"""Only synthetic prefixes, recorded-shape rows and local temporary files."""
from decimal import Decimal
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research"))
import acquire_intermarket_v1 as a
import intermarket_v1 as v
import report_intermarket_v1 as r


DAY = "2024-01-03"
START = 1704288600000


def bars(a, b):
    return [(START, Decimal(100), Decimal(a), 1), (START+60000, Decimal(a), Decimal(b), 1)]


class IntermarketTests(unittest.TestCase):
    def test_clock_and_cut(self):
        for day in ("2024-01-03", "2024-07-03"):
            self.assertEqual(13, v.opening(day).astimezone(v.timezone.utc).hour)
        pair = [bars(101, 94), bars(98, 99)]
        result = r.context(pair, DAY, DAY+"T13:31:00Z", "Bullish")
        self.assertEqual(result, ("aligned", "contrary", 1., -2., 3., 3.))
        self.assertEqual(result, r.context(pair, DAY, DAY+"T08:31:59-05:00", "Bullish"))
        self.assertEqual(r.context(pair, DAY, DAY+"T13:32:00Z", "Bearish"),
                         ("aligned", "aligned", -6., -1., -5., 5.))

    def test_activity_and_neutrality(self):
        pair = [bars(100, 101), bars(101, 102)]
        pair[1][1] = (START+60000, 101, 101, 0)
        self.assertEqual("neutral", r.context(pair, DAY, DAY+"T13:31Z", "Bullish")[0])
        self.assertEqual("ND", r.context(pair, DAY, DAY+"T13:32Z", "Bullish")[0])
        self.assertEqual("ND", r.context(pair, DAY, DAY+"T13:31Z", "ND")[0])

    def test_reject_clock_and_missing_rows(self):
        first, second = bars(100, 101)
        for bad in ([first], [first, first], [second, first]):
            with self.assertRaises(RuntimeError):
                r.context([bars(100, 101), bad], DAY, DAY+"T13:32Z", "Bullish")
        with self.assertRaises(RuntimeError):
            r.context([bars(100, 101)]*2, DAY, DAY+"T13:30Z", "Bullish")

    def test_bounded_schedule_and_reader(self):
        rows = [[p, day, "AuditedWindow", arm, day+"T13:31:00Z", end, "Bullish"]
                for p, day in [("P1", DAY), ("Development", "2026-07-22")]
                for arm, end in [("TP-A", "-"), ("TP-B", day+"T13:32:00Z")]]
        plan = v.schedule(rows)
        self.assertEqual((2, 2), tuple(x[-1] for x in plan))
        queries = a.queries(plan)
        self.assertEqual(4, len(queries))
        self.assertEqual([START+60000]*2, [x.last for x in queries[:2]])
        self.assertEqual(list(v.SYMBOLS), [x.symbol for x in queries[:2]])
        reader = v.java(plan, "a"*64)
        self.assertIn(b"seq <= 4", reader)
        self.assertNotIn(b"OfferSide.ASK", reader)
        self.assertIn(b"IEngine.Type.DEMO", reader)
        self.assertIn(b"IEngine.RunMode.LOCAL", reader)
        self.assertIn(b"Filter.NO_FILTER", reader)

    def test_custody_integrity_and_pilot(self):
        with tempfile.TemporaryDirectory() as tmp:
            root, box = Path(tmp)/"data", Path(tmp)/"box"
            root.mkdir()
            box.mkdir()
            reader = a.PrivateArchive(box, root, [], a.Grid(), lambda: [], "pin")
            self.assertEqual(1, reader.recover())
            for i in (1, 2):
                q = a.Prefix(i, START, 1)
                raw = f"{START},100,100,100,100,{2-i}\n".encode()
                v.c.write(box/f"{i}.part", raw)
                request = q.request(reader.run)
                t = v.c.now()
                v.c.report(root/f"{i}.grant", dict(run=reader.run, binding="pin", previous=reader.previous,
                                                  request=request, atMs=t))
                v.c.signal(box/f"{reader.run}.{i}.request", request)
                v.c.signal(box/f"{i}.ok", request)
                v.c.signal(box/f"{i}.sent", f"{request} {t}")
                v.c.signal(box/f"{i}.result", f"{request} {t} {t} 1 {v.digest(raw)}")
                if i == 1:
                    self.assertEqual(v.digest(raw), reader.consume(q))
                    with self.assertRaises(RuntimeError):
                        v.c.inspect(root/"1.csv", q, "0"*64, a.Grid())
                else:
                    with self.assertRaisesRegex(RuntimeError, "Qualification"):
                        reader.consume(q)
            with self.assertRaises(RuntimeError):
                reader.recover()

    def test_no_imputation(self):
        rows = [dict(opened=opened, grossR=value, mfe=None, mae=None, oriented=None)
                for opened, value in [(True, None), (False, None), (True, -1), (True, 2)]]
        self.assertEqual(r.metrics(rows)[:11], [4, 3, 2, 1, 1, 0, .5, 1, 2., 2, -1])
        self.assertIsNone(r.metrics(rows[:2])[7])

    def test_paired_calendar_and_rank(self):
        dates = [str(i) for i in range(12)]
        w = r.weights(dates)
        self.assertTrue((w.sum(axis=1) == len(dates)).all())
        self.assertTrue((r.weights(dates) == w).all())
        rows = [dict(day=day, direction="Bullish", spPct=1, nqPct=1, grossR=1,
                     sp="aligned") for day in dates]
        self.assertEqual([12, 0, None, 0, None, None], r.contrast(rows, dates, w))
        self.assertIsNone(list(r.prediction("P1", rows))[-1][-1])
        rows[0]["sp"] = "contrary"
        self.assertIsNone(r.contrast(rows, dates, w)[-1])

    def test_continuous_increment(self):
        rows = [dict(day=f"{y}-01-0{i+1}", direction="Bullish", spPct=i*i, nqPct=i, grossR=2*i*i-i)
                for y in (2023, 2024) for i in range(4)]
        result = list(r.prediction("P1", rows))[-1]
        self.assertEqual(8, result[1])
        self.assertAlmostEqual(0, result[3])
        self.assertGreater(result[4], 0)

    def test_reproducible_separate_cut_reports(self):
        dates = [f"{year}-01-0{i+1}" for year in (2023, 2024) for i in range(4)]
        events = [dict(day=d, at=d+"T13:32Z", direction="Bullish", opened=1, reason="example",
                       sp="aligned" if i % 2 else "contrary", nq="aligned", spPct=(-1)**(i+1),
                       nqPct=i+1, delta=0., oriented=0., grossR=1 if i % 2 else -1, mfe=1., mae=1.)
                  for i, d in enumerate(dates)]
        cuts = {("P1", "AuditedWindow", "TP-B", "signal"): events}
        out = r.tables(cuts, {"P1": dates})
        self.assertEqual(out, r.tables(cuts, {"P1": dates}))
        row = out["contrasts.tsv"].splitlines()[1].split(b"\t")
        self.assertEqual(row[4:7], [b"aligned", b"4", b"4"])
        self.assertEqual(float(row[7]), 2.0)
        self.assertNotIn(b"2023-01-01", out["metrics.tsv"])
        self.assertEqual(9, len(out["contexts.tsv"].splitlines()))
        with self.assertRaisesRegex(RuntimeError, "Duplicate"):
            r.tables({next(iter(cuts)): events + [events[0]]}, {"P1": dates})

    def test_scope_rejects_partial_or_extra_minute(self):
        for at in ("T13:30Z", "T13:31:01Z", "T16:31Z"):
            with self.assertRaisesRegex(RuntimeError, "Off-grid"):
                v.schedule([["P1", DAY, "Research", "V4", DAY+at, "-", "Bullish"]])
