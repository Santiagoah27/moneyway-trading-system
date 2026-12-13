import type { StrategyDefinition } from "../types/strategyDefinitions";

export type Stage = {
    id: string;
    frame: string;
    name: string;
    column: number;
    row: number;
    ruleIds: readonly string[];
    explanation: string;
    alternative?: boolean;
};

export type StrategyProfile = {
    id: "nasdaq" | "forex";
    title: string;
    caption: string;
    version: string;
    posture: string;
    research: string;
    description: string;
    summary: string;
    stages: readonly Stage[];
    edges: readonly (readonly [string, string])[];
    branches: string;
    columns: number;
    lanes: readonly (readonly [string, number])[];
    confirmed: readonly (readonly [string, string])[];
    unresolved: readonly (readonly [string, string])[];
};

const stage = (
    id: string,
    frame: string,
    name: string,
    column: number,
    row: number,
    ruleIds: readonly string[],
    explanation: string,
    alternative = false,
): Stage => ({
    id,
    frame,
    name,
    column,
    row,
    ruleIds,
    explanation,
    alternative,
});

export const profiles: readonly StrategyProfile[] = [
    {
        id: "nasdaq",
        title: "Nasdaq · US100",
        caption: "Intraday · Index",
        version: "nasdaq-0.1.0-draft",
        posture: "Observation",
        research: "Experimental",
        description:
            "Review higher-timeframe context and relevant liquidity, then inspect the 5M and 1M confirmation sequence.",
        summary:
            "4H context · First qualifying 5M trigger (OR) · 1M realignment",
        columns: 5,
        lanes: [
            ["4H", 0],
            ["1H / 4H", 1],
            ["5M", 2.5],
            ["1M", 4],
        ],
        branches:
            "After the relevant liquidity take, the first qualifying structural change OR IFVG establishes the 5M trigger. Continuation FVG is optional support for the subsequent 1M review.",
        stages: [
            stage(
                "context",
                "4H",
                "Market context",
                0,
                0,
                ["NQ-H4-001"],
                "At 08:00 America/Bogota, review the closed 4H candle and classify Breakout, Wickfill or Fakeout against the established structure.",
            ),
            stage(
                "take",
                "1H / 4H",
                "Liquidity take",
                1,
                1,
                ["NQ-LIQ-001", "NQ-LIQ-002", "NQ-LIQ-003"],
                "Identify Asia and London highs and lows and relevant 1H or 4H structure. A take exceeds the selected high or goes below the selected low.",
            ),
            stage(
                "sc",
                "5M",
                "Structural change",
                2,
                2,
                ["NQ-M5-001", "NQ-M5-002", "NQ-M5-003"],
                "Structural change and IFVG are alternatives. Retain the first qualifying occurrence after the relevant take.",
                true,
            ),
            stage(
                "ifvg",
                "5M",
                "IFVG",
                2,
                3,
                ["NQ-M5-001", "NQ-M5-004"],
                "An inversion FVG may form the first qualifying trigger. A trigger IFVG and a separate continuation FVG serve different roles.",
                true,
            ),
            stage(
                "fvg",
                "5M",
                "FVG confirmation (optional)",
                3,
                2.5,
                ["NQ-FVG-001", "NQ-FVG-002"],
                "A separate directional continuation FVG can support the trigger. A clean absence does not block M1.",
            ),
            stage(
                "realign",
                "1M",
                "Pullback & realignment",
                4,
                4,
                ["NQ-M1-001", "NQ-M1-002", "NQ-M1-003"],
                "Observe the countertrend pullback, then a return to the permitted direction. Entry mechanics require separate definition and evidence.",
            ),
        ],
        edges: [
            ["context", "take"],
            ["take", "sc"],
            ["take", "ifvg"],
            ["sc", "fvg"],
            ["ifvg", "fvg"],
            ["fvg", "realign"],
        ],
        confirmed: [
            [
                "Preparation and schedule",
                "Preparation [08:00, 08:30), baseline entry [08:30, 11:00), America/Bogota. The separate Standard 11:30 candidate extends the entry window to [08:30, 11:30).",
            ],
            [
                "Session liquidity",
                "Audited baseline: Asia [prior day 17:00, 02:00) and London [02:00, 07:00), America/Bogota. ADR 0028 extends London to 08:00 for the explicit session candidate.",
            ],
            [
                "Confirmation order",
                "Decisive relevant take → first 5M structural change or IFVG → optional separate 5M FVG support → 1M countertrend pullback and realignment.",
            ],
            [
                "Structural SL concept",
                "BUY uses the structural 5M higher low. SELL uses the structural 5M lower high.",
            ],
            [
                "TP concept",
                "BUY targets important highs. SELL targets important lows. Exact target selection and exit treatment depend on the applicable specification.",
            ],
        ],
        unresolved: [
            [
                "Liquidity and evidence",
                "Automatic decisive cross-reference priority and provider-specific completeness outside nominal sessions require evidence. Baseline and candidate session windows are documented.",
            ],
            [
                "5M and 1M",
                "Universal trigger geometry, FVG quality parameters and exact entry mechanics retain documented gaps.",
            ],
            [
                "Protection and targets",
                "Autonomous structural selection and final exit policy remain limited. Research stop and target selectors have their own scope.",
            ],
        ],
    },
    {
        id: "forex",
        title: "Forex",
        caption: "Multi-timeframe · FX",
        version: "forex-0.1.0-draft",
        posture: "Planned",
        research: "Unavailable",
        description:
            "Follow weekly context and zone interaction through daily alignment, a completed 4H pattern, retest and lower-timeframe confirmation.",
        summary: "1W / 1D alignment · 4H patterns (OR) · Retest → signal",
        columns: 6,
        lanes: [
            ["1W", 0],
            ["1D", 1],
            ["4H", 3],
            ["Lower TF", 6],
        ],
        branches:
            "One qualifying 4H pattern is sufficient for the pattern branch. The completed pattern precedes breakout, breakout-candle exclusion and retest. A valid closed signal may come from 2H OR 1H OR 30M.",
        stages: [
            stage(
                "weekly",
                "1W",
                "Direction & zone",
                0,
                0,
                ["FX-W-002", "FX-W-003", "FX-W-004"],
                "Determine weekly direction and a relevant weekly zone. Wait for interaction before reviewing lower timeframes.",
            ),
            stage(
                "daily",
                "1D",
                "Daily alignment",
                1,
                1,
                ["FX-D-001", "FX-D-002"],
                "Review daily structure after weekly-zone interaction and establish alignment with the reviewed weekly context.",
            ),
            stage(
                "head",
                "4H",
                "Head & shoulders",
                2,
                2,
                ["FX-H4-001", "FX-H4-002"],
                "Head and shoulders and inverse head and shoulders are two of the six alternative patterns. Geometry and completion require human review.",
                true,
            ),
            stage(
                "double",
                "4H",
                "Double top / bottom",
                2,
                3,
                ["FX-H4-001", "FX-H4-002"],
                "Double top and double bottom are alternatives. Establish completion before testing the relevant-zone breakout.",
                true,
            ),
            stage(
                "triple",
                "4H",
                "Triple top / bottom",
                2,
                4,
                ["FX-H4-001", "FX-H4-002"],
                "Triple top and triple bottom are alternatives. Their pattern geometry remains visual.",
                true,
            ),
            stage(
                "retest",
                "4H context",
                "Breakout → retest",
                3,
                5,
                ["FX-BO-001", "FX-BO-002", "FX-RT-001"],
                "After pattern completion, wait for a key-zone breakout, exclude entry on the breakout candle and wait for a retest. The exact breakout timeframe and retest geometry remain unresolved.",
            ),
            stage(
                "signal",
                "2H / 1H / 30M",
                "Signal candle close",
                4,
                6,
                ["FX-ENTRY-001", "FX-ENTRY-003"],
                "After retest, look for one valid lower-timeframe signal on 2H, 1H or 30M. Wait for that signal candle to close.",
            ),
            stage(
                "entry",
                "After confirmation",
                "Entry & exits",
                5,
                6,
                ["FX-SL-001", "FX-SL-002", "FX-TP-001"],
                "The entry concept follows the closed signal. Stop loss uses 4H structure. The audited 2:1 take-profit reference has unresolved mandatory status and exit terms.",
            ),
        ],
        edges: [
            ["weekly", "daily"],
            ["daily", "head"],
            ["daily", "double"],
            ["daily", "triple"],
            ["head", "retest"],
            ["double", "retest"],
            ["triple", "retest"],
            ["retest", "signal"],
            ["signal", "entry"],
        ],
        confirmed: [
            [
                "Higher-timeframe context",
                "Weekly direction and zone → zone interaction → daily alignment.",
            ],
            [
                "Pattern alternatives",
                "Head and shoulders, inverse head and shoulders, double top, triple top, double bottom or triple bottom. Wait for pattern completion.",
            ],
            [
                "Breakout sequencing",
                "Key-zone breakout → no breakout-candle entry → retest → lower-timeframe signal → signal candle close → entry concept.",
            ],
            [
                "Protection and target",
                "Stop loss uses 4H structure. The 2:1 target is a reference with unresolved mandatory status.",
            ],
        ],
        unresolved: [
            [
                "Context and patterns",
                "Weekly-zone boundaries, daily alignment criteria, pattern geometry and completion.",
            ],
            [
                "Breakout, retest and signal",
                "Deterministic tolerances, invalidation, signal geometry and conflicting lower-timeframe signals.",
            ],
            [
                "Orders and risk",
                "Exact entry and exit mechanics, protective swing selection, sizing and risk limits.",
            ],
        ],
    },
];

