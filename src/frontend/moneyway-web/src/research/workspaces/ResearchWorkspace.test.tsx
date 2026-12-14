import { fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import App from "../../App";
import {
    early,
    late,
    historical,
    historicalFrame,
    runs,
    snapshots,
} from "../../test/researchWorkspaceFixture";
import { ResearchWorkspace } from "./ResearchWorkspace";
import { asOfSnapshot } from "./researchRead";

afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
    history.replaceState(null, "", "/");
});

function renderWorkspace(route: string) {
    return render(
        <ResearchWorkspace
            route={route}
            api=""
            runs={runs}
            snapshots={snapshots}
        />,
    );
}
const unavailable = () =>
    vi.stubGlobal(
        "fetch",
        vi.fn(async () => new Response(null, { status: 404 })),
    );
const field = (label: string) =>
    screen.getByText(label, { selector: "dt" }).nextElementSibling?.textContent;

describe("Research workspaces", () => {
    it("routes under Strategies and preserves the legacy workspace", async () => {
        unavailable();
        history.replaceState(null, "", "/#strategies/forex");
        const user = userEvent.setup();
        render(<App />);
        await user.click(screen.getByRole("link", { name: "Backtesting" }));
        expect(
            await screen.findByRole("heading", { name: "Backtesting" }),
        ).toBe(document.activeElement);
        expect(
            screen
                .getByRole("link", { name: "Strategies" })
                .getAttribute("aria-current"),
        ).toBe("location");
        await user.click(screen.getByRole("link", { name: "Replay Lab" }));
        expect(await screen.findByRole("heading", { name: "Replay Lab" })).toBe(
            document.activeElement,
        );
        expect(screen.getByText(/Forex is planned/)).toBeTruthy();
        expect(screen.getByRole("button", { name: "Play" })).toHaveProperty(
            "disabled",
            true,
        );
    });

    it("separates modeled R, abstentions, coverage, incompatible comparisons and admission", async () => {
        unavailable();
        const user = userEvent.setup();
        renderWorkspace("#backtesting/nasdaq");
        expect(field("Modeled result")).toBe("1.75 R");
        expect(field("Abstentions")).toBe("4");
        expect(field("Hypothetical losses")).toBe("1");
        expect(field("Currency and costs")).toBe("Unavailable");
        await user.selectOptions(
            screen.getByLabelText("Compare with"),
            "UI07-QA-run-C",
        );
        expect(screen.getByText(/Incompatible comparison scope/)).toBeTruthy();
        await user.selectOptions(
            screen.getByLabelText("Compare with"),
            "UI07-QA-run-B",
        );
        expect(screen.getByText(/Comparable scope.*0.25 R/)).toBeTruthy();
        await user.click(
            screen.getByRole("button", { name: "Temporal admission" }),
        );
        expect(field("Admission record")).toBe("Unavailable");
    });

    it("excludes future evidence and full plot state on rewind and restores the exact candle anchor", async () => {
        unavailable();
        const user = userEvent.setup();
        const { container } = renderWorkspace("#replay/nasdaq");
        const evidence = () =>
            within(
                container.querySelector(
                    ".mw-portfolio-grid > div:last-child",
                )! as HTMLElement,
            );
        expect(
            screen
                .getByRole("slider", { name: "Replay timeline" })
                .getAttribute("aria-valuetext"),
        ).toBe(early);
        expect(
            evidence().queryByRole("button", { name: /QA future evidence/ }),
        ).toBeNull();
        expect(screen.queryByText(/UI07-QA-33/)).toBeNull();
        expect(screen.queryByText(/QA future geometry/)).toBeNull();
        await user.click(
            evidence().getByRole("button", { name: /QA missing anchor/ }),
        );
        expect(
            screen.getByRole("button", {
                name: "Exact candle anchor unavailable",
            }),
        ).toHaveProperty("disabled", true);
        await user.click(screen.getByRole("button", { name: "Next" }));
        const slider = screen.getByRole("slider", { name: "Replay timeline" });
        expect(slider.getAttribute("aria-valuetext")).toBe(late);
        expect(
            screen.getByText(
                /UI07-QA-33.*QA closed result.*dossier unavailable/,
            ),
        ).toBeTruthy();
        expect(screen.queryByRole("link", { name: /UI07-QA-33/ })).toBeNull();
        expect(
            screen.getByRole("button", { name: "QA future geometry" }),
        ).toBeTruthy();
        await user.click(
            evidence().getByRole("button", { name: /QA future evidence/ }),
        );
        await user.click(
            screen.getByRole("button", { name: "Inspect closed candle" }),
        );
        expect(document.activeElement?.getAttribute("aria-valuetext")).toMatch(
            /190.*Pinned/,
        );
        await user.click(screen.getByRole("button", { name: "Previous" }));
        expect(
            screen
                .getByRole("slider", { name: "Price Action" })
                .getAttribute("aria-valuetext"),
        ).not.toMatch(/190|Pinned/);
        expect(screen.queryByText(/UI07-QA-33/)).toBeNull();
        expect(
            screen.queryByRole("button", { name: "Inspect closed candle" }),
        ).toBeNull();
    });

    it("leaves the as-of projection identical when later candles, evidence and operation outcomes are appended", () => {
        const full = snapshots[0];
        const view = full.view!;
        const stripped = {
            ...full,
            operation: undefined,
            view: {
                ...view,
                series: {
                    ...view.series,
                    M5: view.series.M5!.slice(0, -1),
                    M1: [],
                },
                candidates: view.candidates.map((candidate) => ({
                    ...candidate,
                    traces: candidate.traces.filter(
                        ({ id }) => id !== "QA-future",
                    ),
                    annotations: [],
                })),
            },
        };
        expect(asOfSnapshot(full)).toEqual(asOfSnapshot(stripped));
    });

    it("plays, pauses and resets published snapshot positions only", async () => {
        unavailable();
        vi.useFakeTimers();
        renderWorkspace("#replay/nasdaq");
        const timeline = screen.getByRole("slider", {
            name: "Replay timeline",
        });
        fireEvent.click(screen.getByRole("button", { name: "Play" }));
        fireEvent.click(screen.getByRole("button", { name: "Pause" }));
        await vi.advanceTimersByTimeAsync(1000);
        expect(timeline.getAttribute("aria-valuetext")).toBe(early);
        fireEvent.click(screen.getByRole("button", { name: "Play" }));
        await vi.advanceTimersByTimeAsync(1000);
        vi.useRealTimers();
        expect(await screen.findByText("Snapshot 2 of 2")).toBeTruthy();
        fireEvent.click(screen.getByRole("button", { name: "Reset" }));
        expect(timeline.getAttribute("aria-valuetext")).toBe(early);
    });

    it("reads exact configured frames and clears the later verdict before loading the earlier frame", async () => {
        const get = vi.fn(async (url: string) => {
            if (url.endsWith("/api/strategy-definitions"))
                return Response.json([]);
            if (!url.includes("frameStep")) return Response.json(historical);
            expect(url).toContain(
                "frameStep=3&reportSha256=" + historical.reportSha256,
            );
            return Response.json({
                ...historical,
                selectedFrame: historicalFrame(3, early),
                navigation: {
                    ...historical.navigation,
                    selectedStep: 3,
                    previousStep: null,
                    nextStep: 8,
                },
            });
        });
        vi.stubGlobal("fetch", get);
        const user = userEvent.setup();
        render(<ResearchWorkspace route="#replay/nasdaq" api="" />);
        expect(await screen.findByText("HumanValidationRequired")).toBeTruthy();
        await user.click(screen.getByRole("button", { name: "Previous" }));
        expect(await screen.findByText(/Published frame 3/)).toBeTruthy();
        expect(screen.queryByText("HumanValidationRequired")).toBeNull();
        expect(
            screen.queryByRole("slider", { name: "Price Action" }),
        ).toBeNull();
        expect(get).toHaveBeenCalledTimes(3);
    });

    it("rejects a mismatched frame and retries the same reported reset boundary", async () => {
        let requests = 0;
        vi.stubGlobal(
            "fetch",
            vi.fn(async (url: string) => {
                if (url.endsWith("/api/strategy-definitions"))
                    return Response.json([]);
                if (!url.includes("frameStep"))
                    return Response.json(historical);
                requests++;
                return Response.json({
                    ...historical,
                    reportSha256:
                        requests === 1
                            ? "b".repeat(64)
                            : historical.reportSha256,
                    selectedFrame: historicalFrame(3, early),
                    navigation: {
                        ...historical.navigation,
                        selectedStep: 3,
                        previousStep: null,
                        nextStep: 8,
                    },
                });
            }),
        );
        const user = userEvent.setup();
        render(<ResearchWorkspace route="#replay/nasdaq" api="" />);
        const reset = await screen.findByRole("button", { name: "Reset" });
        await screen.findByText("HumanValidationRequired");
        await user.click(reset);
        expect(await screen.findByRole("alert")).toHaveProperty(
            "textContent",
            expect.stringContaining("could not be verified"),
        );
        expect(screen.queryByText("HumanValidationRequired")).toBeNull();
        await user.click(reset);
        expect(await screen.findByText(/Published frame 3/)).toBeTruthy();
        expect(requests).toBe(2);
    });
});
