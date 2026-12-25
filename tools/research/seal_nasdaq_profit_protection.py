"""Seal the exposed P1 calendar and R2 control rows without opening any historical quotes."""
import csv
import hashlib
import json
from pathlib import Path

from tools.research import resolve_nasdaq_clock_population as clock

DIR = clock.DIR.parent / "nasdaq-contextual-tp-protection-v1"
BASE = Path("C:/MoneyWay/session/nasdaq-contextual-tp-v1-77de25a53446")
R2 = clock.archive.ARCHIVE.parent
DEV = "nasdaq-integrated-v5-causal-lifecycle-v1.ndjson"
CLOCK = "492b001deec5bc5597dfa7251fc2c776f77bcfb77cb7ccd5130d0ac6a797b466"
MEMBERS = "b8c5280f3cbd3bb2dd80f764834892600bd1c569431e832b329f3db91ced840a"
ORIGINAL = "99099ddc7e387a2c204fd350bd99a2adfdd1ecdaa9700f982798beff79cac217"
LIFECYCLE = "6cc2744dad2a32a007ed7b37d15d2ba893b939dd9c47e6eab0da71dac6faad77"
DEV_PIN = "dd9f3acad5060aa3bb4de15481de8fa143db01df6bde56e20c279af62abbc595"
CONTROL_PIN = "19232458ddf68bb69c6f7ffb8bc27ab66d7964d244628a8186f73f0c488e278e"
PROTOCOL = "e80a56a1b3fc7f5e1008a61fbd2e1484b09eb83ac4dc276fbb572d452d186c94"


def digest(raw):
    return hashlib.sha256(raw).hexdigest()


def require(ok, reason):
    if not ok:
        raise ValueError(reason)


def prior_rows(group, day):
    name = f"session-{day}.json"
    one, two = [(R2 / group / f"pass-{i}" / name).read_bytes() for i in (1, 2)]
    old = json.loads(one)
    payload = one.split(b',"payload":', 1)[1][:-1]
    require(one == two and digest(payload) == old["hash"] and old["payload"]["day"] == day
            and old["payload"]["cohort"] == group and len(old["payload"]["rows"]) == 6
            and old["payload"]["approval"] == "db3bbaef615c611c4342b5c0d3b2c07d0833b793d847c11ed1d31ad9ebbca3bd",
            f"Invalid prior evidence {day}")
    return payload.split(b',"rows":', 1)[1].rsplit(b',"divergences":', 1)[0]


def manifest():
    pin = clock.source.read_pin
    freeze = json.loads(pin(clock.DIR / "freeze.json", CLOCK, True))
    require(freeze["archiveSha256"] == CONTROL_PIN, "Archive changed")
    pin(clock.archive.ARCHIVE / "benchmark.json", CONTROL_PIN)
    pin(DIR.parent / DEV, DEV_PIN, True)
    pin(DIR / "protocol.md", PROTOCOL, True)
    pin(R2.parent / "freeze.json", LIFECYCLE)
    text = pin(clock.DIR / "membership.tsv", MEMBERS, True).decode("utf-8")
    rows = [r for r in csv.DictReader(text.splitlines(), delimiter="\t") if r["P1"] == "1"]
    dates = [[(r["day"], r["cohort"]) for r in rows if r["windowEnd"] == w] for w in ("1100", "1130")]
    require(dates[0] == dates[1] == sorted(set(dates[0])) and len(dates[0]) == 583, "P1 mismatch")
    sessions = [{"day": day, "cohort": group, "rowsSha256": digest(prior_rows(group, day))}
                for day, group in dates[0]]
    return dict(id="EXP-NQ-CONTEXTUAL-TP-STRUCTURAL-PROTECTION-V1", classification="ExposedConditionalP1",
                protocol=PROTOCOL, clock=CLOCK, membership=MEMBERS, development=DEV_PIN,
                original=ORIGINAL, lifecycle=LIFECYCLE, benchmark=CONTROL_PIN,
                inputs="16 pinned shards in five R2 cohorts, nominal +3. P1 sessions and necessary prefixes only.",
                arms=["V4", "A1", "A2", "B1", "B2", "C", "D25", "D50", "D75", "D+B1", "D+B2"],
                windows=["08:30-11:00", "08:30-11:30"], passes=2, brokerExecution=False,
                canonicalAdmission=False, independent=False, sessions=sessions)


def encoded():
    return (json.dumps(manifest(), indent=2) + "\n").encode("ascii")


if __name__ == "__main__":
    content = encoded()
    target = DIR / "manifest.json"
    if target.exists():
        require(target.read_bytes().replace(b"\r\n", b"\n") == content, "Frozen manifest changed")
    else:
        with target.open("xb") as output:
            output.write(content)
    print(digest(content))
