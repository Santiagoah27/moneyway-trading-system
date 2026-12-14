import { useEffect, useId, useRef } from "react";
import mark from "./assets/moneyway-mark.svg";
import { Overview } from "../overview/Overview";
import { MarketWorkspace } from "../market/MarketWorkspace";
import { OperationsWorkspace } from "../operations/OperationsWorkspace";
import { PortfolioWorkspace } from "../portfolio/PortfolioWorkspace";
import { StrategyWorkspace } from "../strategies/StrategyWorkspace";
import { strategyRoute } from "../strategies/strategyProfiles";
import { ResearchWorkspace } from "../research/workspaces/ResearchWorkspace";
import { SystemMonitor } from "../utilities/SystemMonitor";
import { Settings } from "../utilities/Settings";
import { usePresentation } from "../utilities/PresentationPreferences";
import "../utilities/Utilities.css";
import "./tokens.css";
import "./ApplicationShell.css";

const destinations = {
    "#overview": { title: "Overview" },
    "#performance": { title: "Performance Analytics" },
    "#capital": { title: "Capital & Risk" },
    "#market": { title: "Market" },
    "#operations": { title: "Operations" },
    "#strategies": { title: "Strategies" },
    "#strategies/nasdaq": { title: "Nasdaq Strategy Detail" },
    "#strategies/forex": { title: "Forex Strategy Detail" },
    "#system-monitor": { title: "System Monitor" },
    "#settings": { title: "Settings" },
} as const;

type ShellRoute =
    | keyof typeof destinations
    | `#market@${string}`
    | `#operations/${string}`
    | `#strategies/${string}`
    | "#backtesting"
    | "#replay"
    | `#backtesting/${string}`
    | `#replay/${string}`;

const isResearchRoute = (route: string) =>
    /^#(?:backtesting|replay)(?:\/|$)/.test(route);

const primaryRoutes = [
    "#overview",
    "#market",
    "#operations",
    "#strategies",
] as const;

export function isShellRoute(route: string): route is ShellRoute {
    return (
        Object.hasOwn(destinations, route) ||
        route.startsWith("#market@") ||
        route.startsWith("#operations/") ||
        route.startsWith("#strategies/") ||
        isResearchRoute(route)
    );
}

function EnvironmentIndicator() {
    const dialog = useRef<HTMLDialogElement>(null);
    const titleId = useId();
    return (
        <>
            <button
                type="button"
                className="mw-environment"
                aria-haspopup="dialog"
                onClick={() => dialog.current?.showModal()}
            >
                <span className="mw-environment-pill mw-mono">
                    <span className="mw-environment-dot" aria-hidden="true" />
                    Demo — Observation
                </span>
            </button>
            <dialog
                className="mw-environment-dialog"
                ref={dialog}
                aria-labelledby={titleId}
            >
                <div className="mw-dialog-header">
                    <span className="mw-label">Environment</span>
                    <form method="dialog">
                        <button
                            className="mw-dialog-close"
                            type="submit"
                            aria-label="Close environment"
                            autoFocus
                        >
                            ×
                        </button>
                    </form>
                </div>
                <h2 id={titleId}>Demo — Observation</h2>
                <p>Read-only access to observation and research views.</p>
                <nav className="mw-context-nav" aria-label="Environment tools">
                    <a
                        href="#system-monitor"
                        onClick={() => dialog.current?.close()}
                    >
                        System Monitor
                    </a>
                    <a href="#settings" onClick={() => dialog.current?.close()}>
                        Settings
                    </a>
                </nav>
            </dialog>
        </>
    );
}

const existingViews = {
    "#overview": [],
    "#performance": [],
    "#capital": [],
    "#market": [
        ["#strategy-lab-observation", "Open Nasdaq session observation"],
    ],
    "#operations": [],
    "#strategies": [],
    "#strategies/nasdaq": [],
    "#strategies/forex": [],
    "#system-monitor": [["#status-heading", "Open existing system status"]],
    "#settings": [],
} as const;

