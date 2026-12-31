"""Private, read-only identity check. No acquisition, estimation, P&L or live receipts."""
import csv
import json
from collections import Counter
from pathlib import Path

import nasdaq_ridge_annual as annual
from . import inference as core
from .inference import MINUTE, PREDICTORS, SUPPORT, digest, pinned, require

V1 = annual.v.DOC
V2 = annual.DOC
SHADOW = V1.parent / "nasdaq-decision-focused-learning-v1"
BUY = V1.parent / "nasdaq-buy-participation-v1"
SEALS = {
    V1: "c02461f3a889ef907f6474db6d5210befd482b029ee4989ed15abe49729d76ab",
    V2: "26780e28f6306ed239cbfe4287630995db7c54cb4f09d81734b58aabed2037df",
    SHADOW: "f21f1bf59c03ab80ae4e9e80a4361cebf25e377b64b5a9e6849b1d5b17452316",
    BUY: "f4e0b6b3258c9dcecd41fef29f4991a79f58252a2ac3bc2c13f08da3de504ef1",
}
REVIEWED_V2 = "0f16b88faf94c90bf02a8555e2f7339bee6b7fa20fbe00543deefb48ca44186f"


def table(raw):
    return list(csv.DictReader(raw.decode("utf-8-sig").splitlines(), delimiter="\t"))


def evidence():
    """Only the already admitted archives of the two original arms and their control copy."""
    info, tables, history = {}, {}, {}
    for folder, pin in SEALS.items():
        item = info[folder] = json.loads(pinned(folder / "evidence.json", pin))
        key = "periods.tsv" if folder == BUY else "models.tsv"
        tables[folder] = table(pinned(folder / key, item["tables"][key]))
    source = annual.freeze()
    # The documented monthly grouping correction was made after the historical batch.
    raw = pinned(Path(annual.__file__), REVIEWED_V2)
    original = raw.replace(b'part and key == part[0]["day"][:7]', b'len(key)==7')
    source["sourceLF"][Path(annual.__file__).name] = digest(original)
    require(all(info[V2][key] == value for key, value in source.items())
            and annual.v.fs.CASH_HALTS == core.CASH_HALTS, "Annual source")
    require(info[V2]["tables"]["models.tsv"] == json.loads(
        pinned(core.DOC / "model.json", core.MODEL_SHA256))["sourceLF"], "Model provenance")
    for folder, private in ((V1, annual.v.PRIVATE), (V2, annual.PRIVATE),
                            (SHADOW, annual.HOME / "MoneyWay-Decision-f416976e")):
        for number in (1, 2):
            require(digest((private / f"pass{number}.json").read_bytes()) == SEALS[folder],
                    "Private index")
            raw = (private / f"pass{number}.tsv").read_bytes()
            require(digest(raw) == info[folder]["private"], "Private ledger")
        history[folder] = table(raw)
    require([len(history[k]) for k in (V1, V2, SHADOW)] == [2087, 3391, 3391], "Ledger sizes")
    return tables, history


def archived_parameters(tables):
    reference = {int(r["cycle"]): r for r in tables[SHADOW] if r["arm"] == "Reduced"}
    fits = {}
    for row in tables[V1] + tables[V2]:
        year = int(row["cycle"])
        other = reference[year]
        require(year not in fits and row["n"] == other["labels"]
                and row["intercept"] == other["intercept"], "Training identity")
        fields = []
        for a, b in (("center", "mean"), ("scale", "scale"), ("reduced", "beta")):
            columns = tuple(row[f"{a}_{k}"] for k in PREDICTORS)
            require(columns == tuple(other[f"{b}_{k}"] for k in PREDICTORS), "Fit identity")
            fields.append(tuple(map(float, columns)))
        p = core.Parameters(*fields, float(row["intercept"]), float(row["spreadExit"]))
        fits[year] = int(row["n"]), p
    require(sorted(fits) == list(range(2016, 2026)) and fits[2025] == (2909, core.FIXED),
            "Final fit")
    return fits


def landmarks(days):
    for _, start, length in days:
        if length:
            for i in (*range(30), *range(89, length, 60)):
                yield start + i * MINUTE


