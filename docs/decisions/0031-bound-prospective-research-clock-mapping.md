# ADR 0031: Bound prospective research clock mapping

## Status

Research contract implemented under the owner's explicit prospective
research request. Canonical admission and operational policies are unchanged.

## Decision

The Shadow Worker can assemble a synchronized research snapshot at a
pinned receipt cut. The inputs are a validated Development prefix, its
original discovery labels with monotonic counters, and individually
SHA-256-pinned same-session CorrelatedTick sidecars. A sidecar must link
the tick to the exact first usable M1 observation, receipt and probe in
the prefix. The cut named by the sidecar must be within that prefix.
The hash is a byte pin and the sidecar is research evidence.

- One nonce yields one point. At least two different points must bracket
  the entire requested interval and all must select the same unique
  discrete UTC+2 or UTC+3 hypothesis inside their original host brackets.
  These are the existing candidate offsets. Do not extrapolate across
  dates, gaps in coverage, or outside the brackets.
- Supply an explicit host deviation budget in milliseconds before the
  session. Check elapsed wall versus monotonic time within and between
  point captures and across receipt discoveries, including cumulative
  deviation. Check reference consistency and reported offset plus half
  RTT against the same budget. Known collector discontinuity,
  disconnection or native head regression/non-period advance in the
  prefix blocks projection. Unsampled jumps and provider clock changes
  could still escape detection.
- Under the working assumption of a stable provider offset and a
  representative observed tick, use the budget plus the widest observed
  host request/response span as a modeled uncertainty envelope. It is
  not an authenticated absolute UTC error bound. Omit a bar when either
  endpoint's range touches a supplied decision boundary or cannot fit
  inside the requested interval. The first usable receipt must be in the
  prefix and its local label, conservatively reduced by the host budget,
  must be at or after the latest modeled close.
- Each included bar carries its actual first usable receipt identity and
  availability sequence. A later cut cannot backfill an earlier replay
  observation. Reuse the synchronized cursor solely to assemble the
  final snapshot of that receipt prefix. Never deliver its intermediate
  nominal-close frames to an evaluator. Scope the output to the supplied
  cut, with no evaluation or simulated fill. Use of this snapshot for
  strategy evaluation requires a receipt-aware consumer at each decision
  boundary and evidence for the full consumed history.

## Consequences

Research alignment, clock continuity and original publication remain
distinct. Collected evidence can support a bounded, reviewable research
hypothesis. It cannot authorize canonical time conversion, provider
finality, canonical availability or operational signals. ADR 0029's
retrospective model remains separate. Existing one-shot EA, observer,
frozen capture and collector stay unchanged.
