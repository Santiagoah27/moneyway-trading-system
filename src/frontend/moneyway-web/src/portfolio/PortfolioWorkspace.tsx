import { CapitalRisk } from "./CapitalRisk";
import { PerformanceAnalytics } from "./PerformanceAnalytics";
import type { PortfolioHeading } from "./PortfolioPresentation";
import {
    missingPortfolio,
    scopesOf,
    type FinancialData,
} from "./portfolioEvidence";
import "./PortfolioWorkspace.css";

const portfolioRoutes = [
    ["#overview", "Overview"],
    ["#performance", "Performance Analytics"],
    ["#capital", "Capital & Risk"],
] as const;

export function PortfolioWorkspace({
    route,
    heading,
    titleId,
    data = missingPortfolio,
}: PortfolioHeading & {
    route: "#performance" | "#capital";
    data?: FinancialData;
}) {
    const scopes = scopesOf(data);
    const scope =
        scopes.find(({ strategy }) => strategy === "Nasdaq") ?? scopes[0];
    return (
        <>
            <nav
                aria-label="Portfolio views"
                className="mw-portfolio-nav mw-mono"
            >
                {portfolioRoutes.map(([href, label]) => (
                    <a
                        key={href}
                        href={href}
                        aria-current={route === href ? "page" : undefined}
                    >
                        {label}
                    </a>
                ))}
            </nav>
            {route === "#performance" ? (
                <PerformanceAnalytics
                    data={data}
                    scopes={scopes}
                    initial={scope}
                    heading={heading}
                    titleId={titleId}
                />
            ) : (
                <CapitalRisk
                    data={data}
                    scope={scope}
                    heading={heading}
                    titleId={titleId}
                />
            )}
        </>
    );
}