export const experiments = [
    {
        id: "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V2",
        version: "2.0.0",
        scope: "Experimental control · compatible same-side takes",
        source: "docs/research/nasdaq-conditional-h1-lifecycle-v2.md",
    },
    {
        id: "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V3",
        version: "3.0.0",
        scope: "Experimental replacement of a compatible anchor before confirmation",
        source: "docs/research/nasdaq-conditional-h1-lifecycle-v3.md",
    },
] as const;

export function definitionFor(
    definitions: readonly StrategyDefinition[],
    profile: StrategyProfile,
) {
    const matches = definitions.filter(
        ({ strategyId, version }) =>
            strategyId === "moneyway-" + profile.id &&
            version === profile.version,
    );
    return matches.length === 1 ? matches[0] : undefined;
}

const definitionStatuses: Record<string, string> = {
    Confirmed: "confirmed",
    Candidate: "candidate",
    ContextSpecific: "context_specific",
    VisualOnly: "visual_only",
    HumanValidationRequired: "human_validation_required",
    Unresolved: "unresolved",
    RejectedAiInference: "rejected_ai_inference",
};
export const definitionStatus = (status: string) =>
    Object.hasOwn(definitionStatuses, status)
        ? definitionStatuses[status]
        : "Unavailable";

const replayEvidence: Record<string, readonly [string, string]> = {
    "NQ-H4-001": [
        "Implemented",
        "MoneyWayNasdaqHumanH4ContextEvaluator · Human evidence adapter",
    ],
    "NQ-LIQ-001": [
        "Implemented",
        "MoneyWayNasdaqSessionLiquidityEvaluator · Canonical source registration",
    ],
    "NQ-LIQ-003": [
        "Implemented",
        "MoneyWayNasdaqHumanLiquidityTakeEvaluator · Human evidence adapter",
    ],
    "NQ-M5-001": [
        "Implemented",
        "MoneyWayNasdaqHumanM5TriggerEvaluator · Human evidence adapter",
    ],
    "NQ-FVG-001": [
        "Implemented",
        "MoneyWayNasdaqHumanM5FvgEvaluator · Human evidence adapter",
    ],
    "NQ-M1-002": [
        "Implemented",
        "MoneyWayNasdaqHumanM1RealignmentEvaluator · Human evidence adapter",
    ],
    "FX-W-004": [
        "BlockedByUnresolvedSpecification",
        "Weekly-zone interaction tolerance · Source declaration",
    ],
    "FX-BO-001": [
        "BlockedByUnresolvedSpecification",
        "Breakout geometry · Source declaration",
    ],
    "FX-RT-001": [
        "BlockedByUnresolvedSpecification",
        "Retest tolerance and invalidation · Source declaration",
    ],
    "FX-TP-001": [
        "BlockedByUnresolvedSpecification",
        "Deterministic exit policy · Source declaration",
    ],
};
export const sourceReplayEvidence = (id: string) => replayEvidence[id];

export const traceTabs = {
    rules: "Confirmed rules",
    unresolved: "Unresolved",
    coverage: "Evaluator coverage",
    versions: "Versions",
    validation: "Historical validation",
    experiments: "Experiments",
    backtesting: "Backtesting",
    replay: "Replay",
} as const;
export type TraceTab = keyof typeof traceTabs;

export function strategyRoute(route: string) {
    const match = /^#strategies\/(nasdaq|forex)(?:\/([a-z]+))?$/.exec(route);
    if (!match) return undefined;
    const [, id, key] = match;
    const tab = key ?? "rules";
    if (!Object.hasOwn(traceTabs, tab)) return undefined;
    return {
        profile: profiles.find((profile) => profile.id === id)!,
        tab: tab as TraceTab,
    };
}
