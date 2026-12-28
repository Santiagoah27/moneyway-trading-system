"""Single release, two passes. Pair only against previously sealed control traces."""
import datetime as dt
import json
from pathlib import Path
import subprocess
import sys
import time

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "StructuralResumption"))
import execute as control
from execute import audit, c, monitor, encode, canonical, PASSES

BASE = "c067a9cd9f371ab4362653907f0509f9fd9b09de"
ID = "EXP-NQ-INTERNAL-PIVOT-RECLAIM-V1"
SEAL = "0a5ea4a1b4af7de8141e0fc740c5084d6a3381928fe668ffb64be663a70db578"
REFERENCE = "b8b1f835ae824e22b4f648f66457b7ce31dc18a03def100075acbec8fe0562f0"
VAULT = control.VAULT.parent / "nq-internal-pivot-reclaim-v1-c067a9cd"
DOC = audit.DOC / "nasdaq-internal-pivot-reclaim-v1"
PLAN = VAULT / "freeze.json"
BIN = HERE / "bin/Debug/net10.0"
APP = audit.BASE / "src/backend/MoneyWay.Application/Research/Nasdaq"


def verify_control():
    c.check(c.digest(c.read(control.PLAN)) == SEAL, "Frozen control")
    old = json.loads(c.read(control.PLAN))
    for name, expected in old["sha256"].items():
        if name.endswith((".py", ".cs", ".csproj")):
            c.check(c.digest(canonical(audit.BASE / name)) == expected, "Control source drift")
    for name in PASSES:
        c.check(c.digest(c.read(control.VAULT / (name+".jsonl"))) == REFERENCE, "Control trace")


def freeze():
    spec = control.package()
    paths = [*BIN.glob("*.dll"), *BIN.glob("*.json"), *HERE.glob("*.cs*"), Path(__file__).resolve(),
             DOC / "contract.md", control.HERE / "report.py",
             audit.BASE / "tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqInternalPivotReclaimTests.cs"]
    for stem in ("NasdaqInternalPivotReclaim", "NasdaqStructuralResumption", "StrictConfirmedPivots",
                 "NasdaqPersistenceGeometry", "NasdaqEntryRisk", "M1RealignmentCandidate", "NasdaqResearchTradeSimulation"):
        paths.append(APP / (stem+".cs"))
    return dict(strategy=ID, version="1.0.0", checkpoint=BASE, baseline=SEAL, reference=REFERENCE,
                population=audit.CALENDAR, observations=782, main=738, annex=44, custody=audit.INDEX,
                mask=spec["evidenceSha256Utf8Lf"]["sessions.tsv"], source=spec["source"], instrument=spec["instrument"],
                scope="Exploratory Development Bid only", limitsGiB=dict(start=[16,3.5,6.5], running=[10,3,6]),
                bootstrap=["PCG64",20261203,49999,5,10], variants=1, searches=0,
                outputs=[str(VAULT / (n+".jsonl")) for n in PASSES],
                sha256={p.relative_to(audit.BASE).as_posix(): c.digest(c.read(p)) for p in paths})


