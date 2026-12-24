"""Descriptive attribution from the exposed R2 economic exports only. No market reader."""
import hashlib
import json
import sys
from collections import Counter
from dataclasses import dataclass
from datetime import date, datetime, timedelta, timezone
from decimal import Decimal as D
from pathlib import Path
from statistics import mean, median

DOC = Path(__file__).resolve().parents[2] / "docs/research"
RESULTS = Path("C:/MoneyWay/session/nasdaq-v5-exposed-benchmark-v1-r2-80d46c836dfc/results")
BENCHMARK = "19232458ddf68bb69c6f7ffb8bc27ab66d7964d244628a8186f73f0c488e278e"
CHECKPOINTS = "cffa0af3b34d1e9c6b8e451f2bed11865cb9ede9585145460335764fc09ff1f0"
SCOPE = "1ff3014981942cb43ab5e81b3debef1e7a78550856a1b15b21e0653584e5ec03"
ARMS = ("V4", "A", "B")
MINUTE = timedelta(minutes=1)


def require(condition, detail):
    if not condition:
        raise ValueError(detail)


def pinned(path, digest, *, git_text=False):
    raw = path.read_bytes()
    if git_text:
        raw = raw.replace(b"\r\n", b"\n")
    require(hashlib.sha256(raw).hexdigest() == digest, path.name)
    return json.loads(raw, parse_float=D)


def check_total(actual, expected):
    require(abs(actual - expected) < D("1e-20"), (actual, expected))


def identity(p):
    o = p["outcome"]
    return (p["key"], p["priceRisk"], o["direction"], o["realignmentId"], o["entryUtc"],
            o["entryPrice"], o["stopPivotId"], o["stop"], o["availableAtUtc"])


def drawdown(returns):
    peak = equity = largest = 0
    for value in returns:
        if value is not None:
            equity += value
            peak = max(peak, equity)
            largest = max(largest, peak - equity)
    return largest


def validate_pairs(window, days, incidents):
    for comparison, (left, right) in zip(window["comparisons"], [(1, 0), (2, 0), (2, 1)], strict=True):
        increments = []
        for rows, pair in zip(days, comparison["pairs"], strict=True):
            day = rows[0]["day"]
            x, y = rows[left], rows[right]
            mask = left == 2 and day in incidents
            a, b = x["position"], y["position"]
            same = bool(a and b and identity(a) == identity(b))
            require(not (a and b) or same, day)
            lr, rr = (None, None) if mask else (x["sessionR"], y["sessionR"])
            delta = None if None in (lr, rr) else lr - rr
            require((day, same, lr, rr) == (pair["date"], pair["sameEntry"], pair["leftR"], pair["rightR"]), day)
            if delta is None:
                require(pair["difference"] is None, day)
            else:
                check_total(delta, pair["difference"])
                increments.append(delta)
        require(len(increments) == comparison["observable"], "paired denominator")
        check_total(sum(increments), comparison["totalDifferenceR"])


@dataclass(frozen=True)
class Trade:
    day: str
    arm: str
    group: str
    trigger: str
    side: str
    liquidity: str
    entry: str
    since_open: int
    since_cross: int
    pivot_age: int
    risk: D
    reward: D
    rr: D
    minutes: int
    mfe: D
    mae: D
    r: D | None


