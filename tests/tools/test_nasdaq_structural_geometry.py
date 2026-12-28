"""Synthetic trace checks. No quote input or strategy evaluation."""
from decimal import Decimal
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research/StructuralResumption"))
import attribute_geometry as audit


def fixture(buy=True):
    def stamp(minute):
        return f"2020-01-07T13:{minute:02d}:00+00:00"

    def price(v):
        return Decimal(100 + (v if buy else -v))

    refs = [dict(High=high, Price=price(v), OpenUtc=stamp(i), ConfirmedUtc=stamp(i+10))
            for high, v, i in zip([buy, not buy, buy, not buy], [8, -2, 10, 0], [5, 10, 15, 20])]
    events = [dict(Rule="High" if p["High"] else "Low", Boundary=p["Price"], KnownUtc=p["ConfirmedUtc"])
              for p in refs]
    for rule, v, minute in [("BuyFourth" if buy else "SellFourth", None, 30), ("Pullback", 4, 31),
                            ("Extend", 5, 32), ("Freeze", 5, 33), ("Reserve", 6, 33), ("ModeledOpen", 7, 35)]:
        events.append(dict(Rule=rule, Boundary=None if v is None else price(v), KnownUtc=stamp(minute)))
    trade = dict(Stop=price(0), Target=price(10), EntryPrice=price(7), Direction=int(not buy),
                 EntryUtc=stamp(34), EntryEvidenceCloseUtc=stamp(35), AvailableAtUtc=stamp(33),
                 GrossR=-1, RealignmentId="fixture")
    return dict(date="2020-01-07", trace="fixture", result=dict(Trade=trade, References=refs, Events=events))


class GeometryTests(unittest.TestCase):
    def test_symmetry_and_unobserved_closes(self):
        for buy in (True, False):
            row, private = audit.measure(fixture(buy))
            self.assertEqual(row["edgeSignalOpenBelowOne"], "NYY")
            self.assertEqual((row["minAdvanceBound"], row["waitAdvance"]), (2, 1))
            self.assertEqual(row["realign"], row["reserve"])
            self.assertEqual(row["opening"], "08:34")
            self.assertEqual(row["knownOpen"], "08:35")
            self.assertEqual([None]*3, [s["referenceBid"] for s in private[:3]])
            self.assertEqual([s["ratio"] for s in private[3:]], [Decimal(4)/6, Decimal(4)/6, Decimal(3)/7])
            self.assertAlmostEqual(row["logSignalOpenTP"]+row["logSignalOpenSL"],
                                   (row["openRR"]/row["signalRR"]).ln())

    def test_future_outcome_does_not_determine_geometry(self):
        item = fixture()
        first, _ = audit.measure(item)
        item["result"]["Trade"]["GrossR"] = Decimal(3)/7
        second, _ = audit.measure(item)
        self.assertNotEqual(first.pop("grossR"), second.pop("grossR"))
        self.assertEqual(first, second)

    def test_invalid_delay_or_replaced_level_fails(self):
        for field, value in [("Stop", 99), ("Target", 111), ("EntryUtc", "2020-01-07T13:33:00+00:00")]:
            item = fixture()
            item["result"]["Trade"][field] = value
            with self.assertRaises(ValueError):
                audit.measure(item)