def inputs(guard):
    """Decode only the prefix landmarks from the original archives. Reuse authorized transfers."""
    prior = annual.prior
    parts = [list(prior.calendar(early)) for early in (True, False)]
    prior.validate_calendar(parts)
    days, marks, deps = [], {}, {}

    def collect(rows, quotes):
        for t in landmarks(rows):
            q = quotes.get(t)
            if q:
                require(t not in marks, "Overlapping minute")
                marks[t] = core.Mark(q[0], q[3], q[4], q[5])

    for early, rows in zip((True, False), parts, strict=True):
        collect(rows, prior.quotes(early, rows, guard, select=landmarks))
        days.extend(rows)
    count = 0
    for source in annual.RECENT:
        guard()
        quotes, scope, ref = annual.transfer(source, guard)
        require(not deps.keys() & scope.keys() and scope.keys() == ref.keys(), "Transfer scope")
        deps.update(scope)
        count += len(quotes)
        collect(annual.calendar(deps), quotes)
        del quotes, ref
    require(len(deps) == 1118 and count == 412214, "Transfer counts")
    days.extend(annual.calendar(deps))
    require(len({day for day, _, _ in days}) == len(days) == 3391, "Calendar census")
    return days, marks, deps


def check_score(plan, marks, fit, row, copy, x):
    # Neither centering nor scaling uses evaluation statistics. No re-estimation.
    result = (core.infer(plan, marks) if row["cycle"] == "2025" else core._score(x, fit))
    errors = [abs(x[k] - float(row[k])) for k in SUPPORT]
    z = result["normalized"]
    archived = [(float(row[k]) - mu) / sd
                for k, mu, sd in zip(PREDICTORS, fit.mean, fit.scale, strict=True)]
    dz = max(abs(a-b) for a, b in zip(z, archived, strict=True))
    require(max(errors) < 1e-9 and dz < 1e-9 / min(fit.scale), "Features or normalization")
    # Independent original vectorized arithmetic using the published fit only.
    array = annual.np.asarray
    reference = annual.v.predict(tuple(array([v]) for v in
                                       (fit.intercept, fit.mean, fit.scale, fit.beta)),
                                 array([[x[k] for k in PREDICTORS]]))[0, 0]
    require(reference == result["forecastBp"], "Prediction arithmetic")
    forecast, cost = float(row["ReducedForecast"]), float(row["expectedCost"])
    df = abs(result["forecastBp"] - forecast)
    dc = abs(result["costBp"] - cost)
    # Rounding envelope for mean, scale, slope, intercept and exported prediction (9 dp).
    e = 0.5e-9
    bound = 2 * e + sum(e * abs(v) + (abs(b) + e) * e * (1 + abs(v)) / (s - e)
                        for v, b, s in zip(z, fit.beta, fit.scale, strict=True))
    distance = abs(forecast - (cost + 2))
    require(df <= bound + 1e-11 and dc <= 1.001e-9 and df + dc < distance, "Precision")
    buy = result["decision"] == "BUY"
    require(row["ReducedForecast"] == copy["controlForecast"]
            and row["expectedCost"] == copy["expected"]
            and row["ReducedSide"] in ("-1", "0", "1")
            and (forecast > cost + 2) == buy == (row["ReducedSide"] == "1")
            and copy["controlActive"] == str(int(buy)), "Decision parity")
    return buy, (max(errors), dz, df, dc, distance), result


