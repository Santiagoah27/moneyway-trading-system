import type { ReactNode } from "react";
import { useConditionalDemo } from "../api/useConditionalDemo";
import { useDisplayFormat } from "../utilities/PresentationPreferences";
import { Capital } from "./Capital";
import {
    entryWindowAt,
    projectObservation,
    unavailableEvidence,
} from "./observation";
import "./Overview.css";

type Observation = ReturnType<typeof projectObservation>;
const dialTicks = Array.from({ length: 60 }, (_, index) => index);

function Timestamp({ value }: { value?: string | null }) {
    const format = useDisplayFormat();
    return value ? (
        <time dateTime={value}>
            {format.time(value)} {format.label}
        </time>
    ) : (
        "Unavailable"
    );
}

function SessionOrbit({ observation }: { observation: Observation }) {
    const format = useDisplayFormat();
    const close = observation?.candle?.nominal_close;
    const window =
        close && observation ? entryWindowAt(close, observation.session) : null;
    return (
        <div className="mw-session-orbit">
            <h2 className="mw-overview-label mw-label">Session Orbit</h2>
            <div className="mw-orbit-body">
                <div className="mw-dial">
                    <svg viewBox="0 0 304 304" aria-hidden="true">
                        {dialTicks.map((tick) => (
                            <line
                                key={tick}
                                x1="152"
                                x2="152"
                                y1="4"
                                y2={tick % 5 === 0 ? 19 : 14}
                                transform={`rotate(${tick * 6} 152 152)`}
                                className={
                                    tick % 5 === 0
                                        ? "mw-dial-major"
                                        : "mw-dial-tick"
                                }
                            />
                        ))}
                        {window && window.progress > 0 && (
                            <circle
                                className="mw-dial-progress"
                                cx="152"
                                cy="152"
                                r="144"
                                pathLength="100"
                                transform="rotate(-90 152 152)"
                                strokeDasharray={`${window.progress * 75} 100`}
                            />
                        )}
                        <path
                            className="mw-dial-markers"
                            d="M152 4V22 M300 152H282 M152 300V282 M4 152H22"
                        />
                    </svg>
                    <div className="mw-dial-reading">
                        <p className="mw-label">
                            Nasdaq
                            <br />
                            {observation?.instrument ?? "US100"}
                        </p>
                        <div
                            className="mw-dial-clock"
                            data-unavailable={!close}
                        >
                            {close ? (
                                <time
                                    dateTime={close}
                                    aria-label={
                                        format.time(close) +
                                        " " +
                                        format.label +
                                        " modeled market close"
                                    }
                                >
                                    {format.clock(close)}
                                </time>
                            ) : (
                                "Unavailable"
                            )}
                        </div>
                        <p className="mw-dial-caption mw-label">
                            Last modeled close
                        </p>
                    </div>
                </div>
                <dl className="mw-session-times mw-mono">
                    <div>
                        <dt>Preparation</dt>
                        <dd>08:00</dd>
                    </div>
                    <div>
                        <dt>Conditional window</dt>
                        <dd className="mw-window">08:30 – 11:30</dd>
                    </div>
                    <div>
                        <dt>Scheduled time left at cut</dt>
                        <dd>
                            {window?.remainingMinutes != null
                                ? `${window.remainingMinutes} min`
                                : "Unavailable"}
                        </dd>
                    </div>
                    <div>
                        <dt>Observed session</dt>
                        <dd>
                            {observation ? (
                                <time dateTime={observation.session}>
                                    {observation.session}
                                </time>
                            ) : (
                                "Unavailable"
                            )}
                        </dd>
                    </div>
                </dl>
            </div>
        </div>
    );
}

const verdictLabels = {
    ready: "Ready",
    wait: "Wait",
    no_trade: "No trade",
    human_validation_required: "Human validation required",
    data_unavailable: "Data unavailable",
} as const;

export function CurrentVerdict({
    verdict,
    evaluatedAt,
    children,
}: {
    verdict?: keyof typeof verdictLabels;
    evaluatedAt?: string;
    children?: ReactNode;
}) {
    return (
        <div className="mw-current-verdict">
            <h2 className="mw-label mw-overview-label">Current Verdict</h2>
            <p className="mw-verdict-value mw-mono" data-verdict={verdict}>
                {verdict ? verdictLabels[verdict] : "Unavailable"}
                {verdict === "wait" && <span aria-hidden="true">_</span>}
            </p>
            {verdict ? (
                <p>
                    <Timestamp value={evaluatedAt} />
                </p>
            ) : (
                <p>No verified verdict at this cut.</p>
            )}
            {children}
        </div>
    );
}

function DecisionSummary({ observation }: { observation: Observation }) {
    const format = useDisplayFormat();
    const evidence = observation?.evidence ?? unavailableEvidence;
    return (
        <ol
            className="mw-evidence-summary"
            aria-label="Conditional decision evidence"
        >
            {evidence.map(({ label, lanes }) => (
                <li key={label}>
                    <span className="mw-evidence-mark" aria-hidden="true" />
                    <div>
                        <strong className="mw-label">{label}</strong>
                        {lanes.length ? (
                            lanes.map((lane) => (
                                <p key={lane.label}>
                                    {lane.label} · {lane.text}
                                    {lane.at && (
                                        <>
                                            {" "}
                                            ·{" "}
                                            <time dateTime={lane.at}>
                                                {format.clock(lane.at)}
                                            </time>
                                        </>
                                    )}
                                </p>
                            ))
                        ) : (
                            <p>Unavailable</p>
                        )}
                    </div>
                </li>
            ))}
        </ol>
    );
}

