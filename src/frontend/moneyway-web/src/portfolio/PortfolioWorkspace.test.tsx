import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import App from "../App";
import { PortfolioWorkspace } from "./PortfolioWorkspace";
import { bridge, daysAt, equityTrace, recovery } from "./portfolioEvidence";
import {
    portfolioFixture as scope,
    portfolioFixtureData as data,
} from "../test/portfolioFixture";

const field = (label: string) =>
    screen.getByText(label, { selector: "dt" }).nextElementSibling?.textContent;

afterEach(() => {
    history.replaceState(null, "", "/");
    vi.unstubAllGlobals();
});

describe("Portfolio routes", () => {
    it("opens both views from Overview with focus, active parent and honest production fallback", async () => {
        vi.stubGlobal(
            "fetch",
            vi.fn(async () => new Response(null, { status: 404 })),
        );
        history.replaceState(null, "", "/#overview");
        render(<App />);
        const user = userEvent.setup();
        await user.click(
            screen.getByRole("link", { name: "Performance Analytics" }),
        );
        expect(
            await screen.findByRole("heading", {
                name: "Performance Analytics",
            }),
        ).toBe(document.activeElement);
        expect(
            screen.getByRole("link", { name: "MoneyWay Overview" }),
        ).toBeTruthy();
        expect(
            screen
                .getAllByRole("link", { name: "Overview" })[0]
                .getAttribute("aria-current"),
        ).toBe("location");
        expect(screen.getByText(/No verified portfolio ledger/)).toBeTruthy();
        await user.click(screen.getByRole("link", { name: "Capital & Risk" }));
        expect(
            await screen.findByRole("heading", { name: "Capital & Risk" }),
        ).toBe(document.activeElement);
        expect(field("Open positions")).toBe("Unavailable");
        expect(screen.getByRole("link", { name: "Operations" })).toBeTruthy();
        expect(screen.getByRole("link", { name: "Market" })).toBeTruthy();
    });
});

describe("Performance Analytics", () => {
    it("distinguishes a loading source, query failure and missing evidence", () => {
        const { rerender } = render(
            <PortfolioWorkspace
                route="#performance"
                data={{
                    status: "loading",
                    message: "Loading financial history…",
                }}
            />,
        );
        expect(screen.getByRole("status").textContent).toBe(
            "Loading financial history…",
        );
        rerender(
            <PortfolioWorkspace
                route="#performance"
                data={{ status: "error", message: "Financial query failed." }}
            />,
        );
        expect(screen.getByRole("alert").textContent).toBe(
            "Financial query failed.",
        );
        rerender(<PortfolioWorkspace route="#performance" />);
        expect(screen.getByRole("status").textContent).toContain(
            "No verified portfolio ledger",
        );
        expect(field("Operations")).toBe("Unavailable");
    });

    it("changes actual periods and distinguishes invalid, verified empty and unsupported ranges", async () => {
        const user = userEvent.setup();
        render(<PortfolioWorkspace route="#performance" data={data} />);
        expect(field("Operations")).toBe("10");
        await user.selectOptions(screen.getByLabelText("Period"), "2026-06");
        expect((screen.getByLabelText("From") as HTMLInputElement).value).toBe(
            "2026-06-01",
        );
        expect(field("Historical peak")).toContain("5,190.00");
        const from = screen.getByLabelText("From");
        const to = screen.getByLabelText("To");
        fireEvent.change(from, { target: { value: "2026-06-24" } });
        expect(screen.getByRole("alert").textContent).toContain(
            "inclusive date range",
        );
        fireEvent.change(from, { target: { value: "2026-06-12" } });
        fireEvent.change(to, { target: { value: "2026-06-12" } });
        expect(
            screen.getByText("No settlements in this verified period."),
        ).toBeTruthy();
        expect(field("Operations")).toBe("0");
        expect(field("Profit factor")).toBe("N/A");
        fireEvent.change(to, { target: { value: "2026-06-13" } });
        expect(
            screen.getByText(/No published observations match/),
        ).toBeTruthy();
        expect(field("Operations")).toBe("Unavailable");
        await user.selectOptions(screen.getByLabelText("Strategy"), "Forex");
        expect(
            screen.getByText(
                "Performance data unavailable for the selected strategy.",
            ),
        ).toBeTruthy();
    });

    it("pins calendar and synchronized cursor, with exact detail links and daily zero distinct from missing", async () => {
        const user = userEvent.setup();
        render(<PortfolioWorkspace route="#performance" data={data} />);
        const target = screen.getByRole("button", { name: /^2026-06-14,/ });
        await user.click(target);
        const chart = screen.getByRole("slider", {
            name: "Equity and drawdown date",
        });
        expect(chart.getAttribute("aria-valuetext")).toMatch(
            /2026-06-14.*Pinned/,
        );
        expect(
            screen
                .getByRole("link", { name: "View operation PORTFOLIO-QA-714" })
                .getAttribute("href"),
        ).toBe("#operations/PORTFOLIO-QA-714");
        await user.keyboard("{ArrowLeft}");
        expect(document.activeElement).toBe(
            screen.getByRole("button", { name: /2026-06-10,.*0\.00/ }),
        );
        expect(chart.getAttribute("aria-valuetext")).toContain("2026-06-10");
        expect(
            screen.queryByRole("link", { name: /View operation/ }),
        ).toBeNull();
        chart.focus();
        await user.keyboard("{ArrowLeft}");
        expect(
            screen
                .getByRole("button", { name: /^2026-06-08,/ })
                .getAttribute("aria-pressed"),
        ).toBe("true");
        await user.keyboard("{Escape}");
        expect(chart.getAttribute("aria-valuetext")).not.toContain("Pinned");
        expect(
            (
                screen.getByRole("button", {
                    name: "2026-06-09, Unavailable",
                }) as HTMLButtonElement
            ).disabled,
        ).toBe(true);
    });

    it("preserves historical peak and recovery with partial, future and missing-peak abstentions", () => {
        const trace = equityTrace(scope, daysAt(scope));
        const june = trace.filter(({ date }) => date.startsWith("2026-06"));
        expect(june[0].peak).toBe(511000);
        expect(recovery(trace, june)).toMatchObject({
            date: "2026-06-14",
            status: "Recovered",
        });
        expect(recovery(june.slice(0, 3), june.slice(0, 3))?.status).toBe(
            "Open at evidence cutoff",
        );
        expect(
            equityTrace(
                { ...scope, equityHistory: undefined },
                daysAt(scope),
            )[0].drawdown,
        ).toBeUndefined();
        expect(
            equityTrace({ ...scope, coverage: "partial" }, daysAt(scope))[0]
                .peak,
        ).toBeUndefined();
        expect(daysAt(scope, "2026-06-10T20:30:00Z").at(-1)?.date).toBe(
            "2026-06-08",
        );
        const future = {
            ...scope,
            days: [
                {
                    ...scope.days[0],
                    result: { net: 0, settledAt: scope.cutoff },
                },
            ],
        };
        expect(daysAt(future)[0].result).toBeUndefined();
    });

    it("keeps incompatible strategies separate and omits financial ratios without a source definition", () => {
        const { rerender } = render(
            <PortfolioWorkspace
                route="#performance"
                data={{
                    ...data,
                    scopes: [
                        scope,
                        {
                            ...scope,
                            currency: "JPY",
                            strategy: "Forex",
                            label: "Other currency strategy",
                        },
                    ],
                }}
            />,
        );
        expect(
            screen.queryByText("Other currency strategy", { selector: "dt" }),
        ).toBeNull();
        rerender(
            <PortfolioWorkspace
                route="#performance"
                data={{
                    ...data,
                    scopes: [
                        {
                            ...scope,
                            methodology: undefined,
                            coverage: "partial",
                        },
                    ],
                }}
            />,
        );
        expect(field("Profit factor")).toBe("Unavailable");
        expect(field("Win rate")).toBe("Unavailable");
        expect(
            screen.getByText("Partial coverage for the selected period."),
        ).toBeTruthy();
    });
});

