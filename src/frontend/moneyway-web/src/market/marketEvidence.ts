import type { ConditionalDemo } from "../api/useConditionalDemo";
import { atMost } from "../research/observation/sessionEvidence";

export const frames = ["H4", "H1", "M5", "M1"] as const;
export type Frame = (typeof frames)[number];
export const frameLabel = { H4: "4H", H1: "1H", M5: "5M", M1: "1M" };

export const stages = [
    { name: "Market context", frame: "4H" },
    { name: "Liquidity", frame: "1H / 4H" },
    { name: "Structure or IFVG", frame: "5M" },
    { name: "FVG confirmation", frame: "5M" },
    { name: "Pullback & realignment", frame: "1M" },
] as const;

export const layers = [
    "Liquidity",
    "Structural change",
    "FVG",
    "IFVG",
] as const;
export type Layer = (typeof layers)[number];
export type Candle = {
    id: string;
    scope: string;
    frame: Frame;
    opened: string;
    closed: string;
    available: string;
    open: number;
    high: number;
    low: number;
    close: number;
};
export type Annotation = {
    id: string;
    scope: string;
    layer: Layer;
    evidenceId: string;
    candleId: string;
    label: string;
    available: string;
    low: number;
    high: number;
};
export type Trace = {
    id: string;
    publishedId?: string;
    scope: string;
    stage: number;
    state: string;
    reason?: string;
    at?: string;
    available: string;
    receipt?: number;
    receiptHash?: string;
    reference?: string;
    candleId?: string;
};
export type MarketView = {
    scope: string;
    cutoff: string;
    session: string;
    receipt: number;
    receiptHash?: string;
    prefix?: string | null;
    instrument?: string;
    provider?: string;
    series: Partial<Record<Frame, readonly Candle[]>>;
    candidates: {
        id: string;
        version?: string;
        traces: readonly Trace[];
        annotations: readonly Annotation[];
    }[];
};

const utc = (value: string) =>
    /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|\+00:00)$/.test(
        value,
    ) && Number.isFinite(Date.parse(value));
const visibleBy = (value: string, cutoff: string) =>
    utc(value) && utc(cutoff) && atMost(value, cutoff);

export function admittedCandles(view: MarketView, frame: Frame) {
    const rows = view.series[frame];
    if (!rows) return null;
    const eligible = rows.filter((bar) => {
        if (
            bar.scope !== view.scope ||
            bar.frame !== frame ||
            !bar.id ||
            !visibleBy(bar.available, view.cutoff) ||
            !visibleBy(bar.closed, bar.available) ||
            !utc(bar.opened) ||
            Date.parse(bar.opened) >= Date.parse(bar.closed) ||
            ![bar.open, bar.high, bar.low, bar.close].every(Number.isFinite) ||
            bar.high < Math.max(bar.open, bar.close) ||
            bar.low > Math.min(bar.open, bar.close)
        )
            return false;
        return true;
    });
    const ids = new Map<string, number>();
    const times = new Map<number, number>();
    for (const bar of eligible) {
        const close = Date.parse(bar.closed);
        ids.set(bar.id, (ids.get(bar.id) ?? 0) + 1);
        times.set(close, (times.get(close) ?? 0) + 1);
    }
    return eligible
        .filter(
            (bar) =>
                ids.get(bar.id) === 1 &&
                times.get(Date.parse(bar.closed)) === 1,
        )
        .sort((a, b) => Date.parse(a.closed) - Date.parse(b.closed));
}

export function admittedTraces(view: MarketView, traces: readonly Trace[]) {
    return traces.filter(
        (trace) =>
            trace.scope === view.scope &&
            visibleBy(trace.available, view.cutoff) &&
            (!trace.at || visibleBy(trace.at, trace.available)) &&
            (trace.receipt == null || trace.receipt <= view.receipt),
    );
}

export function admittedAnnotations(
    view: MarketView,
    candidate: MarketView["candidates"][number] | undefined,
    candles: readonly Candle[],
) {
    const traces = admittedTraces(view, candidate?.traces ?? []);
    return (candidate?.annotations ?? []).filter(
        (note) =>
            note.scope === view.scope &&
            visibleBy(note.available, view.cutoff) &&
            Number.isFinite(note.low) &&
            Number.isFinite(note.high) &&
            note.low <= note.high &&
            candles.some(
                (candle) =>
                    candle.id === note.candleId &&
                    visibleBy(candle.available, note.available),
            ) &&
            traces.some(
                (trace) =>
                    trace.id === note.evidenceId &&
                    trace.candleId === note.candleId &&
                    visibleBy(trace.available, note.available),
            ),
    );
}

