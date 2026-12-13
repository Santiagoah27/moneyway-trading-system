import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import App from "../App";
import type { ConditionalDemo } from "../api/useConditionalDemo";
import type { StrategyDefinition } from "../types/strategyDefinitions";

const definition = (id: "nasdaq" | "forex"): StrategyDefinition => ({
    strategyId: "moneyway-" + id,
    version: id + "-0.1.0-draft",
    displayName: id,
    specificationReference: `docs/strategies/${id}/strategy-specification.md`,
    ruleCount: 1,
    requiredRuleCount: 1,
    rules: [
        {
            ruleId: id === "nasdaq" ? "NQ-H4-001" : "FX-W-004",
            name: "Test rule",
            stage: "Test",
            sequence: 1,
            isRequired: true,
            definitionStatus: id === "nasdaq" ? "Confirmed" : "Unresolved",
            description: "Test-only definition",
            sourceReference: "Audited reference fixture",
        },
    ],
});

const at = "2026-06-16T13:44:00Z";
const report: ConditionalDemo = {
    session_date: "2026-06-16",
    boundary: { sequence: 42, record_sha256: "a".repeat(64) },
    receipts_consumed: 2,
    progress: [],
    latest: {
        observed_through_host_utc_candidate: at,
        prefix_manifest_sha256: "b".repeat(64),
        preparation: { as_of_utc: at },
        blocker: null,
        closure: null,
        lanes: [
            {
                lifecycle: {
                    candidate_id: "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V2",
                    version: "2.0.0",
                    blocker: "Test V2 blocker",
                    nominal_projection: null,
                    bracket: null,
                    steps: [
                        {
                            nominal_transition: {
                                at_utc: at,
                                state: "Observed",
                                reason: "Test admitted transition",
                                evidence_ids: ["UI06-TEST-STEP"],
                            },
                            evidence: {
                                discovery_host_utc_candidate: at,
                                candle: {
                                    sequence: 41,
                                    receipt_sha256: "c".repeat(64),
                                },
                            },
                        },
                        {
                            nominal_transition: {
                                at_utc: at,
                                state: "Observed",
                                reason: "Test future transition",
                                evidence_ids: ["UI06-TEST-FUTURE"],
                            },
                            evidence: {
                                discovery_host_utc_candidate:
                                    "2026-06-16T13:45:00Z",
                                candle: {
                                    sequence: 42,
                                    receipt_sha256: "a".repeat(64),
                                },
                            },
                        },
                    ],
                },
                simulation: null,
                outcome_observed_by_host_utc_candidate: null,
            },
            {
                lifecycle: {
                    candidate_id: "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V3",
                    version: "9.0.0",
                    blocker: "Test mismatched candidate",
                    steps: [],
                    nominal_projection: null,
                    bracket: null,
                },
                simulation: null,
                outcome_observed_by_host_utc_candidate: null,
            },
        ],
    },
};

function open(route: string) {
    history.replaceState(null, "", "/" + route);
    render(<App />);
}

function stub(definitions = [definition("nasdaq"), definition("forex")]) {
    const fetch = vi.fn(async (url: string) => {
        if (url.endsWith("/api/strategy-definitions"))
            return Response.json(definitions);
        if (url.endsWith("/api/nasdaq/conditional-demo"))
            return Response.json(report);
        return new Response(null, { status: 404 });
    });
    vi.stubGlobal("fetch", fetch);
    return fetch;
}

afterEach(() => {
    history.replaceState(null, "", "/");
    vi.unstubAllGlobals();
});