export function ApplicationShell({
    route,
    apiBaseUrl,
}: {
    route: ShellRoute;
    apiBaseUrl: string;
}) {
    const heading = useRef<HTMLHeadingElement>(null);
    const previousRoute = useRef(route);
    const titleId = useId();
    useEffect(() => {
        const detail = strategyRoute(route);
        const previousDetail = strategyRoute(previousRoute.current);
        if (
            previousRoute.current !== route &&
            (!detail || detail.profile !== previousDetail?.profile)
        )
            heading.current?.focus();
        previousRoute.current = route;
    }, [route]);

    const research = isResearchRoute(route);
    const section = route.startsWith("#market@")
        ? "#market"
        : route.startsWith("#operations/")
          ? "#operations"
          : route.startsWith("#strategies/") || research
            ? "#strategies"
            : (route as keyof typeof destinations);
    const operations = section === "#operations";
    const portfolio = section === "#performance" || section === "#capital";
    const strategies = section === "#strategies";
    const utilities = section === "#settings" || section === "#system-monitor";
    const { values } = usePresentation();
    const links = existingViews[section];
    const overview = route === "#overview";
    const market = section === "#market";
    const parentRoute =
        route === "#performance" || route === "#capital"
            ? "#overview"
            : route.startsWith("#strategies/")
              ? "#strategies"
              : section;
    return (
        <div
            className="mw-shell"
            data-presentation-density={values.density}
            data-motion={
                !values.animations || values.motion === "reduce"
                    ? "reduce"
                    : "system"
            }
        >
            <a
                className="mw-skip-link"
                href="#mw-content"
                onClick={(event) => {
                    event.preventDefault();
                    heading.current?.focus();
                }}
            >
                Skip to content
            </a>
            <header className="mw-topbar">
                <a
                    className="mw-brand"
                    href="#overview"
                    aria-label="MoneyWay Overview"
                >
                    <img src={mark} alt="" width="72" height="38" />
                    <span className="mw-brand-divider" aria-hidden="true" />
                    <span>MoneyWay</span>
                </a>
                <nav className="mw-primary-nav mw-label" aria-label="Primary">
                    {primaryRoutes.map((target) => (
                        <a
                            key={target}
                            href={target}
                            aria-current={
                                route === target
                                    ? "page"
                                    : parentRoute === target
                                      ? "location"
                                      : undefined
                            }
                        >
                            {destinations[target].title}
                        </a>
                    ))}
                </nav>
                <EnvironmentIndicator />
            </header>
            <main
                className={
                    overview
                        ? "mw-overview-page"
                        : market
                          ? "mw-market-page"
                          : operations
                            ? "mw-operations-page"
                            : utilities
                              ? "mw-portfolio-page mw-utilities-page"
                              : portfolio || research
                                ? research
                                    ? "mw-portfolio-page mw-research-page"
                                    : "mw-portfolio-page"
                                : strategies
                                  ? "mw-strategy-page"
                                  : "mw-page"
                }
                id="mw-content"
                aria-labelledby={titleId}
            >
                {market ? (
                    <MarketWorkspace
                        route={route}
                        apiBaseUrl={apiBaseUrl}
                        heading={heading}
                        titleId={titleId}
                    />
                ) : operations ? (
                    <OperationsWorkspace
                        route={route}
                        heading={heading}
                        titleId={titleId}
                    />
                ) : portfolio ? (
                    <PortfolioWorkspace
                        route={section}
                        heading={heading}
                        titleId={titleId}
                    />
                ) : utilities ? (
                    <>
                        <nav
                            className="mw-portfolio-nav mw-mono"
                            aria-label="Workspace utilities"
                        >
                            <a
                                href="#system-monitor"
                                aria-current={
                                    section === "#system-monitor"
                                        ? "page"
                                        : undefined
                                }
                            >
                                System Monitor
                            </a>
                            <a
                                href="#settings"
                                aria-current={
                                    section === "#settings" ? "page" : undefined
                                }
                            >
                                Settings
                            </a>
                        </nav>
                        {section === "#system-monitor" ? (
                            <SystemMonitor
                                api={apiBaseUrl}
                                heading={heading}
                                titleId={titleId}
                            />
                        ) : (
                            <Settings heading={heading} titleId={titleId} />
                        )}
                    </>
                ) : research ? (
                    <ResearchWorkspace
                        route={route}
                        api={apiBaseUrl}
                        heading={heading}
                        titleId={titleId}
                    />
                ) : strategies ? (
                    <StrategyWorkspace
                        route={route}
                        apiBaseUrl={apiBaseUrl}
                        heading={heading}
                        titleId={titleId}
                    />
                ) : (
                    <>
                        <h1
                            ref={heading}
                            tabIndex={-1}
                            id={titleId}
                            className={
                                overview
                                    ? "mw-visually-hidden mw-overview-title"
                                    : "mw-page-title"
                            }
                        >
                            {destinations[section].title}
                        </h1>
                        {overview ? (
                            <Overview apiBaseUrl={apiBaseUrl} />
                        ) : (
                            <div className="mw-page-heading">
                                <p className="mw-label mw-unavailable">
                                    Unavailable
                                </p>
                            </div>
                        )}
                        {links.length > 0 && (
                            <nav
                                className="mw-context-nav"
                                aria-label="Existing views"
                            >
                                {links.map(([target, label]) => (
                                    <a key={target} href={target}>
                                        {label}
                                    </a>
                                ))}
                            </nav>
                        )}
                    </>
                )}
            </main>
        </div>
    );
}
