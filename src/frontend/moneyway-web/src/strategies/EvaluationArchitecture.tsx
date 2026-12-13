import {
    useId,
    useRef,
    useState,
    type CSSProperties,
    type KeyboardEvent,
} from "react";
import type { StrategyDefinition } from "../types/strategyDefinitions";
import {
    definitionStatus,
    sourceReplayEvidence,
    type Stage,
    type StrategyProfile,
} from "./strategyProfiles";

const laneHeight = 44;
const graphWidth = 1000;
const xStep = (profile: StrategyProfile) => graphWidth / profile.columns;
const nodeWidth = (profile: StrategyProfile) => xStep(profile) * 0.83;
const y = (row: number) => 29 + row * laneHeight;
const graphHeight = (profile: StrategyProfile) =>
    y(profile.stages.at(-1)!.row) + 31;

function GraphLines({
    profile,
    selected,
    miniature = false,
}: {
    profile: StrategyProfile;
    selected?: string;
    miniature?: boolean;
}) {
    const width = xStep(profile);
    return (
        <svg
            className="mw-strategy-edges"
            viewBox={`0 0 ${graphWidth} ${graphHeight(profile)}`}
            preserveAspectRatio="none"
            aria-hidden="true"
        >
            {Array.from(
                { length: profile.stages.at(-1)!.row + 1 },
                (_, index) => (
                    <path
                        className="mw-strategy-gridline"
                        key={index}
                        d={`M0 ${y(index) + 17}H1000`}
                    />
                ),
            )}
            {profile.edges.map(([a, b]) => {
                const from = profile.stages.find(({ id }) => id === a)!;
                const to = profile.stages.find(({ id }) => id === b)!;
                const start =
                    from.column * width +
                    10 +
                    (miniature ? 4 : nodeWidth(profile));
                const end = to.column * width + 10;
                const mid = miniature
                    ? (start + end) / 2
                    : start + (end - start) / 2;
                const branching =
                    to.alternative &&
                    profile.stages.find(({ alternative }) => alternative)
                        ?.id === b;
                return (
                    <g
                        key={a + b}
                        data-related={selected === a || selected === b}
                    >
                        <path
                            className="mw-strategy-connector"
                            d={`M${start} ${y(from.row)}H${mid}V${y(to.row)}H${end}`}
                        />
                        {branching && !miniature && (
                            <text
                                x={mid}
                                y={y(from.row) - 7}
                                textAnchor="middle"
                            >
                                OR
                            </text>
                        )}
                    </g>
                );
            })}
            {miniature &&
                profile.stages.map((stage) => (
                    <rect
                        key={stage.id}
                        x={stage.column * width + 6}
                        y={y(stage.row) - 4}
                        width="8"
                        height="8"
                    />
                ))}
        </svg>
    );
}

export function MiniArchitecture({ profile }: { profile: StrategyProfile }) {
    return <GraphLines profile={profile} miniature />;
}

