import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { OperationsWorkspace } from "./OperationsWorkspace";
import {
    fixtureHistory,
    fixtureMarket,
    fixtureRecords,
} from "../test/operationsFixture";
import type { OperationRecord } from "./operationEvidence";
import {
    marketCutFromRoute,
    marketRouteContext,
} from "../market/marketEvidence";

const [record] = fixtureRecords;
const route = "#operations/" + record.id;

describe("Operations Journal", () => {
    it("keeps aggregate and partial details separate when sorting, filtering, and returning from detail", async () => {
        const user = userEvent.setup();
        const { rerender } = render(
            <OperationsWorkspace
                route="#operations"
                history={fixtureHistory}
            />,
        );
        const visibleDates = () =>
            within(screen.getByRole("table"))
                .getAllByRole("rowheader")
                .map((row) => row.textContent);
        expect(screen.getByText("USD +31")).toBeTruthy();
        expect(screen.getByText("9")).toBeTruthy();
        expect(
            screen.getByText(/Partial coverage.*Showing 2 of 2/),
        ).toBeTruthy();
        expect(
            screen.getAllByRole("link", { name: /View operation/ }),
        ).toHaveLength(1);
        const dateSort = screen.getByRole("button", { name: "Session date" });
        dateSort.focus();
        await user.keyboard("{Enter}");
        expect(visibleDates()).toEqual(["2026-08-05QA-86", "2026-08-06QA-92"]);
        await user.click(screen.getByRole("button", { name: "P&L" }));
        expect(
            screen
                .getByRole("columnheader", { name: "P&L" })
                .getAttribute("aria-sort"),
        ).toBe("descending");
        await user.selectOptions(screen.getByLabelText("Direction"), "Buy");
        await user.selectOptions(screen.getByLabelText("Outcome"), "Loss");
        await user.type(screen.getByRole("searchbox"), "qa-92");
        expect(
            screen.getByText("Portfolio metrics unavailable for this filter."),
        ).toBeTruthy();
        expect(screen.queryByText("USD +31")).toBeNull();
        const detail = screen.getByRole("link", {
            name: "View operation QA-92",
        });
        expect(detail.getAttribute("href")).toBe(route);
        rerender(
            <OperationsWorkspace route={route} history={fixtureHistory} />,
        );
        rerender(
            <OperationsWorkspace
                route="#operations"
                history={fixtureHistory}
            />,
        );
        expect((screen.getByRole("searchbox") as HTMLInputElement).value).toBe(
            "qa-92",
        );
        await user.type(screen.getByRole("searchbox"), "none");
        expect(
            screen.getByText("No matching records in the available detail."),
        ).toBeTruthy();
        await user.click(screen.getByRole("button", { name: "Reset filters" }));
        expect(visibleDates()).toHaveLength(2);
    });

    it("distinguishes unavailable, verified empty, aggregate-only, loading and query failure", () => {
        const { rerender } = render(
            <OperationsWorkspace route="#operations" />,
        );
        expect(
            screen.getByText(/Operation history is unavailable/),
        ).toBeTruthy();
        expect(screen.queryByText("0")).toBeNull();
        rerender(
            <OperationsWorkspace
                route="#operations"
                history={{
                    status: "available",
                    coverage: "complete",
                    scope: "Authoritative empty portfolio",
                    records: [],
                }}
            />,
        );
        expect(
            screen.getByText("No operations in the verified history."),
        ).toBeTruthy();
        expect(screen.getByText("0")).toBeTruthy();
        rerender(
            <OperationsWorkspace
                route="#operations"
                history={{ ...fixtureHistory, coverage: "aggregate-only" }}
            />,
        );
        expect(screen.getByText("9")).toBeTruthy();
        expect(screen.queryByRole("rowheader")).toBeNull();
        rerender(
            <OperationsWorkspace
                route="#operations"
                history={{
                    status: "loading",
                    message: "Loading operation history.",
                }}
            />,
        );
        expect(screen.getByRole("status").textContent).toBe(
            "Loading operation history.",
        );
        rerender(
            <OperationsWorkspace
                route="#operations"
                history={{
                    status: "error",
                    message: "Operation query failed.",
                }}
            />,
        );
        expect(screen.getByRole("alert").textContent).toBe(
            "Operation query failed.",
        );
    });
});

