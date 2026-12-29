"""Offline synthetic checks using the sealed calendar. No economic observations."""
import unittest
import pipeline as p


class Admission(unittest.TestCase):
    def setUp(self):
        self.ref = p.Masks()
        self.ref.active[:] = b"\x01"*len(self.ref.active)
        self.days = self.ref.days

    def test_frozen_denominators(self):
        rows = list(p.classify(self.days, self.ref.active))
        cycles = [p.summarize([r for r in rows if r["cycle"] == i]) for i in range(5)]
        self.assertEqual([v["opened"] for v in cycles], p.OPEN)
        self.assertEqual([v["minimum"] for v in cycles], [239, 240, 241, 240, 240])
        self.assertEqual([v["nominalMinimum"] for v in cycles], list(p.g.MINIMUM))
        self.assertEqual(p.summarize(rows)["minimum"], 1197)
        self.assertEqual(p.summarize(rows)["nominalMinimum"], 1240)

    def test_partial_archive_is_not_complete(self):
        with self.assertRaises(RuntimeError):
            self.ref.complete()

    def test_carry_and_context(self):
        first = next(t for _, i, t, n in self.days if i == 1 and n)
        last = max(t for _, i, t, n in self.days if i == 0 and n)
        self.ref.active[self.days[0][2]] = self.ref.active[last+29] = 0
        rows = list(p.classify(self.days, self.ref.active))
        self.assertFalse(rows[0]["preceding"])
        self.assertEqual(p.summarize(rows)["notEvaluable"], 3)
        self.assertFalse(next(r for r in rows if r["cycle"] == 1)["preceding"])
        self.assertTrue(self.ref.active[first])

    def test_early_close_and_interior(self):
        _, _, t, n = next(d for d in self.days if d[1] >= 0 and d[3] == 210)
        self.ref.active[t+30] = 0
        self.assertEqual(p.summarize(list(p.classify(self.days, self.ref.active)))["interiorOnly"], 1)
        self.ref.active[t+n-1] = 0
        total = p.summarize(list(p.classify(self.days, self.ref.active)))
        self.assertEqual((total["valid"], total["censored"], total["notEvaluable"]), (1259, 1, 0))

    def test_nominal_failure_no_veto_and_cycle_veto(self):
        for j, (_, _, t, n) in enumerate(d for d in self.days if d[1] == 0 and d[3]):
            self.ref.active[t+n-1] = 0
            if j in (11, 12):
                rows = list(p.classify(self.days, self.ref.active))
                cycle = p.summarize([r for r in rows if r["cycle"] == 0])
                self.assertTrue(p.summarize(rows)["passed"])
                self.assertFalse(cycle["nominalPassed"])
                self.assertEqual(cycle["passed"], j == 11)
            if j == 12:
                break

    def test_one_sided_zero(self):
        for side, mask in (("BID", 5), ("ASK", 7)):
            self.ref.accept(side, p.c.FIRST, b"", mask)
        self.assertEqual(self.ref.active[0], 0)
        for side in p.c.SIDES:
            self.ref.accept(side, p.c.FIRST+p.c.MINUTE, b"", 5)
        self.assertEqual(self.ref.active[1], 1)


if __name__ == "__main__":
    unittest.main()
