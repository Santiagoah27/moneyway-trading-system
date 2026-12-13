import { useState, type KeyboardEvent } from "react";
import {
    Fields,
    Heading,
    Mast,
    PanelState,
    type PortfolioHeading,
} from "../../portfolio/PortfolioPresentation";
import type { NasdaqHistoricalReport } from "../../types/nasdaqHistoricalDemo";
import type { StrategyDefinition } from "../../types/strategyDefinitions";
import type { Strategy } from "./researchRead";

export type ResearchRun = {
    id: string;
    strategy: Strategy;
    version: string;
    candidate: string;
    dataset: string;
    period: string;
    coverage: string;
    method: string;
    provenance: string;
    sessions?: number;
    eligible?: number;
    wins?: number;
    losses?: number;
    abstentions?: number;
    netR?: number;
    profitFactor?: number;
    drawdownR?: number;
    points?: readonly {
        id: string;
        date: string;
        cumulativeR: number;
        drawdownR?: number;
    }[];
};

function comparable(a: ResearchRun, b: ResearchRun) {
    return (
        a !== b &&
        a.strategy === b.strategy &&
        a.dataset === b.dataset &&
        a.period === b.period &&
        !!a.coverage &&
        a.coverage === b.coverage &&
        !!a.method &&
        a.method === b.method &&
        a.sessions !== undefined &&
        a.sessions === b.sessions
    );
}

const tabs = [
    "Dataset integrity",
    "Temporal admission",
    "Future-data protection",
    "Independent validation",
    "Evaluator coverage",
    "Diagnostics",
    "Research blockers",
] as const;
const number = (value?: number) =>
    value !== undefined && Number.isFinite(value)
        ? value.toLocaleString("en-US")
        : "Unavailable";
const rLabel = (value?: number) =>
    value !== undefined && Number.isFinite(value)
        ? `${number(value)} R`
        : "Unavailable";

