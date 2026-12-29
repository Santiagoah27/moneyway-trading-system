"""Derive the recovery reader from the private frozen V2 sources, without editing them."""
import hashlib
import json
from pathlib import Path

V3 = Path("C:/MoneyWay/session/nq-direction-v3-77fc59cf")
V2 = V3.parent/"nq-direction-v2-049caa0f"
HERE = V3/"recovery-067"
PIN = "d50154ab55efe1c1430d277a8fc1c6e940d37ae1d8b39b3a99c8f298eed8b420"
INCIDENT = "e0b2afe3c6232a81745c72f8d95aa4ce10c7b8b10a5e1aa0e3e89333b2cd7146"
SOURCES = ("prepare.py", "recover.py", "test_recovery.py", "Iniciar-68.cmd",
           "core67.py", "NQDirectionV3R.java", "NQArchiveOffline.java")


def replace(text, old, new):
    if text.count(old) != 1:
        raise ValueError("Unexpected source layout: "+old)
    return text.replace(old, new)


def source(name, pin):
    path = V2/name
    raw = path.read_bytes()
    if path.resolve() != path or hashlib.sha256(raw).hexdigest() != pin:
        raise ValueError(name)
    return raw.decode()


def derived():
    java = source("NQDirectionV2.java", "82bd7336529c2e595e6eb410fffff629571d5d546c2098957bc265256176900f")
    java = java.replace("NQDirectionV2", "NQDirectionV3R")
    java = replace(java, "seq >= 1 && seq <= 204", "seq == 68")
    java = replace(java, " && (v > 0 || h == l)", " && Double.isFinite(l)")
    java = replace(java, "Double.isFinite(h)", "Double.isFinite(o) && Double.isFinite(c) && Double.isFinite(h)")
    yield "NQDirectionV3R.java", java

    stub = source("NQArchiveOffline.java", "5639d3baff4146d64f7364933ad697e5e4e10db358894988ae1e0ee1e7d8cf27")
    stub = replace(stub, "new NQDirectionV2()", "new NQDirectionV3R()")
    stub = replace(stub, "int n = requests++;", "int n = 67 + requests++;")
    stub = replace(stub, "(getVolume() == 0 ? 0 : 1)", "1")
    yield "NQArchiveOffline.java", stub

    core = source("custody.py", "f9acb455d706a21952ce6ac385262c5c5f98885cc15e0624657f56687f87087d")
    core = replace(core, " and (volume or low == high)", "")
    core = replace(core, "    differences = flat_positive", "    unknown = []\n    differences = flat_positive")
    core = replace(core, "            zeros += mask == 7",
                   "            zeros += mask == 7\n            if mask == 3:\n                unknown.append(t)")
    core = replace(core, "flatZero=zeros)", 'flatZero=zeros, **({"zeroMovingUtcMs": unknown} if unknown else {}))')
    # Sequence 67 must still have its original grant. Its sole exception is handled by
    # the recovery subclass, which requires a pinned incident and no original result.
    core = replace(core, 'first is None and (self.box / f"{n}.result").is_file()',
                   'first is None and (n == 67 or (self.box / f"{n}.result").is_file())')
    # Keep the V2 and V3 mailbox tickets even when a fresh monitor is armed.
    core = replace(core, "        ready = self.box", '        check(first == 68, "Only 68 may resume")\n        ready = self.box')
    yield "core67.py", core


def install():
    if not HERE.is_dir() or HERE.resolve() != HERE:
        raise ValueError("Station")
    for name, text in derived():
        path = HERE/name
        if not path.exists():
            with path.open("xb") as f:
                f.write(text.encode())
        if path.read_bytes() != text.encode():
            raise ValueError(name)
    files = {name: hashlib.sha256((HERE/name).read_bytes()).hexdigest() for name in SOURCES}
    obj = dict(previous=PIN, incident=INCIDENT, first=68, last=204, files=files)
    path = HERE/"freeze.json"
    raw = (json.dumps(obj, sort_keys=True, separators=(",", ":"))+"\n").encode()
    if not path.exists():
        with path.open("xb") as f:
            f.write(raw)
    if path.read_bytes() != raw:
        raise ValueError("Freeze changed")
    print(hashlib.sha256(raw).hexdigest())


if __name__ == "__main__":
    install()
