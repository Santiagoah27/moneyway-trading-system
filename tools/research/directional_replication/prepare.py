"""Bind the reviewed raw monitor to this one station. No provider calls here."""
from pathlib import Path
from datetime import datetime, timedelta, date
import hashlib
import csv
import json
import os
import ast
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
DOC = ROOT / "docs/research"
SOURCE = ROOT / "tools/market-data/jforex"
D = DOC / "nasdaq-opening-range-directional-replication-v1"
E = D.with_name(D.name + "-execution")
ST = Path("C:/MoneyWay/session/nq-opening-direction-replica-v1-fdd9df94")
APPROVAL = "c57cc9ba3053cd2209d1adec2ae6790316f71a8f7f63c4f9cd4d5d3c273d049b"
OLD = "82bc9e417ce9a7fed782f3a1a8981f9acebfdc5370ee18923e5435b090f15e7d"


def require(ok):
    if not ok:
        raise RuntimeError("Release prerequisite failed")


def sha(b):
    return hashlib.sha256(b).hexdigest()


def lf(p):
    return p.read_text(encoding="utf8").encode()


def pinned(p, expected):
    data = lf(p)
    require(sha(data) == expected)
    return data.decode()


def put(name, data):
    p = ST / name
    if isinstance(data, str):
        data = data.encode()
    if p.exists():
        require(p.read_bytes() == data)
    else:
        with p.open("xb") as f:
            f.write(data)
    return sha(data)


def wire(obj):
    return json.dumps(obj, sort_keys=True, separators=(",", ":")) + "\n"


def source():
    require(ST.resolve(strict=True) == ST and not (ST / "release.json").exists())
    pins = json.loads(pinned(D / "approval.json", APPROVAL))["sha256Utf8LF"]
    for name, pin in pins.items():
        pinned(D / name, pin)
    plan = json.loads(lf(D / "plan.json"))
    for key, name in zip(("mandate", "originalContract", "developmentEvidence"),
                         ("nasdaq-economic-feasibility-v1/README.md",
                          "nasdaq-opening-range-state-v1/contract.md",
                          "nasdaq-opening-range-state-v1/evidence.json"), strict=True):
        pinned(DOC / name, plan["priorPinsLF"][key])
    for name, pin in {
        "amendment.md": "592c1fb9627bd03eaa2db3e4eecb29314e5b673c53deeb8d872a3d3d1f3ebfe8",
        "clearance.md": "20868fc5fbaca636a64b7919532638ac525b079bcfa2ae501dfd7940512b2dce",
        "overlap.tsv": "184a03f289d5e8103497cc74d90cdf9a8d79080739b1bc7a3c6107a97958a532"
    }.items():
        put(name, pinned(E / name, pin))
    old = json.loads(pinned(DOC / "nasdaq-raw-archive-v1/manifest.json",
                            "5a22061be1ff15b220648370a985b0db2208dfd6be799d8e43337adcc534a34f"))
    home = Path(os.environ["LOCALAPPDATA"]) / "Programs/JForex4"
    for name, pin in old["librarySha256"].items():
        require(sha((home / "libs/demo/4.9.16" / name).read_bytes()) == pin)
    put("plan.json", lf(D / "plan.json"))
    ac = plan["acquisition"]
    begin = datetime.fromisoformat(ac["utcFrom"])
    end = datetime.fromisoformat(ac["utcUntilExclusive"])
    cursor = begin
    table = "block\tfromUTC\tuntilUTCExclusive\tmaxMinutesPerSide\n"
    for i in range(1, 144):
        stop = min(end, cursor + timedelta(minutes=25920))
        minutes = (stop-cursor)//timedelta(minutes=1)
        require(minutes == (1830 if i == 143 else 25920))
        table += f"{i}\t{cursor:%Y-%m-%dT%H:%MZ}\t{stop:%Y-%m-%dT%H:%MZ}\t{minutes}\n"
        cursor = stop
    require(cursor == end)
    h = put("proposed-blocks.tsv", table)

    def adapt(text):
        return (text.replace("NQRawArchiveV1", "NQDirectionV1").replace(OLD, h)
                .replace("NQRaw_" + OLD[:12], "NQDir_" + h[:12])
                .replace("1543694400000", str(int(begin.timestamp()*1000)))
                .replace("1638334800000", str(int(end.timestamp()*1000)))
                .replace("<= 122", "<= 286").replace(">= 122", ">= 286"))

    def base(name):
        return pinned(SOURCE / name, old["stationSha256"][name])

    put("NQDirectionV1.java", adapt(base("NQRawArchiveV1.java")))
    put("NQArchiveOffline.java", adapt(lf(ROOT / "tests/tools/NQArchiveOffline.java").decode()))
    c = base("custody.py")
    c = c[:c.index("class Reference:")] + c[c.index("def inspect("):]
    c = c[:c.index("APPROVAL =")] + c[c.index("FIRST, END, MINUTE ="):]
    put("custody.py", adapt(c).replace("== 122", "== 286").replace("//2, 62)", "//2, 144)"))
    m = base("monitor.py")
    # Retain the counters, process identity, lock, guard and permission loop.
    m = (m[:m.index("from custody import")] +
         "from custody import MAILBOX, PLAN, Custody, check, directory, schedule\n"
         "from control import STATION, Reference, release, RELEASE_SHA256\n\n" +
         m[m.index("class Perf"):m.index("def release(")] + m[m.index("def main():"):])
    m = m.replace("release(home)\n                guard(sample()",
                  "release(home)\n                reader.reference.admit()\n                guard(sample()")
    put("monitor.py", m.replace("Reference(VAULT)", "Reference()").replace(
        "This preparation deliberately has no pinned production release.", "Dedicated replication station."))
    return old


