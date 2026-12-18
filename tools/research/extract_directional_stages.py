"""Extract observable milestones only from paired sealed Integrated V1 gzip traces."""
import gzip
import hashlib
import json
import sys
from pathlib import Path

DOC = Path("docs/research")
STUDY = DOC / "nasdaq-integrated-development-v1-sessions.ndjson"


class Stream:
    def __init__(self, source):
        self.source = source
        self.buf = b""

    def until(self, key, retain=False):
        parts = []
        while (pos := self.buf.find(key)) < 0:
            if retain:
                parts.append(self.buf[:-len(key)])
            block = self.source.read(1024 * 1024)
            if not block:
                raise ValueError(key)
            self.buf = self.buf[-len(key):] + block
        if retain:
            parts.append(self.buf[:pos])
        self.buf = self.buf[pos + len(key):]
        return b"".join(parts)


def digest(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def extract(day, root):
    paths = [root / f"integrated-v1-{i}" / (day["day"] + ".json.gz") for i in (2, 3)]
    sha = digest(paths[0])
    assert sha == digest(paths[1])
    rows = {}
    with gzip.open(paths[0]) as f:
        stream = Stream(f)
        header = stream.until(b',"steps":[', True)
        assert b'80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38' in header
        packet = json.loads(header + b'}}')["hash"]
        for i in range(209):
            stream.until(b'{"asOfUtc":"')
            at = stream.until(b'","sequence":', True).decode()
            stream.until(b'"authenticatedAvailability":false},"references":[')
            # Skip other H4 reports if the serializer exposes nested reference arrays.
            refs = stream.until(b']}' + (b',{"asOfUtc"' if i < 208 else b'],"stop"'), True)
            if i < 208:
                stream.buf = b'{"asOfUtc"' + stream.buf
            if not refs:
                continue
            for part in refs.split(b'},{"category":'):
                if b'"candidateId":"' not in part or b'"progress":' not in part:
                    continue
                key = part.split(b'"candidateId":"', 1)[1].split(b'"')[0].decode()
                if key not in rows:
                    rows[key] = dict(cross=at, episode=part.split(b'"episode":"')[1].split(b'"')[0].decode())
                r = rows[key]
                if "confirm" not in r and (b'"progress":"DownstreamDocumentaryReady"' in part or
                                           b'"progress":"TriggerArbitrationUnresolved"' in part):
                    assessment = json.loads(part.split(b',"replacement":', 1)[1].split(b',"cancellation":')[0])
                    assert assessment["compatible"] and assessment["claims"]
                    r.update(confirm=at, claims=[c["id"] for c in assessment["claims"]])
                if b'"candidateValidity":"Invalidated"' in part:
                    r.setdefault("invalid", at)
        for _ in range(sum(c["resolved"] for c in day["candidates"])):
            stream.until(b',"source":{"category":')
            key = stream.until(b',"branches":[{"marketEvent":', True).split(b'"candidateId":"')[1].split(b'"')[0].decode()
            stream.until(b',"cuts":[')
            cuts = json.loads(b'[' + stream.until(b'],"firstComplete":', True) + b']')
            r = rows[key]
            assert cuts[0]["asOfUtc"] == r["confirm"]
            for c in cuts:
                if c["continuation"]:
                    r.setdefault("fvg", c["asOfUtc"])
                if c["state"] == "DocumentaryRealignment":
                    r.setdefault("aligned", c["asOfUtc"])
                if c["state"] in ("TriggerContextInvalidated", "OppositeTakeObserved",
                                  "ActiveTargetReached", "ContinuationInverted"):
                    r.setdefault("invalid", c["asOfUtc"])
    assert set(rows) == {c["candidateId"] for c in day["candidates"]}
    for c in day["candidates"]:
        r = rows[c["candidateId"]]
        assert all((k in r) == c[flag] for k, flag in
                   [("confirm", "confirmed"), ("fvg", "fvg"), ("aligned", "aligned")])
        if c["geometry"] and day["integrated"]["outcome"]:
            r["entry"] = day["integrated"]["outcome"]["entryUtc"]
    return dict(day=day["day"], trace=sha, packet=packet, rows=rows)


if __name__ == "__main__":
    root = Path(sys.argv[1])
    inventory = STUDY.read_text()
    assert hashlib.sha256(inventory.encode()).hexdigest() == "57798ddb0c7323a9b572ae87ad34a3071587b7ae9ec7cc406b067e1acfe9bacb"
    for suffix in ("2", "3"):
        assert (root / ("integrated-v1-" + suffix) / "sessions.ndjson").read_text() == inventory
    output = []
    for line in inventory.splitlines():
        day = json.loads(line)
        print(day["day"], flush=True)
        output.append(json.dumps(extract(day, root), separators=(",", ":")))
    with Path(sys.argv[2]).open("x", newline="\n") as f:
        f.write("\n".join(output) + "\n")