export function Backtesting({
    strategy,
    definitions,
    report,
    message,
    runs = [],
    heading,
    titleId,
}: PortfolioHeading & {
    strategy: Strategy;
    definitions: readonly StrategyDefinition[];
    report?: NasdaqHistoricalReport;
    message?: string;
    runs?: readonly ResearchRun[];
}) {
    const [tab, setTab] = useState<(typeof tabs)[number]>("Dataset integrity");
    const [id, setId] = useState("");
    const [compared, setCompared] = useState("");
    const versions = [
        ...new Set([
            ...definitions.map(({ version }) => version),
            ...(report ? [report.strategyVersion] : []),
            ...runs.map(({ version }) => version),
        ]),
    ];
    const [version, setVersion] = useState("");
    const effective = version || report?.strategyVersion || versions[0] || "";
    const choices = runs.filter(
        (item) => item.strategy === strategy && item.version === effective,
    );
    const current = choices.find((item) => item.id === id) ?? choices[0];
    const canonical =
        report?.strategyVersion === effective ? report : undefined;
    const candidates = runs.filter(
        (item) => item.strategy === strategy && item !== current,
    );
    const comparison = candidates.find((item) => item.id === compared);
    const match =
        current && comparison && comparable(current, comparison)
            ? comparison
            : undefined;
    const frame = canonical?.selectedSessionLastFrame;
    const profiles = "#strategies/" + strategy;
    const catalog =
        canonical?.reportScope === "BoundedCanonicalDiagnostic"
            ? "Bounded canonical diagnostic"
            : "Configured historical report";
    function filterRuns(
        key: "candidate" | "dataset" | "period",
        label: string,
        fallback = "Unavailable",
    ) {
        const options = [...new Set(choices.map((item) => item[key]))];
        return (
            <label>
                {label}
                <select
                    value={current?.[key] ?? ""}
                    disabled={options.length < 2}
                    onChange={(event) => {
                        setId(
                            choices.find(
                                (item) => item[key] === event.target.value,
                            )?.id ?? "",
                        );
                        setCompared("");
                    }}
                >
                    {options.length ? (
                        options.map((value) => (
                            <option key={value}>{value}</option>
                        ))
                    ) : (
                        <option value="">{fallback}</option>
                    )}
                </select>
            </label>
        );
    }
    const audit: Record<
        (typeof tabs)[number],
        readonly (readonly [string, string | number | undefined])[]
    > = {
        "Dataset integrity": [
            ["Report SHA-256", canonical?.reportSha256],
            ["Dataset identity", current?.dataset],
            ["Provider", canonical?.providerId],
            ["Source", current?.provenance],
        ],
        "Temporal admission": [
            ["Admission record", undefined],
            ["Provider or modeled clock qualification", undefined],
        ],
        "Future-data protection": [
            ["Run audit", undefined],
            [
                "Published replay end (UTC)",
                canonical?.replayEndUtc ?? undefined,
            ],
        ],
        "Independent validation": [
            ["Independent validation record", undefined],
            ["Report validation field", canonical?.validation],
        ],
        "Evaluator coverage": [
            [
                "Selected frame required coverage",
                frame?.hasCompleteRequiredCoverage == null
                    ? undefined
                    : frame.hasCompleteRequiredCoverage
                      ? "Complete"
                      : "Incomplete",
            ],
            [
                "Missing required rules at frame",
                frame?.missingRequiredRuleIds.join(", ") || undefined,
            ],
            ["Required evaluator gap count for run", undefined],
        ],
        Diagnostics: [
            ["Evidence validation", canonical?.evidenceValidation],
            [
                "Input diagnostics",
                canonical?.inputDiagnosticCodes.join(", ") || undefined,
            ],
            [
                "Binding diagnostics",
                canonical?.bindingDiagnosticCodes.join(", ") || undefined,
            ],
        ],
        "Research blockers": [
            ["Published frame blocker", frame?.blockingRuleId ?? undefined],
            ["Blocking result", frame?.blockingResult ?? undefined],
            ["Reason", frame?.reason ?? undefined],
        ],
    };
    return (
        <>
            <Mast
                heading={heading}
                titleId={titleId}
                title="Backtesting"
                eyebrow="Research Workspace"
                label="Selected modeled result"
                value={rLabel(current?.netR)}
                context="Research Workspace · Historical runs are separate from portfolio performance"
                note={current?.method}
            />
            <div className="mw-portfolio-filters mw-mono">
                <label>
                    Strategy
                    <select
                        value={strategy}
                        onChange={(event) => {
                            location.hash =
                                "#backtesting/" + event.target.value;
                        }}
                    >
                        <option value="nasdaq">Nasdaq · US100</option>
                        <option value="forex">Forex · Planned</option>
                    </select>
                </label>
                <label>
                    Definition version
                    <select
                        value={effective}
                        disabled={!versions.length}
                        onChange={(e) => {
                            setVersion(e.target.value);
                            setCompared("");
                            setId("");
                        }}
                    >
                        {!versions.length && (
                            <option value="">Unavailable</option>
                        )}
                        {versions.map((row) => (
                            <option key={row}>{row}</option>
                        ))}
                    </select>
                </label>
                {filterRuns("candidate", "Candidate")}
                {filterRuns("dataset", "Dataset")}
                {filterRuns(
                    "period",
                    "Historical period",
                    canonical?.tradingDay,
                )}
                <label>
                    Existing run
                    <select
                        disabled={choices.length < 2}
                        value={current?.id ?? ""}
                        onChange={(e) => {
                            setId(e.target.value);
                            setCompared("");
                        }}
                    >
                        {choices.length ? (
                            choices.map((run) => (
                                <option key={run.id}>{run.id}</option>
                            ))
                        ) : (
                            <option value="">
                                {canonical ? catalog : "Unavailable"}
                            </option>
                        )}
                    </select>
                </label>
            </div>
            {message && !current && (
                <p
                    className="mw-portfolio-status"
                    role={message.includes("could not") ? "alert" : "status"}
                >
                    {message}
                </p>
            )}
            {(current?.sessions === 0 || canonical?.frameCount === 0) && (
                <p className="mw-portfolio-status" role="status">
                    The selected published result is empty.
                </p>
            )}
            {canonical && (
                <p className="mw-portfolio-status">
                    {catalog} · {canonical.strategyVersion} · {canonical.symbol}{" "}
                    · {canonical.providerId}
                </p>
            )}
            <div className="mw-portfolio-grid">
                <div>
                    <Heading aside={current ? "Modeled R" : undefined}>
                        Equity &amp; Drawdown
                    </Heading>
                    <OutcomeChart
                        key={current?.id}
                        run={current}
                        comparison={match}
                    />
                    {current && (
                        <p className="mw-portfolio-foot">
                            {current.dataset} · {current.period} · Coverage{" "}
                            {current.coverage} · {current.provenance}
                        </p>
                    )}
                </div>
                <div>
                    <Heading>Candidate Comparison</Heading>
                    {current && candidates.length ? (
                        <label className="mw-research-compare">
                            Compare with{" "}
                            <select
                                value={compared}
                                onChange={(e) => setCompared(e.target.value)}
                            >
                                <option value="">Select a run</option>
                                {candidates.map((item) => (
                                    <option key={item.id} value={item.id}>
                                        {item.candidate} · {item.version} ·{" "}
                                        {item.id}
                                    </option>
                                ))}
                            </select>
                        </label>
                    ) : (
                        <PanelState>
                            Comparable run evidence unavailable.
                        </PanelState>
                    )}
                    {comparison && (
                        <p className="mw-portfolio-foot">
                            {match
                                ? `Comparable scope · ${match.candidate} · ${rLabel(match.netR)}`
                                : `Incompatible comparison scope · ${comparison.dataset} · ${comparison.period} · ${comparison.coverage} · ${comparison.method}`}
                        </p>
                    )}
                    <Fields
                        rows={[
                            ["Evaluated sessions", number(current?.sessions)],
                            [
                                "Eligible observations",
                                number(current?.eligible),
                            ],
                            [
                                "Published report frames",
                                number(canonical?.frameCount),
                            ],
                            [
                                "Selected session frames",
                                number(
                                    canonical?.navigation?.sessionFrameCount,
                                ),
                            ],
                            ["Hypothetical wins", number(current?.wins)],
                            ["Hypothetical losses", number(current?.losses)],
                            ["Abstentions", number(current?.abstentions)],
                            ["Modeled result", rLabel(current?.netR)],
                            ["Profit factor", number(current?.profitFactor)],
                            ["Maximum drawdown", rLabel(current?.drawdownR)],
                            ["Currency and costs", undefined],
                        ]}
                    />
                </div>
            </div>
            <Heading aside="Published provenance">Research Evidence</Heading>
            <nav
                className="mw-strategy-context mw-research-tabs"
                aria-label="Research evidence"
            >
                {tabs.map((item) => (
                    <button
                        type="button"
                        key={item}
                        aria-pressed={tab === item}
                        onClick={() => setTab(item)}
                    >
                        {item}
                    </button>
                ))}
            </nav>
            <h3 className="mw-research-audit-title">{tab}</h3>
            <Fields rows={audit[tab]} />
            <nav className="mw-context-nav" aria-label="Research references">
                <a href={profiles + "/coverage"}>Evaluator coverage source</a>
                <a href={profiles + "/unresolved"}>Specification blockers</a>
                {strategy === "nasdaq" && (
                    <a href="#nasdaq-historical-demo">
                        Existing historical workspace
                    </a>
                )}
            </nav>
        </>
    );
}

