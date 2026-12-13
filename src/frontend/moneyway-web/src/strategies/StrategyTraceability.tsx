import { useEffect, useRef } from "react";
import { useConditionalDemo } from "../api/useConditionalDemo";
import {
    admittedTraces,
    marketReceiptIdentity,
    projectMarketReport,
} from "../market/marketEvidence";
import { Fields } from "../portfolio/PortfolioPresentation";
import type { StrategyDefinition } from "../types/strategyDefinitions";
import {
    experiments,
    sourceReplayEvidence,
    traceTabs,
    type StrategyProfile,
    type TraceTab,
} from "./strategyProfiles";

const auditTabs = [
    "rules",
    "unresolved",
    "coverage",
    "versions",
    "validation",
] as const;
const tools = ["backtesting", "replay", "experiments"] as const;

export function StrategyTraceability({
    profile,
    tab,
    definition,
    apiBaseUrl,
}: {
    profile: StrategyProfile;
    tab: TraceTab;
    definition?: StrategyDefinition;
    apiBaseUrl: string;
}) {
    const heading = useRef<HTMLHeadingElement>(null);
    const previous = useRef(tab);
    useEffect(() => {
        if (previous.current !== tab) heading.current?.focus();
        previous.current = tab;
    }, [tab]);
    const base = "#strategies/" + profile.id;
    const link = (key: TraceTab) => (
        <a
            key={key}
            href={
                key === "backtesting" || key === "replay"
                    ? `#${key}/${profile.id}`
                    : key === "rules"
                      ? base
                      : base + "/" + key
            }
            aria-current={tab === key ? "page" : undefined}
        >
            {traceTabs[key]}
        </a>
    );

    return (
        <section
            className="mw-strategy-trace"
            aria-labelledby="mw-strategy-trace"
        >
            <header className="mw-strategy-section-head">
                <h2 id="mw-strategy-trace">Research &amp; Traceability</h2>
                <span>Definition · Implementation · Evidence</span>
            </header>
            <div className="mw-strategy-tabs">
                <nav aria-label="Strategy research views">
                    {auditTabs.map(link)}
                </nav>
                <nav aria-label="Strategy tools">{tools.map(link)}</nav>
            </div>
            <h3 ref={heading} tabIndex={-1}>
                {traceTabs[tab]}
            </h3>
            <TraceContent
                profile={profile}
                tab={tab}
                definition={definition}
                apiBaseUrl={apiBaseUrl}
            />
        </section>
    );
}

function TraceContent({
    profile,
    tab,
    definition,
    apiBaseUrl,
}: {
    profile: StrategyProfile;
    tab: TraceTab;
    definition?: StrategyDefinition;
    apiBaseUrl: string;
}) {
    switch (tab) {
        case "rules":
            return (
                <>
                    <p>
                        Strategy concepts confirmed by human review.
                        Deterministic algorithm definitions have their own scope
                        and evidence.
                    </p>
                    <Fields rows={profile.confirmed} />
                </>
            );
        case "unresolved":
            return (
                <>
                    <Fields rows={profile.unresolved} />
                    <p>
                        Research candidates use separately documented
                        assumptions and require independent validation before
                        any promotion.
                    </p>
                </>
            );
        case "coverage": {
            const ids = [
                ...new Set(profile.stages.flatMap(({ ruleIds }) => ruleIds)),
            ];
            return (
                <>
                    <p>
                        Deployed evaluator coverage · Unavailable. The read API
                        supplies definitions. The source registry and
                        declarations provide the rule-level evidence below.
                    </p>
                    <Fields
                        rows={ids.flatMap((id) => {
                            const evidence = sourceReplayEvidence(id);
                            return evidence
                                ? [[id, evidence.join(" · ")] as const]
                                : [];
                        })}
                    />
                    <p className="mw-strategy-source">
                        Source · MoneyWayReplayRuleEvaluators and
                        MoneyWayReplayEvaluationCapabilityDeclarations ·{" "}
                        {profile.version}
                    </p>
                </>
            );
        }
        case "versions":
            return (
                <>
                    <p>
                        Candidate version → independent backtest → human
                        approval → activation. ACTIVE versions are immutable.
                    </p>
                    <Fields
                        rows={[
                            ["Strategy identity", definition?.strategyId],
                            ["Definition version", definition?.version],
                            [
                                "Definition source",
                                definition?.specificationReference,
                            ],
                            ["Activation record", "Unavailable"],
                            ["Human approval record", "Unavailable"],
                        ]}
                    />
                </>
            );
        case "validation":
            return (
                <>
                    <p>
                        Independent historical validation · Unavailable. A
                        validation record requires an exact version, admitted
                        dataset, temporal cutoff, run status and provenance.
                    </p>
                    <Fields
                        rows={[
                            ["Dataset and scope", "Unavailable"],
                            ["Canonical validation run", "Unavailable"],
                            ["Operational qualification", "Unavailable"],
                        ]}
                    />
                    <a className="mw-strategy-link" href="#performance">
                        Open Performance Analytics →
                    </a>
                </>
            );
        case "backtesting":
            return (
                <>
                    <p>
                        Inspect the configured historical report and its
                        provenance.
                    </p>
                    <a
                        className="mw-strategy-link"
                        href={"#backtesting/" + profile.id}
                    >
                        Open Backtesting →
                    </a>
                    {profile.id === "nasdaq" && (
                        <a
                            className="mw-strategy-link"
                            href="#strategy-lab-integrated-review"
                        >
                            Open existing integrated research review →
                        </a>
                    )}
                </>
            );
        case "replay":
            return (
                <>
                    <p>
                        Replay uses published frames and evidence available at
                        the selected AsOfUtc.
                    </p>
                    <a
                        className="mw-strategy-link"
                        href={"#replay/" + profile.id}
                    >
                        Open Replay Lab →
                    </a>
                    {profile.id === "nasdaq" && (
                        <a
                            className="mw-strategy-link"
                            href="#nasdaq-historical-demo"
                        >
                            Open existing historical workspace →
                        </a>
                    )}
                </>
            );
        case "experiments":
            return profile.id === "forex" ? (
                <p>Forex research records · Unavailable.</p>
            ) : (
                <>
                    <p>
                        Versioned research hypotheses. They are separate from
                        approved versions and portfolio performance.
                    </p>
                    <Fields
                        rows={experiments.map(
                            (item) =>
                                [
                                    item.id,
                                    <>
                                        {item.version} · {item.scope}
                                        <small className="mw-strategy-source">
                                            {item.source}
                                        </small>
                                    </>,
                                ] as const,
                        )}
                    />
                    <ConditionalObservations apiBaseUrl={apiBaseUrl} />
                </>
            );
    }
}

