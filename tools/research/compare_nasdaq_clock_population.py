"""Reaggregate previously released R2 outcomes for predeclared, equivalent dates only."""
import csv
from datetime import datetime
from decimal import Decimal as D
import json

if __package__:
    from . import resolve_nasdaq_clock_population as population
    from .audit_nasdaq_v5_attribution import validate_pairs
else:
    import resolve_nasdaq_clock_population as population
    from audit_nasdaq_v5_attribution import validate_pairs

archive = population.archive
source = population.source
require = population.require
fmt = archive.fmt
SEAL = "492b001deec5bc5597dfa7251fc2c776f77bcfb77cb7ccd5130d0ac6a797b466"
PERIODS = ("All", "2022", "2023", "2024", "2025")
ARMS = archive.LABELS


def authorize(seal, request):
    if (request != "AggregateExistingResults" or seal.get("permission") != "MetadataAndExistingR2ResultsOnly"
            or seal.get("conditionalPopulation") != "P1" or seal.get("authenticatedSessions") != 0
            or any(seal.get(k) is not False for k in
                   ("priceAccess", "newReplay", "brokerExecution", "canonicalAdmission"))):
        raise PermissionError("Only the released ledger and equivalent subsets are authorized")


def frozen():
    record = json.loads(source.read_pin(population.DIR / "freeze.json", SEAL, True))
    authorize(record, "AggregateExistingResults")
    for path, digest in record["lfSha256"].items():
        content = source.read_pin(source.ROOT / path, digest, True)
        if path.endswith("/membership.tsv"):
            rows = list(csv.DictReader(content.decode("ascii").splitlines(), delimiter="\t"))
    require(len(rows) == 2086, "Incomplete days")
    for suffix, totals in record["counts"].items():
        selected = [r for r in rows if r["windowEnd"] == suffix]
        require(len({r["day"] for r in selected}) == len(selected) == 1043, "Membership")
        require(all(sum(int(r[k]) for r in selected) == v for k, v in totals.items()), "Population drift")
    for r in rows:
        require((r["P1"] == "1") == (r["matching"] == "Equivalent"), "Unknown intersection")
        if r["P1"] == "1":
            require(r["P0"] == r["P2"] == "1" and r["usOffset"] == "3", "Invalid inclusion")
    return record, rows


def ratio(num, den):
    return fmt(D(num) / den if den else None)


def summarize(tag, span, members, ledger):
    # Preserve the nominal sequence. An excluded day breaks a loss streak like unavailability in R2.
    eligible = []
    longest = streak = 0
    for row in ledger:
        if row["day"] not in members:
            streak = 0
            continue
        require(row["unavailable"] is None, row["day"])
        eligible.append(row)
        r = row["sessionR"]
        if r is None or r > 0:
            streak = 0
        elif r < 0:
            streak += 1
        longest = max(longest, streak)
    positions = [d for d in eligible if d["position"]]
    resolved = [d["sessionR"] for d in positions if d["sessionR"] is not None]
    observable = sum(d["sessionR"] is not None for d in eligible)
    winners = sorted((v for v in resolved if v > 0), reverse=True)
    losses = [v for v in resolved if v < 0]
    total = sum(resolved, D(0))

    def without(n):
        return fmt(total - sum(winners[:n])) if resolved else "ND"

    return dict(**tag, eligible=len(eligible), excluded=span - len(eligible),
                candidates=sum(d["candidates"] for d in eligible), positions=len(positions),
                frequency=ratio(len(positions), len(eligible)), wins=len(winners), losses=len(losses),
                incomplete=len(positions) - len(resolved), grossR=without(0),
                rPerClose=ratio(total, len(resolved)), observable=observable,
                rPerSession=ratio(total, observable), pf=ratio(sum(winners), -sum(losses)),
                dd=fmt(archive.drawdown(resolved) if resolved else None), maxLossStreak=longest,
                withoutBest=without(1), withoutTwo=without(2))


def paired(tag, members, report):
    for comparison, (left, right) in zip(report["comparisons"], [(1, 0), (2, 0), (2, 1)], strict=True):
        rows = [r for r in comparison["pairs"] if r["date"] in members]
        observed = [r for r in rows if r["difference"] is not None]
        same = [r for r in observed if r["sameEntry"]]
        delta = sum((r["difference"] for r in observed), D(0))
        yield dict(**tag, comparison=ARMS[left] + "_minus_" + ARMS[right], eligible=len(rows),
                   pairedSessions=len(observed), unavailable=len(rows) - len(observed),
                   leftR=fmt(sum(r["leftR"] for r in observed) if observed else None),
                   rightR=fmt(sum(r["rightR"] for r in observed) if observed else None),
                   deltaR=fmt(delta if observed else None), meanDelta=ratio(delta, len(observed)),
                   pairedPositions=len(same), sameEntryDelta=fmt(sum(r["difference"] for r in same) if same else None))