def decode(row, arm, group):
    p = row["position"]
    day = row["day"]
    o = p["outcome"]
    buy = o["direction"] == "Bullish"
    sign = 1 if buy else -1
    risk = sign * (o["entryPrice"] - o["stop"])
    reward = sign * (o["target"] - o["entryPrice"])
    require(o["direction"] in ("Bullish", "Bearish") and risk == p["priceRisk"] and min(risk, reward) > 0, day)
    entry, signal, end = map(datetime.fromisoformat, (o["entryUtc"], o["availableAtUtc"], p["through"]))
    require(entry == signal + MINUTE and end - entry == p["minutes"] * MINUTE, day)
    require(end <= datetime.fromisoformat(row["horizon"]), day)
    result = row["sessionR"]
    require(result == o["grossR"], day)
    if result is None:
        require(o["status"] == "Incomplete" and o["exitPrice"] is None, day)
    else:
        require(p["through"] == o["exitEvidenceCloseUtc"] and o["status"] in ("TakeProfit", "StopLoss"), day)
        check_total(sign * (o["exitPrice"] - o["entryPrice"]) / risk, result)
        check_total(reward / risk if o["status"] == "TakeProfit" else -1, result)
    key_date, level, frame, raw = p["key"].split("/")
    require(frame == "M1" and key_date == day.replace("-", "") and (level in ("AL", "LL")) == buy, day)
    cross = datetime.fromtimestamp(int(raw), timezone.utc) - timedelta(hours=3) + MINUTE
    opening = datetime.fromisoformat(day + "T13:30:00+00:00")
    require(opening < cross <= signal < entry < opening + 150 * MINUTE, day)
    require("/EXP-NQ-M5-SL-STRICT-1-1-V1/" in o["stopPivotId"], day)
    confirmed = datetime.fromisoformat(o["stopPivotId"].split("/")[-1]) + 10 * MINUTE
    require(confirmed <= signal, day)
    return Trade(day, arm, group, {"StructuralChange": "SC", "IFVG": "IFVG"}[p["trigger"]],
                 "BUY" if buy else "SELL", level, (entry - timedelta(hours=5)).strftime("%H:%M"),
                 (entry - opening) // MINUTE, (entry - cross) // MINUTE, (signal - confirmed) // MINUTE,
                 risk, reward, reward / risk, p["minutes"], p["mfeR"], p["maeR"], result)


def checkpoint(rows, digest):
    day = rows[0]["day"]
    cohort = day[:4] if day < "2025" else ("jan-sep-2025" if day < "2025-10" else "oct-dec-2025")
    name = f"session-{day}.json"
    content = (RESULTS / cohort / "pass-1" / name).read_bytes()
    require(content == (RESULTS / cohort / "pass-2" / name).read_bytes(), day)
    digest.update(content)
    payload = json.loads(content, parse_float=D)["payload"]
    slots = []
    for row, source in zip(rows, payload["rows"][:3], strict=True):
        s = source["source"]
        slot = s["slot"]
        require(s["window"] == "AuditedWindow" and s["day"] == day and s["packet"] == row["packet"]
                and s["horizon"] == row["horizon"] and not s["h4"] and slot["reason"] == row["reason"], day)
        if p := row["position"]:
            require(slot["keys"] == [p["key"]] and slot["outcome"] == p["outcome"]
                    and slot["reserved"] == p["outcome"]["availableAtUtc"] and source["trigger"] == p["trigger"], day)
        slots.append(slot)
    return slots


def audit():
    scope = pinned(DOC / "nasdaq-integrated-v5-exposed-benchmark-v1-scope.json", SCOPE, git_text=True)
    data = pinned(RESULTS / "summary/benchmark.json", BENCHMARK)
    require(data["classification"] == scope["classification"] and not data["independent"]
            and data["scope"] == "f998756cfd9237c3a2da0c23500990f94871318eff3831072ac4e5c8a152456e"
            and not data["authenticatedAvailability"] and data["netR"] is None, "unexpected scope")
    window = data["reports"][0]
    reports = [a["report"] for a in window["arms"]]
    require(window["window"] == "AuditedWindow" and window["covered"] == 900, "window")
    days = list(zip(*(a["ledger"] for a in reports), strict=True))
    dates = [rows[0]["day"] for rows in days]
    require(len(days) == 1043 and dates == sorted(set(dates)), "calendar")
    incidents = {d["day"]: d for d in window["divergences"]}
    validate_pairs(window, days, incidents)
    comparable = [rows for rows in days if rows[0]["day"] not in incidents
                  and all(row["sessionR"] is not None for row in rows)]
    require(len(comparable) == 886, "joint mask")
    check_total(sum(b["sessionR"] - x["sessionR"] for x, _, b in comparable),
                window["comparisons"][1]["totalDifferenceR"])
    digest = hashlib.sha256()
    trades = []
    for rows in days:
        x, a, b = rows
        day = x["day"]
        require(len({(d["day"], d["packet"], d["horizon"], d["unavailable"]) for d in rows}) == 1, day)
        if not any(d["position"] for d in rows):
            continue
        sx, sa, sb = checkpoint(rows, digest)
        if day in incidents:
            inc = incidents[day]
            require(inc["verified"] and not inc["pairedAttributionAllowed"] and inc["pairedDifferenceR"] is None
                    and not x["position"] and not a["position"] and b["position"]
                    and sa == inc["a"] and sb == inc["b"] and sa["reason"] == "TargetTouchedBeforeModeledEntry", day)
        else:
            require(bool(a["position"]) == bool(b["position"]), day)
            if a["position"]:
                require(sa["keys"] == sb["keys"] and sa["reserved"] == sb["reserved"]
                        and a["position"]["trigger"] == b["position"]["trigger"], day)
        if x["position"] and a["position"]:
            require(sx == sa and x["position"]["trigger"] == a["position"]["trigger"], day)
            group = "common"
        elif x["position"]:
            require(x["position"]["trigger"] == "StructuralChange" and sa == sb and sa["reason"] == "Invalidated"
                    and sa["keys"] == sx["keys"] and sa["reserved"] == sx["reserved"], day)
            group = "veto"
        elif x["reason"] == "NoGeometryEligibleSetupInWindow":
            require(not sx["keys"] and sx["reserved"] is None, day)
            group = "recovered"
        else:
            require(day in incidents and x["reason"] == "TargetTouchedBeforeModeledEntry"
                    and sx["reserved"] == sa["reserved"] and sx["keys"] == sa["keys"], day)
            group = "waiting"
        for arm, row in zip(ARMS, rows, strict=True):
            if row["position"]:
                trades.append(decode(row, arm, group))
    require(digest.hexdigest() == CHECKPOINTS, "daily evidence")
    for arm, report in zip(ARMS, reports, strict=True):
        series = [t for t in trades if t.arm == arm]
        gross = report["metrics"]["gross"]
        require(len(series) == report["positions"] and sum(t.minutes for t in series) == report["observedMinutes"], arm)
        check_total(sum(t.r for t in series if t.r is not None), gross["totalR"])
        check_total(drawdown(t.r for t in series), gross["maximumDrawdownR"])
    return trades, reports[0]["ledger"], set(incidents), scope


