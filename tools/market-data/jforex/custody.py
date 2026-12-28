"""Local, sequential custody for NQRawArchiveV1. Never opens a provider connection."""
import base64
import csv
import hashlib
import io
import json
import math
import os
import re
import secrets
import time
from dataclasses import dataclass
from datetime import datetime
from pathlib import Path

PLAN = "82bc9e417ce9a7fed782f3a1a8981f9acebfdc5370ee18923e5435b090f15e7d"
APPROVAL = "2a9ffac956f4d493ee76fb52a371f09325495cd7709106372d16ac78c3ce4bba"
INDEX = "e6d49a3e94df3b8b2cfc510e6271db5a48b32f1bba9fc4fc96b0886b390bb25a"
FIRST, END, MINUTE = 1543694400000, 1638334800000, 60000
MAILBOX = "NQRaw_82bc9e417ce9"
SIDES = ("BID", "ASK")


def check(ok, reason):
    if not ok:
        raise RuntimeError(reason)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def regular(path):
    check(path.resolve(strict=True) == path.absolute() and path.is_file()
          and path.stat().st_nlink == 1, "Unsafe file")


def directory(path):
    check(path.is_dir() and path.resolve(strict=True) == path.absolute(), "Unsafe directory")


def read(path):
    regular(path)
    return path.read_bytes()


def write(path, data):
    directory(path.parent)
    with path.open("xb") as stream:
        stream.write(data)
        stream.flush()
        os.fsync(stream.fileno())


def publish(source, target):
    # Custody runs on Windows, where rename fails if the target exists.
    directory(target.parent)
    check(not os.path.lexists(target), "Refuse overwrite")
    source.rename(target)


def report(path, obj):
    payload = json.dumps(obj, sort_keys=True, separators=(",", ":"), allow_nan=False).encode() + b"\n"
    if path.exists():
        check(read(path) == payload, "Record drift")
    else:
        temp = path.with_suffix(path.suffix + ".tmp")
        write(temp, payload)
        publish(temp, path)
    return digest(payload)


def stamp(utc):
    return int(datetime.fromisoformat(utc).timestamp()) * 1000


@dataclass(frozen=True)
class Query:
    seq: int
    first: int
    count: int

    @property
    def side(self):
        return SIDES[(self.seq - 1) % 2]

    @property
    def last(self):
        return self.first + (self.count - 1) * MINUTE

    def request(self, run):
        return f"{run} {PLAN} {self.seq} {self.first} {self.last} {self.side}"


