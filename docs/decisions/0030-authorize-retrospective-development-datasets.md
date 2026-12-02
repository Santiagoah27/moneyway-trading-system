# ADR 0030: Authorize retrospective Nasdaq Development datasets

## Status

Accepted by explicit owner authorization on 2026-12-02 for the 42
preselected July and August 2026 sessions and eligible warm-up. This
extends the range policy of ADR 0029 and retains its other safeguards.

## Decision

Register each additional dataset in the reviewed
`NasdaqRetrospectiveAuthorizations.json` resource. The Worker embeds that
registry at build time. A caller-supplied SHA-256 checks the supplied
bytes. The reviewed registry independently authorizes the exact packet
SHA-256, dataset ID, operating dates, raw interval, original hashes and
metadata hashes. The packer checks original bytes and metadata against
the same reviewed entry and retains the raw time integers. An unpinned
draft entry can prepare bytes for review, but cannot authorize replay.
Future owner-approved entries require reviewed registry data and a build.
They require no Worker implementation change.

The Worker checks protected dates independently of the registry entry
and checks the entire projected raw interval, including warm-up, under
each existing clock hypothesis. The existing documentary exposure policy
and frozen November Validation and HeldOut dates remain excluded. A
scope must bound each session's 40-hour warm-up and cutoff for all
hypotheses. Actual data gaps retain the existing research abstention.
July's retained original files start at raw 00:00 on July 1. The
authorized packet starts at raw 08:00 so its early bars cannot overlap
protected June 30 Bogotá under any hypothesis. Original files remain
intact. The July 1–2 bars serve only as warm-up. August uses the retained
July 29–31 warm-up. The preselection SHA-256 is
`bd7e33e3d37460c7d62bf8417ce3fda712009a4d5f3c0e4045fb044804121562`.

The legacy October contract is isolated in its own registry entry and
continues accepting its original packet and date subsets under the
original raw bounds. New datasets require the registered packet pin.
The three hypotheses remain direct UTC, UTC+3 and UTC+2. All reported
availability remains modeled at nominal close. The registry grants no
canonical admission, operational signals, strategy promotion, broker
access or retrospective authentication.

## Reproduction

Use the existing packer and Worker. Run each registered month separately,
with fresh output directories. Append `--compare-h4-scenarios` for stage
progression or `--diagnose-trade-outcomes` for six-profile simulation and
diagnostics.

```powershell
$root = 'C:\MoneyWay\session\nasdaq-retrospective-development-202607-202608-v1'
$source = Join-Path $root '2026-07'
$packet = Join-Path $source 'authorized-retrospective-packet-v1.json'
python -B tools/research/prepare_nasdaq_retrospective.py --source $source --output $packet --dataset development-2026-07
$digest = (Get-FileHash -LiteralPath $packet -Algorithm SHA256).Hash.ToLowerInvariant()
dotnet run --project src/backend/MoneyWay.Worker -- nasdaq-retrospective-development --packet $packet --sha256 $digest --output (Join-Path $source 'scenario-v1') --compare-h4-scenarios
```

[ADR 0029](0029-permit-modeled-nasdaq-retrospective-development.md) ·
[Reviewed authorization registry](../../src/backend/MoneyWay.Worker/NasdaqRetrospectiveAuthorizations.json)
