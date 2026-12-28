"""Offline attribution of already recorded events. No evaluator, candles or alternate fills."""
import csv
from datetime import datetime, timedelta
from decimal import Decimal, localcontext
import hashlib
import io
import json
from pathlib import Path

BASE = Path(__file__).resolve().parents[3]
SOURCE = Path("C:/MoneyWay/session/nq-structural-resumption-v1-e507be86")
PRIVATE = Path("C:/MoneyWay/session/nq-structural-opportunity-v1-e561f19a")
PUBLIC = BASE / "docs/research/nasdaq-structural-opportunity-consumption-v1"
BOOK = BASE / "docs/research/nasdaq-structural-resumption-economic-v1/sessions.tsv"
SEAL = "0a5ea4a1b4af7de8141e0fc740c5084d6a3381928fe668ffb64be663a70db578"
TRACE = "b8b1f835ae824e22b4f648f66457b7ce31dc18a03def100075acbec8fe0562f0"
LEDGER = "799c3a8af819e7fa9e85fdfebf3864bb5ac6807e34a095e7c3a81c7825b12e4b"
MINUTE = timedelta(minutes=1)


def check(ok):
    if not ok:
        raise ValueError("Trace, coordinate or reconciliation mismatch")


def digest(data):
    return hashlib.sha256(data).hexdigest()


def clock(utc):
    return (utc - timedelta(hours=5)).strftime("%H:%M")


