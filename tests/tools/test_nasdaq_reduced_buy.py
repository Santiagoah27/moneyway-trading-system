"""Stage A synthetic proofs. Private identity verification is deliberately opt-in."""
import ast
import json
import math
import os
import sys
import tempfile
import unittest
from dataclasses import replace
from datetime import date, datetime, timedelta, timezone
from pathlib import Path
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research"))
from reduced_buy_v1 import inference as m, proof

M = m.MINUTE
PIN = (m.DOC / "manifest.sha256").read_text(encoding="ascii").split()[0]


def fake_calendar(day):
    dates = [date.fromisoformat(day) - timedelta(days=i) for i in range(14)]
    return {t.isoformat(): 390 for t in dates if t.weekday() < 5}


def pair(t, price, received=None, close=None):
    stamp = t + M + 300 if received is None else received
    end = price if close is None else close
    return tuple(proof.Bar(side, t, stamp, (price+s, max(price, end)+s, min(price, end)+s, end+s, 1))
                 for side, s in (("BID", -0.01), ("ASK", 0.01)))


def fixture(day="2024-12-10", *, early=False, buy=True):
    calendar = fake_calendar(day)
    if early:
        calendar[day] = 210
    plan = m.schedule(calendar, day)
    marks = {t: pair(t, 100., plan.start - M) for t in plan.history}
    marks.update({t: pair(t, 100.) for t in plan.opening})
    if buy:
        marks[plan.opening[-1]] = pair(plan.opening[-1], 100., close=101.)
    return plan, proof.Snapshot(day, calendar, marks)


def mutate(snapshot, t, **kw):
    bid, ask = snapshot.pairs[t]
    return replace(snapshot, pairs={**snapshot.pairs, t: (bid, replace(ask, **kw))})


def clock(plan):
    t = plan.start + 30 * M
    return iter((t + 500, t + 700, t + 800)).__next__


class MathAndCalendar(unittest.TestCase):
    def test_frozen_inference_and_cost(self):
        plan, snap = fixture()
        marks = {t: m.Mark(b.ohlcv[0], b.ohlcv[3], a.ohlcv[0], a.ohlcv[3])
                 for t, (b, a) in snap.pairs.items()}
        result = m.infer(plan, marks)
        x = result["features"]
        self.assertEqual([x[k] for k in m.SUPPORT[:4]], [0.] * 4)
        r = 10000 * math.log(1.01)
        self.assertAlmostEqual(x["opening"], r, places=10)
        self.assertAlmostEqual(x["openingRV"], r, places=10)
        z = (-4.841934529 / 77.755275624, (r - 1.113383212) / 41.853929852,
             (r - 37.230521760) / 19.319930226)
        for a, b in zip(z, result["normalized"], strict=True):
            self.assertAlmostEqual(a, b, places=11)
        y = 2.157575713 + z[0]*1.427343655 + z[1]*2.415188465 + z[2]*2.339814287
        self.assertAlmostEqual(result["forecastBp"], y, places=10)
        self.assertAlmostEqual(result["costBp"], (200/101 + 1.717674129)/2, places=10)
        self.assertEqual(result["decision"], "BUY")

    def test_exact_boundary(self):
        cost = 1.717674129
        limit = cost + 2
        self.assertEqual(m.action(math.nextafter(limit, math.inf), cost), "BUY")
        for f in (limit, math.nextafter(limit, -math.inf), -100.):
            self.assertEqual(m.action(f, cost), "ABSTAIN")
        for f, c in ((math.inf, 1), (0, math.nan), (0, -1)):
            self.assertRaises(m.Unavailable, m.action, f, c)

    def test_full_support_including_unscored_fields(self):
        x = dict.fromkeys(m.SUPPORT, 1.0)
        for k in m.SUPPORT:
            for bad in (None, False, math.nan, math.inf):
                self.assertRaises(m.Unavailable, m._score, dict(x, **{k: bad}), m.FIXED)
        for key in ("previousRV", "openingRV", "spreadT"):
            self.assertRaises(m.Unavailable, m._score, dict(x, **{key: -1}), m.FIXED)

    def test_future_minute_cannot_be_mapped_into_history(self):
        plan, _ = fixture()
        mark = m.Mark(100., 100., 101., 101.)
        marks = dict.fromkeys(plan.history + plan.opening, mark)
        original = m.infer(plan, marks)
        marks[plan.last] = m.Mark(500., 500., 510., 510.)
        self.assertEqual(m.infer(plan, marks), original)
        forged = replace(plan, history=plan.history[:-1] + (plan.last,))
        self.assertRaisesRegex(m.IntegrityError, "Invalid calendar projection", m.infer, forged, marks)

    def test_et_clock_crosses_both_dst_boundaries(self):
        for day, hour in (("2024-03-08", 14), ("2024-03-11", 13),
                          ("2024-11-01", 13), ("2024-11-04", 14)):
            plan = m.schedule(fake_calendar(day), day)
            opening = datetime.fromtimestamp(plan.start / 1000, timezone.utc)
            self.assertEqual(opening.isoformat(), f"{day}T{hour}:30:00+00:00")
            self.assertEqual(plan.entry, plan.start + 31*M)
            self.assertEqual(plan.last, plan.start + 389*M)

    def test_previous_short_session_and_holiday_lags(self):
        day = "2024-12-02"
        calendar = dict(fake_calendar(day), **{"2024-11-29": 210, "2024-11-28": 0})
        plan = m.schedule(calendar, day)
        self.assertEqual(len(plan.history + plan.opening), 37)
        first, second, previous = map(m.cash_open, ("2024-11-22", "2024-11-27", "2024-11-29"))
        self.assertEqual(plan.history, (first, second+389*M, previous,
                                        *(previous+i*M for i in (29, 89, 149, 209))))
        del calendar["2024-11-28"]
        self.assertRaisesRegex(m.Unavailable, "ContextIncomplete", m.schedule, calendar, day)
        self.assertRaisesRegex(m.Unavailable, "SessionClosed", m.schedule, calendar, "2024-12-01")

    def test_known_halt_cannot_be_filled(self):
        p, s = fixture("2020-03-09")
        status = proof._prediction(s, PIN, p.start + 30*M + 500)
        self.assertEqual(status["reason"], "SuspendedMinute")
        self.assertIsNone(status["decision"])