export function EvaluationArchitecture({
    profile,
    definition,
}: {
    profile: StrategyProfile;
    definition?: StrategyDefinition;
}) {
    const [selected, setSelected] = useState(profile.stages[0].id);
    const title = useId();
    const description = useId();
    const controls = useRef(new Map<string, HTMLButtonElement>());
    const current =
        profile.stages.find(({ id }) => id === selected) ?? profile.stages[0];

    function navigate(event: KeyboardEvent<HTMLButtonElement>, stage: Stage) {
        const index = profile.stages.indexOf(stage);
        const destinations = {
            Home: 0,
            End: profile.stages.length - 1,
            ArrowLeft: index - 1,
            ArrowUp: index - 1,
            ArrowRight: index + 1,
            ArrowDown: index + 1,
        };
        if (!Object.hasOwn(destinations, event.key)) return;
        event.preventDefault();
        const next = Math.max(
            0,
            Math.min(
                profile.stages.length - 1,
                destinations[event.key as keyof typeof destinations],
            ),
        );
        setSelected(profile.stages[next].id);
        controls.current.get(profile.stages[next].id)?.focus();
    }

    return (
        <section className="mw-strategy-architecture" aria-labelledby={title}>
            <header className="mw-strategy-section-head">
                <h2 id={title}>Evaluation Architecture</h2>
                <span>Audited conceptual model</span>
            </header>
            <div
                className="mw-strategy-map"
                style={
                    {
                        "--diagram-height": graphHeight(profile) + "px",
                    } as CSSProperties
                }
            >
                <div className="mw-strategy-lanes" aria-hidden="true">
                    {profile.lanes.map(([label, row]) => (
                        <span key={label} style={{ top: y(row) + "px" }}>
                            {label}
                        </span>
                    ))}
                </div>
                <div
                    className="mw-strategy-flow"
                    role="group"
                    aria-label="Strategy stages in evaluation order"
                    aria-describedby={description}
                >
                    <GraphLines profile={profile} selected={selected} />
                    {profile.stages.map((stage) => {
                        const firstAlternative =
                            stage.alternative &&
                            stage ===
                                profile.stages.find(
                                    ({ alternative }) => alternative,
                                );
                        return (
                            <button
                                className="mw-strategy-node"
                                type="button"
                                key={stage.id}
                                data-branch={
                                    stage.alternative ? "or" : undefined
                                }
                                data-branch-start={firstAlternative}
                                aria-pressed={selected === stage.id}
                                style={
                                    {
                                        "--node-offset":
                                            (stage.column * xStep(profile) +
                                                10) /
                                                10 +
                                            "%",
                                        "--node-width":
                                            nodeWidth(profile) / 10 + "%",
                                        "--node-top": y(stage.row) - 20 + "px",
                                    } as CSSProperties
                                }
                                ref={(node) => {
                                    if (node)
                                        controls.current.set(stage.id, node);
                                    else controls.current.delete(stage.id);
                                }}
                                onClick={() => setSelected(stage.id)}
                                onKeyDown={(event) => navigate(event, stage)}
                            >
                                <span>
                                    {stage.frame}
                                    {stage.alternative && " · OR alternative"}
                                </span>
                                <strong>{stage.name}</strong>
                            </button>
                        );
                    })}
                </div>
            </div>
            <p className="mw-strategy-branch-note" id={description}>
                {profile.branches}
            </p>
            <div
                className="mw-strategy-inspector"
                aria-label="Stage Inspector"
                aria-live="polite"
            >
                <div>
                    <p className="mw-strategy-kicker">
                        Selected stage / {current.frame}
                    </p>
                    <h3>{current.name}</h3>
                </div>
                <div>
                    <p>{current.explanation}</p>
                    <p className="mw-strategy-source">
                        Audited source · docs/strategies/{profile.id}
                        /strategy-specification.md · {profile.version}
                    </p>
                    {current.ruleIds.map((id) => {
                        const rule = definition?.rules.find(
                            ({ ruleId }) => ruleId === id,
                        );
                        const replay = sourceReplayEvidence(id);
                        const metadata = (
                            <>
                                <strong>{id}</strong> · Definition{" "}
                                {rule
                                    ? definitionStatus(rule.definitionStatus)
                                    : "Unavailable"}
                                {rule &&
                                    ` · ${rule.isRequired ? "Required" : "Optional"} · ${rule.sourceReference}`}
                                {" · Source replay classification "}
                                {replay?.[0] ?? "Unavailable"}
                                {replay && " · " + replay[1]}
                            </>
                        );
                        return rule ? (
                            <details className="mw-strategy-source" key={id}>
                                <summary>{metadata}</summary>
                                <p>
                                    <strong>{rule.name}</strong> ·{" "}
                                    {rule.description}
                                </p>
                            </details>
                        ) : (
                            <p className="mw-strategy-source" key={id}>
                                {metadata}
                            </p>
                        );
                    })}
                    <p className="mw-strategy-source">
                        Runtime evidence for this definition and stage ·
                        Unavailable
                    </p>
                    {profile.id === "nasdaq" &&
                        ["take", "sc", "ifvg"].includes(current.id) && (
                            <a
                                className="mw-strategy-link"
                                href="#strategies/nasdaq/experiments"
                            >
                                Related Lifecycle V2 / V3 research →
                            </a>
                        )}
                </div>
            </div>
        </section>
    );
}
