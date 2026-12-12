import { useEffect, useId, useRef } from "react";
import mark from "./assets/moneyway-mark.svg";
import "./tokens.css";
import "./ApplicationShell.css";

const destinations = {
    "#overview": { title: "Overview" },
    "#market": { title: "Market" },
    "#operations": { title: "Operations" },
    "#strategies": { title: "Strategies" },
    "#system-monitor": { title: "System Monitor" },
    "#settings": { title: "Settings" },
} as const;

type ShellRoute = keyof typeof destinations;

const primaryRoutes = [
    "#overview",
    "#market",
    "#operations",
    "#strategies",
] as const;

export function isShellRoute(route: string): route is ShellRoute {
    return Object.hasOwn(destinations, route);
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
    "#overview": [
        ["#nasdaq-conditional-demo", "Open Nasdaq Demo"],
        ["#", "Open existing workspace"],
    ],
    "#market": [
        ["#strategy-lab-observation", "Open Nasdaq session observation"],
    ],
    "#operations": [["#nasdaq-conditional-demo", "Open Demo results"]],
    "#strategies": [
        ["#strategy-lab", "Open Strategy Lab"],
        ["#definitions-heading", "Open strategy definitions"],
    ],
    "#system-monitor": [["#status-heading", "Open existing system status"]],
    "#settings": [],
} as const;

export function ApplicationShell({ route }: { route: ShellRoute }) {
    const heading = useRef<HTMLHeadingElement>(null);
    const previousRoute = useRef(route);
    const titleId = useId();
    useEffect(() => {
        if (previousRoute.current !== route) heading.current?.focus();
        previousRoute.current = route;
    }, [route]);

    const links = existingViews[route];
    return (
        <div className="mw-shell">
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
                            aria-current={route === target ? "page" : undefined}
                        >
                            {destinations[target].title}
                        </a>
                    ))}
                </nav>
                <EnvironmentIndicator />
            </header>
            <main className="mw-page" id="mw-content" aria-labelledby={titleId}>
                <div className="mw-page-heading">
                    <h1 ref={heading} tabIndex={-1} id={titleId}>
                        {destinations[route].title}
                    </h1>
                    <p className="mw-label mw-unavailable">
                        {route === "#overview"
                            ? "Overview dashboard pending"
                            : "Unavailable"}
                    </p>
                </div>
                {links.length > 0 && (
                    <nav className="mw-context-nav" aria-label="Existing views">
                        {links.map(([target, label]) => (
                            <a key={target} href={target}>
                                {label}
                            </a>
                        ))}
                    </nav>
                )}
            </main>
        </div>
    );
}
