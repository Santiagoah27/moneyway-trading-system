"""Pre-experiment attribution from previously released ledgers. No quote files."""
import csv
import io
from collections import defaultdict
from decimal import Decimal as D
from pathlib import Path

from tools.research import audit_nasdaq_profit_protection as prior
from tools.research import seal_nasdaq_profit_protection as seal
from tools.research.seal_nasdaq_profit_protection import digest, require

DIR = seal.DIR.parent / "nasdaq-entry-risk-invalidation-v1"
BASE = Path("C:/MoneyWay/session/nasdaq-entry-risk-v1-a62718c39dd6")
HEAD = "a62718c39dd638d484ce4bdad6968c266d160e32"
REPRODUCTION = "5f04bc70a636f119a3715c71c0afd1f24202c91a5677036cc39647e714b6924b"


def pinned(file, sha, binary=False):
    raw = file.read_bytes() if binary else file.read_bytes().replace(b"\r\n", b"\n")
    require(digest(raw) == sha, file.name)
    return raw


def plan():
    ledger = pinned(seal.DIR / "SHA256SUMS", "73fc3b9dd02d8c35a9e0ad5ccb61e169aaa0e1ebc18e55262fa2b97b955efd93")
    for line in ledger.decode().splitlines():
        sha, rel = line.split("  ", 1)
        if not rel.startswith("../"):
            pinned(seal.DIR / rel, sha)
    meta = prior.decode((seal.DIR / "p1-reproduction.json").read_bytes())
    require(meta["orderedSessionHashesSha256"] == REPRODUCTION, "Unexpected P1 results")
    pinned(seal.BASE / "results/summary/complete.json", meta["completionSha256"])
    pinned(seal.BASE / "owner-approval.json", meta["ownerApprovalSha256"], True)
    pinned(seal.BASE / "owner-approval.sig", meta["detachedSignatureSha256"], True)
    pinned(seal.clock.DIR / "freeze.json", seal.CLOCK)
    pinned(seal.clock.DIR / "membership.tsv", seal.MEMBERS)
    return prior.decode(pinned(seal.DIR / "manifest.json", prior.SCOPE))


def classify(v4, a, b):
    left, right = v4["source"], b["source"]
    original, slot = left["slot"], right["slot"]
    same = original["reserved"] == slot["reserved"] and original["keys"] == slot["keys"]
    if left["opened"] and right["opened"]:
        if prior.identity(v4) != prior.identity(b):
            return "ChangedEntryOrStop"
        require(prior.identity(v4) == prior.identity(a) and
                prior.outcome(v4)["target"] == prior.outcome(a)["target"], "Near target drift")
        return "Unchanged" if prior.outcome(b)["target"] == prior.outcome(a)["target"] else "TargetOnly"
    if left["opened"]:
        require(same and v4["trigger"] == "StructuralChange" and slot["reason"] == "Invalidated" and
                a["source"]["slot"] == slot, "Unexplained loss of reservation")
        return "SCOriginVeto"
    if right["opened"]:
        if a["source"]["opened"]:
            require(prior.identity(a) == prior.identity(b), "Unpaired opening")
        else:
            require(a["source"]["slot"]["reason"] == "TargetTouchedBeforeModeledEntry", "New gate")
        if original["reason"] == "NoGeometryEligibleSetupInWindow":
            return "Persistence" if a["source"]["opened"] else "PersistenceAndTargetGate"
        require(same and original["reason"] == "TargetTouchedBeforeModeledEntry" and not a["source"]["opened"],
                "Unexplained new entry")
        return "TargetGate"
    return "NoOpening"


def entries():
    for record in prior.sessions(plan(), "p1"):
        for window, name in prior.WINDOWS.items():
            v4, a, b = [r for r in record["controls"] if r["source"]["window"] == window]
            group = classify(v4, a, b)
            if group == "NoOpening":
                continue
            opened = [r["source"]["opened"] for r in (v4, a, b)]
            v, x, y = [prior.outcome(r).get("grossR") for r in (v4, a, b)]
            management = next(w["management"] for w in record["windows"] if w["window"] == window)
            exits = {e["arm"]: e["grossR"] for e in management["exits"]} if management else {}
            signal = management and management["context"]
            source = b if opened[-1] else v4
            trade = prior.outcome(source)
            yield dict(day=record["day"], window=name, mechanism=group, key=source["key"],
                       trigger=source["trigger"], side=trade["direction"], entry=prior.local(trade["entryUtc"]),
                       stopConfirmedAtSignal=signal and signal["stopConfirmed"] == signal["signal"],
                       stopId=trade["stopPivotId"], v4Reason=v4["source"]["slot"]["reason"],
                       nearReason=a["source"]["slot"]["reason"], farReason=b["source"]["slot"]["reason"],
                       v4Open=opened[0], aOpen=opened[1], bOpen=opened[2], v4=v, near=x, far=y,
                       pairedDelta=y - v if group in ("TargetOnly", "Unchanged") and None not in (y, v) else None,
                       protectedDirect=exits.get("D+B1"), protectedStructural=exits.get("D+B2"))


def summary(rows):
    groups = defaultdict(list)
    for row in rows:
        groups[row["window"], row["mechanism"]].append(row)
    for (window, mechanism), block in groups.items():
        old, near, far = [sum(r[k] for r in block) for k in ("v4Open", "aOpen", "bOpen")]
        def total(k):
            return prior.closed_sum(r[k] for r in block)
        yield dict(window=window, mechanism=mechanism, dates=len(block), v4=old, a=near, b=far, countDelta=far-old,
                   oldR=total("v4"), aR=total("near"), bR=total("far"), paired=total("pairedDelta"),
                   directHalf=total("protectedDirect"), structuralHalf=total("protectedStructural"))


def development():
    for line in pinned(seal.DIR.parent / seal.DEV, seal.DEV_PIN).splitlines():
        row = prior.decode(line)
        for w in row["windows"]:
            series = {s["label"].split("Session-B/")[-1]: s["arm"]["slot"] for s in w["series"]
                      if "/Session-B/" in s["label"]}
            def step(policy):
                slot = series[policy + "/SL-A/TP-A"]
                outcome = slot["outcome"] or {}
                return prior.local(outcome.get("entryUtc")), outcome.get("grossR"), slot["reason"]
            steps = [step(k) for k in ("SC-B1/P0T0", "SC-B1/P1T0", "SC-B1/P1T1", "SC-Control/P1T1")]
            if len(set(steps)) == 1 and not steps[0][0]:
                continue
            item = dict(day=row["day"], window=prior.WINDOWS[w["window"]])
            for label, (at, r, why) in zip(("persist", "early", "joint", "withoutSC"), steps):
                item.update({label: at, label+"R": r, label+"Reason": why})
            yield item


def publish(name, rows):
    rows = list(rows)
    require(rows, name)
    buf = io.StringIO()
    writer = csv.writer(buf, delimiter="\t", lineterminator="\n")
    writer.writerow(rows[0])
    for row in rows:
        require(row.keys() == rows[0].keys(), "Columns")
        writer.writerow("ND" if x is None or x == "" else format(x, ".9f") if isinstance(x, D) else x
                        for x in (row[k] for k in rows[0]))
    data = buf.getvalue().encode("utf-8")
    path = DIR / name
    if not path.exists():
        with path.open("xb") as f:
            f.write(data)
    pinned(path, digest(data))
    print(name, len(rows), digest(data))


if __name__ == "__main__":
    data = list(entries())
    publish("attribution.tsv", data)
    publish("mechanisms.tsv", summary(data))
    publish("development-clocks.tsv", development())
