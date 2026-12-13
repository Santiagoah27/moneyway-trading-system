import { act, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import App from "../App";
import type { ConditionalDemo } from "../api/useConditionalDemo";
import { Capital } from "./Capital";
import { entryWindowAt, projectObservation } from "./observation";
import { CurrentVerdict, Overview } from "./Overview";

const available = "2026-08-06T14:31:09+00:00";
const close = "2026-08-06T14:31:00+00:00";
function report(sequence = 20): ConditionalDemo {
    return {
        session_date: "2026-08-06",
        boundary: { sequence, record_sha256: "a".repeat(64) },
        receipts_consumed: 5,
        progress: [],
        latest: {
            observed_through_host_utc_candidate: available,
            preparation: { as_of_utc: "2026-08-06T13:00:05+00:00" },
            blocker: null,
            closure: null,
            evidence: [
                {
                    timeframe: "M1",
                    nominal_close: close,
                    available_by: available,
                    sequence,
                },
            ],
            lanes: [
                {
                    lifecycle: {
                        candidate_id: "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V2",
                        version: "2.0.0",
                        blocker: "RequiredM1CoverageUnavailable",
                        nominal_projection: {
                            reason: "RequiredM1CoverageUnavailable",
                            state: "InsufficientEvidence",
                            instrument: "US100",
                            as_of_utc: available,
                        },
                        bracket: null,
                        steps: [],
                    },
                    simulation: null,
                    outcome_observed_by_host_utc_candidate: null,
                },
            ],
        },
    };
}

afterEach(() => {
    history.replaceState(null, "", "/");
    vi.useRealTimers();
    vi.unstubAllGlobals();
});

describe("Overview conditional evidence", () => {
    it("shows the report's modeled close, actual discovery and version without inventing portfolio or verdict", async () => {
        vi.stubGlobal(
            "fetch",
            vi.fn().mockResolvedValue(Response.json(report())),
        );
        render(<Overview apiBaseUrl="" />);
        expect(screen.getByText("Loading observation…")).toBeTruthy();
        expect(await screen.findByText("#20")).toBeTruthy();
        expect(
            screen
                .getByLabelText(/09:31:00 Bogotá modeled market close/)
                .getAttribute("datetime"),
        ).toBe(close);
        expect(
            screen
                .getAllByText("2026-08-06 09:31:09 Bogotá")[0]
                .getAttribute("datetime"),
        ).toBe(available);
        expect(screen.getByText("Lifecycle V2 / 2.0.0")).toBeTruthy();
        expect(
            screen.getByText("Required M1 coverage unavailable"),
        ).toBeTruthy();
        expect(
            screen.getByText("No verified verdict at this cut."),
        ).toBeTruthy();
        expect(screen.queryByText(/^(wait|no trade)$/i)).toBeNull();
        expect(
            within(
                screen.getByRole("list", { name: /decision evidence/ }),
            ).getAllByText("Unavailable"),
        ).toHaveLength(5);
        expect(
            screen.getByText("Net P&L").nextElementSibling?.textContent,
        ).toBe("Unavailable");
        expect(
            screen.getByText("Operations").nextElementSibling?.textContent,
        ).toBe("Unavailable");
    });

    it.each([
        [404, "No observation report published."],
        [503, "Observation report could not be loaded."],
    ])("handles report status %s", async (status, expected) => {
        vi.stubGlobal(
            "fetch",
            vi.fn().mockResolvedValue(new Response(null, { status })),
        );
        render(<Overview apiBaseUrl="" />);
        expect(await screen.findByText(expected)).toBeTruthy();
    });

    it("ignores an older receipt and displays all fields from one newer snapshot", async () => {
        vi.useFakeTimers();
        const later = report(21);
        later.latest.observed_through_host_utc_candidate =
            "2026-08-06T14:32:12+00:00";
        later.latest.preparation.as_of_utc = "2026-08-06T13:00:05+00:00";
        later.latest.evidence = [
            {
                timeframe: "M1",
                nominal_close: "2026-08-06T14:32:00+00:00",
                available_by: later.latest.observed_through_host_utc_candidate,
                sequence: 21,
            },
        ];
        const fetch = vi
            .fn()
            .mockResolvedValueOnce(Response.json(report()))
            .mockResolvedValueOnce(Response.json(later))
            .mockResolvedValueOnce(Response.json(report()));
        vi.stubGlobal("fetch", fetch);
        render(<Overview apiBaseUrl="" />);
        await act(async () => {});
        expect(screen.getByText("#20")).toBeTruthy();
        await act(async () => vi.advanceTimersByTimeAsync(5000));
        expect(screen.getByText("#21")).toBeTruthy();
        expect(
            screen.getByLabelText(/09:32:00 Bogotá modeled market close/),
        ).toBeTruthy();
        await act(async () => vi.advanceTimersByTimeAsync(5000));
        expect(screen.getByText("#21")).toBeTruthy();
        expect(screen.queryByText("#20")).toBeNull();
        expect(
            screen.getByLabelText(/09:32:00 Bogotá modeled market close/),
        ).toBeTruthy();
    });

    it("ignores evidence beyond the receipt or discovery fence and preserves observed events", () => {
        const snapshot = report();
        snapshot.latest.evidence?.push(
            {
                timeframe: "M1",
                nominal_close: available,
                available_by: "2026-08-06T14:31:09.000001Z",
                sequence: 20,
            },
            {
                timeframe: "M1",
                nominal_close: close,
                available_by: available,
                sequence: 21,
            },
            {
                timeframe: "M1",
                nominal_close: close,
                available_by: "2026-08-06T14:32:00Z",
                sequence: 20,
            },
        );
        const lane = snapshot.latest.lanes[0].lifecycle;
        lane.steps.push(
            {
                nominal_transition: {
                    at_utc: close,
                    state: "WaitingForM5Confirmation",
                    reason: "DecisiveTakeAndTargetFixed",
                },
                evidence: {
                    discovery_host_utc_candidate: available,
                    candle: { sequence: 20 },
                },
            },
            {
                nominal_transition: {
                    at_utc: close,
                    state: "WaitingForM1Realignment",
                    reason: "UniqueM5TriggerObserved",
                },
                evidence: {
                    discovery_host_utc_candidate: available,
                    candle: { sequence: 21 },
                },
            },
        );
        const observation = projectObservation(snapshot);
        expect(observation?.candle?.sequence).toBe(20);
        expect(
            observation?.evidence.find(
                ({ label }) => label === "Liquidity take",
            )?.lanes[0].text,
        ).toBe("Observed");
        expect(
            observation?.evidence.find(({ label }) => label === "M5 SC / IFVG")
                ?.lanes,
        ).toEqual([]);
    });

    it("uses Bogotá's fixed entry window at the original cut", () => {
        const date = "2026-08-06";
        expect(entryWindowAt(date + "T13:29:00Z", date)).toEqual({
            progress: 0,
            remainingMinutes: null,
        });
        expect(entryWindowAt(date + "T13:30:00Z", date)).toEqual({
            progress: 0,
            remainingMinutes: 180,
        });
        expect(entryWindowAt(date + "T15:00:00Z", date)).toEqual({
            progress: 0.5,
            remainingMinutes: 90,
        });
        expect(entryWindowAt(date + "T16:30:00Z", date)).toEqual({
            progress: 1,
            remainingMinutes: null,
        });
        expect(entryWindowAt("2026-08-07T13:30:00Z", date)).toBeNull();
    });

    it("preserves supplied verdict categories without deriving from individual evidence", () => {
        render(
            <CurrentVerdict
                verdict="human_validation_required"
                evaluatedAt={close}
            />,
        );
        expect(screen.getByText("Human validation required")).toBeTruthy();
        expect(
            screen
                .getByText("2026-08-06 09:31:00 Bogotá")
                .getAttribute("datetime"),
        ).toBe(close);
    });

    it("makes contextual destinations reachable and leaves Forex planned", async () => {
        vi.stubGlobal(
            "fetch",
            vi.fn().mockResolvedValue(new Response(null, { status: 404 })),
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
        ).toBeTruthy();
        await user.click(
            within(
                screen.getByRole("navigation", { name: "Portfolio views" }),
            ).getByRole("link", { name: "Overview" }),
        );
        await user.click(
            await screen.findByRole("link", { name: /Forex.*Planned/ }),
        );
        expect(
            await screen.findByRole("heading", {
                name: "Forex",
            }),
        ).toBeTruthy();
        expect(screen.getAllByText("Planned").length).toBeGreaterThan(0);
    });
});

describe("Capital Journey with isolated equity evidence", () => {
    it("inspects and pins exact points by keyboard without changing the capital snapshot", async () => {
        const user = userEvent.setup();
        render(
            <Capital
                snapshot={{
                    equity: 1750,
                    currency: "USD",
                    at: available,
                    scope: "Test ledger",
                    period: "Test period",
                    accumulatedReturn: 0.1,
                    netPnl: 150,
                    winRate: 0.5,
                    profitFactor: "not-applicable",
                    operations: 2,
                }}
                history={{
                    status: "available",
                    currency: "USD",
                    points: [
                        { at: "2026-08-05T20:00:00Z", equity: 1600 },
                        { at: available, equity: 1750 },
                    ],
                }}
            />,
        );
        const chart = screen.getByRole("slider", { name: "Capital Journey" });
        expect(chart.getAttribute("aria-valuenow")).toBe("2");
        chart.focus();
        await user.keyboard("{Home}{Enter}");
        expect(chart.getAttribute("aria-valuetext")).toMatch(
            /\$1,600\.00.+Pinned/,
        );
        expect(screen.getByText("$1,750.00")).toBeTruthy();
        expect(
            screen.getByText("Net P&L").nextElementSibling?.textContent,
        ).toBe("+$150.00");
        expect(
            screen.getByText("Win rate").nextElementSibling?.textContent,
        ).toBe("50.0%");
        expect(
            screen.getByText("Profit factor").nextElementSibling?.textContent,
        ).toBe("N/A");
        await user.keyboard("{Escape}");
        expect(chart.getAttribute("aria-valuetext")).toMatch(/\$1,750\.00/);
        expect(chart.getAttribute("aria-valuetext")).not.toContain("Pinned");
    });

    it("distinguishes missing, loading, failed and verified empty history", () => {
        const { rerender } = render(
            <Capital snapshot={null} history={{ status: "unavailable" }} />,
        );
        expect(screen.getByText("Equity history unavailable")).toBeTruthy();
        rerender(<Capital snapshot={null} history={{ status: "loading" }} />);
        expect(screen.getByText("Loading equity history…")).toBeTruthy();
        rerender(<Capital snapshot={null} history={{ status: "error" }} />);
        expect(
            screen.getByText("Equity history could not be loaded."),
        ).toBeTruthy();
        rerender(
            <Capital
                snapshot={null}
                history={{ status: "available", currency: "USD", points: [] }}
            />,
        );
        expect(
            screen.getByText("No observations in this period."),
        ).toBeTruthy();
        expect(screen.queryByRole("slider")).toBeNull();
    });
});
