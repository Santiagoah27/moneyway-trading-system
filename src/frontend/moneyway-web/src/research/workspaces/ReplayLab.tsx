import { useEffect, useState } from "react";
import { getNasdaqHistoricalReport } from "../../api/nasdaqHistoricalDemoApi";
import { CandlestickChart } from "../../market/CandlestickChart";
import {
    admittedCandles,
    frameLabel,
    frames,
    stages,
    type Candle,
    type Frame,
} from "../../market/marketEvidence";
import {
    Fields,
    Heading,
    Mast,
    PanelState,
    type PortfolioHeading,
} from "../../portfolio/PortfolioPresentation";
import type { NasdaqHistoricalReport } from "../../types/nasdaqHistoricalDemo";
import {
    useDisplayFormat,
    usePresentation,
} from "../../utilities/PresentationPreferences";
import {
    asOfSnapshot,
    sameRun,
    validStep,
    type ReplaySnapshot,
    type Strategy,
} from "./researchRead";

export function ReplayLab({
    api,
    report,
    message,
    strategy,
    snapshots = [],
    heading,
    titleId,
}: PortfolioHeading & {
    api: string;
    report?: NasdaqHistoricalReport;
    message?: string;
    strategy: Strategy;
    snapshots?: readonly ReplaySnapshot[];
}) {
    const format = useDisplayFormat();
    const first = report?.navigation?.firstStep;
    const last = report?.navigation?.lastStep;
    const initial = report?.selectedFrame ?? report?.selectedSessionLastFrame;
    const [position, setPosition] = useState(0);
    const [selection, setSelection] = useState<{ step: number }>();
    const request = selection?.step;
    const [loaded, setLoaded] = useState<NasdaqHistoricalReport>();
    const [failure, setFailure] = useState<number>();
    const [playing, setPlaying] = useState(false);
    const [speed, setSpeed] = useState(1);
    const [frame, setFrame] = useState<Frame>("M5");
    const linked =
        request === undefined
            ? report
            : loaded?.selectedFrame?.step === request
              ? loaded
              : undefined;
    const published = request === undefined ? initial : linked?.selectedFrame;
    const frameItem =
        published && report?.sessionId && report.strategyVersion
            ? {
                  session: report.sessionId,
                  version: report.strategyVersion,
                  asOf: published.asOfUtc,
                  rules: published.rules,
                  verdict: published.verdict,
                  diagnostic: published.snapshotDiagnostic,
              }
            : undefined;
    const snapshot = snapshots[position] ?? frameItem;
    const shown = snapshot && asOfSnapshot(snapshot);
    const nav = linked?.navigation;
    const step = published?.step;
    const prev = snapshots.length
        ? position > 0
            ? position - 1
            : undefined
        : validStep(nav?.previousStep) &&
            validStep(step) &&
            nav.previousStep < step
          ? nav.previousStep
          : undefined;
    const next = snapshots.length
        ? position < snapshots.length - 1
            ? position + 1
            : undefined
        : validStep(nav?.nextStep) && validStep(step) && nav.nextStep > step
          ? nav.nextStep
          : undefined;
    const reset = snapshots.length ? 0 : validStep(first) ? first : undefined;
    const loading = request !== undefined && !linked && failure !== request;

    useEffect(() => {
        if (request === undefined || !report) return;
        const controller = new AbortController();
        void getNasdaqHistoricalReport(api, controller.signal, {
            frameStep: request,
            reportSha256: report.reportSha256,
        })
            .then((cut) => {
                if (
                    !sameRun(report, cut) ||
                    cut.selectedFrame?.step !== request ||
                    cut.navigation?.selectedStep !== request
                )
                    throw new Error("Frame identity mismatch");
                if (!controller.signal.aborted) setLoaded(cut);
            })
            .catch(() => {
                if (!controller.signal.aborted) {
                    setFailure(request);
                    setPlaying(false);
                }
            });
        return () => controller.abort();
    }, [api, report, request, selection]);

    useEffect(() => {
        if (!playing || loading || next === undefined) return;
        const timer = window.setTimeout(() => {
            if (snapshots.length) setPosition(next);
            else {
                setFailure(undefined);
                setLoaded(undefined);
                setSelection({ step: next });
            }
        }, 1000 / speed);
        return () => window.clearTimeout(timer);
    }, [playing, loading, next, speed, snapshots.length]);

    function move(index: number | undefined) {
        if (index === undefined) return;
        setPlaying(false);
        if (snapshots.length) setPosition(index);
        else if (index !== step || failure !== undefined) {
            setFailure(undefined);
            setLoaded(undefined);
            setSelection({ step: index });
        }
    }

    return (
        <>
            <Mast
                heading={heading}
                titleId={titleId}
                title="Replay Lab"
                eyebrow="Research Workspace"
                label={"As-of time · " + format.label}
                value={
                    shown && snapshot
                        ? format.clock(snapshot.asOf)
                        : "Unavailable"
                }
                note={shown ? snapshot?.asOf : undefined}
                context={
                    snapshot
                        ? `${snapshot.session} · ${snapshot.version} · Historical observation`
                        : "Synchronized historical observation"
                }
            />
            <div className="mw-portfolio-filters mw-mono mw-replay-transport">
                <label>
                    Session
                    <select disabled aria-label="Session">
                        <option>
                            {snapshot?.session ??
                                report?.sessionId ??
                                "Unavailable"}
                        </option>
                    </select>
                </label>
                <button
                    type="button"
                    disabled={reset === undefined || loading}
                    onClick={() => move(reset)}
                >
                    Reset
                </button>
                <button
                    type="button"
                    disabled={prev === undefined || loading}
                    onClick={() => move(prev)}
                >
                    Previous
                </button>
                <button
                    type="button"
                    disabled={next === undefined && !(playing && loading)}
                    onClick={() => setPlaying(!playing)}
                >
                    {playing && (loading || next !== undefined)
                        ? "Pause"
                        : "Play"}
                </button>
                <button
                    type="button"
                    disabled={next === undefined || loading}
                    onClick={() => move(next)}
                >
                    Next
                </button>
                <label>
                    Speed
                    <select
                        disabled={!snapshot}
                        value={speed}
                        onChange={(e) => setSpeed(Number(e.target.value))}
                    >
                        {[1, 2, 4, 8].map((value) => (
                            <option key={value} value={value}>
                                {value}×
                            </option>
                        ))}
                    </select>
                </label>
                <span className="mw-replay-verdict">
                    Current Verdict{" "}
                    <strong>
                        {(shown && snapshot?.verdict) || "Unavailable"}
                    </strong>
                </span>
            </div>
            <div className="mw-replay-timeline">
                <input
                    type="range"
                    aria-label="Replay timeline"
                    min={0}
                    max={Math.max(1, snapshots.length - 1)}
                    value={position}
                    disabled={snapshots.length < 2}
                    aria-valuetext={shown ? snapshot?.asOf : "Unavailable"}
                    onChange={(e) => move(Number(e.target.value))}
                />
                <p>
                    {snapshots.length
                        ? `Snapshot ${position + 1} of ${snapshots.length}`
                        : step
                          ? `Published frame ${step}${last ? ` · Last ${last}` : ""} · Navigate by linked frames`
                          : "Replay position unavailable"}
                </p>
            </div>
            {loading && (
                <p role="status" className="mw-portfolio-status">
                    Loading the exact published frame…
                </p>
            )}
            {failure !== undefined && failure === request && (
                <p role="alert" className="mw-portfolio-status">
                    The requested frame could not be verified against this
                    report.
                </p>
            )}
            {!snapshot && !loading && failure === undefined && (
                <p className="mw-portfolio-status" role="status">
                    {message ?? "No published frame is available."}
                </p>
            )}
            <ReplayCut
                key={`${snapshot?.session}/${snapshot?.asOf}/${step ?? position}`}
                snapshot={snapshot}
                strategy={strategy}
                frame={frame}
                chooseFrame={setFrame}
            />
        </>
    );
}