def schedule(path):
    raw = read(path).replace(b"\r\n", b"\n")
    check(digest(raw) == PLAN, "Unapproved schedule")
    cursor = FIRST
    requests = []
    for i, block in enumerate(csv.DictReader(io.StringIO(raw.decode()), delimiter="\t"), 1):
        count = int(block["maxMinutesPerSide"])
        check(i == int(block["block"]) and stamp(block["fromUTC"]) == cursor
              and count == min(25920, (END - cursor) // MINUTE) and count > 0, "Invalid block")
        requests.extend(Query(n, cursor, count) for n in (2*i-1, 2*i))
        cursor += count*MINUTE
        check(cursor == stamp(block["untilUTCExclusive"]), "Block end")
    check(cursor == END and len(requests) == 122, "Plan incomplete")
    return requests


class Reference:
    """Repartition incoming rows onto the old API boundaries, never onto the CSV channel."""

    def __init__(self, vault):
        directory(vault)
        raw = read(vault / "index.json")
        check(digest(raw) == INDEX, "Qualification index")
        index = json.loads(raw)
        parts = []
        for i in range(1, 123):
            name = f"{i}.result"
            buf = read(vault / "markers" / name)
            check(digest(buf) == index["markers"][name], "Qualification receipt")
            seq, start, side, _, _, count, h, *bits = buf.decode().strip().split(";")
            check(int(seq) == i, "Receipt order")
            parts.append((int(start), side, int(count), h, bits))
        reused = read(vault / "reused-masks.json")
        check(digest(reused) == index["files"]["reused-masks.json"], "Prior masks")
        parts.extend((start, side, 1440, None, bits) for start, side, *bits in json.loads(reused))
        self.masks = {}
        self.ends = {}
        for side in SIDES:
            cursor = FIRST
            masks = bytearray()
            ends = {}
            for first, channel, count, h, bits in sorted(parts):
                if channel != side:
                    continue
                check(first == cursor and len(bits) == 4, "Unbound reference")
                present, zero, flat, crossed = (base64.b64decode(x, validate=True) for x in bits)
                check(not any(crossed), "Crossed baseline")
                expanded = [bytes(x).ljust((count+7)//8, b"\0") for x in (present, zero, flat)]
                for a, b, c in zip(*expanded, strict=True):
                    for bit in range(8):
                        masks.append(((a >> bit) & 1) | (((b >> bit) & 1) << 1) | (((c >> bit) & 1) << 2))
                if count % 8:
                    del masks[-(8-count%8):]
                cursor += count*MINUTE
                ends[cursor-MINUTE] = h
            check(cursor == END and len(masks) == (END-FIRST)//MINUTE, "Reference extent")
            self.masks[side], self.ends[side] = masks, ends
        self.reset()

    def reset(self):
        self.hashes = {side: hashlib.sha256() for side in SIDES}
        self.next = dict.fromkeys(SIDES, FIRST)
        self.matched = 0

    def accept(self, side, t, line, mask):
        check(t == self.next[side], "Reference order")
        expected = self.masks[side][(t-FIRST)//MINUTE]
        # CSV omits the entire 14 Jan 2020 break. A newly present flat zero
        # is recorded as a channel difference. It never becomes activity.
        csv_break = 1579036500000 <= t < 1579042800000
        check(mask == expected or (csv_break and expected == 0 and mask == 7), "Mask drift")
        self.hashes[side].update(line)
        if t in self.ends[side]:
            h = self.ends[side][t]
            if h is not None:
                check(self.hashes[side].hexdigest() == h, "Qualification price digest drift")
                self.matched += 1
            self.hashes[side] = hashlib.sha256()
        self.next[side] += MINUTE
        return int(mask != expected)

    def complete(self):
        check(self.matched == 122 and set(self.next.values()) == {END}, "Incomplete reconciliation")


def inspect(path, q, expected_hash, reference, bids=None):
    regular(path)
    check(0 < path.stat().st_size <= 256*q.count, "Unexpected response size")
    h = hashlib.sha256()
    values = []
    differences = flat_positive = zeros = 0
    with path.open("rb") as stream:
        for i, line in enumerate(stream):
            check(i < q.count and line.endswith(b"\n") and len(line) <= 256, "Row framing")
            ts, *fields = line[:-1].split(b",")
            t = q.first + i*MINUTE
            check(ts == str(t).encode() and len(fields) == 5, "Timestamp or column drift")
            o, high, low, close, volume = row = tuple(map(float, fields))
            check(all(map(math.isfinite, row)) and 0 < low <= min(o, close)
                  and max(o, close) <= high and volume >= 0 and (volume or low == high), "OHLCV")
            if q.side == "ASK":
                check(bids is not None and len(bids) == q.count and
                      all(b <= a for b, a in zip(bids[i][:4], row[:4])), "Unpaired or crossed")
            mask = 1 | (2 if volume == 0 else 0) | (4 if low == high else 0)
            differences += reference.accept(q.side, t, line, mask)
            flat_positive += mask == 5
            zeros += mask == 7
            h.update(line)
            values.append(row)
    check(h.hexdigest() == expected_hash and len(values) == q.count, "Truncated or modified response")
    return values, dict(csvBreakDifferences=differences, flatPositive=flat_positive, flatZero=zeros)


def now():
    return time.time_ns() // 1_000_000


def marker(path):
    deadline = time.monotonic() + 2
    while True:
        raw = read(path)
        if raw.endswith(b"\n"):
            return raw[:-1].decode("ascii")
        check(time.monotonic() < deadline, "Incomplete marker")
        time.sleep(.03)


def signal(path, text):
    temp = path.with_suffix(path.suffix + ".tmp")
    write(temp, (text + "\n").encode("ascii"))
    publish(temp, path)


class Custody:
    """One append-only grant, sent marker and receipt per side, one atomic directory per pair."""

    def __init__(self, box, root, queries, reference, sample, binding):
        self.box, self.root, self.queries = box, root, queries
        self.reference, self.sample, self.binding = reference, sample, binding
        self.run = secrets.token_hex(16)
        self.bids = None
        self.previous = PLAN
        for path in (box, root):
            directory(path)

    def consume(self, q):
        n = q.seq
        grant = json.loads(read(self.root / f"{n}.grant"))
        run = grant["run"]
        request = q.request(run)
        check(re.fullmatch("[a-f0-9]{32}", run) and grant["request"] == request
              and grant["binding"] == self.binding and grant["previous"] == self.previous,
              "Wrong grant")
        permit = self.box / f"{n}.ok"
        check(marker(permit) == request and marker(self.box / f"{run}.{n}.request") == request,
              "Permit mismatch")
        result = marker(self.box / f"{n}.result")
        sent_marker = marker(self.box / f"{n}.sent")
        check(result.startswith(sent_marker + " ") and sent_marker.startswith(request + " "), "Send mismatch")
        sent = int(sent_marker[len(request)+1:])
        end, count, hash_value = result[len(sent_marker)+1:].split(" ")
        check(int(count) == q.count and sent <= int(end) and re.fullmatch("[a-f0-9]{64}", hash_value)
              and -500 <= sent - grant["atMs"] < 2500
              and -500 <= sent - permit.stat().st_mtime_ns//1000000 < 2500, "Timing or size")
        block = (n+1)//2
        pending = self.root / f"{block:02}.pending"
        sealed = self.root / f"{block:02}.sealed"
        check(not (pending.exists() and sealed.exists()), "Ambiguous pair")
        if not pending.exists() and not sealed.exists():
            check(q.side == "BID", "Missing Bid")
            pending.mkdir()
        parent = sealed if sealed.exists() else pending
        directory(parent)
        raw = parent / (q.side + ".csv")
        part = self.box / f"{n}.part"
        if part.exists():
            check(parent == pending, "Duplicate payload")
            regular(part)
            publish(part, raw)
        values, stats = inspect(raw, q, hash_value, self.reference, self.bids)
        receipt = dict(grant=grant, sentMs=sent, receivedMs=int(end), rows=q.count, sha256=hash_value,
                       firstOpenUtcMs=q.first, lastOpenUtcMs=q.last, side=q.side, sequence=n, **stats)
        record = parent / (q.side + ".json")
        check(parent != sealed or record.exists(), "Missing sealed receipt")
        self.previous = report(record, receipt)
        self.bids = values if q.side == "BID" else None
        if q.side == "ASK":
            for side in SIDES:
                r = json.loads(read(parent / (side + ".json")))
                check(digest(read(parent / (side + ".csv"))) == r["sha256"], "Pair reread failed")
            pair = parent / "pair.json"
            check(parent != sealed or pair.exists(), "Missing pair seal")
            self.previous = report(pair, dict(block=block, binding=self.binding,
                                             bid=digest(read(parent / "BID.json")), ask=self.previous))
            check({f.name for f in parent.iterdir()} ==
                  {"BID.csv", "ASK.csv", "BID.json", "ASK.json", "pair.json"}, "Unexpected pair files")
            if parent == pending:
                publish(pending, sealed)
        return hash_value

    def recover(self):
        self.reference.reset()
        self.previous, self.bids = PLAN, None
        first = None
        for q in self.queries:
            n = q.seq
            grant = self.root / f"{n}.grant"
            if grant.exists():
                check(first is None and (self.box / f"{n}.result").is_file(),
                      "Uncertain permit or send. Preserve and reconcile. No retry.")
                self.sample()
                self.consume(q)
            else:
                first = first or n
                check(not any(os.path.lexists(self.box / f"{n}.{ext}")
                              for ext in ("sent", "ok", "part", "result", "ack"))
                      and not (self.root / f"{n}.grant.tmp").exists(), "Attempt without grant")
        if first is None:
            self.finish()
        else:
            check(not (self.root / "complete.json").exists(), "Broken archive chain")
            for block in range((first+1)//2, 62):
                check(not (self.root / f"{block:02}.sealed").exists(), "Orphan seal")
                if block*2 != first:
                    check(not (self.root / f"{block:02}.pending").exists(), "Orphan payload")
        return first

    def finish(self):
        self.reference.complete()
        report(self.root / "complete.json", dict(lastPairSha256=self.previous, plan=PLAN,
                                                binding=self.binding, pairs=len(self.queries)//2,
                                                state="Quarantined"))

    def wait(self, name, timeout):
        deadline = time.monotonic() + timeout
        file = self.box / name
        while not file.exists():
            self.sample()
            check(time.monotonic() < deadline and not (self.box / (self.run + ".error")).exists()
                  and not (self.box / (self.run + ".halt")).exists(), "Reader stopped or timeout")
            time.sleep(.05)
        return marker(file)

    def supervise(self, before_grant):
        first = self.recover()
        if first is None:
            return
        ready = self.box / "ready"
        if ready.exists():
            regular(ready)
            check(now()-ready.stat().st_mtime_ns//1000000 >= 2500, "Active monitor")
            publish(ready, self.box / (self.run + ".prior"))
        try:
            before_grant(True)
            signal(ready, f"{PLAN} {self.run} {first}")
            start = self.box / (self.run + ".start")
            armed = time.monotonic()
            while not start.exists():
                check(time.monotonic()-armed < 1200, "Arm expired")
                self.sample()
                ready.touch(exist_ok=True)
                time.sleep(.2)
            check(marker(start) == f"{PLAN} {first}" and
                  -500 <= now()-start.stat().st_mtime_ns//1000000 < 2500, "Stale start")
            begin = time.monotonic()
            for q in self.queries[first-1:]:
                n = q.seq
                req = self.wait(f"{self.run}.{n}.request", 90)
                check(req == q.request(self.run), "Outside approved scope")
                before_grant(n == first)
                check(time.monotonic()-begin < 600 and not (self.box / (self.run + ".halt")).exists()
                      and not (self.box / (self.run + ".error")).exists(), "Stopped")
                grant = self.root / f"{n}.grant"
                check(not grant.exists() and not any((self.box / f"{n}.{s}").exists()
                      for s in ("sent", "result", "ok", "part", "ack")), "Already consumed")
                reserve = self.sample()
                report(grant, dict(run=self.run, request=req, atMs=now(), binding=self.binding,
                                   previous=self.previous, reserve=reserve))
                signal(self.box / f"{n}.ok", req)
                self.wait(f"{n}.result", 90)
                self.sample()
                value = self.consume(q)
                self.sample()
                signal(self.box / f"{n}.ack", self.run + " " + value)
            check(self.wait(self.run + ".complete", 10) == PLAN, "Completion mismatch")
            self.finish()
        except BaseException:
            (self.box / (self.run + ".halt")).touch(exist_ok=True)
            raise
        finally:
            if ready.is_file():
                os.utime(ready, (1000000000, 1000000000))
