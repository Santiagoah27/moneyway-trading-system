import { useMemo, useState, type Ref } from "react";
import { useConditionalDemo } from "../api/useConditionalDemo";
import { useDisplayFormat } from "../utilities/PresentationPreferences";
import { CurrentVerdict } from "../overview/Overview";
import { CandlestickChart } from "./CandlestickChart";
import {
    admittedCandles,
    admittedTraces,
    frames,
    marketCutFromRoute,
    marketRouteContext,
    projectMarketReport,
    stages,
    type Candle,
    type MarketView,
} from "./marketEvidence";
import "./MarketWorkspace.css";

export function MarketWorkspace({
    route,
    apiBaseUrl,
    heading,
    titleId,
}: {
    route: string;
    apiBaseUrl: string;
    heading: Ref<HTMLHeadingElement>;
    titleId: string;
}) {
    const { report, status } = useConditionalDemo(apiBaseUrl, true);
    const view = useMemo(() => projectMarketReport(report), [report]);
    const routeIssue =
        status !== "loading" ? marketCutFromRoute(route, view) : null;
    const message =
        status === "loading"
            ? "Loading published snapshot…"
            : status === "error"
              ? "Snapshot query failed."
              : status === "missing"
                ? "No snapshot published."
                : view
                  ? "OHLC contract unavailable"
                  : "Snapshot unavailable.";
    return (
        <>
            {routeIssue && (
                <p className="mw-market-route-message" role="status">
                    {routeIssue}{" "}
                    <a href="#market">Open latest Market snapshot</a>
                </p>
            )}
            <MarketSurface
                key={route}
                view={routeIssue ? null : view}
                state={routeIssue ? "Requested cut unavailable" : message}
                heading={heading}
                titleId={titleId}
                initialCandidate={
                    marketRouteContext(route).get("candidate") ?? undefined
                }
            />
        </>
    );
}

export function MarketSurface({
    view,
    state,
    heading,
    titleId,
    initialCandidate,
}: {
    view: MarketView | null;
    state: string;
    heading?: Ref<HTMLHeadingElement>;
    titleId?: string;
    initialCandidate?: string;
}) {
    const [pinnedView, setPinnedView] = useState<MarketView | null>(null);
    const current = view ? (pinnedView ?? view) : null;
    return (
        <MarketSnapshot
            key={current?.scope ?? "unavailable"}
            view={current}
            state={state}
            heading={heading}
            titleId={titleId}
            initialCandidate={initialCandidate}
            frozen={!!pinnedView}
            onPin={(pinned) => setPinnedView(pinned ? current : null)}
        />
    );
}