function StrategyStrip() {
    return (
        <section
            className="mw-strategy-strip"
            aria-labelledby="mw-overview-strategies"
        >
            <h2
                id="mw-overview-strategies"
                className="mw-overview-label mw-label"
            >
                Strategies
            </h2>
            <a
                href="#strategies/nasdaq"
                className="mw-overview-strategy mw-mono"
                data-selected="true"
            >
                <svg viewBox="0 0 52 59" aria-hidden="true">
                    <path
                        d="M10 9v47M26 6v43M42 2v39"
                        stroke="currentColor"
                        strokeWidth="1.5"
                    />
                    <path
                        d="M5 23h10v24H5zm16-7h10v25H21zm16-6h10v23H37z"
                        fill="currentColor"
                    />
                </svg>
                <span>
                    <strong>Nasdaq · US100</strong>
                    <small>In observation</small>
                </span>
                <span className="mw-strategy-pill">Selected</span>
            </a>
            <a
                href="#strategies/forex"
                className="mw-overview-strategy mw-mono"
            >
                <svg viewBox="0 0 76 32" fill="none" aria-hidden="true">
                    <path
                        d="M1 28 17 9q8-9 16 0l10 11q8 9 16 0L75 3"
                        stroke="currentColor"
                        strokeWidth="2.2"
                    />
                    <path
                        d="m12 25 7-7q8-8 16 0l9-10q6-7 14 0l9-10q6-7 13-1"
                        stroke="currentColor"
                        strokeOpacity=".6"
                    />
                </svg>
                <span>
                    <strong>Forex</strong>
                    <small>Multi-timeframe</small>
                </span>
                <span className="mw-strategy-pill">Planned</span>
            </a>
        </section>
    );
}

export function Overview({ apiBaseUrl }: { apiBaseUrl: string }) {
    const { report, status } = useConditionalDemo(apiBaseUrl, true);
    const observation = projectObservation(report);
    const statusText =
        status === "loading"
            ? "Loading observation…"
            : status === "missing"
              ? "No observation report published."
              : status === "error"
                ? "Observation report could not be loaded."
                : observation
                  ? ""
                  : "Observation unavailable.";
    return (
        <>
            <div className="mw-overview-grid">
                <Capital snapshot={null} history={{ status: "unavailable" }} />
                <section className="mw-observation">
                    <SessionOrbit observation={observation} />
                    <div className="mw-verdict-evidence">
                        <CurrentVerdict>
                            <div className="mw-observation-source mw-mono">
                                <p role="status">
                                    {statusText}
                                    {statusText &&
                                        observation &&
                                        " Showing the last available report."}
                                </p>
                                {observation && (
                                    <>
                                        <p>
                                            Conditional research · Modeled OHLC
                                        </p>
                                        <p>
                                            Receipt{" "}
                                            <span
                                                title={
                                                    observation.boundary
                                                        .record_sha256
                                                }
                                            >
                                                #{observation.boundary.sequence}
                                            </span>
                                            {" · Discovered "}
                                            <Timestamp
                                                value={observation.discovered}
                                            />
                                        </p>
                                        <details className="mw-observation-details">
                                            <summary>
                                                Observation details
                                            </summary>
                                            <p>
                                                Modeled cut{" "}
                                                <Timestamp
                                                    value={
                                                        observation.evaluationCut
                                                    }
                                                />
                                                {" · Preparation discovered "}
                                                <Timestamp
                                                    value={
                                                        observation.preparation
                                                    }
                                                />
                                            </p>
                                            {observation.candidates.length >
                                                0 && (
                                                <p>
                                                    {observation.candidates
                                                        .map(
                                                            ({
                                                                label,
                                                                version,
                                                            }) =>
                                                                label +
                                                                (version
                                                                    ? " / " +
                                                                      version
                                                                    : ""),
                                                        )
                                                        .join(" · ")}
                                                </p>
                                            )}
                                            <nav
                                                className="mw-context-nav"
                                                aria-label="Research views"
                                            >
                                                <a href="#strategy-lab-observation">
                                                    Session observation
                                                </a>
                                                <a href="#">
                                                    Existing workspace
                                                </a>
                                            </nav>
                                        </details>
                                        {observation.diagnostics.map(
                                            (diagnostic) => (
                                                <p key={diagnostic}>
                                                    {diagnostic}
                                                </p>
                                            ),
                                        )}
                                    </>
                                )}
                                <nav
                                    className="mw-context-nav"
                                    aria-label="Observation details"
                                >
                                    <a href="#nasdaq-conditional-demo">
                                        Open Nasdaq Demo
                                    </a>
                                </nav>
                            </div>
                        </CurrentVerdict>
                        <DecisionSummary observation={observation} />
                    </div>
                </section>
            </div>
            <StrategyStrip />
        </>
    );
}
