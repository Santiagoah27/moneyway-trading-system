"""Bind the exposed calendar and reconstruct prior attribution using released results only."""
import csv
import io
import json
from collections import Counter
from decimal import Decimal as D
from pathlib import Path

from tools.research import compare_nasdaq_entry_risk as risk
from tools.research.audit_nasdaq_entry_mechanisms import digest, pinned, require, seal

DIR = risk.DIR.parent / "nasdaq-target-identity-persistence-v1"
BASE = Path("C:/MoneyWay/session/nasdaq-target-identity-v1-7e4b525ecdf0")
HEAD = "7e4b525ecdf0abc3e6688c6c5488263516d67bbe"
PROTOCOL = "071e40db37944400ff88cc5d4aaaf96c4ce6ccb6ca086339078033bb433c8d36"
ORDERED = "72c862689cd94e6948059722d01215219b665af5509203cabae375fa4c2f85e3"
CLOCKS = ["Off", "P0T0", "P1T0", "P1T1"]
ARMS = ["V4", *[f"{c}-{t}" for c in CLOCKS for t in "AB"], "B1", "B2", "D50",
        "D+B1", "D+B2", "Off-D+B1", "Off-D+B2"]


def publish(path, data, write):
    if write and not path.exists():
        with path.open("xb") as stream:
            stream.write(data)
    pinned(path, digest(data))
    print(path.name, digest(data))


def released(folder, name):
    with (folder / f"{name}.tsv").open(encoding="utf-8", newline="") as f:
        return list(csv.DictReader(f, delimiter="\t"))


def reconstruction():
    trades = {(x["day"], x["window"], x["arm"]): x for x in released(risk.DIR, "p1-exits")}
    cases = released(risk.DIR, "attribution")
    summary = {}
    out = []
    for w in ("1100", "1130"):
        rows = [x for x in cases if x["window"] == w]
        groups = Counter(x["mechanism"] for x in rows)
        require(groups == dict(Unchanged=23 if w == "1100" else 24, Persistence=19 if w == "1100" else 20,
                               TargetOnly=13, SCOriginVeto=4, TargetGate=6,
                               PersistenceAndTargetGate=2 if w == "1100" else 3), w)
        for x in rows:
            key = x["day"], w
            v, a, b = [trades.get((*key, name), {}) for name in ("V4", "A1", "A2")]
            original = b or v
            if v and b:
                for k in ("key", "buy", "entry", "price", "stopId", "stop"):
                    require(v[k] == b[k] == a[k], "Changed entry")
                require(v["target"] == a["target"] and
                        (a["target"] != b["target"]) == (x["mechanism"] == "TargetOnly"), "Changed TP")
            if x["mechanism"] != "Unchanged":
                sign = 1 if original["buy"] == "True" else -1
                item = dict(x, price=original["price"], sl=original["stop"], risk=original["risk"])
                for label, leg in zip(("v4", "a", "b"), (v, a, b)):
                    item[label + "Target"] = leg.get("target", "ND")
                    item[label + "Distance"] = sign * (D(leg["target"]) - D(leg["price"])) if leg else None
                out.append(item)
        def total(field, mechanisms):
            return sum(D(x[field]) for x in rows if x["mechanism"] in mechanisms and x[field] != "ND")
        summary[w] = dict(target=total("pairedDelta", ["TargetOnly"]),
                          persistence=total("far", ["Persistence"]),
                          remaining=total("far", ["TargetGate", "PersistenceAndTargetGate"]),
                          veto=-total("v4", ["SCOriginVeto"]))
        for name, old in (("V4", "v4"), ("A1", "near"), ("A2", "far"),
                          ("D+B1", "protectedDirect"), ("D+B2", "protectedStructural")):
            expected = next(r for r in released(seal.DIR, "p1-metrics")
                            if r["window"] == w and r["arm"] == name and r["year"] == "All")
            require(abs(total(old, groups) - D(expected["grossR"])) < D(".0000001"), name)
    buf = io.StringIO()
    writer = csv.writer(buf, delimiter="\t", lineterminator="\n")
    writer.writerow(out[0])
    for x in out:
        writer.writerow("ND" if v is None else v for v in x.values())
    return buf.getvalue().encode("utf-8"), summary


def manifest():
    for folder, sha in ((risk.DIR, "9545fa71b6523845c63f646c2d83243c628addf0a3d234f85e0544a36403a40c"),
                        (seal.DIR, "73fc3b9dd02d8c35a9e0ad5ccb61e169aaa0e1ebc18e55262fa2b97b955efd93")):
        for line in pinned(folder / "SHA256SUMS", sha).decode().splitlines():
            checksum, rel = line.split("  ", 1)
            if not rel.startswith("../"):
                pinned(folder / rel, checksum)
    pinned(DIR / "protocol.md", PROTOCOL)
    scope = json.loads(pinned(risk.DIR / "manifest.json", risk.SCOPE))
    meta = json.loads((risk.DIR / "p1-reproduction.json").read_bytes())
    prior = json.loads(pinned(risk.BASE / "results/summary/complete.json", meta["completionSha256"], True))
    require(prior["scope"] == risk.SCOPE and prior["passes"] == 2 and len(prior["hashes"]) == 583 and
            digest(json.dumps(prior["hashes"], separators=(",", ":")).encode()) == ORDERED, "E/F/G")
    for f, key in [("owner-approval.json", "ownerApprovalSha256"), ("owner-approval.sig", "detachedSignatureSha256")]:
        pinned(risk.BASE / f, meta[key], True)
    sessions = [dict(day, riskSha256=h) for day, h in zip(scope["sessions"], prior["hashes"], strict=True)]
    return dict(scope, id="EXP-NQ-TARGET-IDENTITY-PERSISTENCE-V1", baseline=HEAD, protocol=PROTOCOL,
                attribution=digest(reconstruction()[0]), riskScope=risk.SCOPE, riskRecord=meta["ownerApprovalSha256"],
                sessions=sessions, arms=ARMS, diagnostics=["I2", "J1", "J2", "SC-B1", "SC-B2"])


def encoded():
    return (json.dumps(manifest(), indent=2) + "\n").encode("ascii")


if __name__ == "__main__":
    content = encoded()
    rows, evidence = reconstruction()
    print(evidence)
    publish(DIR / "baseline.tsv", rows, True)
    publish(DIR / "manifest.json", content, True)