function ConditionalObservations({ apiBaseUrl }: { apiBaseUrl: string }) {
    const { report, status } = useConditionalDemo(apiBaseUrl, true);
    const view = projectMarketReport(report);
    return (
        <div className="mw-strategy-observations">
            <h4>Conditional receipt observations</h4>
            {view && report ? (
                <>
                    {status !== "ready" && (
                        <p role="status">
                            Latest read unavailable. Showing the last published
                            cut below.
                        </p>
                    )}
                    <p className="mw-strategy-source">
                        Session {view.session} · Receipt {view.receipt} · Host
                        discovery cutoff (candidate) {view.cutoff}
                    </p>
                    <p>
                        Published hypothetical research observations. Canonical
                        evaluation and qualification are separate.
                    </p>
                    <Fields
                        rows={experiments.map((item) => {
                            const candidate = view.candidates.find(
                                ({ id, version }) =>
                                    id === item.id && version === item.version,
                            );
                            const lane = report.latest.lanes.find(
                                ({ lifecycle }) =>
                                    lifecycle.candidate_id === item.id &&
                                    lifecycle.version === item.version,
                            );
                            const traces = admittedTraces(
                                view,
                                candidate?.traces ?? [],
                            ).filter(
                                ({ publishedId, receiptHash, receipt }) =>
                                    publishedId &&
                                    receiptHash &&
                                    receipt !== undefined &&
                                    Number.isSafeInteger(receipt) &&
                                    receipt > 0 &&
                                    (receipt < view.receipt ||
                                        receiptHash === view.receiptHash),
                            );
                            const href =
                                candidate && view.receiptHash && view.prefix
                                    ? `#market@${Date.parse(view.cutoff)}?${new URLSearchParams({ receipt: marketReceiptIdentity(view), candidate: item.id, version: item.version })}`
                                    : undefined;
                            return [
                                item.id,
                                candidate ? (
                                    <>
                                        {lane?.lifecycle.blocker ??
                                            report.latest.blocker ??
                                            (traces.length
                                                ? "Published evidence available"
                                                : "Stage evidence unavailable")}
                                        {traces.map((trace) => (
                                            <small
                                                className="mw-strategy-source"
                                                key={trace.id}
                                            >
                                                {trace.reason} ·{" "}
                                                {trace.publishedId} · Modeled
                                                time {trace.at} · Discovery{" "}
                                                {trace.available} · Receipt{" "}
                                                {trace.receipt}
                                            </small>
                                        ))}
                                        {href && (
                                            <a
                                                className="mw-strategy-link"
                                                href={href}
                                            >
                                                Inspect matching Market snapshot
                                                →
                                            </a>
                                        )}
                                    </>
                                ) : (
                                    "Unavailable"
                                ),
                            ] as const;
                        })}
                    />
                </>
            ) : (
                <p role={status === "error" ? "alert" : "status"}>
                    {status === "loading"
                        ? "Loading the published conditional report…"
                        : status === "error"
                          ? "Conditional report query failed."
                          : "Conditional receipt observations · Unavailable."}
                </p>
            )}
        </div>
    );
}
