"""Freeze just the authorized dates, prior ledger identities and new hypotheses."""
import json

from tools.research.audit_nasdaq_entry_mechanisms import (
    DIR, HEAD, REPRODUCTION, digest, pinned, plan, prior, require, seal,
)

PROTOCOL = "ebdc9b9a1b4cb2534e98573845ec861206e301be5e1c9f7e6dd895d9e8adbd6e"
ATTRIBUTION = "036df5f80238ff50b18413537fa0a397069686106e3a9c0b8631a3b952ae9707"


def manifest():
    scope = plan()
    pinned(DIR / "protocol.md", PROTOCOL)
    pinned(DIR / "phase-1.md", ATTRIBUTION)
    result = json.loads((seal.BASE / "results/summary/complete.json").read_bytes())
    require(result["scope"] == prior.SCOPE and result["passes"] == 2 and
            digest(json.dumps(result["hashes"], separators=(",", ":")).encode()) == REPRODUCTION,
            "Unexpected released control set")
    sessions = [dict(pin, profitSha256=h) for pin, h in zip(scope["sessions"], result["hashes"], strict=True)]
    return dict(scope, id="EXP-NQ-ENTRY-RISK-INVALIDATION-V1", baseline=HEAD,
                protocol=PROTOCOL, attribution=ATTRIBUTION, control=prior.SCOPE,
                controlRecord=result["approval"]["recordSha256"], sessions=sessions,
                arms=["V4", "A1", "A2", "B1", "B2", "C", "D50", "D+B1", "D+B2",
                      "F2-A", "F2-B", "G1-A", "G1-B", "G1+B1", "G1+B2"],
                diagnostics=["E1", "E2", "F1", "G2", "SC-Wick", "B1/P0T0", "B1/P1T0", "B1/P1T1", "Control/P1T1"])


def encoded():
    return (json.dumps(manifest(), indent=2) + "\n").encode("ascii")


if __name__ == "__main__":
    content = encoded()
    target = DIR / "manifest.json"
    if target.exists():
        require(target.read_bytes().replace(b"\r\n", b"\n") == content, "Frozen manifest changed")
    else:
        with target.open("xb") as output:
            output.write(content)
    print(digest(content))
