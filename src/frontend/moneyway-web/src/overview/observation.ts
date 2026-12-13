import type { ConditionalDemo } from "../api/useConditionalDemo";
import {
    atMost,
    bogotaTime,
    sameTime,
} from "../research/observation/sessionEvidence";

const entryStart = 8 * 60 + 30;
const entryEnd = 11 * 60 + 30;

export function entryWindowAt(close: string, session: string) {
    const [date, time] = bogotaTime(close).split(" ");
    if (date !== session) return null;
    const [hour, minute, second] = time.split(":").map(Number);
    const elapsed = hour * 60 + minute + second / 60 - entryStart;
    const length = entryEnd - entryStart;
    return {
        progress: Math.max(0, Math.min(1, elapsed / length)),
        remainingMinutes:
            elapsed >= 0 && elapsed < length
                ? Math.ceil(length - elapsed)
                : null,
    };
}

const stages = [
    ["4H market context", []],
    ["Liquidity take", ["DecisiveTakeAndTargetFixed"]],
    ["M5 SC / IFVG", ["UniqueM5TriggerObserved"]],
    ["M5 continuation FVG", []],
    [
        "M1 pullback / realignment",
        ["PullbackObserved", "FirstEligibleRealignmentObserved"],
    ],
] as const;

export const unavailableEvidence = stages.map(([label]) => ({
    label,
    lanes: [],
}));

const knownReasons: Record<string, string> = {
    RequiredM1CoverageUnavailable: "Required M1 coverage unavailable",
    RequiredH1InventoryUnavailable_NoQuoteClosureWaiver:
        "Required H1 inventory unavailable",
};

export function projectObservation(report: ConditionalDemo | null) {
    const discovered = report?.latest.observed_through_host_utc_candidate;
    if (!report || !discovered || !Number.isFinite(Date.parse(discovered)))
        return null;
    const withinBoundary = (
        close: string,
        available: string,
        sequence: number,
    ) =>
        sequence <= report.boundary.sequence &&
        Number.isFinite(Date.parse(close)) &&
        Number.isFinite(Date.parse(available)) &&
        atMost(close, available) &&
        atMost(available, discovered);
    const candle = (report.latest.evidence ?? [])
        .filter((item) =>
            withinBoundary(
                item.nominal_close,
                item.available_by,
                item.sequence,
            ),
        )
        .reduce<
            NonNullable<ConditionalDemo["latest"]["evidence"]>[number] | null
        >((newest, item) => {
            if (!newest) return item;
            const equal = sameTime(item.nominal_close, newest.nominal_close);
            return (!equal &&
                atMost(newest.nominal_close, item.nominal_close)) ||
                (equal && item.timeframe === "M1")
                ? item
                : newest;
        }, null);
    const lanes = report.latest.lanes.map(({ lifecycle }) => ({
        ...lifecycle,
        label: lifecycle.candidate_id.replace(
            "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-",
            "Lifecycle ",
        ),
        steps: lifecycle.steps.filter(({ nominal_transition, evidence }) =>
            withinBoundary(
                nominal_transition.at_utc,
                evidence.discovery_host_utc_candidate,
                evidence.candle.sequence,
            ),
        ),
    }));

    return {
        session: report.session_date,
        boundary: report.boundary,
        discovered,
        candle,
        preparation: atMost(report.latest.preparation.as_of_utc, discovered)
            ? report.latest.preparation.as_of_utc
            : undefined,
        instrument: lanes.find((lane) => lane.nominal_projection?.instrument)
            ?.nominal_projection?.instrument,
        evaluationCut: lanes.find(
            (lane) =>
                lane.nominal_projection?.as_of_utc &&
                sameTime(lane.nominal_projection.as_of_utc, discovered),
        )?.nominal_projection?.as_of_utc,
        diagnostics: [
            report.latest.blocker,
            ...lanes.map((lane) => lane.blocker),
        ]
            .filter((reason): reason is string => !!reason)
            .filter((reason, index, values) => values.indexOf(reason) === index)
            .map((reason) => knownReasons[reason] ?? reason),
        evidence: stages.map(([label, reasons]) => ({
            label,
            lanes: lanes.flatMap<{ label: string; text: string; at?: string }>(
                (lane) => {
                    const matched = lane.steps.filter(
                        ({ nominal_transition }) =>
                            reasons.some(
                                (reason) =>
                                    reason === nominal_transition.reason,
                            ),
                    );
                    if (
                        label === "M5 continuation FVG" &&
                        lane.steps.some(
                            ({ nominal_transition }) =>
                                nominal_transition.reason ===
                                "FirstEligibleRealignmentObserved",
                        )
                    ) {
                        const ids =
                            lane.nominal_projection
                                ?.optional_continuation_fvg_ids;
                        return ids
                            ? [
                                  {
                                      label: lane.label,
                                      text: ids.length
                                          ? "Observed at realignment"
                                          : "None observed at realignment",
                                  },
                              ]
                            : [];
                    }
                    return matched.length
                        ? [
                              {
                                  label: lane.label,
                                  text: matched.some(
                                      ({ nominal_transition }) =>
                                          nominal_transition.reason ===
                                          "FirstEligibleRealignmentObserved",
                                  )
                                      ? "Realignment observed"
                                      : label === "M1 pullback / realignment"
                                        ? "Pullback observed"
                                        : "Observed",
                                  at: matched.at(-1)?.nominal_transition.at_utc,
                              },
                          ]
                        : [];
                },
            ),
        })),
        candidates: lanes.map(({ label, version }) => ({ label, version })),
    };
}
