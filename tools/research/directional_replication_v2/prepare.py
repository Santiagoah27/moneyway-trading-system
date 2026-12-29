"""Build a dedicated five-cycle station from the exact private V1 release, offline."""
import csv
from datetime import datetime, timedelta
import hashlib
import json
from pathlib import Path
import sys

HERE = Path(__file__).resolve().parent
DOC = HERE.parents[2] / "docs/research"
ST = Path("C:/MoneyWay/session/nq-direction-v2-049caa0f")
OLD = ST.parent / "nq-opening-direction-replica-v1-fdd9df94"
PROBE = ST.parent / "nq-history-check-v1-79fcdc1a"
FIRST = 1385735400000
END = 1543611600000
V1 = "32ce702e412d6ec5af0d4214cb9fbc145baa9f58617b439af90ff84dba3e8cc1"
GO = "d30101e90b8fc2bed9ee51dfe4e978f35cb8d93f308cbb43fa2b9ae070eafa7a"


def require(ok, reason):
    if not ok:
        raise RuntimeError(reason)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def pinned(file, pin):
    data = file.read_text(encoding="utf8").encode()
    require(digest(data) == pin, "Drift " + file.name)
    return data.decode()


def encode(obj):
    return json.dumps(obj, sort_keys=True, separators=(",", ":")) + "\n"


