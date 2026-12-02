# Nasdaq retrospective trade outcome simulation V1

`EXP-NQ-M1-DELAYED-OPEN-BRACKET-V1` / `1.0.0` uses the ADR 0029
hash-pinned October Development packet in a separate report mode. The
existing preparation, scenario and geometry reports keep their contracts.
Run the command in ADR 0029 with a fresh output directory and append
`--simulate-trade-outcomes`.

## Evidence and selection

The canonical outcome backtest summarizes strategy observations. Historical
trade contacts and snapshots require independently evidenced execution.
This experiment reuses the canonical closed-candle replay cursor and the
same directional price-level predicates without constructing historical
execution records or canonical strategy outcomes.
[ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md) ·
[Audited entry and reentry rules](../strategies/nasdaq/strategy-specification.md)

Keep eligible complete geometry from the existing H1 control, frozen H4
and scenario-conditioned H4 arms. Within each arm/date/clock group, merge
supporting branches by the exact market realignment ID. Evaluate the three
frozen SL profiles independently with each existing TP pool. Swing TP
uses the matching pivot profile. Session TP uses the existing nearest
eligible session extreme. Equal-price sources do not create extra fills.
For each profile and arm, reserve one attempt at the earliest observable
event with both prices inside the existing experimental entry window
`[08:30,11:30)` Bogotá. Distinct tied events abstain. Later events cannot
replace the reserved event, including after rejection or uncertainty.
The owner-confirmed limit of one local supervised trade per session is
preserved as an upper bound. The earliest-event selection and reservation
rules are experimental. The published 11:00 boundary remains in force
for its own strategy contract.

## Execution hypothesis

Let T be the confirmed M1 realignment close and modeled availability of
the geometry. Consider the open at T plus one minute, strictly after T.
Require a fully closed, contiguous waiting minute and execution minute.
Contact with either bracket level during the waiting minute rejects the
attempt. An opening price at or beyond a bracket boundary rejects the
attempt. This guards the modeled waiting interval. It does not adjudicate
canonical pre-eligibility target consumption, full setup lifecycle or
human entry prerequisites. The M1 open is a retrospective price proxy
and the simulated fill can only be reported once that minute closes.

The bracket uses the original SL pivot price without an offset and the
selected TP reference. At entry and afterward, evaluate only closed M1
ranges. With an opening price between the levels, one touched level uses
its reference price under an idealized contact-fill assumption. Two
contacts in the same minute leave the order unresolved. A later opening
through SL uses the adverse open. An opening through TP uses the limit
price without improvement. No intraminute exit instant is inferred.
Missing minutes stop the evaluation. Positions still open at the dataset
cutoff are incomplete without a forced close or cross-session carry.

Gross R uses modeled entry-to-stop distance. Expectancy, win rate, profit
factor and drawdown describe only settled outcomes in each independent
arm/clock/profile, with drawdown sampled in chronological trade order in
R from zero. Empty samples or zero loss denominators have null metrics.
Results omit costs and cannot establish real fill quality, spread,
slippage within a bar, commission, funding, BE management or profitability.
No clock or geometry profile is selected from outcomes.

## October Development result

The H1 inventory yields 7, 19 and 20 complete market realignments for
direct UTC, UTC+3 and UTC+2. It merges 137, 381 and 268 additional
supporting path associations, respectively. Both sets of H4-conditioned
arms remain at zero complete geometries and simulated entries.

The session-extreme TP with SL profile 1/1 yields 4, 8 and 11 modeled
entries. Settled TP/SL counts are 0/2, 1/3 and 1/7. The remaining 2,
4 and 3 entries reach the data cutoff without an exit. Across all lanes,
the observed rejections are missing geometry for the lane, the already
reserved session slot, or contact during the waiting minute. No
same-minute ambiguity appears in these October runs. The report retains
all six independent profile combinations and every candidate's reason.
