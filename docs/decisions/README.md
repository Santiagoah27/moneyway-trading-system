# Architecture Decision Records

Cada ADR deberá incluir:

- ID.
- Title.
- Status.
- Context.
- Decision.
- Alternatives considered.
- Consequences.
- Date.

## Naming convention

Usar `NNNN-short-decision-title.md`.

Ejemplo: `0001-select-application-stack.md`.

Las decisiones reales se registran y enumeran a continuación.

## Decision index

- [ADR 0027: Permit isolated experimental strategy hypotheses](0027-permit-isolated-experimental-strategy-hypotheses.md) — Status: `Accepted` (research only; no strategy promotion).

- [ADR 0001: Select application stack](0001-select-application-stack.md) — Status: `Accepted`.
- [ADR 0002: Select bootstrap toolchain and physical solution structure](0002-select-bootstrap-toolchain.md) — Status: `Accepted`.
- [ADR 0003: Define canonical replay prerequisite gating](0003-define-canonical-replay-prerequisite-gating.md) — Status: `Accepted`.
- [ADR 0004: Support observable market-data resolution in canonical replay](0004-support-observable-market-data-resolution-in-canonical-replay.md) — Status: `Accepted`.
- [ADR 0005: Transport strategy-owned evidence to replay lifecycle policies](0005-transport-strategy-owned-evidence-to-replay-lifecycle-policies.md) — Status: `Accepted`.
- [ADR 0006: Define the Nasdaq preparation replay input contract](0006-define-nasdaq-preparation-replay-input-contract.md) — Status: `Accepted`.
- [ADR 0007: Define the Nasdaq human-reviewed origin-vertex replay input](0007-define-nasdaq-human-origin-vertex-replay-input.md) — Status: `Accepted`.
- [ADR 0008: Define the Nasdaq human origin-vertex conflict policy](0008-define-nasdaq-human-origin-vertex-conflict-policy.md) — Status: `Accepted`.
- [ADR 0009: Define the Nasdaq human-reviewed rebuilt-candidate vertex replay input](0009-define-nasdaq-rebuilt-candidate-vertex-replay-input.md) — Status: `Accepted`.
- [ADR 0010: Define the Nasdaq collision StructuralPrice replay input](0010-define-nasdaq-collision-structural-price-replay-input.md) — Status: `Accepted`.
- [ADR 0011: Define Nasdaq H4 reconstruction replay lifecycle](0011-define-nasdaq-h4-reconstruction-replay-lifecycle.md) — Status: `Accepted`.
- [ADR 0012: Define Nasdaq H4 reconstruction snapshot variants](0012-define-nasdaq-h4-reconstruction-snapshot-variants.md) — Status: `Accepted`.
- [ADR 0013: Define Nasdaq post-invalidation candidate transition contract](0013-define-nasdaq-post-invalidation-candidate-transition-contract.md) — Status: `Accepted`.
- [ADR 0014: Clarify Nasdaq H4 breakout human-evidence lifecycle](0014-clarify-nasdaq-breakout-human-evidence-lifecycle.md) — Status: `Accepted`.
- [ADR 0015: Define Nasdaq H4 breakout evidence waiting policy](0015-define-nasdaq-breakout-evidence-waiting-policy.md) — Status: `Accepted`.
- [ADR 0016: Decouple Nasdaq rebuilt membership resolution from lifecycle state](0016-decouple-nasdaq-rebuilt-membership-resolution.md) — Status: `Accepted`.
- [ADR 0017: Clarify Nasdaq invalidated-origin evidence replay lifecycle](0017-clarify-nasdaq-invalidated-origin-evidence-replay-lifecycle.md) — Status: `Accepted`.
- [ADR 0018: Define Nasdaq invalidated-origin late-evidence catch-up](0018-define-nasdaq-invalidated-origin-late-evidence-catch-up.md) — Status: `Accepted`.
- [ADR 0019: Clarify Nasdaq post-completion H4 lifecycle](0019-clarify-nasdaq-post-completion-h4-lifecycle.md) — Status: `Accepted`.
- [ADR 0020: Define Nasdaq post-completion active structural handoff](0020-define-nasdaq-post-completion-active-structural-handoff.md) — Status: `Accepted`.
- [ADR 0021: Define Nasdaq active-extreme final-cluster membership](0021-define-nasdaq-active-extreme-final-cluster-membership.md) — Status: `Accepted`.
- [ADR 0022: Define Nasdaq post-completion active-extreme evidence lifecycle](0022-define-nasdaq-post-completion-active-extreme-evidence-lifecycle.md) — Status: `Accepted`.
- [ADR 0023: Clarify Nasdaq active-extreme membership validity and data availability](0023-clarify-nasdaq-active-extreme-membership-validity-and-data-availability.md) — Status: `Accepted`.
- [ADR 0024: Clarify Nasdaq post-completion 009 first-turn and rebuilt-tracking causal order](0024-clarify-nasdaq-009-rebuilt-tracking-order.md) — Status: `Accepted`.
- [ADR 0025: Define Nasdaq Demo v0 human-assisted evidence contract](0025-define-nasdaq-demo-human-evidence-contract.md) — Status: `Accepted`.
- [ADR 0026: Define Nasdaq Wickfill Scenario 2 applicability](0026-define-nasdaq-wickfill-scenario-2-applicability.md) — Status: `Accepted` (specification only; runtime unimplemented).
- [ADR 0029: Permit modeled Nasdaq retrospective Development replay](0029-permit-modeled-nasdaq-retrospective-development.md) — Status: `Accepted`.
- [ADR 0030: Authorize retrospective Nasdaq Development datasets](0030-authorize-retrospective-development-datasets.md) — Status: `Accepted`.
- [ADR 0031: Bound prospective research clock mapping](0031-bound-prospective-research-clock-mapping.md) — Status: `Implemented for research`.
- [ADR 0032: Causal prospective research clock estimate](0032-causal-prospective-research-clock.md) — Status: `Implemented for research`.

- [ADR 0034: Adopt the MoneyWay Economic Decision System mandate](0034-adopt-economic-decision-system-mandate.md) — Status: `Accepted` (strategic direction only; no operational or data-access authorization).

## Pending proposals

- [ADR 0033 · Independent Nasdaq V4 evaluation under separate custody](0033-propose-isolated-nasdaq-independent-evaluation.md) — `Proposed`, 2026-12-22. Extending Development or trusting a caller-supplied digest would defeat the exposure boundary. The proposed independent reader requires a distinct reviewed grant. Until then only the technical Development control can run.
