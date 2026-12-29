"""Offline fixtures only. No market connection or private artifacts required."""
import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research/iex_breadth_v1"))
import audit as a


def make_roster():
    return a.encode([dict(date=date, symbols=sorted("T" + chr(65+i//26) + chr(65+i%26)
                                                    for i in range(size)))
                       for date, _, _, _, size in a.DATES])


def make_jobs():
    # Synthetic names, a patched digest only for this artificial roster.
    roster = make_roster()
    with patch.object(a, "PIN", a.digest(roster)):
        return a.plan(roster)


class Qualification(unittest.TestCase):
    def setUp(self):
        self.job = make_jobs()[1]
        self.bar = dict(t=self.job["start"], o=2, h=3, l=1, c=2, v=4, n=2)

    def test_plan_and_dst(self):
        jobs = make_jobs()
        self.assertEqual((12, 3678), (len(jobs), sum(j["limit"] for j in jobs)))
        self.assertTrue(all(j["feed"] == "iex" and j["adjustment"] == "raw" for j in jobs))
        self.assertEqual([14, 14, 14, 13, 13, 14], [int(j["start"][11:13]) for j in jobs[1::2]])
        self.assertEqual([5, 5, 5, 5, 4, 4], [int(j["start"][11:13]) for j in jobs[::2]])
        self.assertEqual("2021-03-15T14:02:59Z", jobs[7]["end"])
        self.assertEqual("2021-11-05T04:00:00Z", jobs[10]["start"])
        with self.assertRaises(ValueError):
            a.plan(b"[]")

    def test_no_neutral_imputation(self):
        rows, metrics = a.classify("2021-03-12", ["A", "B"], {("A", 0): 2},
                                   {("A", 0): 3, ("A", 1): 1, ("A", 2): 2,
                                    ("B", 2): 1, ("A", 3): None})
        self.assertEqual(["ADUXX", "XXXXX"], [row["states"] for row in rows])
        self.assertEqual([1, -1, 0, None, None], [m["B"] for m in metrics])
        self.assertEqual((0, 1), (metrics[0]["lower"], metrics[0]["upper"]))
        self.assertEqual((-1, 1), (metrics[4]["lower"], metrics[4]["upper"]))
        self.assertIn("invalid_minute", rows[0]["reasons"][3])

    def test_action_and_prefix(self):
        def run(v, blocked=()):
            return a.classify("2021-11-05", ["A"], {("A", 0): 2},
                              {("A", 1): 2, ("A", 2): v}, blocked)
        self.assertEqual(run(1)[1][:2], run(3)[1][:2])
        self.assertEqual("XXXXX", run(2, ["A"])[0][0]["states"])

    def test_integrity(self):
        for obj in (dict(bars={}, next_page_token="more"), dict(bars={}, feed="sip"),
                    dict(bars={"TAA": [self.bar, self.bar]}), dict(bars={"ZZ": []}),
                    dict(bars={"TAA": [dict(self.bar, t="2020-12-18T15:03:00Z")]})):
            with self.assertRaises(ValueError):
                a.parse(self.job, a.encode(obj))
        with self.assertRaises(ValueError):
            a.parse(self.job, b'{"bars":{},"bars":{}}')

    def test_prices(self):
        for changes in (dict(h=1), dict(c=0), dict(v=-1), dict(n=0), dict(o=True)):
            self.assertIsNone(a.parse(self.job, a.encode(dict(bars={
                "TAA": [dict(self.bar, **changes)]})))[("TAA", 0)])
        b = json.dumps(dict(bars={"TAA": [dict(self.bar, c=2.01)]})).encode()
        self.assertEqual(a.Decimal("2.01"), a.parse(self.job, b)[("TAA", 0)])

    def test_algebra(self):
        for i in range(5):
            for j in range(5-i):
                for k in range(5-i-j):
                    s = a.summarize("A"*i + "D"*j + "U"*k + "X"*(4-i-j-k))
                    self.assertEqual(4, sum(s[t] for t in "ADUX"))
                    if s["B"] is not None:
                        self.assertLessEqual(s["lower"], s["B"])
                        self.assertLessEqual(s["B"], s["upper"])

    def test_offline_custody_and_reproduction(self):
        roster = make_roster()
        with TemporaryDirectory() as folder, patch.object(a, "PIN", a.digest(roster)):
            base = Path(folder)
            (base / "universe.json").write_bytes(roster)
            archive = base / "capture"
            archive.mkdir()
            chain = a.PIN
            for i, job in enumerate(a.plan(roster), 1):
                stem = archive / f"{i:02}"
                request = a.encode(job)
                raw = a.encode(dict(bars={"TAA": [dict(self.bar, t=job["start"])]}))
                receipt = a.encode(dict(sequence=i, status=200, previous=chain, count=1,
                                        invalid=0, request=a.digest(request), body=a.digest(raw)))
                for suffix, payload in ((".request", request), (".json", raw), (".receipt", receipt)):
                    stem.with_suffix(suffix).write_bytes(payload)
                chain = a.digest(receipt)
            result = a.replay(base)
            self.assertEqual(result, a.replay(base))
            self.assertEqual((chain, 12, 613, 30), (result["chain"], result["records"],
                                                   len(result["components"]), len(result["minutes"])))
            self.assertEqual("UXXXX", result["components"][0]["states"])
            (archive / "06.json").write_bytes(b"{}")
            with self.assertRaisesRegex(ValueError, "custody"):
                a.replay(base)


if __name__ == "__main__":
    unittest.main()
