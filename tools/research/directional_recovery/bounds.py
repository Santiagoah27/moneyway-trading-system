"""Availability bounds from failed dependencies. No price input or inference on unsampled dates."""
import csv
import hashlib
import math
from pathlib import Path
from statistics import NormalDist

DOC = Path(__file__).resolve().parents[3] / "docs/research"
FOLDER = DOC / "nasdaq-independent-historical-recovery-v1"
CALENDAR = Path("C:/MoneyWay/session/nq-opening-direction-replica-v1-fdd9df94/calendar.tsv")


def ceilings(calendar, samples):
    cash = [d for d in calendar if int(d["cashMinutes"]) > 0]
    prior = {today["dateET"]: prev["dateET"] for prev, today in zip(cash, cash[1:])}
    unknown, missing_close = set(), set()
    for row in samples:
        d, p = row["dayET"], row["priorET"]
        if prior[d] != p:
            raise ValueError("Nonadjacent cash dates")
        if int(row["prior"]) < 30:
            unknown.add(p)
        if int(row["opening"]) < 30:
            unknown.add(d)
        if not int(row["end"]):
            missing_close.add(d)
    return {d for d, p in prior.items() if p in unknown or d in unknown or d in missing_close}


def planning(cash, sigma, inflation, fraction):
    normal = NormalDist()
    critical = normal.inv_cdf(.95)
    se = sigma * math.sqrt(inflation / (cash * .95 * fraction * (1 - fraction)))
    return [normal.cdf(x / se - critical) for x in (5, 7.5, 10)], se * (critical + normal.inv_cdf(.8))


def main():
    raw = CALENDAR.read_bytes()
    if hashlib.sha256(raw).hexdigest() != "3cf78707b8606fc98dd3680f5eb4454158f26cb60022a5e26c8195d93f2f9b16":
        raise ValueError("Calendar drift")
    calendar = list(csv.DictReader(raw.decode().splitlines(), delimiter="\t"))
    samples = list(csv.DictReader((FOLDER / "coverage.tsv").read_text().splitlines(), delimiter="\t"))
    if len(samples) != 32 or len({r["dayET"] for r in samples}) != 32:
        raise ValueError("Missing sample")
    lost = ceilings(calendar, samples)
    print("Unsupported pairs", sorted(lost))
    for i in range(7):
        days = [r for r in calendar if r["cycle"] == str(i)]
        cash = [r for r in days if int(r["cashMinutes"])]
        controls = [r for r in samples if r["cycle"] == str(i)]
        print(i, len(days), len(cash), len(controls), sum(int(r["usable"]) for r in controls),
              len([r for r in cash if r["dateET"] not in lost]), math.ceil(.95*len(days)))
    # Proposed suffix only. Its boundary and denominator still require an amendment.
    proposed = [r for r in calendar if int(r["cycle"]) >= 2]
    cash = sum(int(r["cashMinutes"]) > 0 for r in proposed)
    print(len(proposed), cash, math.ceil(.95*len(proposed)))
    for args in [(100, 1.25, .4), (120, 1.50, .35)]:
        print(args, planning(cash, *args))


if __name__ == "__main__":
    main()