describe("Strategy Library and profiles", () => {
    it("loads exact draft definitions and opens supported profiles with focus and no financial results", async () => {
        stub([
            definition("nasdaq"),
            definition("forex"),
            { ...definition("nasdaq"), version: "test-other-version" },
        ]);
        const user = userEvent.setup();
        open("#strategies");
        expect(
            screen.getByRole("heading", { name: "Strategy Library" }),
        ).toBeTruthy();
        expect(await screen.findByText("nasdaq-0.1.0-draft")).toBeTruthy();
        expect(screen.queryByText("test-other-version")).toBeNull();
        expect(screen.getAllByText("Portfolio performance")).toHaveLength(2);
        expect(screen.queryByText("+8.50%")).toBeNull();
        await user.click(
            screen.getByRole("link", { name: /Open Nasdaq profile/ }),
        );
        expect(
            await screen.findByRole("heading", { name: "Nasdaq · US100" }),
        ).toBe(document.activeElement);
        expect(
            screen
                .getByRole("link", { name: "Strategies" })
                .getAttribute("aria-current"),
        ).toBe("location");
        expect(
            screen
                .getByRole("link", { name: "Open Nasdaq Demo" })
                .getAttribute("href"),
        ).toBe("#nasdaq-conditional-demo");
        await user.click(
            within(
                screen.getByRole("navigation", { name: "Strategy views" }),
            ).getByRole("link", { name: "Forex" }),
        );
        expect(await screen.findByRole("heading", { name: "Forex" })).toBe(
            document.activeElement,
        );
        expect(screen.getAllByText("Planned").length).toBeGreaterThan(0);
    });

    it("keeps the Nasdaq first-occurrence alternative and optional continuation rule explicit", async () => {
        stub();
        const user = userEvent.setup();
        open("#strategies/nasdaq");
        const stages = screen.getByRole("group", { name: /Strategy stages/ });
        expect(stages.querySelectorAll('[data-branch="or"]')).toHaveLength(2);
        expect(
            screen.getByText(/first qualifying structural change OR IFVG/),
        ).toBeTruthy();
        expect(screen.getByText(/08:30–11:00 \/ 08:30–11:30/)).toBeTruthy();
        const context = within(stages).getByRole("button", {
            name: /Market context/,
        });
        expect(
            await screen.findByText(/Definition confirmed · Required/),
        ).toBeTruthy();
        const inspector = screen.getByLabelText("Stage Inspector");
        expect(
            within(inspector).getByText(
                /Source replay classification Implemented/,
            ),
        ).toBeTruthy();
        expect(
            within(inspector).getByText(/Runtime evidence.*Unavailable/),
        ).toBeTruthy();
        context.focus();
        await user.keyboard("{ArrowRight}{ArrowRight}{ArrowRight}");
        const ifvg = within(stages).getByRole("button", { name: /IFVG/ });
        expect(document.activeElement).toBe(ifvg);
        expect(ifvg.getAttribute("aria-pressed")).toBe("true");
        expect(stages.querySelectorAll('[data-related="true"]')).toHaveLength(
            2,
        );
        await user.keyboard("{End}{ArrowLeft}");
        expect(
            within(inspector).getByText(/clean absence does not block M1/),
        ).toBeTruthy();
    });

    it("shows all six Forex patterns as alternatives and keeps breakout before retest and entry", async () => {
        stub();
        const user = userEvent.setup();
        open("#strategies/forex");
        const stages = screen.getByRole("group", { name: /Strategy stages/ });
        expect(stages.querySelectorAll('[data-branch="or"]')).toHaveLength(3);
        expect(
            screen.getByText(
                /inverse head and shoulders, double top, triple top, double bottom or triple bottom/,
            ),
        ).toBeTruthy();
        const retest = within(stages).getByRole("button", {
            name: /Breakout.*retest/,
        });
        await user.click(retest);
        const inspector = screen.getByLabelText("Stage Inspector");
        expect(
            within(inspector).getByText(
                /exclude entry on the breakout candle and wait for a retest/,
            ),
        ).toBeTruthy();
        expect(
            within(inspector).getAllByText(/BlockedByUnresolvedSpecification/),
        ).toHaveLength(2);
        await user.keyboard("{ArrowRight}");
        expect(
            within(inspector).getByText(/Wait for that signal candle to close/),
        ).toBeTruthy();
    });

    it("uses hash tabs, focus and read-only version data and shows separate availability", async () => {
        stub();
        const user = userEvent.setup();
        open("#strategies/nasdaq");
        await user.click(screen.getByRole("link", { name: "Versions" }));
        expect(await screen.findByRole("heading", { name: "Versions" })).toBe(
            document.activeElement,
        );
        expect(
            screen.getByText("Activation record").nextElementSibling
                ?.textContent,
        ).toBe("Unavailable");
        expect(
            screen.queryByRole("button", {
                name: /activate|promote|edit version/i,
            }),
        ).toBeNull();
        await user.click(
            screen.getByRole("link", { name: "Evaluator coverage" }),
        );
        expect(
            await screen.findByText(
                /Deployed evaluator coverage · Unavailable/,
            ),
        ).toBeTruthy();
        await user.click(
            screen.getByRole("link", { name: "Historical validation" }),
        );
        expect(
            await screen.findByText(
                /Independent historical validation · Unavailable/,
            ),
        ).toBeTruthy();
        await user.click(screen.getByRole("link", { name: "Backtesting" }));
        expect(
            await screen.findByRole("heading", { name: "Backtesting" }),
        ).toBeTruthy();
        await user.click(screen.getByRole("link", { name: "Replay Lab" }));
        expect(
            await screen.findByRole("heading", { name: "Replay Lab" }),
        ).toBeTruthy();
    });

    it("links the exact conditional candidate and excludes future and mismatched observations", async () => {
        stub();
        open("#strategies/nasdaq/experiments");
        expect(await screen.findByText(/UI06-TEST-STEP/)).toBeTruthy();
        expect(
            screen.getByText(/nasdaq-conditional-h1-lifecycle-v3.md/),
        ).toBeTruthy();
        expect(
            screen.queryByText(/Test mismatched candidate|UI06-TEST-FUTURE/),
        ).toBeNull();
        const link = screen.getByRole("link", {
            name: /Inspect matching Market snapshot/,
        });
        expect(link.getAttribute("href")).toMatch(
            /#market@.*receipt=.*candidate=EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V2&version=2.0.0/,
        );
    });

    it("keeps unknown routes safe and distinguishes empty, loading and query failure", async () => {
        const fetch = stub([]);
        const user = userEvent.setup();
        open("#strategies/unsupported");
        expect(
            screen.getByRole("heading", { name: "Strategy unavailable" }),
        ).toBeTruthy();
        expect(fetch).not.toHaveBeenCalled();
        await user.click(
            screen.getByRole("link", { name: "Return to Strategy Library" }),
        );
        expect(
            await screen.findByText(
                "No matching versioned definition was published.",
            ),
        ).toBeTruthy();
        fetch.mockResolvedValue(new Response(null, { status: 503 }));
        await user.click(screen.getByRole("link", { name: "Overview" }));
        await user.click(screen.getByRole("link", { name: "Strategies" }));
        expect(await screen.findByRole("alert")).toBeTruthy();
    });

    it("reaches both profiles from Strategy Comparison", async () => {
        stub();
        const user = userEvent.setup();
        open("#performance");
        const comparison = screen.getByRole("navigation", {
            name: "Strategy profiles",
        });
        expect(
            within(comparison)
                .getByRole("link", { name: "Forex" })
                .getAttribute("href"),
        ).toBe("#strategies/forex");
        await user.click(
            within(comparison).getByRole("link", { name: /Nasdaq/ }),
        );
        expect(
            await screen.findByRole("heading", { name: "Nasdaq · US100" }),
        ).toBeTruthy();
    });
});
