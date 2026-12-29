"""Build an isolated, single-use metadata probe from the audited JForex guard templates."""
import csv
import hashlib
import json
from datetime import date
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
BASE = REPO / "tools/market-data/jforex"
ST = Path("C:/MoneyWay/session/nq-history-check-v1-79fcdc1a")
ORIGINAL = ST.parent / "nq-opening-direction-replica-v1-fdd9df94"


def sha(data):
    return hashlib.sha256(data).hexdigest()


def req(ok):
    if not ok:
        raise RuntimeError("Source or scope changed")


def pinned(p, h):
    b = p.read_text(encoding="utf8").encode()
    req(sha(b) == h)
    return b.decode()


def put(name, text):
    p = ST / name
    b = text.encode()
    if p.exists():
        req(p.read_bytes() == b)
    else:
        with p.open("xb") as f:
            f.write(b)
    return sha(b)


def plan():
    # The second Wednesday of Dec, Mar, Jun and Sep, plus four technical controls.
    raw = pinned(ORIGINAL / "calendar.tsv", "3cf78707b8606fc98dd3680f5eb4454158f26cb60022a5e26c8195d93f2f9b16")
    cash = [r for r in csv.DictReader(raw.splitlines(), delimiter="\t") if r["cashMinutes"] != "0"]
    controls = {"2011-12-01": "failedStart", "2011-12-21": "outsideFailedBlock",
                "2018-07-10": "priorPositive", "2018-11-30": "lastDate"}
    blocks = []
    for prev, row in zip(cash, cash[1:]):
        d = date.fromisoformat(row["dateET"])
        regular = d.month in (12, 3, 6, 9) and d.weekday() == 2 and 8 <= d.day <= 14
        if not regular and str(d) not in controls:
            continue
        start, end = int(prev["startUtcMs"]), int(row["startUtcMs"]) + 390*60000
        req(prev["cashMinutes"] == row["cashMinutes"] == "390" and end-start == 1830*60000)
        blocks.append((row["cycle"], prev["dateET"], str(d), controls.get(str(d), "quarter"),
                       start, end-60000))
    req(len(blocks) == 32 and all(x[-1] < y[-2] for x, y in zip(blocks, blocks[1:])))
    req(all(sum(b[0] == str(i) and b[3] == "quarter" for b in blocks) == 4 for i in range(7)))
    return blocks


def build():
    req(ST.resolve(strict=True) == ST and not (ST / "release.json").exists())
    req(sha((ORIGINAL / "blocked-attempt.json").read_bytes()) ==
        "a5b30bdbdb658113fedcd76feb4d0a1810c853159b06d74369cb24d67737fafa")
    raw = json.loads(pinned(REPO / "docs/research/nasdaq-raw-archive-v1/manifest.json",
                           "5a22061be1ff15b220648370a985b0db2208dfd6be799d8e43337adcc534a34f"))
    def template(name):
        return pinned(BASE / name, raw["stationSha256"][name])
    blocks = plan()
    table = "cycle\tpriorET\tdayET\tpurpose\tfirst\tlast\n" + "".join(
        "\t".join(map(str, b))+"\n" for b in blocks)
    pin = put("schedule.tsv", table)
    put("contract.md", (REPO / "docs/research/nasdaq-independent-historical-recovery-v1/contract.md")
        .read_text(encoding="utf8"))
    j = template("NQRawArchiveV1.java")
    # Only reuse the local-mode, permission, signal and lifecycle scaffolding.
    j = (j[:j.index("    private static final long FIRST")] +
         "    private static final long MINUTE = 60000L;\n    private static final long[][] RANGES = {\n" +
         "".join("        {%dL,%dL},\n" % b[-2:] for b in blocks) + "    };\n" +
         j[j.index("    private File dir;"):j.index("    private String persist")] +
         (HERE / "inspect.java.in").read_text(encoding="utf8").replace("@SHORT@", pin[:12]) + "\n" +
         j[j.index("    public void onStart"):])
    j = j.replace(raw["stationSha256"]["proposed-blocks.tsv"], pin).replace("NQRawArchiveV1", "NQHistoryCheck")
    j = j.replace("import java.security.DigestOutputStream;\nimport java.security.MessageDigest;\n", "")
    j = j.replace('seq + " " + ex.getClass()', 'seq + " " + phase + " " + ex.getClass()')
    req(j.count("history.getBars(") == 1 and "persist(" not in j and "Filter.NO_FILTER" in j)
    put("NQHistoryCheck.java", j)
    c = template("custody.py")
    c = (c[:c.index('PLAN = ')] + f'PLAN = "{pin}"\nMAILBOX = "NQCheck_{pin[:12]}"\n' +
         c[c.index('def check('):c.index('def stamp(')] +
         c[c.index('def now('):c.index('    def consume(')] + c[c.index('    def wait('):])
    put("custody.py", c)
    m = template("monitor.py")
    put("resources.py", m[m.index("import ctypes"):m.index("from custody import")] +
        "from custody import check\n\n" + m[m.index("class Perf"):m.index("def release(")])
    for fn in ("audit.py", "test_probe.py"):
        put(fn, (HERE / fn).read_text(encoding="utf8"))
    mock = (REPO / "tests/tools/NQArchiveOffline.java").read_text(encoding="utf8")
    mock = mock[:mock.index('                case "getBars":')] + (
        '                case "getDataService": return stub(IDataService.class);\n'
        '                case "getTimeOfFirstCandle": return 1322663400000L;\n'
        '                case "getBars":\n'
        '                    int n = requests++;\n'
        '                    long start = (long)a[4], end = (long)a[5]+60000;\n'
        '                    boolean ask = n%2 == 1;\n'
        '                    if (end-start != 1830*60000L || n >= 64 || a[3] != Filter.NO_FILTER ||\n'
        '                        a[1] != Period.ONE_MIN || a[2] != (ask ? OfferSide.ASK : OfferSide.BID))\n'
        '                        throw new AssertionError();\n'
        '                    if (n < 2) return java.util.Collections.emptyList();\n'
        '                    if (n == 2) return null;\n') + mock[mock.index("                    return new AbstractList"):]
    put("NQArchiveOffline.java", mock.replace("NQRawArchiveV1", "NQHistoryCheck"))
    names = ["schedule.tsv", "contract.md", "NQHistoryCheck.java", "NQArchiveOffline.java",
             "resources.py", "custody.py", "audit.py", "test_probe.py"]
    manifest = dict(base="79fcdc1a03b7cb245a7b563b5402c7e315bd4085", plan=pin,
                    files={n: sha((ST / n).read_bytes()) for n in names}, symbol="USATECH.IDX/USD",
                    metadata=1, barsCalls=64, maxRows=117120, retries=0, economics=False,
                    libraries=raw["librarySha256"])
    print(pin, put("manifest.json", json.dumps(manifest, sort_keys=True)+"\n"))


if __name__ == "__main__":
    build()