def metadata():
    refs = []
    for folder, path, fname, field, count in (
        ("nasdaq-jforex-qualification-results-v1", "nq-jforex-qualification-v1-efa075b3/R2/sealed-results-v1",
         "acquisition-manifest.json", "resultFileSha256", 10),
        ("nasdaq-jforex-temporal-stage-a-results-v1", "nq-jforex-temporal-v1-3c7a7e97/sealed-stage-a-results-v1",
         "result.json", "sha256Marker", 4)):
        folder = DOC / folder
        pin = json.loads(lf(folder / fname))["contentSha256Utf8Lf"]["receipts.tsv"]
        rows = csv.DictReader(pinned(folder / "receipts.tsv", pin).splitlines(), delimiter="\t")
        for i in range(1, count+1):
            row = next(rows)
            marker = (ST.parent / path / "markers" / f"{i}.result").read_bytes()
            require(sha(marker) == row[field])
            seq, start, side, _, _, n, digest, *bits = marker.decode().strip().split(";")
            require(int(seq) == i and side == row["side"] and int(n) == int(row["rows"])
                    and len(bits) == 4 and digest == row.get("sha256Reported", row.get("ohlcvDigestReported")))
            refs.append([int(start), side, int(n), digest, bits])
    put("technical.json", wire(refs))


def freeze():
    old = source()
    metadata()
    put("control.py", lf(HERE / "control.py"))
    sys.path.insert(0, str(ST))
    from control import expanded
    put("calendar.tsv", expanded())
    # Extract only the approved pure functions. Never import the discovery data loader.
    original = pinned(HERE.parent / "nasdaq_opening_range_state.py",
                      "821758d959e1a86ca13af92fb7f590032fa88cc085269497b001f0235d250304")
    parts = [ast.get_source_segment(original, fn) for fn in ast.parse(original).body
             if isinstance(fn, ast.FunctionDef) and fn.name in ("opening", "draws", "interval")]
    require(len(parts) == 3)
    put("primitives.py", "import math, custody as c, monitor\nfrom analysis import np\n\n" +
        "\n\n".join(parts) + "\n")
    for name in ("control.py", "analysis.py", "checks.py"):
        put(name, lf(HERE / name))
    files = ["plan.json", "amendment.md", "clearance.md", "overlap.tsv", "proposed-blocks.tsv",
             "NQDirectionV1.java", "custody.py", "monitor.py", "technical.json", "primitives.py",
             "control.py", "analysis.py", "checks.py", "NQArchiveOffline.java", "calendar.tsv"]
    manifest = dict(approval=APPROVAL, calls=286, rows=7364940, librarySha256=old["librarySha256"],
                    station={name: sha((ST / name).read_bytes()) for name in files})
    print(put("manifest.json", wire(manifest)))


if __name__ == "__main__":
    freeze()
