"""Fixed Reduced BUY Only. Pure inference, cash-session clock and published model identity."""
from dataclasses import dataclass
from datetime import date, datetime, timedelta, timezone
import hashlib
import json
import math
from pathlib import Path
from typing import NamedTuple

ROOT = Path(__file__).resolve().parents[3]
DOC = ROOT / "docs/research/nasdaq-reduced-buy-v1"
MODEL_SHA256 = "21ab31b1c58e4409010be7c921c8815c23e9eaf0e2b75bdfe6e59a7323dcac1d"
MINUTE = 60_000
SYMBOL = "USATECH.IDX/USD"
SUPPORT = ("previous", "fourPrior", "previousRV", "gap", "opening", "openingRV", "spreadT")
PREDICTORS = SUPPORT[3:6]
# Same cash-market interruptions as nasdaq_full_session.CASH_HALTS.
CASH_HALTS = {"2020-03-09": range(4, 20), "2020-03-12": range(5, 21),
              "2020-03-16": range(16), "2020-03-18": range(206, 222)}


class IntegrityError(ValueError):
    """A failed binding, schema or source check invalidates the evidence."""


class Unavailable(ValueError):
    """Expected missing or inadmissible observations. Never a valid abstention."""


def require(condition, reason):
    if not condition:
        raise IntegrityError(reason)


def digest(raw):
    return hashlib.sha256(raw).hexdigest()


def pinned(path, pin):
    raw = path.read_bytes().replace(b"\r\n", b"\n")
    require(digest(raw) == pin, f"IntegrityFailure: {path.name}")
    return raw


def verify_package(expected, base=ROOT):
    """The expected manifest digest must come from the reviewed checkpoint."""
    manifest = json.loads(pinned(base / DOC.relative_to(ROOT) / "manifest.json", expected))
    require(manifest["candidate"] == CANDIDATE and manifest["stage"] == "A"
            and manifest["status"] == "CoverageBlocked" and manifest["modelCycle"] == 2025
            and all(manifest[flag] is False for flag in
                    ("prospectiveAuthorized", "demoAdmission", "brokerOrders"))
            and manifest["filesLF"][(DOC / "model.json").relative_to(ROOT).as_posix()] == MODEL_SHA256,
            "Invalid manifest")
    for name, pin in manifest["filesLF"].items():
        path = (base / name).resolve()
        require(path.is_relative_to(base.resolve()) and path.is_file(), "Package member")
        pinned(path, pin)
    return expected


@dataclass(frozen=True)
class Parameters:
    mean: tuple
    scale: tuple
    beta: tuple
    intercept: float
    exit_spread: float


def load_model():
    m = json.loads(pinned(DOC / "model.json", MODEL_SHA256))
    require(tuple(m["support"]) == SUPPORT and tuple(m["predictors"]) == PREDICTORS
            and m["marginBp"] == 2 and m["sourceInstrument"] == SYMBOL, "Model schema")
    return m["id"], Parameters(*(tuple(map(float, m[k])) for k in ("mean", "scale", "beta")),
                               float(m["interceptBp"]), float(m["meanExitSpreadBp"]))


CANDIDATE, FIXED = load_model()


def cash_open(day):
    """Post-2007 Eastern cash open in UTC milliseconds, as in the frozen calendars."""
    d = date.fromisoformat(day)
    require(d.year >= 2007 and day == d.isoformat(), "Calendar date")

    def sunday(month, first):
        start = date(d.year, month, first)
        return start + timedelta(days=6 - start.weekday())

    hour = 13 if sunday(3, 8) <= d < sunday(11, 1) else 14
    return int(datetime(d.year, d.month, d.day, hour, 30, tzinfo=timezone.utc).timestamp()) * 1000


@dataclass(frozen=True)
class Plan:
    day: str
    start: int
    minutes: int
    calendar: tuple
    history: tuple

    @property
    def opening(self):
        return tuple(self.start + i * MINUTE for i in range(30))

    @property
    def entry(self):
        return self.start + 31 * MINUTE

    @property
    def last(self):
        return self.start + (self.minutes - 1) * MINUTE