function OutcomeChart({
    run,
    comparison,
}: {
    run?: ResearchRun;
    comparison?: ResearchRun;
}) {
    const [position, setPosition] = useState(0);
    const points =
        run?.points?.filter(({ cumulativeR }) =>
            Number.isFinite(cumulativeR),
        ) ?? [];
    if (!points.length)
        return (
            <PanelState className="mw-portfolio-trace-empty">
                No published equity or cumulative R series.
            </PanelState>
        );
    const other =
        comparison?.points?.filter(({ cumulativeR }) =>
            Number.isFinite(cumulativeR),
        ) ?? [];
    const values = [...points, ...other].map(({ cumulativeR }) => cumulativeR);
    const low = Math.min(...values);
    const span = Math.max(...values) - low;
    const floor = Math.min(
        -0.01,
        ...points.map(({ drawdownR }) =>
            typeof drawdownR === "number" && Number.isFinite(drawdownR)
                ? drawdownR
                : 0,
        ),
    );
    const x = (index: number) =>
        12 + (index / Math.max(1, points.length - 1)) * 976;
    const y = (value: number) =>
        span ? 165 - ((value - low) / span) * 145 : 90;
    const current = points[position] ?? points[0];
    const aligned =
        other.length === points.length &&
        other.every((point, index) => point.date === points[index].date);
    function inspect(event: KeyboardEvent) {
        const keys: Record<string, number> = {
            Home: 0,
            End: points.length - 1,
            ArrowLeft: position - 1,
            ArrowDown: position - 1,
            ArrowRight: position + 1,
            ArrowUp: position + 1,
        };
        if (!Object.hasOwn(keys, event.key)) return;
        event.preventDefault();
        setPosition(Math.max(0, Math.min(keys[event.key], points.length - 1)));
    }
    return (
        <>
            <p className="mw-portfolio-quote">
                {current.date} · Cumulative {rLabel(current.cumulativeR)} ·
                Drawdown {rLabel(current.drawdownR)}
            </p>
            <div
                className="mw-portfolio-trace"
                tabIndex={0}
                role="slider"
                aria-label="Modeled outcome observation"
                aria-valuemin={1}
                aria-valuemax={points.length}
                aria-valuenow={position + 1}
                aria-valuetext={`${current.date} · ${rLabel(current.cumulativeR)}`}
                onKeyDown={inspect}
                onPointerMove={(event) => {
                    const bounds = event.currentTarget.getBoundingClientRect();
                    if (bounds.width)
                        setPosition(
                            Math.max(
                                0,
                                Math.min(
                                    points.length - 1,
                                    Math.round(
                                        ((event.clientX - bounds.left) /
                                            bounds.width) *
                                            (points.length - 1),
                                    ),
                                ),
                            ),
                        );
                }}
            >
                <svg
                    viewBox="0 0 1000 245"
                    preserveAspectRatio="none"
                    aria-hidden="true"
                >
                    <path
                        d="M12 20H988M12 90H988M12 165H988M12 185H988M12 230H988"
                        className="mw-portfolio-axis"
                    />
                    <polyline
                        points={points
                            .map(
                                (point, index) =>
                                    `${x(index)},${y(point.cumulativeR)}`,
                            )
                            .join(" ")}
                        className="mw-equity-line"
                    />
                    {aligned && (
                        <polyline
                            points={other
                                .map(
                                    (point, index) =>
                                        `${x(index)},${y(point.cumulativeR)}`,
                                )
                                .join(" ")}
                            className="mw-peak-line"
                        />
                    )}
                    {points.every(
                        ({ drawdownR }) =>
                            drawdownR !== undefined &&
                            Number.isFinite(drawdownR),
                    ) && (
                        <polyline
                            points={points
                                .map(
                                    (point, index) =>
                                        `${x(index)},${185 + (point.drawdownR! / floor) * 45}`,
                                )
                                .join(" ")}
                            className="mw-drawdown-line"
                        />
                    )}
                    <line
                        x1={x(position)}
                        x2={x(position)}
                        y1={12}
                        y2={230}
                        className="mw-portfolio-cursor"
                    />
                    <circle
                        cx={x(position)}
                        cy={y(current.cumulativeR)}
                        r={4}
                        className="mw-portfolio-dot"
                    />
                </svg>
            </div>
        </>
    );
}
