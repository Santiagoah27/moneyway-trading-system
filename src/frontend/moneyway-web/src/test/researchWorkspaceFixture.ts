import type { Candle, MarketView } from "../market/marketEvidence";
import type {
    NasdaqHistoricalReport,
    HistoricalFrame,
} from "../types/nasdaqHistoricalDemo";
import type { ResearchRun } from "../research/workspaces/Backtesting";
import type { ReplaySnapshot } from "../research/workspaces/researchRead";

export const early = "2026-06-14T13:30:00Z";
export const late = "2026-06-14T13:36:00Z";
const scope = "UI07-ISOLATED-SCOPE";
const session = "synthetic-session-71";
const version = "synthetic-qa-2";
const candle = (
    id: string,
    frame: Candle["frame"],
    opened: string,
    closed: string,
    available: string,
    close: number,
): Candle => ({
    id,
    scope,
    frame,
    opened,
    closed,
    available,
    open: close - 2,
    high: close + 1,
    low: close - 3,
    close,
});
const m5 = [
    ...Array.from({ length: 18 }, (_, index) => {
        const opened = new Date(
            Date.UTC(2026, 5, 14, 11, 55 + index * 5),
        ).toISOString();
        const closed = new Date(Date.parse(opened) + 300_000).toISOString();
        return candle(
            "QA-warmup-" + index,
            "M5",
            opened,
            closed,
            closed,
            112 + index / 3 + Math.sin(index) * 4,
        );
    }),
    candle("QA-204", "M5", "2026-06-14T13:25:00Z", early, early, 120),
    candle("QA-205", "M5", early, "2026-06-14T13:35:00Z", late, 190),
];
const earlyTrace = {
    id: "QA-known",
    scope,
    stage: 1,
    state: "Observed",
    reason: "QA early evidence",
    at: early,
    available: early,
    candleId: "QA-204",
};
const futureTrace = {
    id: "QA-future",
    scope,
    stage: 2,
    state: "Observed",
    reason: "QA future evidence",
    at: late,
    available: late,
    candleId: "QA-205",
};
const missingAnchor = {
    id: "QA-anchorless",
    scope,
    stage: 0,
    state: "Observed",
    reason: "QA missing anchor",
    at: early,
    available: early,
    candleId: "unknown",
};
const view: MarketView = {
    scope,
    cutoff: early,
    session,
    receipt: 7,
    instrument: "QA-US100",
    series: {
        H4: [
            candle(
                "QA-4",
                "H4",
                "2026-06-14T08:00:00Z",
                "2026-06-14T12:00:00Z",
                early,
                115,
            ),
        ],
        H1: [
            candle(
                "QA-1h",
                "H1",
                "2026-06-14T12:00:00Z",
                "2026-06-14T13:00:00Z",
                early,
                116,
            ),
        ],
        M5: m5,
        M1: [candle("QA-1", "M1", early, "2026-06-14T13:31:00Z", late, 180)],
    },
    candidates: [
        {
            id: version,
            version,
            traces: [earlyTrace, futureTrace, missingAnchor],
            annotations: [
                {
                    id: "QA-layer",
                    scope,
                    layer: "FVG",
                    candleId: "QA-205",
                    evidenceId: "QA-future",
                    label: "QA future geometry",
                    available: late,
                    low: 188,
                    high: 191,
                },
            ],
        },
    ],
};
const operation = {
    id: "UI07-QA-33",
    available: late,
    outcomeAvailable: late,
    outcome: "QA closed result",
};
export const snapshots: ReplaySnapshot[] = [
    { session, version, asOf: early, view, operation },
    {
        session,
        version,
        asOf: late,
        view: { ...view, cutoff: late },
        operation,
        verdict: "Wait",
    },
];

const base: ResearchRun = {
    id: "UI07-QA-run-A",
    strategy: "nasdaq",
    version,
    candidate: "QA control",
    dataset: "QA-development-only",
    period: "2026-06-11 — 2026-06-14",
    coverage: "QA partial",
    method: "QA modeled OHLC",
    provenance: "Isolated UI-07 synthetic fixture",
    netR: 1.75,
    wins: 2,
    losses: 1,
    abstentions: 4,
    sessions: 7,
    drawdownR: -0.5,
    points: [
        { id: "A", date: "2026-06-11", cumulativeR: -0.5, drawdownR: -0.5 },
        { id: "B", date: "2026-06-12", cumulativeR: 0.25, drawdownR: 0 },
        { id: "C", date: "2026-06-14", cumulativeR: 1.75, drawdownR: 0 },
    ],
};
export const runs: ResearchRun[] = [
    base,
    {
        ...base,
        id: "UI07-QA-run-B",
        version: "synthetic-qa-3",
        candidate: "QA extension",
        netR: 0.25,
    },
    {
        ...base,
        id: "UI07-QA-run-C",
        candidate: "QA incompatible",
        dataset: "QA unrelated",
        netR: -1,
    },
];

export const historicalFrame = (
    step: number,
    asOfUtc: string,
): HistoricalFrame => ({
    step,
    asOfUtc,
    verdict: step === 8 ? "HumanValidationRequired" : null,
    reason: null,
    blockingRuleId: null,
    blockingResult: null,
    hasCompleteRequiredCoverage: false,
    missingRequiredRuleIds: ["QA-RULE"],
    snapshotState: null,
    snapshotDiagnostic: null,
    factualEvaluationState: null,
    factualRequiresHumanValidation: null,
    rules: [],
});
export const historical: NasdaqHistoricalReport = {
    sessionId: session,
    strategyId: "moneyway-nasdaq",
    strategyVersion: version,
    providerId: "QA-provider",
    symbol: "QA-US100",
    tradingDay: "2026-06-14",
    schemaVersion: 1,
    reportScope: "BoundedCanonicalDiagnostic",
    frameCount: 8,
    reportSha256: "a".repeat(64),
    reportBytes: 128,
    replayStartUtc: early,
    replayEndUtc: late,
    finalVerdict: null,
    validation: "QA report validation",
    evidenceValidation: "QA evidence validation",
    inputDiagnosticCodes: [],
    bindingDiagnosticCodes: [],
    selectedSessionLastFrame: historicalFrame(8, late),
    navigation: {
        firstStep: 3,
        lastStep: 8,
        previousStep: 3,
        nextStep: null,
        selectedStep: 8,
        sessionFrameCount: 2,
    },
};