def transitions(a, b):
    if a.r is None or b.r is None:
        return "Censura"
    if a.r < 0 and b.r < 0:
        return "SL → SL"
    if a.r > 0 and b.r < 0:
        return "TP → SL"
    require(b.r >= a.r > 0, a.day)
    return "TP igual" if a.r == b.r else "TP mayor"


def stats(series):
    closed = [t.r for t in series if t.r is not None]
    wins = [v for v in closed if v > 0]
    losses = [v for v in closed if v < 0]
    return [len(series), len(wins), len(losses), len(series) - len(closed),
            sum(wins) if closed else None, sum(losses) if closed else None, mean(closed) if closed else None,
            sum(closed) if closed else None, drawdown(closed) if closed else None,
            sum(t.minutes for t in series)]


def groups(trades, incidents):
    settled = settled_days(trades)
    for arm in ARMS:
        subset = [t for t in trades if t.arm == arm]
        common = [t for t in subset if t.group == "common"]
        extra = [t for t in subset if t.group == "recovered" and t.day not in incidents]
        yield arm, subset
        yield arm + " comunes", common
        for tag in ("SC", "IFVG"):
            yield arm + " " + tag, [t for t in subset if t.trigger == tag]
        for level in ("AH", "AL", "LH", "LL"):
            yield arm + " " + level, [t for t in subset if t.liquidity == level]
        for joint in (True, False):
            suffix = " SL simultáneo" if joint else " SL anterior"
            yield arm + suffix, [t for t in subset if (t.pivot_age == 0) == joint]
            if extra:
                yield arm + " altas" + suffix, [t for t in extra if (t.pivot_age == 0) == joint]
        if arm == "V4":
            yield "V4 ausentes en V5", [t for t in subset if t.group == "veto"]
        else:
            yield arm + " altas sin divergencia", extra
            yield arm + " altas con tres retornos observables", [t for t in extra if t.day in settled]
            for name in ("SC", "IFVG", "AH", "AL", "LH", "LL"):
                yield arm + " altas " + name, [t for t in extra if name in (t.trigger, t.liquidity)]
    only_b = [t for t in trades if t.day in incidents]
    yield "B divergentes", only_b
    yield "B divergentes con recuperación", [t for t in only_b if t.group == "recovered"]
    yield "B divergentes con veto de espera en V4", [t for t in only_b if t.group == "waiting"]
    yield "B todas las recuperadas", [t for t in trades if t.arm == "B" and t.group == "recovered"]
    yield "B todas las adicionales", [t for t in trades if t.arm == "B" and t.group != "common"]


def settled_days(trades):
    return {t.day for t in trades} - {t.day for t in trades if t.r is None}


def calendar_bounds(year):
    def sunday(month, day, direction=1):
        start = date(year, month, day)
        return start + timedelta(days=direction * ((6 - start.weekday()) * direction % 7))

    return sunday(3, 8), sunday(11, 1), sunday(3, 31, -1), sunday(10, 31, -1)


