"""Single-use private Development run. Never log price fields or partially release results."""
import datetime as dt
import json
from pathlib import Path
import subprocess
import sys
import time

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
import audit_nasdaq_interruption_eligibility as audit
from audit_nasdaq_interruption_eligibility import c, monitor

BASE = "e507be8692316dae2bb7d342deed2ead336baef6"
APPROVAL = "e173da7ea1b664a9a2c0bd1633d610c7cccc98ce665d055d48071fea3a4e8adb"
VAULT = monitor.STATION.parent / "nq-structural-resumption-v1-e507be86"
BIN = HERE / "bin/Debug/net10.0"
PLAN = VAULT / "freeze.json"
PASSES = ("primary", "repeat")


def canonical(path):
    return c.read(path).replace(b"\r\n", b"\n")


def package():
    proposal = canonical(audit.OUTPUT / "proposal.json")
    c.check(c.digest(proposal) == APPROVAL, "Owner approval")
    spec = json.loads(proposal)
    for key, root in [("input", audit.BASE), ("code", audit.BASE), ("evidence", audit.OUTPUT)]:
        for name, digest in spec[key+"Sha256Utf8Lf"].items():
            c.check(c.digest(canonical(root / name)) == digest, "Frozen dependency " + name)
    c.check(spec["custodyIndexSha256"] == audit.INDEX and spec["calendarSha256Utf8Lf"] == audit.CALENDAR,
            "Population binding")
    return spec


def freeze(spec):
    files = [*BIN.glob("*.dll"), *BIN.glob("*.json"), *HERE.glob("*.cs*"), Path(__file__).resolve(),
             audit.BASE / "src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqStructuralResumption.cs"]
    return dict(approval=APPROVAL, checkpoint=BASE, source=spec["source"], symbol=spec["instrument"],
                strategy=spec["strategy"], version="1.0.0", calendar=audit.CALENDAR, custody=audit.INDEX,
                prefix=spec["evidenceSha256Utf8Lf"]["sessions.tsv"], dates=782, main=738, appendix=44,
                scope="Development exploratory Bid gross vs abstention", adjustments=0, controls=None,
                limitsGiB=dict(start=[16, 3.5, 6.5], running=[10, 3, 6]), bootstrap=["PCG64", 20261203, 49999, 5, 10],
                statistics="NumPy 2.5.5", stressSensitivitiesR=[-0.05, -0.10],
                outputs=[str(VAULT / (p+".jsonl")) for p in PASSES],
                sha256={p.relative_to(audit.BASE).as_posix(): c.digest(c.read(p)) for p in sorted(files)})


def encode(obj):
    return (json.dumps(obj, sort_keys=True, indent=2)+"\n").encode()


def local(stamp):
    return (dt.datetime.fromisoformat(stamp)-dt.timedelta(hours=5)).strftime("%H:%M")


def reconcile(path, mask, seal):
    special = {r["dayBogota"]: r for r in audit.checked_table(audit.OUTPUT / "cuts.tsv",
               package()["evidenceSha256Utf8Lf"]["cuts.tsv"]) if r["side"] == "BID"}
    with path.open(encoding="utf8") as stream:
        for line, row in zip(stream, mask, strict=True):
            item = json.loads(line)
            day = row["dayBogota"]
            result = item["result"]
            state = result["State"]
            trade = result["Trade"] or {}
            c.check(item["date"] == day and item["freeze"] == seal and item["custody"] == audit.INDEX,
                    "Trace binding")
            c.check(state in ("Resolved", "Censored", "NoTrade", "NotEvaluable") and
                    (state == "Resolved") == (trade.get("GrossR") is not None) and
                    (state in ("Resolved", "Censored")) == (trade.get("EntryUtc") is not None),
                    "Outcome conservation")
            if row["prefixStatus"] != "Eligible":
                expected = "NoTrade" if day == "2020-01-02" else "NotEvaluable"
                c.check(state == expected, "Partial decision")
            if day in special:
                prior = special[day]
                c.check(result["Reason"] == prior["state"], "Partial boundary")
                if prior["fourthKnown"] != "-":
                    events = {x["Rule"]: local(x["KnownUtc"]) for x in result["Events"]}
                    refs = result["References"]
                    times = [local(x["ConfirmedUtc"]) for x in refs]
                    closes = ",".join((dt.datetime.fromisoformat(x["OpenUtc"]) +
                                      dt.timedelta(minutes=5, hours=-5)).strftime("%H:%M") for x in refs)
                    c.check(times[-1] == prior["fourthKnown"] and closes == prior["extremeCloses"]
                            and events["Pullback"] == prior["pullbackKnown"] and events["Freeze"] == prior["freezeKnown"]
                            and local(result["KnownUtc"]) == prior["establishedAt"], "Terminal reference")
                else:
                    c.check(local(result["EvidenceThroughUtc"]) == prior["through"], "Partial cutoff")


def run():
    c.check(Path.cwd() == audit.BASE and subprocess.check_output(["git", "rev-parse", "HEAD"], text=True).strip()
            == BASE, "Checkpoint")
    monitor.guard(monitor.resources(), True)
    c.check(not PLAN.exists(), "Attempt already frozen")
    spec = package()
    rows = audit.screen(audit.private_activity())
    plan = freeze(spec)
    c.check(c.digest(audit.table(rows)) == plan["prefix"], "Eligibility membership")
    c.write(PLAN, encode(plan))
    seal = c.digest(c.read(PLAN))
    evidence = {}
    for name in PASSES:
        low = monitor.resources()[:3]
        monitor.guard(low, True)
        c.check(c.read(PLAN) == encode(freeze(package())), "Release drift")
        c.write(VAULT / (name+".started"), encode(dict(seal=seal, utc=dt.datetime.now(dt.UTC).isoformat())))
        start = time.monotonic()
        proc = subprocess.Popen(["dotnet", str(BIN / "StructuralResumption.dll"), name, seal])
        try:
            while proc.poll() is None:
                low = list(map(min, low, monitor.resources()[:3]))
                time.sleep(.25)
        except BaseException:
            proc.terminate()
            raise
        c.check(proc.returncode == 0, "Replay interrupted")
        path = VAULT / (name+".jsonl")
        reconcile(path, rows, seal)
        evidence[name] = dict(sha256=c.digest(c.read(path)), seconds=round(time.monotonic()-start, 3), lowBytes=low)
        print(name, "reconciled", flush=True)
    c.check(evidence["primary"]["sha256"] == evidence["repeat"]["sha256"], "Replay mismatch")
    evidence["freeze"] = seal
    c.write(VAULT / "verified.json", encode(evidence))
    print(evidence)


if __name__ == "__main__":
    run()
