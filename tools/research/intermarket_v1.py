"""Frozen trace projection and local JForex plan. No strategy execution."""
import csv
import json
import sys
from datetime import datetime, timedelta, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOC = ROOT / "docs/research/nasdaq-intermarket-context-v1"
SESSION = Path("C:/MoneyWay/session")
STATION = SESSION / "nq-intermarket-v1-4190b7eb"
LIB = ROOT / "tools/market-data/jforex"
sys.path.insert(0, str(LIB))
import custody as c
from custody import check, digest, read

BASE = "4190b7ebbab7907d999e22178d48dd271941fb9d"
ARMS = ("V4", "TP-A", "TP-B")
SYMBOLS = ("USA500.IDX/USD", "USATECH.IDX/USD")
WINDOWS = ("AuditedWindow", "Research")
BOG = timezone(timedelta(hours=-5))


def opening(day):
    return datetime.fromisoformat(day + "T08:30:00").replace(tzinfo=BOG)


def traces():
    """Use the existing six arms in each published output, never the packets."""
    path = DOC.parent / "nasdaq-historical-clock-resolution-v1/membership.tsv"
    with path.open(encoding="utf-8-sig") as stream:
        rows = [r for r in csv.DictReader(stream, delimiter="\t") if r["P1"] == "1"]
    members = {r["day"]: r["cohort"] for r in rows if r["windowEnd"] == "1100"}
    check(len(members) == 583 and len(rows) == 1166 and members ==
          {r["day"]: r["cohort"] for r in rows if r["windowEnd"] == "1130"}, "P1 scope")
    src = DOC.parent / "nasdaq-integrated-v5-causal-lifecycle-v1.ndjson"
    dev = [json.loads(line) for line in read(src).decode("utf-8-sig").splitlines()]
    check(len(dev) == len({x["day"] for x in dev}) == 75, "Development scope")
    labels = [w["series"][i]["label"] for w in dev[0]["windows"] for i in (3, 8, 9)]
    for x in dev:
        for j, w in enumerate(x["windows"]):
            for k, i in enumerate((3, 8, 9)):
                s = w["series"][i]
                check(s["label"] == labels[3*j+k], "Development arm")
                arm = s["arm"]
                yield "Development", x["day"], j, k, arm["slot"], (arm.get("observation") or {}).get("path")
    base = SESSION / "nasdaq-v5-exposed-benchmark-v1-r2-80d46c836dfc/results"
    for day, cohort in sorted(members.items()):
        check(cohort in {"2022", "2023", "2024", "jan-sep-2025", "oct-dec-2025"} and datetime.fromisoformat(day).date().isoformat() == day, "Scope")
        raw = read(base / cohort / "pass-1" / f"session-{day}.json")
        document = json.loads(raw)
        payload = document["payload"]
        check(document["hash"] == digest(raw.split(b'"payload":', 1)[1].rstrip()[:-1])
              and payload["day"] == day and payload["cohort"] == cohort
              and [r["label"] for r in payload["rows"]] == labels, "P1 output " + day)
        for i, r in enumerate(payload["rows"]):
            yield "P1", day, i//3, i % 3, r["source"]["slot"], r["path"]


def projection():
    rows = []
    for pop, day, j, k, slot, _ in traces():
        outcome = slot["outcome"] or {}
        signal, entry = slot["reserved"], outcome.get("entryUtc")
        check(not outcome or signal == outcome["availableAtUtc"], "Reservation time " + day)
        check(not entry or signal and entry > signal, "Entry ordering")
        levels = {x.split("/")[1][-1] for x in slot["keys"]}
        direction = {("H",): "Bearish", ("L",): "Bullish"}.get(tuple(levels), "ND")
        if outcome:
            check(outcome["direction"] == direction, "Direction " + day)
        rows.append([pop, day, WINDOWS[j], ARMS[k], signal or "-", entry or "-", direction])
    check(len(rows) == 658*6, "Trace count")
    return sorted(rows)


def schedule(rows):
    ends = {}
    for pop, day, window, arm, signal, entry, direction in rows:
        if signal == "-":
            continue
        start = opening(day)
        for ts in {signal, entry} - {"-"}:
            cutoff = datetime.fromisoformat(ts)
            elapsed = (cutoff-start).total_seconds()
            check(0 < elapsed <= 180*60 and elapsed % 60 == 0, "Off-grid " + ts)
            ends[pop, day] = max(ends.get((pop, day), 0), int(elapsed//60))
    check(len({day for _, day in ends}) == len(ends), "Population overlap")
    first = [min(k for k in ends if k[0] == p) for p in ("P1", "Development")]
    order = first + sorted(set(ends)-set(first))
    return [(pop, day, int(opening(day).timestamp())*1000, ends[pop, day]) for pop, day in order]


def tsv(header, rows):
    return ("\n".join(["\t".join(header.split())] + ["\t".join(map(str, r)) for r in rows]) + "\n").encode()


def inputs():
    rows = projection()
    plan = schedule(rows)
    return {"events.tsv": tsv("population day window arm signal entry direction", rows),
            "prefixes.tsv": tsv("population day startUtcMs minutes", plan),
            "contract.md": read(DOC / "contract.md").replace(b"\r\n", b"\n")}


def java(plan, seal):
    # Bind the existing local Demo template to exact inclusive first/last M1 opens.
    s = read(LIB / "NQRawArchiveV1.java").decode().replace("\r\n", "\n")
    s = s.replace("NQRawArchiveV1", "MWIntermarketV1").replace(c.MAILBOX, "MWIM_" + seal[:12])
    s = s.replace(c.PLAN, seal)
    a = s.index("    private static final String SYMBOL")
    b = s.index("    private File dir;")
    ranges = ",\n".join("        {%sL, %sL}" % (start, start + (minutes-1)*60000)
                        for _, _, start, minutes in plan)
    s = s[:a] + """    private static final long MINUTE = 60000L;
    private static final long[][] RANGES = {
""" + ranges + "\n    };\n" + s[b:]
    s = s[:s.index("        Instrument symbol")] + s[s.index("        dir = new File"):]
    a = s.index("            long first = FIRST")
    b = s.index("            local(c);", a)
    s = s[:a] + """            long[] range = RANGES[(seq-1)/2];
            long first = range[0], last = range[1];
            String code = seq % 2 == 1 ? "USA500.IDX/USD" : "USATECH.IDX/USD";
            Instrument symbol = Instrument.fromString(code);
            check(symbol != null && code.equals(symbol.toString()));
            OfferSide side = OfferSide.BID;
            String request = run + " " + PLAN + " " + seq + " " + first + " " + last + " " + code + " BID";
""" + s[b:]
    check(s.count("seq <= 122") == 2 and s.count("history.getBars(") == 1, "Reader template")
    return s.replace("seq <= 122", "seq <= " + str(2*len(plan))).encode()


def freeze():
    import monitor
    monitor.guard(monitor.resources(), True)
    files = inputs()
    plan = schedule(projection())
    seal = digest(json.dumps({k: digest(v) for k, v in files.items()}, sort_keys=True).encode())
    files["MWIntermarketV1.java"] = java(plan, seal)
    STATION.mkdir()
    for name, data in files.items():
        c.write(STATION / name, data)
    print(c.report(STATION / "freeze.json", dict(base=BASE, seal=seal, calls=2*len(plan),
          rows=2*sum(p[-1] for p in plan), files={k: digest(v) for k, v in files.items()})))


if __name__ == "__main__" and sys.argv[1:] == ["freeze"]:
    freeze()