class Receipts(unittest.TestCase):
    def setUp(self):
        root = tempfile.TemporaryDirectory()
        self.addCleanup(root.cleanup)
        self.root = Path(root.name)
        self.p, self.s = fixture()
        self.t = self.p.start + 30*M

    def seal(self, s=None, timer=None, name="test"):
        root = self.root / name
        snap = s or self.s
        pin = proof.seal_fixture(root, snap, PIN, timer or clock(self.p))
        return root, snap, PIN, pin

    def nd(self, reason, s=None, timer=None, name="test"):
        record = self.seal(s, timer, name)
        status = proof.replay(*record)
        self.assertEqual((status["status"], status["reason"], status["decision"]), ("ND", reason, None))
        r = proof.settle_fixture(*record, {}, self.p.last + 2*M)
        self.assertIsNone(r["policyBp"])
        self.assertIsNone(r["alwaysBuyBp"])

    def test_missing_each_required_pair(self):
        self.assertEqual(len(self.s.pairs), 40)
        for i, t in enumerate(self.s.pairs):
            data = self.s.pairs.copy()
            del data[t]
            self.nd("OpeningIncomplete" if t >= self.p.start else "ContextIncomplete",
                    replace(self.s, pairs=data), name=str(i))

    def test_per_side_receipt_and_ohlcv_guards(self):
        t = self.p.opening[7]
        bad = [
            ("InvalidBarIdentity", dict(side="BID")),
            ("InvalidBarIdentity", dict(opened_ms=t+M)),
            ("InvalidBarIdentity", dict(symbol="UNKNOWN")),
            ("InvalidBarIdentity", dict(interval="M5")),
            ("TemporalIncident", dict(received_ms=t+M-1)),
            ("TemporalIncident", dict(received_ms=self.t+501)),
            ("LateReceipt", dict(received_ms=t+2*M)),
            ("InvalidBidAsk", dict(ohlcv=(98, 98, 98, 98, 1))),
            ("InvalidBidAsk", dict(ohlcv=(101, 100, 99, 101, 1))),
            ("InvalidBidAsk", dict(ohlcv=(101, 101, 101, math.nan, 1))),
            ("ActivityIndeterminate", dict(ohlcv=(101, 101, 101, 101, 0))),
        ]
        for i, (reason, change) in enumerate(bad):
            self.nd(reason, mutate(self.s, t, **change), name=str(i))
        self.nd("IncompletePair", replace(self.s, pairs={**self.s.pairs, t: self.s.pairs[t][:1]}))
        self.nd("LateReceipt", mutate(self.s, self.p.history[0], received_ms=self.p.start), name="lag")
        self.nd("SuspendedMinute", replace(self.s, suspended=frozenset([t])), name="halt")

    def test_unknown_closed_and_unsupported_calendar(self):
        for i, n in enumerate((None, 0, 180, False)):
            self.nd("SessionClosed" if i == 1 else "CalendarUnavailable",
                    replace(self.s, calendar={self.s.day: n}), name=str(i))

    def test_no_late_earlier_or_reversed_seal(self):
        t, limit = self.t, self.p.entry
        for i, (reason, times) in enumerate((
                ("OutsideWindow", (t-1, t+1, t+2)), ("OutsideWindow", (limit, limit, limit)),
                ("LateSeal", (t+500, t+800, limit)), ("LateSeal", (t+500, limit, limit+1)),
                ("TemporalIncident", (t+500, t+499, t+900)))):
            self.nd(reason, timer=iter(times).__next__, name=str(i))
        ok = self.seal(timer=iter((t+500, limit-2, limit-1)).__next__)
        self.assertEqual(proof.replay(*ok)["decision"], "BUY")

    def test_replay_idempotent_future_invariant_and_receipt_bound(self):
        a = self.seal()
        extra = {self.t: pair(self.t, 70.), self.p.entry: pair(self.p.entry, 40.),
                 self.p.last: pair(self.p.last, 30.)}
        future = replace(self.s, pairs={**self.s.pairs, **extra},
                         calendar={**self.s.calendar, "2024-12-11": 0})
        b = self.seal(future, name="future")
        self.assertEqual(a[-1], b[-1])
        before = proof.replay(*a)
        self.assertEqual(before, proof.replay(*b))
        self.assertEqual(before, proof.replay(*a))
        self.assertEqual(before["decision"], "BUY")
        changed = mutate(self.s, self.p.opening[-1], received_ms=self.t+350)
        self.assertRaisesRegex(m.IntegrityError, "Replay mismatch", proof.replay,
                               a[0], changed, PIN, a[-1])
        changed = replace(self.s, pairs={**self.s.pairs, self.p.opening[10]: pair(self.p.opening[10], 97)})
        self.assertRaises(m.IntegrityError, proof.replay, a[0], changed, PIN, a[-1])

    def test_duplicate_and_interrupted_attempt(self):
        record = self.seal()
        self.assertRaisesRegex(m.IntegrityError, "DuplicateAttempt", self.seal)
        self.assertEqual(proof.replay(*record)["decision"], "BUY")
        with patch.object(proof, "_write", side_effect=OSError):
            self.assertRaises(OSError, self.seal, name="torn")
        self.assertRaisesRegex(m.IntegrityError, "DuplicateAttempt", self.seal, name="torn")
        self.assertRaises(m.IntegrityError, proof.replay, self.root/"torn", self.s, PIN, record[-1])

    def test_evidence_integrity(self):
        for name in ("prediction.json", "receipt.json", "status.json"):
            record = self.seal(name=name)
            path = record[0] / m.CANDIDATE / self.s.day / name
            path.write_bytes(path.read_bytes() + b" ")
            self.assertRaises(m.IntegrityError, proof.replay, *record)

    def test_early_close_bilateral_and_missing_endpoints(self):
        p, s = fixture(early=True)
        self.assertEqual(p.last, p.start + 209*M)
        record = self.seal(s)
        entry = {p.entry: pair(p.entry, 100.)}
        exit_bar = {p.last: pair(p.last, 104., close=105.)}
        for pending in (p.entry, p.entry+M, p.last, p.last+M):
            r = proof.settle_fixture(*record, entry, pending)
            self.assertEqual(r["status"], "Waiting")
            self.assertIsNone(r["policyBp"])
        for endpoints, state in ((exit_bar, "EntryUnknown"), (entry, "Censored"),
                                 ({**entry, p.last: pair(p.last, 105., p.last+2*M)}, "Censored")):
            r = proof.settle_fixture(*record, endpoints, p.last + 2*M)
            self.assertEqual(r["status"], state)
            self.assertIsNone(r["policyBp"])
            self.assertIsNone(r["alwaysBuyBp"])
        r = proof.settle_fixture(*record, {**entry, **exit_bar}, p.last + M + 400)
        self.assertEqual(r["status"], "Resolved")
        self.assertAlmostEqual(r["policyBp"], 498.)
        self.assertAlmostEqual(r["crossingBp"], 2.)
        self.assertAlmostEqual(r["policyBp"], r["grossBp"] - r["crossingBp"])

    def test_endpoint_revisions_cannot_rewrite_decision(self):
        record = self.seal()
        before = proof.replay(*record)
        for price in (50., 150.):
            endpoints = {self.p.entry: pair(self.p.entry, 100.), self.p.last: pair(self.p.last, price)}
            r = proof.settle_fixture(*record, endpoints, self.p.last + 2*M)
            self.assertEqual(r["policyBp"] > 0, price > 100)
            self.assertEqual(r["decision"], before["decision"])
            self.assertEqual(proof.replay(*record), before)

    def test_abstention_preserves_control(self):
        p, s = fixture(buy=False)
        record = self.seal(s)
        self.assertEqual(proof.replay(*record)["decision"], "ABSTAIN")
        marks = {p.entry: pair(p.entry, 100.), p.last: pair(p.last, 99.)}
        for endpoints in (marks, {}):
            r = proof.settle_fixture(*record, endpoints, p.last + 2*M)
            self.assertEqual(r["policyBp"], 0.)
            if endpoints:
                self.assertAlmostEqual(r["alwaysBuyBp"], -102.)
            else:
                self.assertIsNone(r["alwaysBuyBp"])