function ReplayCut({
    snapshot,
    strategy,
    frame,
    chooseFrame,
}: {
    snapshot?: ReplaySnapshot;
    strategy: Strategy;
    frame: Frame;
    chooseFrame: (frame: Frame) => void;
}) {
    const format = useDisplayFormat();
    const [active, setActive] = useState<string>();
    const [target, setTarget] = useState<{ candle: Candle }>();
    const shown = snapshot && asOfSnapshot(snapshot);
    const view = shown?.view ?? null;
    const selected = shown?.traces.find(({ id }) => id === active);
    const matches =
        selected?.candleId && view
            ? frames
                  .flatMap((item) => admittedCandles(view, item) ?? [])
                  .filter(({ id }) => id === selected.candleId)
            : [];
    return (
        <>
            <div className="mw-replay-charts">
                <div className="mw-replay-main-chart">
                    <Heading aside={shown ? snapshot?.asOf : undefined}>
                        Closed candles
                    </Heading>
                    <CandlestickChart
                        key={frame}
                        view={view}
                        initialTimeframe={frame}
                        candidate={shown?.candidate}
                        state={
                            view
                                ? "Published closed series"
                                : "No admissible closed OHLC series at this cut"
                        }
                        target={target}
                        onEvidence={setActive}
                        onTimeframe={(item) => {
                            setTarget(undefined);
                            chooseFrame(item);
                        }}
                    />
                </div>
                <div
                    className="mw-replay-previews"
                    aria-label="Synchronized timeframes"
                >
                    {frames
                        .filter((item) => item !== frame)
                        .map((item) => {
                            const candles = view && admittedCandles(view, item);
                            const last = candles && candles.at(-1);
                            return (
                                <button
                                    type="button"
                                    key={item}
                                    disabled={!last}
                                    aria-pressed={item === frame}
                                    onClick={() => {
                                        setTarget(undefined);
                                        chooseFrame(item);
                                    }}
                                >
                                    <span>{frameLabel[item]}</span>
                                    <small>
                                        {last
                                            ? `Closed ${format.clock(last.closed)} · C ${format.price(last.close)}`
                                            : "Unavailable"}
                                    </small>
                                    {candles && candles.length > 0 && (
                                        <MiniCandles
                                            candles={candles.slice(-18)}
                                        />
                                    )}
                                </button>
                            );
                        })}
                </div>
            </div>
            <div className="mw-portfolio-grid">
                <div>
                    <Heading>Decision DNA</Heading>
                    {strategy === "nasdaq" && (
                        <div className="mw-replay-dna">
                            {stages.map(({ name, frame: tf }, index) => {
                                const trace = shown?.traces.findLast(
                                    ({ stage }) => stage === index,
                                );
                                return (
                                    <button
                                        type="button"
                                        key={name}
                                        disabled={!trace}
                                        aria-pressed={
                                            !!trace && active === trace.id
                                        }
                                        onClick={() =>
                                            trace && setActive(trace.id)
                                        }
                                    >
                                        <small>{tf}</small>
                                        <strong>{name}</strong>
                                        <span>
                                            {trace?.state ?? "Unavailable"}
                                        </span>
                                    </button>
                                );
                            })}
                        </div>
                    )}
                    {shown?.rules.length ? (
                        <Fields
                            rows={shown.rules.map((rule) => [
                                rule.ruleId,
                                `${rule.result} · ${rule.evaluatedAtUtc}${rule.evidenceId ? ` · ${rule.evidenceId}` : ""}`,
                            ])}
                        />
                    ) : (
                        <PanelState>
                            Canonical rule results unavailable.
                        </PanelState>
                    )}
                    <p className="mw-portfolio-foot">
                        {shown?.operation ? (
                            <a
                                className="mw-portfolio-link"
                                href={`#operations/${shown.operation.id}`}
                            >
                                Open operation {shown.operation.id}
                                {shown.operation.outcome &&
                                    ` · ${shown.operation.outcome}`}
                            </a>
                        ) : (
                            "Operation detail unavailable at this cut."
                        )}
                    </p>
                </div>
                <div>
                    <Heading>Evidence Trace</Heading>
                    {snapshot?.diagnostic && shown && (
                        <p className="mw-portfolio-foot">
                            {snapshot.diagnostic}
                        </p>
                    )}
                    {shown?.traces.length ? (
                        shown.traces.map((trace) => (
                            <button
                                className="mw-replay-evidence"
                                type="button"
                                key={trace.id}
                                aria-pressed={active === trace.id}
                                onClick={() => setActive(trace.id)}
                            >
                                <strong>{trace.reason ?? trace.state}</strong>
                                <small>
                                    {trace.publishedId ?? trace.id} · Available{" "}
                                    {trace.available}
                                </small>
                            </button>
                        ))
                    ) : (
                        <PanelState>
                            Linked chart evidence unavailable.
                        </PanelState>
                    )}
                    {selected && (
                        <button
                            type="button"
                            className="mw-replay-evidence"
                            disabled={matches.length !== 1}
                            onClick={() => {
                                if (matches.length === 1) {
                                    chooseFrame(matches[0].frame);
                                    setTarget({ candle: matches[0] });
                                }
                            }}
                        >
                            {matches.length === 1
                                ? "Inspect closed candle"
                                : "Exact candle anchor unavailable"}
                        </button>
                    )}
                </div>
            </div>
        </>
    );
}

function MiniCandles({ candles }: { candles: readonly Candle[] }) {
    const { values } = usePresentation();
    const low = Math.min(...candles.map((candle) => candle.low));
    const high = Math.max(...candles.map((candle) => candle.high));
    const y = (value: number) =>
        high === low ? 18 : 32 - ((value - low) / (high - low)) * 28;
    const width = 180 / candles.length;
    return (
        <svg viewBox="0 0 180 36" preserveAspectRatio="none" aria-hidden="true">
            {candles.map((candle, index) => {
                const x = (index + 0.5) * width;
                return (
                    <g
                        key={candle.id}
                        data-down={candle.close < candle.open}
                        data-outline={
                            candle.close < candle.open
                                ? values.bearish === "outline"
                                : candle.close > candle.open &&
                                  values.bullish === "outline"
                        }
                    >
                        <line
                            x1={x}
                            x2={x}
                            y1={y(candle.high)}
                            y2={y(candle.low)}
                        />
                        <rect
                            x={x - width / 4}
                            width={width / 2}
                            y={Math.min(y(candle.open), y(candle.close))}
                            height={Math.max(
                                1,
                                Math.abs(y(candle.open) - y(candle.close)),
                            )}
                        />
                    </g>
                );
            })}
        </svg>
    );
}
