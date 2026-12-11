# Nasdaq prospective entry feasibility V1

`EXP-NQ-PROSPECTIVE-ENTRY-FEASIBILITY-V1` compares the frozen Lifecycle V2
and V3 brackets on common receipt and quote evidence. The report describes
conditional feasibility only. It creates no reservation, position or fill.

In the existing clock request, opt in to prospective lifecycle research
and add `decision_consumer.entry_feasibility` with `version`, a pinned
`decision` cut, `declared_at_utc`, and a path/SHA-256 `policy_basis`.
Supply the optional `quote` and `risk` objects in this new object using
the existing causal entry evidence formats. Keep the sibling `quote`
and `entry` absent. The outer CLI cutoff is the feasibility cutoff.

The policy basis names `version`, `development_date`,
`lifecycle_research_version`, `declared_at_utc` and `risk_profile`.
Use `EXP-NQ-SUPERVISED-SIM-H1-CLOSURE-AWARE-V2` as the source of the
reviewed USD 1 budget and maximum 0.01 lot ceiling. Its approval to
simulate does not transfer. The new basis explicitly scopes those limits
to this diagnostic comparison and must be declared before calibration.
Supply dated, applicable allowance, directional capacity and margin
evidence. The hash pins the declaration, while its underlying evidence
and approval remain separately reviewable.

Both pinned cuts must pass the causal lifecycle guards and preserve the
same signal, protective pivot and target sources per candidate. The
quote and its request must be strictly after the decision under the
existing clock bounds. Capture, review and instrument specifications
must already be observable and applicable by the feasibility cutoff.
The evaluator uses Ask for BUY and Bid for SELL, the opposite quote
side for stop distance, and the existing volume grid, monetary
conversion, capacity and margin constraints. If costs are absent, an
otherwise feasible result describes stop-only risk.