class Identity(unittest.TestCase):
    def test_manifest_and_model(self):
        self.assertEqual(m.verify_package(PIN), PIN)
        self.assertRaises(m.IntegrityError, m.verify_package, "0" * 64)
        with tempfile.TemporaryDirectory() as directory:
            base = Path(directory)
            manifest = m.DOC / "manifest.json"
            for path in [manifest, *(m.ROOT / p for p in json.loads(manifest.read_bytes())["filesLF"])]:
                target = base / path.relative_to(m.ROOT)
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(path.read_bytes())
            self.assertEqual(m.verify_package(PIN, base), PIN)
            (base / m.DOC.relative_to(m.ROOT) / "model.json").write_bytes(b"{}")
            self.assertRaises(m.IntegrityError, m.verify_package, PIN, base)

    def test_runtime_isolation(self):
        allowed = {"dataclasses", "datetime", "hashlib", "json", "math", "pathlib", "typing",
                   "os", "inference"}
        for module in (m, proof):
            tree = ast.parse(Path(module.__file__).read_bytes())
            for node in ast.walk(tree):
                if isinstance(node, ast.Import):
                    self.assertTrue(all(i.name in allowed for i in node.names))
                if isinstance(node, ast.ImportFrom):
                    self.assertIn(node.module, allowed | {None})
                if isinstance(node, ast.Call) and isinstance(node.func, ast.Name):
                    self.assertNotIn(node.func.id, {"exec", "eval", "__import__"})
                if isinstance(node, ast.Attribute) and isinstance(node.value, ast.Name):
                    if node.value.id == "os":
                        self.assertEqual(node.attr, "fsync")

    @unittest.skipUnless(os.environ.get("MONEYWAY_REDUCED_PARITY") == "1", "private archive required")
    def test_historical_parity(self):
        from reduced_buy_v1 import parity
        m.verify_package(PIN)
        expected = json.loads((m.DOC / "parity.json").read_bytes())
        actual = parity.verify(parity.annual.monitor.resources)
        self.assertEqual(actual, expected)
        self.assertEqual(actual["checks"], 2286)
        self.assertEqual(actual["mismatches"], 0)


if __name__ == "__main__":
    unittest.main()
