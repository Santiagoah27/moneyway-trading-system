"""Offline exclusion check. Read only repository metadata, never a historical source."""

import hashlib
import json
from datetime import datetime, timedelta
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / "docs/research"
V5 = "nasdaq-integrated-v5-independent-economics-v1"
SCOPE = "nasdaq-h-retro-04-custody-v1"
REQUEST = "2910ff6e5e24aa9f809c604e637d6b9ee08a0a511bb220088bfe6fe16965074c"
EXPOSURE = "aaec3f387b3ff3efc69958e7ae3ed7f4c32cc1072e44807bae1f0da71d1135b6"
COHORTS = "22ad83d8e263caa409eadca23046edefd0903d92042c2c7cc89d1a1637863bdc"
ADAPTER = "8e831a1aaa3644e8415725dd1662c0dca8e6218125a01e451e1050db11f00851"


def digest(data):
    return hashlib.sha256(data).hexdigest()


def checked(content, expected):
    data = content.replace(b"\r\n", b"\n")
    if digest(data) != expected:
        raise ValueError("Unverified metadata. Keep access closed.")
    return data


def document(name, expected):
    path = DOCS / name
    if path.resolve(strict=True) != path or not path.is_file() or path.stat().st_nlink != 1:
        raise ValueError("Expected an ordinary repository metadata file")
    return checked(path.read_bytes(), expected)


def overlaps(start, end, lower, upper):
    if start >= end or lower >= upper:
        raise ValueError("Invalid half-open range")
    return start < upper and lower < end


def classify(day, session_dates, intervals, offsets):
    if day in session_dates:
        return "PriorSession"
    midnight = datetime.fromisoformat(day)
    for offset in offsets:
        start = midnight + timedelta(hours=5 + offset)
        if any(overlaps(start, start + timedelta(days=1), a, b) for a, b in intervals):
            return "PriorRawInterval"
    # A negative match can never establish custody, independence or read permission.
    return "Unverified"


def evaluate():
    request = json.loads(document(V5 + "-custody-request.json", REQUEST))
    scope = request["scope"]
    protocol = request["protocol"]["sha256"]
    document(V5 + "-protocol.md", protocol)
    inventory = json.loads(document(V5 + "-inventory.json", scope["inventorySha256"]))
    previous = json.loads(document("nasdaq-controlled-retrospective-cohorts-v1.json", COHORTS))
    document("nasdaq-controlled-retrospective-adapter-v1.md", ADAPTER)
    evidence = json.loads(document(SCOPE + "-exposure.json", EXPOSURE))
    source = previous["source"]
    if (source["server"], source["symbol"], source["demo"]) != (scope["server"], scope["symbol"], True):
        raise ValueError("Unbound provider")
    dates = inventory["dates"]
    encoded = "".join(day + "\n" for day in dates).encode("ascii")
    if digest(encoded) != scope["datesSha256"] or len(dates) != len(set(dates)):
        raise ValueError("Calendar mismatch")

    by_id = {c["id"]: c for c in previous["cohorts"]}
    intervals = []
    sessions = set()
    shards = []
    for proof in evidence["cohorts"]:
        c = by_id[proof["cohort"]]
        covered = {day for day in dates if c["firstDay"] <= day <= c["lastDay"]}
        if len(covered) != c["nominalSessions"] or len(covered) != proof["sessionNames"] or sessions & covered:
            raise ValueError("Contradictory cohort membership")
        sessions.update(covered)
        for shard in c["shards"]:
            if set(shard["frameOriginalSha256"]) != set(scope["frames"]):
                raise ValueError("Frame pin mismatch")
            shards.append(shard["id"])
            # These are native integers encoded as +00:00, not authenticated UTC.
            intervals.append(tuple(datetime.fromisoformat(shard[k]).replace(tzinfo=None)
                                   for k in ("rawStart", "rawEndExclusive")))
    if shards != evidence["acquisitions"] or len(sessions) != evidence["sessionNames"]:
        raise ValueError("Prior acquisition evidence mismatch")
    offsets = inventory["projectionHoursForOverlap"]
    classes = {day: classify(day, sessions, intervals, offsets) for day in dates}
    prefix = [day for day in dates if classes[day] == "PriorRawInterval"]
    if prefix != evidence["additionalPrefixDates"]:
        raise ValueError("Previous raw coverage mismatch")

    start, end = map(datetime.fromisoformat, scope["nativeHalfOpen"])
    # Check management tails against adjacent requests, even outside nominal years.
    adjacent = []
    for c in previous["cohorts"]:
        for shard in c["shards"]:
            if shard["id"] in shards:
                continue
            lower, upper = (datetime.fromisoformat(shard[k]).replace(tzinfo=None)
                            for k in ("rawStart", "rawEndExclusive"))
            if overlaps(start, end, lower, upper):
                adjacent.append({"id": shard["id"], "from": max(start, lower).isoformat(),
                                 "untilExclusive": min(end, upper).isoformat()})
    return {
        "schema": "MoneyWay.Nasdaq.HRetro04.CustodyDecision.1",
        "scope": scope["id"],
        "requestSha256": REQUEST,
        "protocolSha256": protocol,
        "inventorySha256": scope["inventorySha256"],
        "calendarSha256": scope["datesSha256"],
        "priorCohortsSha256": COHORTS,
        "priorAdapterSha256": ADAPTER,
        "exposureSha256": EXPOSURE,
        "verifierSha256": digest(Path(__file__).read_bytes().replace(b"\r\n", b"\n")),
        "nominalDays": len(dates),
        "priorSessionDates": len(sessions),
        "additionalRawOverlap": prefix,
        "unverifiedDates": [d for d in dates if classes[d] == "Unverified"],
        "adjacentRequestIntersections": adjacent,
        "overlappingStudyShards": sum(overlaps(start, end, a, b) for a, b in intervals),
        "independentAdmissibleDates": 0,
        "disposition": "BlockedPriorExposure",
        "independentCustodyVerified": False,
        "acquisitionAuthorized": False,
        "populationSealed": False,
        "evaluationAuthorized": False,
        "evaluationExecuted": False,
        "studyClass": "ExposedControlledRetrospectiveOnly",
        "extension": "None",
        "technicalProtocol": "FrozenUnchanged",
        "ownerSignatureVerified": False,
        "brokerExecution": False,
        "canonicalAdmission": False,
    }


if __name__ == "__main__":
    print(json.dumps(evaluate(), indent=2))
