import { useEffect, useState, type Ref } from "react";
import { getStrategyDefinitions } from "../api/strategyDefinitionsApi";
import { Fields } from "../portfolio/PortfolioPresentation";
import type { StrategyDefinition } from "../types/strategyDefinitions";
import {
    EvaluationArchitecture,
    MiniArchitecture,
} from "./EvaluationArchitecture";
import { definitionFor, profiles, strategyRoute } from "./strategyProfiles";
import { StrategyTraceability } from "./StrategyTraceability";
import "./StrategyWorkspace.css";

type DefinitionRead =
    | { status: "loading" | "error" }
    | { status: "available"; definitions: StrategyDefinition[] };

export function StrategyWorkspace({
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
    const [read, setRead] = useState<DefinitionRead>({ status: "loading" });
    const parsed = strategyRoute(route);
    const library = route === "#strategies";
    const requested = library || !!parsed;
    useEffect(() => {
        if (!requested) return;
        const controller = new AbortController();
        getStrategyDefinitions(apiBaseUrl, controller.signal)
            .then((definitions) => {
                if (
                    !Array.isArray(definitions) ||
                    definitions.some(
                        (definition) =>
                            !definition || !Array.isArray(definition.rules),
                    )
                )
                    throw Error("Invalid strategy definition response");
                if (!controller.signal.aborted)
                    setRead({ status: "available", definitions });
            })
            .catch(() => {
                if (!controller.signal.aborted) setRead({ status: "error" });
            });
        return () => controller.abort();
    }, [apiBaseUrl, requested]);
    const definitions = read.status === "available" ? read.definitions : [];
    const profile = parsed?.profile;
    const definition = profile && definitionFor(definitions, profile);
    const message =
        read.status === "loading"
            ? "Loading published definitions…"
            : read.status === "error"
              ? "Published strategy definitions could not be loaded."
              : (
                      profile
                          ? !definition
                          : !profiles.some((item) =>
                                definitionFor(definitions, item),
                            )
                  )
                ? "No matching versioned definition was published."
                : "";

    return (
        <>
            {!library && (
                <nav
                    className="mw-strategy-context"
                    aria-label="Strategy views"
                >
                    <a href="#strategies">Strategy Library</a>
                    {profiles.map((item) => (
                        <a
                            key={item.id}
                            href={"#strategies/" + item.id}
                            aria-current={item === profile ? "page" : undefined}
                        >
                            {item.title}
                        </a>
                    ))}
                </nav>
            )}
            <header className="mw-strategy-mast" data-library={library}>
                <div>
                    <p className="mw-strategy-kicker">
                        {library ? "Strategy Research" : "Strategy Profile"}
                    </p>
                    <h1 ref={heading} tabIndex={-1} id={titleId}>
                        {library
                            ? "Strategy Library"
                            : (profile?.title ?? "Strategy unavailable")}
                    </h1>
                    <p className="mw-strategy-intro">
                        {library
                            ? "Operational posture · Research status · Validation evidence"
                            : (profile?.description ??
                              "The requested strategy or research view is unavailable.")}
                    </p>
                </div>
                {(library || profile) && (
                    <div className="mw-strategy-posture">
                        <span className="mw-strategy-kicker">
                            {library ? "Environment" : "Operational posture"}
                        </span>
                        <strong>
                            {library ? "Demo — Observation" : profile?.posture}
                        </strong>
                        {profile && (
                            <small>Research · {profile.research}</small>
                        )}
                    </div>
                )}
            </header>
            {requested && message && (
                <p
                    className="mw-strategy-notice"
                    role={read.status === "error" ? "alert" : "status"}
                >
                    {message}
                </p>
            )}
            {library ? (
                <>
                    <div
                        className="mw-strategy-catalog"
                        aria-label="Strategy catalog"
                    >
                        {profiles.map((item) => {
                            const metadata = definitionFor(definitions, item);
                            return (
                                <article
                                    key={item.id}
                                    className="mw-strategy-row"
                                >
                                    <div>
                                        <p className="mw-strategy-source">
                                            {item.caption}
                                        </p>
                                        <h2>{item.title}</h2>
                                        <div className="mw-strategy-pills">
                                            <span data-state={item.posture}>
                                                {item.posture}
                                            </span>
                                            {item.research ===
                                                "Experimental" && (
                                                <span
                                                    data-state={item.research}
                                                >
                                                    {item.research}
                                                </span>
                                            )}
                                        </div>
                                        <p className="mw-strategy-summary">
                                            {item.description}
                                        </p>
                                        <a
                                            className="mw-strategy-link"
                                            href={"#strategies/" + item.id}
                                        >
                                            Open{" "}
                                            {item.id === "nasdaq"
                                                ? "Nasdaq"
                                                : "Forex"}{" "}
                                            profile →
                                        </a>
                                    </div>
                                    <div className="mw-strategy-mini">
                                        <p className="mw-strategy-kicker">
                                            Evaluation architecture
                                        </p>
                                        <MiniArchitecture profile={item} />
                                        <p className="mw-strategy-source">
                                            {item.summary}
                                        </p>
                                    </div>
                                    <div>
                                        <p className="mw-strategy-kicker">
                                            Portfolio performance
                                        </p>
                                        <strong className="mw-strategy-value">
                                            Unavailable
                                        </strong>
                                        <Fields
                                            rows={[
                                                [
                                                    "Definition version",
                                                    metadata?.version,
                                                ],
                                                ["Research", item.research],
                                                [
                                                    "Historical validation",
                                                    "Unavailable",
                                                ],
                                            ]}
                                        />
                                    </div>
                                </article>
                            );
                        })}
                    </div>
                    <nav
                        className="mw-strategy-existing"
                        aria-label="Existing strategy tools"
                    >
                        <a className="mw-strategy-link" href="#strategy-lab">
                            Open Strategy Lab
                        </a>
                        <a
                            className="mw-strategy-link"
                            href="#definitions-heading"
                        >
                            Open strategy definitions
                        </a>
                    </nav>
                </>
            ) : parsed ? (
                <>
                    <Fields
                        className="mw-strategy-facts"
                        rows={
                            profile?.id === "nasdaq"
                                ? [
                                      ["Preparation", "08:00 · America/Bogota"],
                                      [
                                          "Baseline / Standard research entry",
                                          "08:30–11:00 / 08:30–11:30 · America/Bogota",
                                      ],
                                      [
                                          "Definition version",
                                          definition?.version,
                                      ],
                                  ]
                                : [
                                      ["Operating status", "Planned"],
                                      ["Historical validation", "Unavailable"],
                                      [
                                          "Definition version",
                                          definition?.version,
                                      ],
                                  ]
                        }
                    />
                    <EvaluationArchitecture
                        key={"architecture-" + parsed.profile.id}
                        profile={parsed.profile}
                        definition={definition}
                    />
                    <StrategyTraceability
                        key={"trace-" + parsed.profile.id}
                        profile={parsed.profile}
                        tab={parsed.tab}
                        definition={definition}
                        apiBaseUrl={apiBaseUrl}
                    />
                    {parsed.profile.id === "nasdaq" && (
                        <nav
                            className="mw-strategy-existing"
                            aria-label="Nasdaq research workspaces"
                        >
                            <a
                                className="mw-strategy-link"
                                href="#nasdaq-conditional-demo"
                            >
                                Open Nasdaq Demo
                            </a>
                            <a className="mw-strategy-link" href="#market">
                                Open Market Workspace
                            </a>
                        </nav>
                    )}
                </>
            ) : (
                <a className="mw-strategy-link" href="#strategies">
                    Return to Strategy Library
                </a>
            )}
        </>
    );
}