def calendar(days, trades, scope):
    yield ["Año", "Nom.", "Cub.", "Solo prefijo", "H4", "H1", "M5", "M1", "H4 exacto/40 h",
           "DST EE. UU.", "BST", "Desfase US/GB", "Estándar US", "V4/A/B estándar", "De ellas desde 10:00"]
    for year in range(2022, 2026):
        raw = [d for d in days if d["day"].startswith(str(year))]
        counts = Counter(d["unavailable"] for d in raw)
        available = [date.fromisoformat(d["day"]) for d in raw if not d["unavailable"]]
        screens = [s for c in scope["cohorts"] if c["id"].endswith(str(year)) for s in c["screens"]
                   if s["offset"] == 3 and s["cutoffMinutes"] == 180]
        require(sum(s["counts"]["Covered"] for s in screens) == len(available), year)
        us, end, uk, stop = calendar_bounds(year)
        standard = {d.isoformat() for d in available if not us <= d < end}
        mismatch = sum((us <= d < end) != (uk <= d < stop) for d in available)
        def openings(start):
            return "/".join(str(sum(t.day in standard and t.arm == arm and t.entry >= start for t in trades))
                            for arm in ARMS)
        yield [year, len(raw), len(available), counts["PrefixOnly"], counts["H4Scope"], counts["MissingH1"],
               counts["MissingM5"], counts["MissingM1"],
               "/".join(str(sum(s[key] for s in screens)) for key in ("h4ExactClose", "h4Continuous40h")),
               f"{us:%m-%d}/{end:%m-%d}", f"{uk:%m-%d}/{stop:%m-%d}", mismatch, len(standard),
               openings("08:30"), openings("10:00")]


def year_rows(trades, days):
    for year in ("2022", "2023", "2024", "2025"):
        covered = sum(d["day"].startswith(year) and not d["unavailable"] for d in days)
        for arm in ARMS:
            subset = [t for t in trades if t.day.startswith(year) and t.arm == arm]
            wins = sorted((t for t in subset if t.r and t.r > 0), key=lambda t: -t.r)
            n, w, l, c, _, _, exp, total, dd, minutes = stats(subset)
            yield [year, arm, n, 100 * n / covered, sum(t.side == "BUY" for t in subset),
                   sum(t.side == "SELL" for t in subset), sum(t.trigger == "SC" for t in subset),
                   sum(t.trigger == "IFVG" for t in subset), w, l, c, 100 * w / (w + l), mean(t.rr for t in subset),
                   median(t.rr for t in subset), mean(t.r for t in wins), exp, total, dd, minutes, wins[0].day,
                   total - wins[0].r, total - sum(t.r for t in wins[:2])]


def fmt(value):
    if value is None:
        return "N/D"
    return f"{value:.6f}" if isinstance(value, (float, D)) else str(value)