def schedule(calendar, day):
    """Require explicit weekday status. Only confirmed closures skip a lag ordinal."""
    here = date.fromisoformat(day)
    if day != here.isoformat() or here.year < 2007:
        raise Unavailable("CalendarUnavailable")
    if here.weekday() >= 5 or (type(calendar.get(day)) is int and calendar[day] == 0):
        raise Unavailable("SessionClosed")
    sessions, proof = [], []
    while len(sessions) < 6:
        if here.weekday() < 5:
            key = here.isoformat()
            n = calendar.get(key)
            if type(n) is not int or n not in (0, 210, 390):
                raise Unavailable("CalendarUnavailable" if key == day else "ContextIncomplete")
            proof.append((key, n))
            if n:
                sessions.append((cash_open(key), n))
        here -= timedelta(days=1)
    start, length = sessions[0]
    previous, count = sessions[1]
    t2, n2 = sessions[2]
    history = (sessions[5][0], t2 + (n2 - 1) * MINUTE, previous,
               *(previous + i * MINUTE for i in range(29, count, 60)))
    return Plan(day, start, length, tuple(reversed(proof)), history)


class Mark(NamedTuple):
    """Endpoints of an already admitted bilateral M1."""
    bid_open: float
    bid_close: float
    ask_open: float
    ask_close: float

    @property
    def opening(self):
        return (self.bid_open + self.ask_open) / 2

    @property
    def closing(self):
        return (self.bid_close + self.ask_close) / 2


def _rv(marks):
    logs = [math.log(x) for x in marks]
    return math.sqrt(math.fsum((10000 * (b - a)) ** 2 for a, b in zip(logs, logs[1:])))


def features(plan, marks):
    """Only use the five-session prefix and first thirty completed M1s."""
    require(plan == schedule(dict(plan.calendar), plan.day), "Invalid calendar projection")
    if any(marks.get(t) is None for t in plan.history):
        raise Unavailable("ContextIncomplete")
    if any(marks.get(t) is None for t in plan.opening):
        raise Unavailable("OpeningIncomplete")
    for day, _ in plan.calendar:
        if day in CASH_HALTS:
            start = cash_open(day)
            suspended = {start + i * MINUTE for i in CASH_HALTS[day]}
            if suspended.intersection(plan.history + plan.opening):
                raise Unavailable("SuspendedMinute")
    for t in plan.history + plan.opening:
        m = marks[t]
        if (not isinstance(m, Mark)
                or not all(type(p) in (int, float) and math.isfinite(p) and p > 0 for p in m)
                or m.bid_open > m.ask_open or m.bid_close > m.ask_close):
            raise Unavailable("InvalidBidAsk")
    first, second, previous, *hourly = (marks[t] for t in plan.history)
    morning = [marks[t] for t in plan.opening]
    o, last = morning[0].opening, morning[-1]
    close = hourly[-1].closing

    def change(a, b):
        return 10000 * math.log(b / a)

    return dict(previous=change(previous.opening, close),
                fourPrior=change(first.opening, second.closing),
                previousRV=_rv([previous.opening] + [x.closing for x in hourly]),
                gap=change(close, o), opening=change(o, last.closing),
                openingRV=_rv([o] + [x.closing for x in morning]),
                spreadT=10000 * (last.ask_close - last.bid_close) / last.closing)


def action(forecast, expected):
    if not math.isfinite(forecast) or not math.isfinite(expected) or expected < 0:
        raise Unavailable("InvalidScore")
    return "BUY" if forecast > expected + 2.0 else "ABSTAIN"


def _score(x, fit):
    """The offline parity verifier also checks archived fits with this same arithmetic."""
    if any(type(x.get(k)) not in (float, int) or not math.isfinite(x[k]) for k in SUPPORT):
        raise Unavailable("ContextIncomplete")
    if min(x["openingRV"], x["previousRV"], x["spreadT"]) < 0:
        raise Unavailable("InvalidFeature")
    z = tuple((x[k] - mu) / sd for k, mu, sd in zip(PREDICTORS, fit.mean, fit.scale, strict=True))
    a, b, c = (v * beta for v, beta in zip(z, fit.beta, strict=True))
    forecast = fit.intercept + ((a + b) + c)
    expected = (x["spreadT"] + fit.exit_spread) / 2
    return dict(normalized=z, forecastBp=forecast, costBp=expected,
                boundaryBp=expected + 2.0, decision=action(forecast, expected))


def infer(plan, marks):
    x = features(plan, marks)
    return dict(features=x, **_score(x, FIXED))