def measure(item):
    result = item["result"]
    t = result["Trade"]
    check(t["Direction"] in (0, 1))
    buy = t["Direction"] == 0
    sign = 1 if buy else -1
    pivot = result["References"]
    events = result["Events"]
    fourth = "BuyFourth" if buy else "SellFourth"
    codes = [fourth, "Pullback", "Freeze", "Reserve", "ModeledOpen"]
    selected = [e for e in events if e["Rule"] in codes]
    check([e["Rule"] for e in selected] == codes and selected[0]["Boundary"] is None)
    a, b, f, s, k = [datetime.fromisoformat(e["KnownUtc"]) for e in selected]
    o = datetime.fromisoformat(t["EntryUtc"])
    check(a < b < f <= s and s + MINUTE == o and o + MINUTE == k)
    check("08:30" <= clock(a) < clock(o) < "11:00" and t["AvailableAtUtc"] == selected[3]["KnownUtc"]
          and t["EntryEvidenceCloseUtc"] == selected[4]["KnownUtc"])
    check(len(pivot) == 4 and pivot[3]["ConfirmedUtc"] == selected[0]["KnownUtc"])
    check([p["High"] for p in pivot] == [buy, not buy, buy, not buy])
    check(all(datetime.fromisoformat(p["OpenUtc"]) + 10*MINUTE == datetime.fromisoformat(p["ConfirmedUtc"]) <= a
              for p in pivot))
    check(all((p["ConfirmedUtc"], p["Price"]) == (e["KnownUtc"], e["Boundary"])
              for p, e in zip(pivot, [e for e in events if e["Rule"] in ("High", "Low")][-4:], strict=True)))
    sl, tp = pivot[3]["Price"], pivot[2]["Price"]
    check((sl, tp) == (t["Stop"], t["Target"]) and t["EntryPrice"] == selected[4]["Boundary"])
    width = sign * (tp-sl)
    # Directed coordinate measured from the stop. P and F are thresholds, never closing prices.
    p, h, r, x = [sign*(e["Boundary"]-sl) for e in selected[1:]]
    check(0 < p <= h < r < width and 0 < x < width)
    check([e["Boundary"] for e in events if e["Rule"] in ("Pullback", "Extend")][-1] == selected[2]["Boundary"])
    key = dict(day=item["date"], side="BUY" if buy else "SELL")
    private = []
    for stage, at, known, ref, edge in [
        ("M5Confirmed", a, a, None, None), ("FirstOppositeClose", b, b, None, p),
        ("RangeFrozen", f, f, None, h), ("M1Realigned", s, s, r, None),
        ("Reserved", s, s, r, None), ("ModeledOpen", o, k, x, None)
    ]:
        private.append(dict(**key, trace=item["trace"], identity=t["RealignmentId"], stage=stage,
                            eventUtc=at.isoformat(), knownUtc=known.isoformat(),
                            referenceBid=sl+sign*ref if ref is not None else None,
                            rangeEdge=sl+sign*edge if edge is not None else None,
                            target=tp, stop=sl, reward=width-ref if ref is not None else None, risk=ref,
                            ratio=(width-ref)/ref if ref is not None else None,
                            signedFromFirstEdge=ref-p if ref is not None else None,
                            minutesSinceConfirmation=(at-a)//MINUTE))
    # The signed change in log(reward/risk) splits exactly into numerator and denominator terms.
    def split(left, right):
        return (((width-right)/(width-left)).ln(), (left/right).ln())

    pc, pb = split(p, r)
    dc, db = split(r, x)
    public = dict(**key, targetPivot=clock(datetime.fromisoformat(pivot[2]["OpenUtc"])),
                  stopPivot=clock(datetime.fromisoformat(pivot[3]["OpenUtc"])), changed=0,
                  confirm=clock(a), pullback=clock(b), freeze=clock(f), realign=clock(s),
                  reserve=clock(s), opening=clock(o), knownOpen=clock(k),
                  toPullbackMin=(b-a)//MINUTE, toRealignMin=(s-b)//MINUTE, waitMin=(o-s)//MINUTE,
                  width=width, confirmRR=None, pullbackCloseRR=None, firstEdgeRR=(width-p)/p,
                  frozenEdgeRR=(width-h)/h, edgeExtension=h-p, reclaimBeyondEdge=r-h, minAdvanceBound=r-p,
                  minAdvancePct=100*(r-p)/width, signalReward=width-r, signalRisk=r, signalRR=(width-r)/r,
                  waitAdvance=x-r, waitPct=100*(x-r)/width, openReward=width-x, openRisk=x, openRR=(width-x)/x,
                  logEdgeSignalTP=pc, logEdgeSignalSL=pb, logSignalOpenTP=dc, logSignalOpenSL=db,
                  edgeSignalOpenBelowOne="".join("Y" if 2*v > width else "N" for v in (p,r,x)),
                  waitWorse=int(x>r), grossR=t["GrossR"])
    return public, private


def reconstruct():
    raw = (SOURCE / "primary.jsonl").read_bytes()
    book = BOOK.read_bytes().replace(b"\r\n", b"\n")
    check(digest(raw) == digest((SOURCE / "repeat.jsonl").read_bytes()) == TRACE and
          digest((SOURCE / "freeze.json").read_bytes()) == SEAL and digest(book) == LEDGER)
    ledger = list(csv.DictReader(io.StringIO(book.decode()), delimiter="\t"))
    check(len(ledger) == len(set(r["day"] for r in ledger)) == 782)
    public, private = [], []
    for line, day in zip(raw.splitlines(), ledger, strict=True):
        item = json.loads(line, parse_float=Decimal, parse_int=Decimal)
        result = item["result"]
        check(item["freeze"] == SEAL and item["date"] == day["day"] and result["State"] == day["state"])
        if result["State"] != "Resolved":
            check(day["grossR"] == "ND" and not (result["Trade"] or {}).get("EntryUtc"))
            continue
        row, stages = measure(item)
        check(row["side"] == day["direction"] and day["open"] == row["opening"]
              and abs(row["grossR"]-Decimal(day["grossR"])) <= Decimal("0.000000005"))
        public.append(row)
        private.extend(stages)
    check(len(public) == 73 and len(private) == 438)
    return public, private


def publish(path, rows):
    buf = io.StringIO()
    writer = csv.DictWriter(buf, delimiter="\t", fieldnames=rows[0], lineterminator="\n")
    writer.writeheader()
    for row in rows:
        writer.writerow({key: "ND" if val is None else f"{val:.10f}" if isinstance(val, Decimal) else val
                         for key, val in row.items()})
    data = buf.getvalue().encode()
    path.parent.mkdir(exist_ok=True)
    if not path.exists():
        with path.open("xb") as stream:
            stream.write(data)
    check(path.read_bytes().replace(b"\r\n", b"\n") == data)
    print(path.name, len(rows), digest(data))


if __name__ == "__main__":
    with localcontext() as ctx:
        ctx.prec = 40
        matrix, stages = reconstruct()
        publish(PRIVATE / "stages.tsv", stages)
        publish(PUBLIC / "attribution.tsv", matrix)