describe("Capital & Risk", () => {
    it("changes the full statement, keeps historical exposure unavailable, and shows negative capital movement", async () => {
        const user = userEvent.setup();
        const { container } = render(
            <PortfolioWorkspace route="#capital" data={data} />,
        );
        expect(field("Open positions")).toBe("0");
        expect(field("Margin")).toBe("Unavailable");
        expect(field("Trading costs")).toMatch(/-.*3\.00/);
        expect(field("Deposits")).toMatch(/\+.*160\.00/);
        await user.selectOptions(
            screen.getByLabelText("Statement cutoff"),
            "2026-05-31T22:00:00Z",
        );
        expect(field("Open positions")).toBe("Unavailable");
        expect(field("Available capital")).toBe("Unavailable");
        expect(screen.queryByText("Deposits", { selector: "dt" })).toBeNull();
        expect(
            container
                .querySelector(".mw-capital-composition")
                ?.getAttribute("data-negative"),
        ).toBe("true");
        expect(
            screen
                .getByRole("link", { name: "Inspect Drawdown Trace" })
                .getAttribute("href"),
        ).toBe("#performance");
    });

    it("reconciles the bridge in minor units and rejects mismatched movements and risk timestamps", () => {
        const cut = scope.snapshots![1];
        expect(bridge(cut)?.at(-1)).toEqual({
            label: "Net change",
            from: 0,
            to: 37000,
            value: 37000,
        });
        expect(bridge({ ...cut, closing: cut.closing + 1 })).toBeUndefined();
        const wrong = {
            ...cut,
            closing: cut.closing + 1,
            risk: { valuedAt: scope.snapshots![0].at, exposure: 0 },
        };
        render(
            <PortfolioWorkspace
                route="#capital"
                data={{ ...data, scopes: [{ ...scope, snapshots: [wrong] }] }}
            />,
        );
        expect(
            screen.getByText(
                "Published movements do not reconcile to closing capital.",
            ),
        ).toBeTruthy();
        expect(field("Open exposure")).toBe("Unavailable");
    });
});