def verify(guard):
    """Reconcile knowledge masks before scoring. Outcomes are checked for presence only."""
    guard()
    tables, history = evidence()
    fits = archived_parameters(tables)
    periods = {r["period"]: r for r in tables[BUY]}
    days, marks, deps = inputs(guard)
    calendar = {day: n for day, _, n in days}
    cohorts = {y: Counter() for y in range(2013, 2026)}
    errors, absent, missing_exit = [], Counter(), []
    times = ("decisionMs", "entryMs", "endMs")
    keys = ("day", "cycle", "minutes", "startUtcMs", *times, *SUPPORT)
    chain = core.MODEL_SHA256
    for i, (day, start, n) in enumerate(days):
        if i % 128 == 0:
            guard()
        yr = int(day[:4]) - int(day[5:7] < "12")
        cohort = cohorts[yr]
        cohort["nominal"] += 1
        row = history[V1 if yr < 2021 else V2][i]
        copy = history[SHADOW][i]
        require(all(row[k] == copy[k] for k in keys) and day == row["day"]
                and yr == int(row["cycle"]) and n == int(row["minutes"]), "Calendar row")
        scope = (deps.get(day, {}).get("state", "Unacquired") if n else "MarketClosed")
        if yr >= 2021:
            require(scope == copy["scope"], "Perimeter")
        if not n:
            require(copy["controlActive"] == row["ReducedSide"] == "ND", "Closed")
            continue
        cohort["opened"] += 1
        require(start == core.cash_open(day) == int(row["startUtcMs"])
                and [int(row[k]) for k in times] ==
                [start + j * MINUTE for j in (30, 31, n)], "ET clock")
        admitted = yr < 2021 or scope == "Candidate"
        available = all(row[k] != "ND" for k in SUPPORT)
        try:
            if not admitted:
                raise core.Unavailable(scope)
            plan = core.schedule(calendar, day)
            x = core.features(plan, marks)
        except core.Unavailable:
            require(not available and row["ReducedSide"] == copy["controlActive"] == "ND",
                    "Unexpected missing decision")
            if yr >= 2021:
                absent[scope if not admitted else "Inactive"] += 1
            continue
        require(available and all(abs(x[k] - float(row[k])) < 1e-9 for k in SUPPORT),
                "Availability or inputs")
        cohort["context"] += 1
        label = row["y"] != "ND"
        require(label == (row["entryOK"] == row["exitOK"] == "1") == (copy["y"] != "ND"),
                "Market label mask")
        cohort["labels"] += int(label)
        if yr < 2016:
            require(row["ReducedSide"] == copy["controlActive"] == "ND", "Training only")
            continue
        require(int(row["model"]) == yr, "Look-ahead")
        buy, residual, result = check_score(plan, marks, fits[yr][1], row, copy, x)
        chain = digest(json.dumps([chain, day, yr, x, result], sort_keys=True,
                                  separators=(",", ":"), allow_nan=False).encode())
        errors.append(residual)
        cohort["buy" if buy else "abstain"] += 1
        cohort["formerSell"] += int(row["ReducedSide"] == "-1")
        if not label:
            require(not buy and row["entryOK"] == "1", "Censored control")
            missing_exit.append(day)

    mapping = {"opened": "opened", "context": "known", "buy": "resolved",
               "abstain": "abstentions", "labels": "common"}
    for yr, (size, _) in fits.items():
        prior_labels = sum(cohorts[k]["labels"] for k in cohorts if k < yr)
        require(prior_labels == size, "Training cutoff")
        cohort = cohorts[yr]
        cohort["trainingLabels"] = size
        period = periods[f"C{yr}"]
        require(all(cohort[k] == int(period[v]) for k, v in mapping.items())
                and cohort["opened"] - cohort["context"] == int(period["missingDecision"]),
                "Published BUY counts")
    require(len(errors) == 2286 and sum(c["buy"] for c in cohorts.values()) == 450
            and (cohorts[2025]["context"], cohorts[2025]["buy"]) == (88, 31), "Census")
    require(missing_exit == ["2017-07-03", "2018-02-02", "2023-11-24", "2025-07-03"]
            and absent == {"Inactive": 10, "Unacquired": 178, "NotEvaluable": 17,
                           "ProtectedPrefix": 5}, "Missingness")
    guard()
    return dict(candidate=core.CANDIDATE, modelLF=core.MODEL_SHA256, coverage="CoverageBlocked",
                annual={str(k): dict(v) for k, v in cohorts.items()}, missingRecent=dict(absent),
                publishedLF={k.name: pin for k, pin in SEALS.items()},
                checks=len(errors), mismatches=0, inferenceChain=chain,
                minimumDistanceBp=min(e[4] for e in errors),
                maxResidual=dict(zip(("featureBp", "normalized", "forecastBp", "costBp"),
                                     (max(e[j] for e in errors) for j in range(4)), strict=True)))
