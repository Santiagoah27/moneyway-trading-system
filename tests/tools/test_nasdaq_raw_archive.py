"""Unit and recovery cases. No provider, installed terminal or historical prices required."""
import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest

BASE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(BASE / "tools/market-data/jforex"))
import custody as c
import monitor


class CustodyTests(unittest.TestCase):
    def setUp(self):
        tmp = TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.path = Path(tmp.name)
        self.box, self.root = self.path / "mail", self.path / "private"
        self.box.mkdir()
        self.root.mkdir()
        self.queries = [c.Query(i, c.FIRST, 1) for i in (1, 2)]
        self.ref = c.Reference.__new__(c.Reference)
        self.ref.masks = dict.fromkeys(c.SIDES, bytes([1]))
        self.ref.ends = {s: {c.FIRST: c.digest(self.payload())} for s in c.SIDES}
        self.ref.reset()

    def payload(self, price=1):
        return f"{c.FIRST},{price},3,1,2,1\n".encode()

    def archive(self):
        return c.Custody(self.box, self.root, self.queries, self.ref, lambda: [], "offline")

    def issue(self, n, previous=c.PLAN):
        q = self.queries[n-1]
        run = "c"*32
        req = q.request(run)
        c.report(self.root / f"{n}.grant", dict(run=run, request=req, atMs=c.now(),
                                              binding="offline", previous=previous, reserve=[]))
        c.signal(self.box / f"{run}.{n}.request", req)
        c.signal(self.box / f"{n}.ok", req)
        sent = f"{req} {c.now()}"
        c.signal(self.box / f"{n}.sent", sent)
        return sent

    def result(self, n, sent):
        data = self.payload()
        c.write(self.box / f"{n}.part", data)
        c.signal(self.box / f"{n}.result", f"{sent} {c.now()} 1 {c.digest(data)}")

    def test_locked_even_with_local_file(self):
        c.write(self.path / "release.json", b'{"acquisitionApproved":true}')
        with self.assertRaisesRegex(RuntimeError, "BLOCKED"):
            monitor.release(self.path)

    def test_limits(self):
        for first, limits in ((False, (10, 3, 6)), (True, (16, 3.5, 6.5))):
            ok = [int(n*2**30) for n in limits] + [512*2**20]
            monitor.guard(ok, first, 0)
            for i in range(4):
                bad = ok[:]
                bad[i] += 1 if i == 3 else -1
                with self.assertRaises(RuntimeError):
                    monitor.guard(bad, first, 0)

    def test_plan(self):
        path = BASE / "docs/research/nasdaq-historical-data-semantic-contract-v1/proposed-blocks.tsv"
        qs = c.schedule(path)
        self.assertEqual(len(qs), 122)
        self.assertEqual(qs[0].first, c.FIRST)
        self.assertEqual(qs[-1].last+c.MINUTE, c.END)
        self.assertEqual(sum(q.count for q in qs), 3154680)
        c.write(self.path / "bad", path.read_bytes().replace(b"22140", b"22141"))
        with self.assertRaises(RuntimeError):
            c.schedule(self.path / "bad")

    def test_outstanding_grant_cannot_be_retried(self):
        self.issue(1)
        with self.assertRaisesRegex(RuntimeError, "Uncertain"):
            self.archive().recover()
        self.assertFalse((self.root / "01.sealed").exists())

    def test_orphan(self):
        c.write(self.box / "1.sent", b"x")
        with self.assertRaises(RuntimeError):
            self.archive().recover()

    def test_resume_after_bid_and_reverify_seal(self):
        self.assertEqual(self.archive().recover(), 1)
        self.result(1, self.issue(1))
        a = self.archive()
        self.assertEqual(a.recover(), 2)
        self.assertEqual(self.archive().recover(), 2)
        self.assertFalse((self.root / "01.sealed").exists())
        self.result(2, self.issue(2, a.previous))
        b = self.archive()
        # Verify the real completion guard rejects the tiny fixture.
        with self.assertRaisesRegex(RuntimeError, "Incomplete reconciliation"):
            b.recover()
        sealed = self.root / "01.sealed"
        self.assertTrue((sealed / "pair.json").is_file())
        (sealed / "BID.csv").write_bytes(self.payload(2))
        with self.assertRaisesRegex(RuntimeError, "digest drift"):
            self.archive().recover()

    def test_broken_chain(self):
        self.result(1, self.issue(1))
        self.result(2, self.issue(2))
        with self.assertRaisesRegex(RuntimeError, "Wrong grant"):
            self.archive().recover()

    def test_stale_permit(self):
        self.result(1, self.issue(1))
        grant = self.root / "1.grant"
        obj = json.loads(grant.read_bytes())
        obj["atMs"] -= 3000
        grant.write_text(json.dumps(obj))
        with self.assertRaisesRegex(RuntimeError, "Timing"):
            self.archive().recover()

    def test_no_overwrite(self):
        f = self.path / "log"
        c.write(f, b"original")
        with self.assertRaises(FileExistsError):
            c.write(f, b"new")
        with self.assertRaises(RuntimeError):
            c.report(f, {"other": 1})
        self.assertEqual(f.read_bytes(), b"original")

    def test_invalid_rows(self):
        for i, buf in enumerate((b"", self.payload()*2, self.payload().replace(b",3,", b",0,"),
                                self.payload().replace(b",3,", b",nan,"),
                                self.payload().replace(b",2,1\n", b",2,0\n"),
                                self.payload().replace(b"1543", b"1544"))):
            self.ref.reset()
            path = self.path / str(i)
            c.write(path, buf)
            with self.assertRaises(RuntimeError):
                c.inspect(path, self.queries[0], c.digest(buf), self.ref)

    def test_reference_partition_across_two_blocks(self):
        self.ref.masks["BID"] = bytes([1, 1])
        self.ref.ends["BID"] = {c.FIRST+c.MINUTE: c.digest(b"first\nsecond\n")}
        self.ref.accept("BID", c.FIRST, b"first\n", 1)
        self.assertEqual(self.ref.matched, 0)
        self.ref.accept("BID", c.FIRST+c.MINUTE, b"second\n", 1)
        self.assertEqual(self.ref.matched, 1)

    def test_csv_break_is_not_a_price_or_activity(self):
        start = 1579036500000
        self.ref.next["BID"] = start
        self.ref.masks["BID"] = bytes((start-c.FIRST)//c.MINUTE + 2)
        self.assertEqual(self.ref.accept("BID", start, b"zero\n", 7), 1)
        with self.assertRaisesRegex(RuntimeError, "Mask drift"):
            self.ref.accept("BID", start+c.MINUTE, b"positive\n", 1)


if __name__ == "__main__":
    unittest.main()