const stepStage: Record<string, number> = {
    DecisiveTakeAndTargetFixed: 1,
    CompatibleSweepAnchorRevised: 1,
    UniqueM5TriggerObserved: 2,
    PullbackObserved: 4,
    FirstEligibleRealignmentObserved: 4,
};

export function projectMarketReport(
    report: ConditionalDemo | null,
): MarketView | null {
    if (!report || !utc(report.latest.observed_through_host_utc_candidate))
        return null;
    const { latest, boundary } = report;
    const scope = [
        report.session_date,
        boundary.sequence,
        boundary.record_sha256,
        latest.prefix_manifest_sha256,
    ].join("/");
    const projection = latest.lanes.find(
        ({ lifecycle }) => lifecycle.nominal_projection,
    )?.lifecycle.nominal_projection;
    return {
        scope,
        cutoff: latest.observed_through_host_utc_candidate,
        session: report.session_date,
        receipt: boundary.sequence,
        receiptHash: boundary.record_sha256,
        prefix: latest.prefix_manifest_sha256,
        instrument: projection?.instrument,
        provider: projection?.provider,
        // Receipt metadata has no OHLC and no scoped geometry. Historical diagnostic prices are a separate contract.
        series: {},
        candidates: latest.lanes.map(({ lifecycle }) => ({
            id: lifecycle.candidate_id,
            version: lifecycle.version,
            annotations: [],
            traces: [
                ...lifecycle.steps.map(
                    ({ nominal_transition: step, evidence }, index) => ({
                        publishedId: step.evidence_ids?.[0],
                        id:
                            step.evidence_ids?.[0] ??
                            lifecycle.candidate_id + "/step/" + index,
                        scope,
                        stage: stepStage[step.reason] ?? -1,
                        state: step.state,
                        reason: step.reason,
                        at: step.at_utc,
                        available: evidence.discovery_host_utc_candidate,
                        receipt: evidence.candle.sequence,
                        receiptHash: evidence.candle.receipt_sha256,
                        reference:
                            evidence.candle.native_open &&
                            [
                                evidence.candle.timeframe,
                                evidence.candle.native_open.display,
                            ]
                                .filter(Boolean)
                                .join(" · "),
                    }),
                ),
                ...(lifecycle.blocker || latest.blocker
                    ? [
                          {
                              id: lifecycle.candidate_id + "/blocker",
                              scope,
                              stage: -1,
                              state:
                                  lifecycle.nominal_projection?.state ??
                                  "Blocked",
                              reason:
                                  lifecycle.blocker ??
                                  latest.blocker ??
                                  undefined,
                              available:
                                  latest.observed_through_host_utc_candidate,
                              receipt: boundary.sequence,
                              receiptHash: boundary.record_sha256,
                          },
                      ]
                    : []),
            ],
        })),
    };
}

export function marketReceiptIdentity(view: MarketView) {
    return JSON.stringify([
        view.scope,
        view.session,
        view.provider,
        view.instrument,
        view.receipt,
        view.receiptHash,
        view.prefix,
    ]);
}

export function marketRouteContext(route: string) {
    return new URLSearchParams(route.split("?", 2)[1]);
}

export function marketCutFromRoute(route: string, view: MarketView | null) {
    if (route === "#market") return null;
    const raw = route.slice("#market@".length).split("?", 1)[0];
    if (!/^\d{1,15}$/.test(raw) || !Number.isSafeInteger(Number(raw)))
        return "The requested observation timestamp is invalid.";
    if (!view || Number(raw) !== Date.parse(view.cutoff))
        return "No published Market snapshot matches the requested timestamp.";
    const context = marketRouteContext(route);
    const candidate = context.get("candidate");
    if (
        route.includes("?") &&
        (context.get("receipt") !== marketReceiptIdentity(view) ||
            (candidate &&
                !view.candidates.some(
                    ({ id, version }) =>
                        id === candidate && version === context.get("version"),
                )))
    )
        return "The requested operation context does not match the published Market snapshot.";
    return null;
}