describe("Operation Detail", () => {
    const detail = (candidate: OperationRecord, published = fixtureMarket) => (
        <OperationsWorkspace
            route={route}
            publishedMarket={published}
            history={{ ...fixtureHistory, records: [candidate] }}
        />
    );

    it("uses only supported detail identities and displays a safe fallback otherwise", () => {
        const { rerender } = render(
            <OperationsWorkspace
                route="#operations/unknown"
                history={fixtureHistory}
            />,
        );
        expect(screen.getByText(/No supported detail/)).toBeTruthy();
        expect(
            screen
                .getByRole("link", { name: "Back to Operations" })
                .getAttribute("href"),
        ).toBe("#operations");
        rerender(
            <OperationsWorkspace
                route="#operations/bad%2Fid"
                history={fixtureHistory}
            />,
        );
        expect(screen.getByText(/identifier is malformed/)).toBeTruthy();
        rerender(
            <OperationsWorkspace
                route="#operations/QA-86"
                history={fixtureHistory}
            />,
        );
        expect(screen.getByText(/No supported detail/)).toBeTruthy();
    });

    it("shows identity and provenance independently from loss and retrospective diagnostics", () => {
        const { rerender } = render(detail(record));
        expect(
            screen.getByRole("heading", { name: "Nasdaq · US100" }),
        ).toBeTruthy();
        expect(screen.getByText("Operation detail / QA-92")).toBeTruthy();
        expect(screen.getAllByText("USD -12.5")).toHaveLength(2);
        expect(
            screen.getByText("Diagnostic evidence unavailable."),
        ).toBeTruthy();
        expect(screen.queryByText("valid_strategy_loss")).toBeNull();
        const diagnostic = {
            category: "inconclusive",
            source: "Synthetic audit",
            available: fixtureMarket.cutoff,
        } as const;
        rerender(detail({ ...record, diagnostic }));
        expect(screen.getByText("inconclusive")).toBeTruthy();
        expect(screen.getByText("Retrospective classification")).toBeTruthy();
        rerender(
            detail({
                ...record,
                mode: "Conditional model",
                terms: undefined,
                settlement: { ...record.settlement!, modeledR: -1 },
            }),
        );
        expect(screen.queryByText("USD -12.5")).toBeNull();
        expect(screen.getByText("-1 R · gross modeled")).toBeTruthy();
        expect(screen.getByText(/Conditional model/)).toBeTruthy();
        expect(
            screen.getByText("Position size").nextElementSibling?.textContent,
        ).toBe("Unavailable");
    });

    it("links exact candles and Market cuts, supports timeline focus and rejects unrelated evidence", async () => {
        const user = userEvent.setup();
        const { container, rerender } = render(detail(record));
        expect(container.querySelector("path[data-marker=Entry]")).toBeTruthy();
        expect(container.querySelector("path[data-marker=Exit]")).toBeTruthy();
        const href = screen
            .getByRole("link", { name: "Open in Market" })
            .getAttribute("href")!;
        expect(href.split("?")[0]).toBe(
            "#market@" + Date.parse(fixtureMarket.cutoff),
        );
        expect(marketRouteContext(href).get("operation")).toBe(record.id);
        expect(marketCutFromRoute(href, fixtureMarket)).toBeNull();
        expect(
            marketCutFromRoute(href, {
                ...fixtureMarket,
                receipt: fixtureMarket.receipt + 1,
            }),
        ).toContain("operation context");
        const setup = screen.getByRole("button", {
            name: "Candle unavailable for Published setup",
        }) as HTMLButtonElement;
        expect(setup.disabled).toBe(true);
        const event = screen.getByRole("button", {
            name: "Inspect candle for Opening event",
        });
        event.focus();
        await user.keyboard("{Enter}");
        const chart = screen.getByRole("slider");
        expect(document.activeElement).toBe(chart);
        expect(chart.getAttribute("aria-valuetext")).toContain("Pinned");
        await user.keyboard("{ArrowLeft}");
        expect(chart.getAttribute("aria-valuenow")).toBe("11");
        rerender(
            detail(
                { ...record, chart: undefined },
                { ...fixtureMarket, receiptHash: "c".repeat(64) },
            ),
        );
        expect(screen.queryByRole("slider")).toBeNull();
        expect(
            screen.queryByRole("link", { name: "Open in Market" }),
        ).toBeNull();
        expect(
            screen.getByText(
                "Closed OHLC linked to this operation is unavailable.",
            ),
        ).toBeTruthy();
        rerender(
            detail({
                ...record,
                events: record.events.map((event) => ({
                    ...event,
                    candleId: "m5-0",
                })),
            }),
        );
        expect(container.querySelector("path[data-marker]")).toBeNull();
    });

    it("excludes future or not yet published evidence and preserves delayed settlements", () => {
        const early = { ...record, cutoff: "2026-08-06T14:35:00Z" };
        const { rerender } = render(detail(early));
        expect(screen.getByText("Status").nextElementSibling?.textContent).toBe(
            "Closed",
        );
        expect(screen.queryByText("USD -12.5")).toBeNull();
        rerender(
            detail({
                ...early,
                cutoff: "2026-08-06T14:34:30Z",
                diagnostic: {
                    category: "execution_error",
                    available: fixtureMarket.cutoff,
                    source: "Later audit",
                },
            }),
        );
        expect(screen.queryByText(/Closing event/)).toBeNull();
        expect(screen.queryByText("execution_error")).toBeNull();
        expect(screen.getByText("Status").nextElementSibling?.textContent).toBe(
            "Open",
        );
        expect(
            screen.queryByRole("link", { name: "Open in Market" }),
        ).toBeNull();
    });
});