def build():
    require(ST.resolve(strict=True) == ST and not (ST/"release.json").exists(), "Used station")
    base = json.loads(pinned(OLD/"manifest.json", V1))
    files = {}

    def old(name):
        return pinned(OLD/name, base["station"][name])

    def put(name, text):
        b = text.encode()
        p = ST / name
        if p.exists():
            require(p.read_bytes() == b, "Refuse replacement " + name)
        else:
            with p.open("xb") as f:
                f.write(b)
        files[name] = digest(b)
        return files[name]

    put("amendment.md", pinned(DOC/"nasdaq-independent-directional-replication-v2/amendment.md", GO))
    for name in ("technical.json", "clearance.md", "overlap.tsv", "primitives.py"):
        put(name, old(name))
    put("annual.md", old("amendment.md"))
    put("population.md", pinned(DOC/"nasdaq-independent-historical-recovery-v1/README.md",
        "aa134378b0763c6d8374d66a106cb8762b9ff1231f42135e1b062befe30f7f9b"))
    # Follow the chain backwards. Only masks from this population are read.
    chain = json.loads(pinned(PROBE/"receipts/complete.json",
        "edf5e5f7f66f74db0dc13794d09633f67100ddb0a850532d06da864a013a1dfb"))
    expected = chain["last"]
    masks = []
    for n in range(65, 21, -1):
        r = json.loads(pinned(PROBE/f"receipts/{n}.json", expected))
        grant = r["grant"]
        run, plan, seq, first, last, side = grant["request"].split()
        mask = r["metadata"]
        require(grant["binding"] == chain["release"] and run == chain["run"] and
                n == int(seq) == r["sequence"] and int(first) >= FIRST and int(last) < END and
                int(last)-int(first) == 1829*60000 and len(mask) == r["count"] == 1830 and
                side == ("BID" if n % 2 == 0 else "ASK") and set(mask) <= set("123") and
                plan == "737e832ab3485a0cf816279348a9f7d76963c3c16962a17d6f7496a1cbba4750",
                "Unbound probe")
        masks.append([int(first), side, mask])
        expected = grant["previous"]
    put("recovery.json", encode(sorted(masks)))

    plan = json.loads(old("plan.json"))
    plan.update(id="NQ-OPENING-RANGE-DIRECTIONAL-REPLICATION-V2", version="2.0.0",
                status="OwnerApprovedEstimationOnly", base="049caa0fe17c7775e1c1d749e09164e5c71aa1dc",
                amendment=GO, halfBoundary="2016-06-01", annualUnanimity=False)
    calendar = plan["calendar"]
    calendar.update(weekdaysFrom="2013-12-02", openingOnlyContext="2013-11-29",
                    weekdays=1305, cashDates=1260, minimumPairs=1240)
    for k in ("closedET", "earlyET"):
        calendar[k] = [d for d in calendar[k] if d >= "2013-11-29"]
    ac = plan["acquisition"]
    ac.update(utcFrom="2013-11-29T14:30:00Z", blocks=102, lastBlockMinutes=13350, maxCalls=204,
              maxRowsBoth=5262540, station=ST.as_posix())
    put("plan.json", encode(plan))
    t = datetime.fromisoformat(ac["utcFrom"])
    end = datetime.fromisoformat(ac["utcUntilExclusive"])
    schedule = "block\tfromUTC\tuntilUTCExclusive\tmaxMinutesPerSide\n"
    for i in range(1, 103):
        stop = min(end, t+timedelta(minutes=25920))
        count = (stop-t)//timedelta(minutes=1)
        require(count == (13350 if i == 102 else 25920), "Grid")
        schedule += f"{i}\t{t:%Y-%m-%dT%H:%MZ}\t{stop:%Y-%m-%dT%H:%MZ}\t{count}\n"
        t = stop
    require(t == end, "Truncated plan")
    pin = put("proposed-blocks.tsv", schedule)
    prev = base["station"]["proposed-blocks.tsv"]

    def adapt(s):
        return (s.replace(OLD.as_posix(), ST.as_posix()).replace("NQDirectionV1", "NQDirectionV2")
                .replace(prev, pin).replace("NQDir_"+prev[:12], "NQDir2_"+pin[:12])
                .replace("1322663400000", str(FIRST)).replace(" 286", " 204")
                .replace(" 144)", " 103)").replace("7364940", "5262540"))

    java = adapt(old("NQDirectionV1.java"))
    java = java.replace("    private int seq;", '    private int seq;\n    private String phase = "MODE";')
    java = java.replace("            List<IBar> rows =", '            phase = "GET_BARS";\n            List<IBar> rows =')
    java = java.replace("            String hash = persist", """            phase = rows == null ? "NULL" : rows.isEmpty() ? "EMPTY" :
                    rows.size() != (last-first)/MINUTE+1 ? "COUNT" : "PERSIST";
            check("PERSIST".equals(phase));
            String hash = persist""")
    java = java.replace('seq + " " + ex.getClass()', 'seq + " " + phase + " " + ex.getClass()')
    java = java.replace('            String request =', '            phase = "PERMIT";\n            String request =')
    java = java.replace('            save(seq + ".result"', '            phase = "RESULT";\n            save(seq + ".result"')
    put("NQDirectionV2.java", java)
    put("NQArchiveOffline.java", adapt(old("NQArchiveOffline.java")))
    put("custody.py", adapt(old("custody.py")))
    put("monitor.py", adapt(old("monitor.py")).replace(
        "                return resources(proc, initial[3])", """                v = resources(proc, initial[3])
                for i in range(3):
                    minimum[i] = min(minimum[i], v[i])
                peak[0] = max(peak[0], v[3])
                return v""").replace("            def sample():", """            minimum = initial[:3]
            peak = [initial[3]]

            def sample():""").replace("            reader.supervise(preflight)", """            try:
                reader.supervise(preflight)
            finally:
                from custody import report
                report(STATION / (reader.run + ".usage"), dict(initial=initial, minimum=minimum,
                       growth=peak[0]-initial[3]))"""))
    ctrl = (adapt(old("control.py")).replace("(249, 247, 247, 248, 249, 248, 248)", "(247, 248, 249, 248, 248)")
            .replace("d.year - 2011", "d.year - 2013").replace("[0]*7", "[0]*5").replace(">= 1736", ">= 1240")
            .replace("self.reset()", """self.extra = {k: {} for k in SIDES}
        for t, side, flags in json.loads(read(STATION / "recovery.json")):
            for i, flag in enumerate(flags):
                self.extra[side][t+i*MINUTE] = {"1": 7, "2": 5, "3": 1}[flag]
        check(all(len(v) == 22*1830 for v in self.extra.values()), "Recovery overlap")
        self.reset()""")
            .replace('        j = self.index[side]', '''        check(self.extra[side].get(t, mask) == mask, "Recovery mask drift")
        j = self.index[side]'''))
    put("control.py", ctrl)
    sys.path.insert(0, str(ST))
    import control
    grid = control.expanded().decode()
    old_grid = list(csv.DictReader(old("calendar.tsv").splitlines(), delimiter="\t"))
    current = list(csv.DictReader(grid.splitlines(), delimiter="\t"))
    require(len(current) == 1306, "Calendar")
    for a, b in zip(old_grid[-1306:], current, strict=True):
        require(dict(a, cycle=str(int(a["cycle"])-2)) == b, "Calendar drift")
    put("calendar.tsv", grid)
    study = (adapt(old("analysis.py")).replace("range(7)", "range(5)").replace("2015-06-01", "2016-06-01")
             .replace("y-2011", "y-2013").replace("== 1827", "== 1305"))
    put("analysis.py", study)
    checks = (adapt(old("checks.py")).replace("1828, 1762, 16", "1306, 1260, 12")
              .replace('self.assertEqual(d["2012-10-29"][1]+d["2012-10-30"][1], 0)',
                       'self.assertEqual(d["2013-11-29"], (c.FIRST, 210))')
              .replace('self.assertEqual(d[g.HALT][1], 390)', 'self.assertNotIn(g.HALT, d)')
              .replace("r.active[r.days[4][2]] = 0", "r.active[r.days[4][2]] = 0\n        r.active[r.days[7][2]] = 0")
              .replace("feasible(r.days[4]", "feasible(r.days[7]").replace("range(7)", "range(5)")
              .replace("2012+i", "2014+i").replace("599, 14", "399, 10").replace("(286,", "(204,")
              .replace("count, 1830", "count, 13350"))
    checks = checks.replace('    def test_reader(self):', '''    def test_prior_mismatch(self):
        ref = g.Reference()
        t = min(ref.extra["BID"])
        ref.cursor["BID"] = t
        wrong = 1 if ref.extra["BID"][t] != 1 else 7
        with self.assertRaisesRegex(RuntimeError, "Recovery mask drift"):
            ref.accept("BID", t, b"", wrong)

    def test_reader(self):''')
    checks = checks.replace('            runner = c.Custody(box, root, q, g.Reference(),', '''            fixture = g.Reference()
            # Match the artificial seven-minute pattern of the offline Java stub only.
            for side in c.SIDES:
                fixture.extra[side] = {t: 7 if t % 420000 == 0 else 1 for t in fixture.extra[side]}
            runner = c.Custody(box, root, q, fixture,''')
    put("checks.py", checks)
    for name in ("launch.py", "verify_v2.py"):
        put(name, (HERE/name).read_text(encoding="utf8"))
    manifest = dict(approval=GO, base=plan["base"], calls=204, rows=5262540, station=files.copy(),
                    librarySha256=base["librarySha256"], prior=V1, recovery=chain["last"])
    print(pin, put("manifest.json", encode(manifest)))


if __name__ == "__main__":
    build()