function MarketSnapshot({
    view,
    state,
    heading,
    titleId,
    initialCandidate,
    frozen,
    onPin,
}: {
    view: MarketView | null;
    state: string;
    heading?: Ref<HTMLHeadingElement>;
    titleId?: string;
    initialCandidate?: string;
    frozen: boolean;
    onPin: (pinned: boolean) => void;
}) {
    const format = useDisplayFormat();
    const [candidateId, setCandidateId] = useState(
        initialCandidate ?? view?.candidates[0]?.id ?? "",
    );
    const [stage, setStage] = useState<number | null>(null);
    const [traceId, setTraceId] = useState<string | null>(null);
    const [target, setTarget] = useState<{ candle: Candle }>();
    const candidate = view?.candidates.find((item) => item.id === candidateId);
    const traces = view ? admittedTraces(view, candidate?.traces ?? []) : [];
    const active =
        (traceId ? traces.find((trace) => trace.id === traceId) : undefined) ??
        (stage !== null
            ? traces.find((trace) => trace.stage === stage)
            : traces[0]);
    const anchor =
        active?.candleId && view
            ? frames
                  .flatMap((frame) => admittedCandles(view, frame) ?? [])
                  .find((candle) => candle.id === active.candleId)
            : undefined;
    const shortName = (id: string) =>
        id.replace("EXP-NQ-CONDITIONAL-H1-LIFECYCLE-", "Lifecycle ");
    const chooseTrace = (id: string) => {
        const trace = traces.find((item) => item.id === id);
        if (!trace) return;
        setTraceId(id);
        setStage(trace.stage >= 0 ? trace.stage : null);
    };

    return (
        <>
            <header className="mw-market-mast">
                <div>
                    <p className="mw-label mw-market-kicker">
                        Market Workspace
                    </p>
                    <div className="mw-market-title">
                        <h1 ref={heading} id={titleId} tabIndex={-1}>
                            Nasdaq <span>·</span> {view?.instrument ?? "US100"}
                        </h1>
                        <span className="mw-market-mode mw-mono">
                            {view ? "Conditional research" : "Observation"}
                        </span>
                    </div>
                    <p className="mw-market-meta mw-mono">
                        {view ? (
                            <>
                                {view.session} · Receipt{" "}
                                <span title={view.receiptHash}>
                                    #{view.receipt}
                                </span>{" "}
                                · Discovery cutoff{" "}
                                <time dateTime={view.cutoff}>
                                    {format.time(view.cutoff)}
                                </time>{" "}
                                · {format.label}
                            </>
                        ) : (
                            "Observation cut unavailable · America/Bogota"
                        )}
                    </p>
                    <p className="mw-market-meta mw-mono">
                        {view?.provider && <>{view.provider} · </>}
                        Preparation 08:00 · Conditional window 08:30–11:30
                        Bogotá
                    </p>
                </div>
                <CurrentVerdict />
            </header>
            <CandlestickChart
                view={view}
                candidate={candidate}
                target={target}
                state={
                    frozen ? "Pinned receipt · Latest restores updates" : state
                }
                onPin={(pinned) => {
                    if (!pinned) setTarget(undefined);
                    onPin(pinned);
                }}
                onEvidence={chooseTrace}
            />
            <section
                className="mw-market-dna"
                aria-labelledby="mw-market-dna-title"
            >
                <div className="mw-market-dna-heading">
                    <h2 id="mw-market-dna-title" className="mw-label">
                        Decision DNA
                    </h2>
                    {view?.candidates.length ? (
                        <label className="mw-mono">
                            Research candidate{" "}
                            <select
                                value={candidateId}
                                onChange={(event) => {
                                    setCandidateId(event.target.value);
                                    setStage(null);
                                    setTraceId(null);
                                }}
                            >
                                {view.candidates.map(({ id, version }) => (
                                    <option key={id} value={id}>
                                        {shortName(id)}
                                        {version && " · " + version}
                                    </option>
                                ))}
                            </select>
                        </label>
                    ) : (
                        <span className="mw-mono">Evidence unavailable</span>
                    )}
                </div>
                <div className="mw-market-evidence-grid">
                    <ol className="mw-market-stages">
                        {stages.map((item, index) => (
                            <li key={item.name}>
                                <button
                                    type="button"
                                    aria-pressed={stage === index}
                                    onClick={() => {
                                        setStage(index);
                                        setTraceId(null);
                                    }}
                                >
                                    <small className="mw-mono">
                                        {item.frame}
                                    </small>
                                    <strong>{item.name}</strong>
                                    <small className="mw-mono">
                                        {traces.some(
                                            (trace) => trace.stage === index,
                                        )
                                            ? "Evidence available"
                                            : "Unavailable"}
                                    </small>
                                </button>
                            </li>
                        ))}
                    </ol>
                    <aside
                        className="mw-market-trace"
                        aria-label="Evidence Trace"
                    >
                        <div className="mw-market-trace-header">
                            <h3 className="mw-label">Evidence Trace</h3>
                            {view?.prefix && (
                                <span className="mw-mono" title={view.prefix}>
                                    Sealed prefix
                                </span>
                            )}
                        </div>
                        {active ? (
                            <>
                                <strong>{active.state}</strong>
                                {active.reason && <p>{active.reason}</p>}
                                <p className="mw-mono">
                                    {candidate
                                        ? shortName(candidate.id) +
                                          (candidate.version
                                              ? " · " + candidate.version
                                              : "")
                                        : ""}
                                </p>
                                {active.publishedId && (
                                    <p className="mw-market-trace-id mw-mono">
                                        Evidence {active.publishedId}
                                    </p>
                                )}
                                {active.at && (
                                    <p>
                                        Modeled event{" "}
                                        <time dateTime={active.at}>
                                            {format.time(active.at)}{" "}
                                            {format.label}
                                        </time>
                                    </p>
                                )}
                                <p>
                                    Discovered{" "}
                                    <time dateTime={active.available}>
                                        {format.time(active.available)}{" "}
                                        {format.label}
                                    </time>
                                    {active.receipt != null && (
                                        <span title={active.receiptHash}>
                                            {" "}
                                            · Receipt #{active.receipt}
                                        </span>
                                    )}
                                </p>
                                {active.reference && (
                                    <p>Source candle · {active.reference}</p>
                                )}
                                {anchor ? (
                                    <button
                                        type="button"
                                        onClick={() => {
                                            setTarget({ candle: anchor });
                                            onPin(true);
                                        }}
                                    >
                                        Show associated candle
                                    </button>
                                ) : (
                                    <p>
                                        No price candle link is available for
                                        this evidence.
                                    </p>
                                )}
                            </>
                        ) : (
                            <p>No published evidence for this selection.</p>
                        )}
                        {stage !== null && (
                            <button
                                type="button"
                                onClick={() => {
                                    setStage(null);
                                    setTraceId(null);
                                }}
                            >
                                Show session evidence
                            </button>
                        )}
                        {traces.filter((trace) => trace.stage === (stage ?? -1))
                            .length > 1 && (
                            <div
                                className="mw-market-trace-list"
                                aria-label="Evidence in selected stage"
                            >
                                {traces
                                    .filter(
                                        (trace) =>
                                            trace.stage === (stage ?? -1),
                                    )
                                    .map((trace) => (
                                        <button
                                            type="button"
                                            key={trace.id}
                                            aria-pressed={
                                                trace.id === active?.id
                                            }
                                            onClick={() =>
                                                chooseTrace(trace.id)
                                            }
                                        >
                                            {trace.reason ?? trace.state}
                                        </button>
                                    ))}
                            </div>
                        )}
                        <nav
                            className="mw-context-nav"
                            aria-label="Other evidence views"
                        >
                            <a href="#nasdaq-conditional-demo">
                                Conditional Demo
                            </a>
                            <a href="#strategy-lab-observation">
                                Session observation
                            </a>
                            <a href="#nasdaq-historical-demo">
                                Historical workspace
                            </a>
                        </nav>
                    </aside>
                </div>
            </section>
        </>
    );
}
