import type { PortfolioHeading } from "../../portfolio/PortfolioPresentation";
import { Backtesting, type ResearchRun } from "./Backtesting";
import { ReplayLab } from "./ReplayLab";
import {
    researchRoute,
    useResearchDefinitions,
    useResearchReport,
    type ReplaySnapshot,
} from "./researchRead";
import "./ResearchWorkspace.css";

export function ResearchWorkspace({
    route,
    api,
    heading,
    titleId,
    runs,
    snapshots,
}: PortfolioHeading & {
    route: string;
    api: string;
    runs?: readonly ResearchRun[];
    snapshots?: readonly ReplaySnapshot[];
}) {
    const selected = researchRoute(route);
    if (!selected)
        return (
            <>
                <h1 ref={heading} tabIndex={-1} id={titleId}>
                    Research workspace unavailable
                </h1>
                <p>
                    The requested route does not identify a supported strategy.
                </p>
                <a href="#strategies">Return to Strategy Library</a>
            </>
        );
    return (
        <ResearchView
            key={selected.mode + "/" + selected.strategy}
            {...selected}
            api={api}
            heading={heading}
            titleId={titleId}
            runs={runs}
            snapshots={snapshots}
        />
    );
}

function ResearchView({
    mode,
    strategy,
    api,
    heading,
    titleId,
    runs,
    snapshots,
}: PortfolioHeading &
    NonNullable<ReturnType<typeof researchRoute>> & {
        api: string;
        runs?: readonly ResearchRun[];
        snapshots?: readonly ReplaySnapshot[];
    }) {
    const definitions = useResearchDefinitions(api, strategy);
    const read = useResearchReport(api, strategy);
    const report = read.status === "ready" ? read.report : undefined;
    const message = read.status !== "ready" ? read.message : undefined;
    return (
        <>
            <nav
                className="mw-portfolio-nav mw-mono"
                aria-label="Research workspace"
            >
                <a href={`#strategies/${strategy}`}>Strategy Profile</a>
                <a
                    href={`#backtesting/${strategy}`}
                    aria-current={mode === "backtesting" ? "page" : undefined}
                >
                    Backtesting
                </a>
                <a
                    href={`#replay/${strategy}`}
                    aria-current={mode === "replay" ? "page" : undefined}
                >
                    Replay Lab
                </a>
                <a href={`#strategies/${strategy}/experiments`}>Experiments</a>
            </nav>
            {mode === "backtesting" ? (
                <Backtesting
                    strategy={strategy}
                    definitions={definitions}
                    report={report}
                    message={message}
                    heading={heading}
                    titleId={titleId}
                    runs={runs}
                />
            ) : (
                <ReplayLab
                    strategy={strategy}
                    api={api}
                    report={report}
                    message={message}
                    heading={heading}
                    titleId={titleId}
                    snapshots={snapshots}
                />
            )}
            {strategy === "nasdaq" && (
                <nav
                    className="mw-context-nav"
                    aria-label="Existing read tools"
                >
                    <a href="#nasdaq-historical-demo">
                        Historical workspace and native receipt cuts
                    </a>
                    <a href="#strategy-lab">Strategy Lab</a>
                </nav>
            )}
        </>
    );
}