def attribution(tag, events):
    def transitions(key):
        return [r for r in events if r["transition"] == key]

    def delta(key):
        return sum((r["deltaBA"] for r in transitions(key)), D(0))

    extended, flips = transitions("Extended"), transitions("TPtoSL")
    singles = transitions("StandaloneB")
    both = sum(len(transitions(t)) for t in ("BothSL", "SameTP", "Extended", "TPtoSL"))
    require(all(r["deltaBA"] == "ND" for r in transitions("Censored") + singles), "Unpaired result")
    return dict(**tag, bothResolved=both, sameTarget=len(transitions("SameTP")), extended=len(extended),
                tpToSl=len(flips), bothSL=len(transitions("BothSL")), censored=len(transitions("Censored")),
                entryDivergences=len(singles), addedR=fmt(delta("Extended") if extended else None),
                foregoneR=fmt(delta("TPtoSL") if flips else None),
                sameEntryDelta=fmt(delta("Extended") + delta("TPtoSL") if both else None),
                standaloneBR=fmt(sum(r["TP-B_R"] for r in singles) if singles else None))


def target_timing(a, b):
    """Record only the separation between observed closes. Intrabar ordering remains unknown."""
    if not a or not b:
        return "ND", "ND"
    same = a["target"] == b["target"]
    require(same == (a["targetReferenceIds"] == b["targetReferenceIds"]), "Target identity")
    if a["status"] != "TakeProfit" or not b["exitEvidenceCloseUtc"]:
        return int(same), "ND"
    gap = datetime.fromisoformat(b["exitEvidenceCloseUtc"]) - datetime.fromisoformat(a["exitEvidenceCloseUtc"])
    require(gap.total_seconds() >= 0 and gap.total_seconds() % 60 == 0, "Exit order")
    return int(same), int(gap.total_seconds() // 60)


def traces(event, membership, records, incident):
    common = membership["P1"] == "1"
    trace = dict(day=event["day"], windowEnd=event["windowEnd"], common=int(common),
                 use="EquivalentP1" if common else "OriginalOnly",
                 transition=event["transition"], key=event["key"], trigger=event["trigger"],
                 side=event["side"], entryBogota=event["entryBogota"], deltaBA=event["deltaBA"],
                 reservation="SameReservation" if incident else "-")
    trace["sameTarget"], trace["minutesAfterAHit"] = target_timing(
        *((row["position"] or {}).get("outcome") for row in records[1:]))
    for name, row in zip(ARMS, records, strict=True):
        p = row["position"]
        o = p["outcome"] if p else {}
        # The original identifier embeds price levels. Publish only its stable link to R2.
        trace[name + "_positionSha256"] = source.sha(p["positionId"].encode("utf-8")) if p else "ND"
        for k in ("through", "minutes", "maeR", "mfeR"):
            trace[name + "_" + k] = p[k] if p and p[k] is not None else "ND"
        for k in ("realignmentId", "stopPivotId", "availableAtUtc", "entryUtc",
                  "entryEvidenceCloseUtc", "exitEvidenceCloseUtc"):
            trace[name + "_" + k] = o.get(k) or "ND"
        trace[name + "_targetReferences"] = "|".join(o.get("targetReferenceIds", [])) or "ND"
        trace[name + "_status"] = event[name]
        trace[name + "_R"] = event[name + "_R"]
        trace[name + "_reason"] = row["reason"] or "-"
    return trace


def compare():
    record, rows = frozen()
    control = archive.check()
    for file, values in control.items():
        source.read_pin(population.clock.DIR / file, source.sha(population.clock.serialize(values)), True)
    raw = source.read_pin(archive.ARCHIVE / "benchmark.json", record["archiveSha256"])
    data = json.loads(raw, parse_float=D)
    metrics, pairs, changes, cases = [], [], [], []
    for report, suffix in zip(data["reports"], ("1100", "1130"), strict=True):
        screen = {r["day"]: r for r in rows if r["windowEnd"] == suffix}
        incidents = {r["day"] for r in report["divergences"]}
        ledgers = [arm["report"]["ledger"] for arm in report["arms"]]
        days = list(zip(*ledgers, strict=True))
        require([d[0]["day"] for d in days] == list(screen), "Unmatched ledger")
        validate_pairs(report, days, incidents)
        events = {e["day"]: e for e in control["openings.tsv"] if e["windowEnd"] == suffix}
        for triple in days:
            day = triple[0]["day"]
            if day in events:
                cases.append(traces(events[day], screen[day], triple, day in incidents))
        for label in ("P0", "P1"):
            for year in PERIODS:
                tag = dict(population=label, windowEnd=suffix, year=year)
                dates = [d for d in screen if year == "All" or d.startswith(year)]
                members = {d for d in dates if screen[d][label] == "1"}
                for arm, ledger in zip(ARMS, ledgers, strict=True):
                    period = [d for d in ledger if year == "All" or d["day"].startswith(year)]
                    summary = summarize(dict(**tag, arm=arm), len(dates), members, period)
                    if label == "P0":
                        ref, = (x for x in control["reference.tsv"] if
                                (x["windowEnd"], x["year"], x["arm"]) == (suffix, year, arm))
                        require(all(summary[k] == v for k, v in ref.items() if k != "corrected"), "R2 control")
                    metrics.append(summary)
                pairs.extend(paired(tag, members, report))
                change = attribution(tag, [r for d, r in events.items() if d in members])
                require(change["sameEntryDelta"] == pairs[-1]["sameEntryDelta"], "Attribution")
                changes.append(change)
    return {"metrics.tsv": metrics, "paired.tsv": pairs, "transitions.tsv": changes, "traces.tsv": cases}


if __name__ == "__main__":
    population.output(compare())
