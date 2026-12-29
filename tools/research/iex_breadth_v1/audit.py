"""Offline Nasdaq breadth qualification. No credentials, network or trading logic."""
from collections import Counter
from datetime import datetime, timedelta, timezone
from decimal import Decimal
from hashlib import sha256
import json
from pathlib import Path
import re

PIN = "c9a1495cd89c51630a4a1ca685a135ccbe0939d991196b3a8ca5581b32205129"
# New York UTC offsets for the observation and preceding session separately.
DATES = (
    ("2020-12-18", "2020-12-17", -5, -5, 103),
    ("2020-12-21", "2020-12-18", -5, -5, 102),
    ("2021-03-12", "2021-03-11", -5, -5, 102),
    ("2021-03-15", "2021-03-12", -4, -5, 102),
    ("2021-11-05", "2021-11-04", -4, -4, 102),
    ("2021-11-08", "2021-11-05", -5, -4, 102),
)


def check(ok, code):
    if not ok:
        raise ValueError(code)


def digest(blob):
    return sha256(blob).hexdigest()


def encode(data):
    return (json.dumps(data, sort_keys=True, separators=(",", ":"), allow_nan=False) + "\n").encode()


def instant(date, clock, offset):
    local = datetime.fromisoformat(date + "T" + clock).replace(tzinfo=timezone(timedelta(hours=offset)))
    return local.astimezone(timezone.utc)


def stamp(t):
    return t.strftime("%Y-%m-%dT%H:%M:%SZ")


def plan(blob):
    check(digest(blob) == PIN, "universe")
    jobs = []
    for item, (day, prior, off, earlier, size) in zip(json.loads(blob), DATES, strict=True):
        names = item["symbols"]
        check(day == item["date"] and len(names) == size and sorted(set(names)) == names
              and all(re.fullmatch("[A-Z]{1,5}", x) for x in names), "membership")
        for frame, start, seconds, count in (
            ("1Day", instant(prior, "00:00", earlier), 86400, 1),
            ("1Min", instant(day, "09:58", off), 300, 5),
        ):
            jobs.append(dict(symbols=",".join(names), timeframe=frame, start=stamp(start),
                             end=stamp(start + timedelta(seconds=seconds-1)), feed="iex",
                             adjustment="raw", asof=day, sort="asc", limit=size*count))
    check(len(jobs) == 12 and sum(q["limit"] for q in jobs) == 3678, "budget")
    return jobs


def unique(items):
    d = dict(items)
    check(len(d) == len(items), "duplicate_field")
    return d


def valid(bar):
    keys = ("o", "h", "l", "c", "v", "n")
    if not all(type(bar.get(k)) in (int, Decimal) and Decimal(bar[k]).is_finite()
               and bar[k] > 0 for k in keys):
        return False
    return (bar["l"] <= min(bar["o"], bar["c"]) <= max(bar["o"], bar["c"]) <= bar["h"]
            and bar["n"] == int(bar["n"]) and bar["v"] == int(bar["v"]))


def parse(job, raw):
    response = json.loads(raw, parse_float=Decimal, object_pairs_hook=unique)
    check(response.get("next_page_token") in (None, ""), "pagination")
    check(response.get("feed", "iex") == "iex", "feed")
    check(isinstance(response.get("bars"), dict), "shape")
    symbols = set(job["symbols"].split(","))
    start = datetime.fromisoformat(job["start"])
    allowed = {start + timedelta(minutes=i): i for i in range(1 if job["timeframe"] == "1Day" else 5)}
    cells = {}
    for name, bars in response["bars"].items():
        check(name in symbols and isinstance(bars, list), "unexpected_symbol_or_shape")
        for bar in bars:
            ts = datetime.fromisoformat(bar["t"])
            check(ts.tzinfo is not None and ts in allowed, "timestamp")
            key = name, allowed[ts]
            check(key not in cells, "duplicate")
            cells[key] = bar["c"] if valid(bar) else None
    check(len(cells) <= job["limit"], "oversize")
    return cells


def summarize(states):
    n = len(states)
    counts = Counter(states)
    check(n and set(counts) <= set("ADUX"), "states")
    a, d, u, x = (counts[c] for c in "ADUX")
    check(a+d+u+x == n, "conservation")
    return dict(N=n, A=a, D=d, U=u, X=x, B=(a-d)/(n-x) if x < n else None,
                lower=(a-d-x)/n, upper=(a-d+x)/n)


def classify(day, symbols, refs, minutes, ambiguous=()):
    """Compute observed raw IEX relations. Unresolved identity/action pairs are unknown."""
    rows, totals = [], []
    for name in symbols:
        ref = refs.get((name, 0))
        states, reasons = "", []
        for i in range(5):
            key = (name, i)
            value = minutes.get(key)
            reasons_here = []
            if name in ambiguous:
                reasons_here.append("identity_or_action")
            if ref is None:
                reasons_here.append("invalid_reference" if (name, 0) in refs else "missing_reference")
            if value is None:
                reasons_here.append("invalid_minute" if key in minutes else "missing_minute")
            states += "X" if reasons_here else "A" if value > ref else "D" if value < ref else "U"
            reasons.append(reasons_here)
        rows.append(dict(date=day, symbol=name, daily=ref is not None,
                         minuteMask="".join("1" if minutes.get((name, i)) is not None else "0"
                                            for i in range(5)), states=states, reasons=reasons))
    for i in range(5):
        totals.append(dict(date=day, minute=(datetime.fromisoformat(day + "T09:58")
                           + timedelta(minutes=i)).strftime("%H:%M"),
                           **summarize([r["states"][i] for r in rows])))
    return rows, totals


def replay(root):
    root = Path(root)
    jobs = plan((root / "universe.json").read_bytes())
    archive = root / "capture"
    rows, totals, receipts = [], [], []
    chain = PIN
    for idx, job in enumerate(jobs, 1):
        stem = archive / f"{idx:02}"
        request = stem.with_suffix(".request").read_bytes()
        raw = stem.with_suffix(".json").read_bytes()
        receipt = stem.with_suffix(".receipt").read_bytes()
        info = json.loads(receipt)
        check(request == encode(job) and info["request"] == digest(request)
              and info["body"] == digest(raw) and info["previous"] == chain
              and info["sequence"] == idx and info["status"] == 200, "custody")
        cells = parse(job, raw)
        check(len(cells) == info["count"] and sum(c is None for c in cells.values()) == info["invalid"],
              "counts")
        chain = digest(receipt)
        receipts.append(info)
        if idx % 2:
            refs = cells
        else:
            check(job["symbols"] == jobs[idx-2]["symbols"], "pair")
            matrix, metrics = classify(job["asof"], job["symbols"].split(","), refs, cells)
            rows.extend(matrix)
            totals.extend(metrics)
    check(len(rows) == 613 and len(totals) == 30 and sum(t["N"] for t in totals) == 3065, "size")
    return dict(chain=chain, requests=len(receipts), records=sum(r["count"] for r in receipts),
                components=rows, minutes=totals)


if __name__ == "__main__":
    import sys
    base = Path(sys.argv[1])
    result = encode(replay(base))
    check(result == (base / "capture" / "result.json").read_bytes(), "reproduction")
    print("Reproduced", digest(result))