def reconcile(row, item, seal):
    c.check(item["date"] == row["date"] and item["strategy"] == ID and item["freeze"] == seal and
            item["custody"] == audit.INDEX and row["freeze"] == SEAL, "Lineage")
    x, y, pivot = row["result"], item["result"], item["pivot"]
    trade = y["Trade"] or {}
    c.check(y["State"] in ("NoTrade", "Resolved", "Censored", "NotEvaluable")
            and (y["State"] == "Resolved") == (trade.get("GrossR") is not None)
            and (y["State"] in ("Resolved","Censored")) == (trade.get("EntryUtc") is not None), "State")
    if not pivot:
        c.check(x == y, "Fallback drift")
        return
    c.check(x["References"] == y["References"] and len(y["References"]) == 4, "M5 change")
    reserves = [e for e in y["Events"] if e["Rule"] == "Reserve"]
    c.check(len(reserves) == 1 and reserves[0]["KnownUtc"] == pivot["BrokenUtc"], "Reservation")
    broken = pivot["BrokenUtc"]
    c.check([e for e in x["Events"] if e["KnownUtc"] <= broken] ==
            [e for e in y["Events"] if e["KnownUtc"] <= broken and e["Rule"] != "Reserve"],
            "Pre-reservation divergence")
    c.check(all(e["KnownUtc"] > broken for e in x["Events"] if e["Rule"] == "Reserve"), "Original priority")
    parse = dt.datetime.fromisoformat
    minute = dt.timedelta(minutes=1)
    events = {e["Rule"]: e for e in y["Events"]}
    c.check(parse(events["Pullback"]["KnownUtc"])-minute <= parse(pivot["ExtremeOpenUtc"]) and
            parse(pivot["ExtremeOpenUtc"])+2*minute == parse(pivot["ConfirmedUtc"]) < parse(broken) and
            parse(pivot["ConfirmedUtc"]) <= parse(events["Freeze"]["KnownUtc"]), "Unavailable pivot")
    tp, sl = y["References"][2:]
    sign = 1 if tp["High"] else -1
    signal = reserves[0]["Boundary"]
    c.check(sign*(signal-pivot["Price"]) > 0 and sign*(signal-events["Freeze"]["Boundary"]) <= 0 and
            sign*(tp["Price"]-signal) > 0 and sign*(signal-sl["Price"]) > 0 and sl["ConfirmedUtc"] < broken,
            "Non-internal or invalid signal")
    if trade:
        c.check(trade["Target"] == tp["Price"] and trade["Stop"] == sl["Price"] and
                trade["AvailableAtUtc"] == broken, "Bracket changed")
        if trade["EntryUtc"]:
            c.check(parse(trade["EntryUtc"]) == parse(broken)+minute and
                    parse(trade["EntryEvidenceCloseUtc"]) == parse(broken)+2*minute, "Delay")


def main():
    c.check(Path.cwd() == audit.BASE and subprocess.check_output(["git","rev-parse","HEAD"], text=True).strip()
            == BASE, "Checkpoint")
    monitor.guard(monitor.resources(), True)
    verify_control()
    c.check(not PLAN.exists(), "Attempt already frozen")
    spec = freeze()
    rows = audit.screen(audit.private_activity())
    c.check(c.digest(audit.table(rows)) == spec["mask"], "Population")
    VAULT.mkdir(exist_ok=True)
    c.write(PLAN, encode(spec))
    seal = c.digest(c.read(PLAN))
    print("Frozen", seal, flush=True)
    evidence = {"freeze": seal}
    for name in PASSES:
        low = monitor.resources()[:3]
        monitor.guard(low, True)
        c.check(encode(freeze()) == c.read(PLAN) == encode(spec), "Binding")
        c.write(VAULT / (name+".started"), encode(dict(seal=seal, utc=dt.datetime.now(dt.UTC).isoformat())))
        start = time.monotonic()
        proc = subprocess.Popen(["dotnet",str(BIN / "InternalPivotReclaim.dll"),name,seal])
        try:
            while proc.poll() is None:
                low = list(map(min,low,monitor.resources()[:3]))
                time.sleep(.25)
        except BaseException:
            proc.terminate()
            raise
        c.check(proc.returncode == 0, "Interrupted")
        path = VAULT / (name+".jsonl")
        with (control.VAULT / (name+".jsonl")).open() as old, path.open() as new:
            for a,b,day in zip(old,new,rows,strict=True):
                item = json.loads(b)
                c.check(day["dayBogota"] == item["date"], "Calendar")
                reconcile(json.loads(a), item, seal)
        evidence[name] = dict(sha256=c.digest(c.read(path)), seconds=round(time.monotonic()-start,3), lowBytes=low)
    verify_control()
    c.check(evidence["primary"]["sha256"] == evidence["repeat"]["sha256"], "Mismatch")
    c.write(VAULT / "verified.json",encode(evidence))
    print(evidence)


if __name__ == "__main__":
    main()