def render(trades, days, incidents, scope):
    lines = ["# US100 · Anexo de atribución económica V1", "",
             "Ventana principal de Bogotá. [Método y dictamen](nasdaq-integrated-v5-negative-economic-attribution-v1.md).",
             "A y B son TP-A y TP-B de V5. Solo R bruto. C es censura. DD es magnitud en R. Las filas se solapan.",
             "El guion largo indica ausencia de apertura. N/D indica resultado o contraste indeterminado."]

    def table(title, header, rows):
        lines.extend(["", "## " + title, "", "| " + " | ".join(header) + " |", "|" + "---|" * len(header)])
        for row in rows:
            require(len(row) == len(header), title)
            lines.append("| " + " | ".join(map(fmt, row)) + " |")

    measures = ["N", "G", "P", "C", "R+", "R−", "E/cierre", "R", "DD", "Min"]
    table("Economía por grupo", ["Grupo", *measures],
          ([label, *stats(series)] for label, series in groups(trades, incidents)))
    book = {arm: {t.day: t for t in trades if t.arm == arm} for arm in ARMS}
    pairs = [(a, book["B"][day]) for day, a in book["A"].items()]
    require(all(b.reward >= a.reward and b.minutes >= a.minutes for a, b in pairs), "extension")
    bridge = []
    joint = settled_days(trades) - incidents
    for key, label in (("common", "Comunes"), ("veto", "Ausentes"), ("recovered", "Altas")):
        section = [t for t in trades if t.group == key and t.day in joint]
        x, a, b = [sum(t.r for t in section if t.arm == arm) for arm in ARMS]
        bridge.append([label, len({t.day for t in section}), x, a, b, a - x, b - a, b - x])
    bridge.append(["Total con apertura", *map(sum, zip(*(row[1:] for row in bridge)))])
    table("Contribución por sesión en la intersección de 886 fechas",
          ["Grupo", "Fechas", "V4", "A", "B", "A−V4", "B−A", "B−V4"], bridge)
    paired, excursions = [], []
    for label in ("TP igual", "TP mayor", "TP → SL", "SL → SL", "Censura", "Resueltas"):
        selected = [(a, b) for a, b in pairs if transitions(a, b) == label or
                    (label == "Resueltas" and transitions(a, b) != "Censura")]
        left, right = zip(*selected)
        for series in (left, right):
            paired.append([label, series[0].arm, *stats(series)])
        delta = [b.r - a.r for a, b in selected if transitions(a, b) != "Censura"]
        excursions.append([label, len(selected), sum(delta) if delta else None,
                           sum(b.minutes - a.minutes for a, b in selected),
                           *[mean(getattr(t, field) for t in series) for field in ("mfe", "mae") for series in (left, right)]])
    table("Transiciones por salida", ["Transición", "Brazo", *measures], paired)
    table("Medias de excursión hasta la salida propia o censura",
          ["Transición", "N", "Δ R", "Δ min", "MFE A", "MFE B", "MAE A", "MAE B"], excursions)
    quality = []
    for name, series in groups(trades, incidents):
        if name not in (*ARMS, "A comunes", "A altas sin divergencia", "B altas sin divergencia", "B divergentes"):
            continue
        for sign, label in ((1, "G"), (-1, "P")):
            s = [t for t in series if t.r is not None and t.r * sign > 0]
            quality.append([name, label, len(s),
                            *[median(getattr(t, k) for t in s) for k in
                              ("since_open", "since_cross", "pivot_age", "risk", "reward", "rr", "mfe", "mae", "minutes")],
                            sum(t.rr < 1 for t in s), median(t.mfe / t.rr for t in s)])
    table("Medianas por resultado observado", ["Grupo", "Fin", "N", "Desde 08:30", "Desde cruce", "Edad SL",
          "SL pts", "TP pts", "RR", "MFE", "MAE", "Min", "N RR<1", "MFE/RR"], quality)
    header, *data = calendar(days, trades, scope)
    table("Calendario y cobertura", header, data)
    table("Anual", ["Año", "Brazo", "N", "% cub.", "BUY", "SELL", "SC", "IFVG", "G", "P", "C", "% acierto", "RR medio",
          "RR mediano", "Media G", "E/cierre", "R", "DD", "Min", "Mejor", "Sin 1", "Sin 2"], year_rows(trades, days))

    annual = []
    for year in ("2022", "2023", "2024", "2025"):
        for arm in ARMS:
            for key, label in (("common", "Comunes"), ("veto", "Ausentes"), ("recovered", "Recuperadas"),
                               ("waiting", "Espera")):
                section = [t for t in book[arm].values() if t.day.startswith(year) and t.group == key]
                if section:
                    annual.append([year, arm, label, *stats(section)])
    table("Partición anual por origen", ["Año", "Brazo", "Grupo", *measures], annual)

    def cells(t):
        return "—" if t is None else "/".join(map(fmt, [t.r, t.minutes, t.mfe, t.mae]))

    ledger = []
    for day in sorted({t.day for t in trades}):
        x, a, b = (book[k].get(day) for k in ARMS)
        t = a or b or x
        delta = b.r - a.r if a and a.r is not None and b.r is not None else None
        kind = {"common": "Común", "recovered": "Recuperada", "waiting": "Espera", "veto": "Veto"}[t.group]
        ledger.append([day, kind, t.entry, t.side, t.trigger, t.liquidity, t.since_cross, t.pivot_age,
                       transitions(a, b) if a else "Divergente" if b else "Solo V4",
                       cells(x), cells(a), cells(b), delta])
    table("Fechas con apertura · cada celda de brazo contiene R/minutos/MFE/MAE",
          ["Fecha", "Origen", "Hora", "Lado", "Evento", "Nivel", "Cruce", "Edad SL", "A → B", *ARMS, "Δ B−A"], ledger)
    return "\n".join(lines) + "\n"


if __name__ == "__main__":
    sys.stdout.buffer.write(render(*audit()).encode("utf-8"))
