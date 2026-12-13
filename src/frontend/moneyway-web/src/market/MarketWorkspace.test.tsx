import { act, fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, expect, it, vi } from "vitest";
import App from "../App";
import { MarketSurface, MarketWorkspace } from "./MarketWorkspace";
import {
    admittedAnnotations,
    admittedCandles,
    admittedTraces,
    type Candle,
    type Frame,
    type MarketView,
} from "./marketEvidence";

const scope = "test market receipt";
const at = (minute: number) =>
    new Date(Date.UTC(2026, 7, 6, 14, minute)).toISOString();
const bar = (
    id: string,
    frame: Frame,
    minute: number,
    bearish = false,
): Candle => ({
    id,
    frame,
    scope,
    opened: at(minute - 1),
    closed: at(minute),
    available: at(minute),
    open: bearish ? 113 : 110,
    high: 115,
    low: 108,
    close: bearish ? 109 : 114,
});
function fixture(): MarketView {
    return {
        scope,
        cutoff: at(30),
        session: "2026-08-06",
        receipt: 12,
        instrument: "US100",
        provider: "Synthetic test source",
        series: {
            M5: Array.from({ length: 30 }, (_, i) =>
                bar("m5-" + i, "M5", i + 1, i % 2 === 1),
            ),
            H1: [bar("h1-available", "H1", 6), bar("h1-later", "H1", 16)],
            M1: [bar("m1-available", "M1", 13)],
        },
        candidates: [
            {
                id: "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V2",
                version: "2.0.0",
                traces: [
                    {
                        id: "confirmed-v2",
                        scope,
                        stage: 2,
                        state: "Observed",
                        reason: "Recorded structure",
                        at: at(11),
                        available: at(11),
                        receipt: 12,
                        candleId: "m5-10",
                    },
                ],
                annotations: [
                    {
                        id: "annotation",
                        scope,
                        layer: "Structural change",
                        evidenceId: "confirmed-v2",
                        candleId: "m5-10",
                        label: "Recorded level",
                        low: 113,
                        high: 113,
                        available: at(11),
                    },
                ],
            },
            {
                id: "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V3",
                version: "3.0.0",
                traces: [
                    {
                        id: "coverage-v3",
                        scope,
                        stage: -1,
                        state: "Blocked",
                        reason: "Required M1 coverage unavailable",
                        available: at(28),
                        receipt: 12,
                    },
                ],
                annotations: [],
            },
        ],
    };
}

afterEach(() => {
    history.replaceState(null, "", "/");
    vi.unstubAllGlobals();
    vi.useRealTimers();
});

it("renders the Market route with the actual metadata-only contract and safe navigation", async () => {
    vi.stubGlobal(
        "fetch",
        vi.fn().mockResolvedValue(
            Response.json({
                session_date: "2026-08-06",
                boundary: { sequence: 12 },
                latest: {
                    observed_through_host_utc_candidate: at(30),
                    blocker: "RequiredM1CoverageUnavailable",
                    lanes: [
                        {
                            lifecycle: {
                                candidate_id: fixture().candidates[0].id,
                                version: "2.0.0",
                                steps: [],
                                nominal_projection: {
                                    state: "InsufficientEvidence",
                                    instrument: "US100",
                                    provider: "test-provider",
                                },
                            },
                        },
                    ],
                },
            }),
        ),
    );
    history.replaceState(null, "", "/#market");
    render(<App />);
    expect(await screen.findByText("#12")).toBeTruthy();
    expect(
        screen
            .getByRole("link", { name: "Market" })
            .getAttribute("aria-current"),
    ).toBe("page");
    expect(
        screen.getByRole("heading", { name: /Nasdaq · US100/ }),
    ).toBeTruthy();
    expect(
        screen.getByRole<HTMLButtonElement>("button", {
            name: "5M unavailable",
        }).disabled,
    ).toBe(true);
    expect(screen.getByText("No verified verdict at this cut.")).toBeTruthy();
    expect(screen.queryByText(/^wait$/i)).toBeNull();
    expect(
        screen.getByText(
            "No price candle link is available for this evidence.",
        ),
    ).toBeTruthy();
    expect(
        screen
            .getByRole("link", { name: "Conditional Demo" })
            .getAttribute("href"),
    ).toBe("#nasdaq-conditional-demo");
    expect(
        screen
            .getByRole("link", { name: "Historical workspace" })
            .getAttribute("href"),
    ).toBe("#nasdaq-historical-demo");
});

it("rejects a timestamp deep link that cannot be bound and preserves the Market route", async () => {
    vi.stubGlobal(
        "fetch",
        vi.fn().mockResolvedValue(
            Response.json({
                session_date: "2026-08-06",
                boundary: { sequence: 12 },
                latest: {
                    observed_through_host_utc_candidate: at(30),
                    lanes: [],
                },
            }),
        ),
    );
    history.replaceState(null, "", "/#market@" + Date.parse(at(31)));
    render(<App />);
    expect(
        await screen.findByText(/No published Market snapshot matches/),
    ).toBeTruthy();
    expect(screen.queryByText("#12")).toBeNull();
    expect(
        screen
            .getByRole("link", { name: "Open latest Market snapshot" })
            .getAttribute("href"),
    ).toBe("#market");
});

it.each([
    [404, "No snapshot published."],
    [503, "Snapshot query failed."],
])("distinguishes loading and lookup outcome %s", async (status, message) => {
    vi.stubGlobal(
        "fetch",
        vi.fn().mockResolvedValue(new Response(null, { status })),
    );
    render(
        <MarketWorkspace
            route="#market"
            apiBaseUrl=""
            heading={null}
            titleId="title"
        />,
    );
    expect(screen.getByText("Loading published snapshot…")).toBeTruthy();
    expect(await screen.findByText(message)).toBeTruthy();
});

it("filters invalid, duplicate, future and out-of-scope candles, trace and annotations", () => {
    const view = fixture();
    const testBar = bar("same", "M5", 20);
    view.series.M5 = [
        bar("m5-10", "M5", 11),
        testBar,
        { ...testBar, high: 116 },
        { ...bar("invalid", "M5", 21), high: 1 },
        { ...bar("wrong-scope", "M5", 22), scope: "other" },
        {
            ...bar("late-discovery", "M5", 24),
            available: "2026-08-06T14:30:00.000001Z",
        },
        bar("future", "M5", 31),
    ];
    const good = view.candidates[0];
    const trace = good.traces[0];
    const candidate = {
        ...good,
        traces: [
            ...good.traces,
            { ...trace, id: "future trace", available: at(31) },
            { ...trace, id: "future receipt", receipt: 13 },
        ],
        annotations: [
            ...good.annotations,
            {
                ...good.annotations[0],
                id: "future annotation",
                available: at(31),
            },
            { ...good.annotations[0], id: "not linked", evidenceId: "wrong" },
            { ...good.annotations[0], id: "wrong scope", scope: "other" },
        ],
    };
    const admitted = admittedCandles(view, "M5")!;
    expect(admitted.map(({ id }) => id)).toEqual(["m5-10"]);
    expect(admittedTraces(view, candidate.traces).map(({ id }) => id)).toEqual([
        "confirmed-v2",
    ]);
    expect(
        admittedAnnotations(view, candidate, admitted).map(({ id }) => id),
    ).toEqual(["annotation"]);
});

it("inspects OHLC by keyboard and pointer, retains the original pin across frames, and clears it", async () => {
    const user = userEvent.setup();
    render(<MarketSurface view={fixture()} state="Available" />);
    const chart = screen.getByRole("slider", { name: "Price Action" });
    expect(chart.querySelector('[data-direction="up"]')).toBeTruthy();
    expect(chart.querySelector('[data-direction="down"]')).toBeTruthy();
    chart.focus();
    await user.keyboard("{Home}");
    expect(chart.getAttribute("aria-valuetext")).toContain("09:01:00");
    fireEvent.pointerMove(chart, { clientX: 20, clientY: 40 });
    await user.keyboard("{End}{Enter}");
    expect(chart.getAttribute("aria-valuetext")).toContain(
        "09:30:00 Bogotá · Pinned",
    );
    await user.click(screen.getByRole("button", { name: "1H" }));
    expect(chart.getAttribute("aria-valuetext")).toContain(
        "09:16:00 Bogotá · Pinned",
    );
    await user.click(screen.getByRole("button", { name: "1M" }));
    expect(chart.getAttribute("aria-valuetext")).toContain(
        "09:13:00 Bogotá · Pinned",
    );
    await user.click(screen.getByRole("button", { name: "5M" }));
    expect(chart.getAttribute("aria-valuetext")).toContain(
        "09:30:00 Bogotá · Pinned",
    );
    chart.focus();
    await user.keyboard("{Escape}");
    expect(chart.getAttribute("aria-valuetext")).not.toContain("Pinned");
});

it("toggles only visible geometry and navigates bidirectionally through exact evidence", async () => {
    const user = userEvent.setup();
    render(<MarketSurface view={fixture()} state="Available" />);
    await user.click(screen.getByText("Layers"));
    await user.click(
        screen.getByRole("checkbox", { name: "Outline bearish candles" }),
    );
    const chart = screen.getByRole("slider");
    expect(
        chart.querySelector('[data-direction="down"][data-outline="true"]'),
    ).toBeTruthy();
    await user.click(
        screen.getByRole("checkbox", { name: "Structural change" }),
    );
    expect(screen.queryByRole("button", { name: "Recorded level" })).toBeNull();
    await user.click(
        screen.getByRole("checkbox", { name: "Structural change" }),
    );
    await user.click(screen.getByRole("button", { name: "Recorded level" }));
    const trace = within(
        screen.getByRole("complementary", { name: "Evidence Trace" }),
    );
    expect(trace.getByText("Recorded structure")).toBeTruthy();
    await user.click(
        trace.getByRole("button", { name: "Show associated candle" }),
    );
    expect(document.activeElement).toBe(chart);
    expect(chart.getAttribute("aria-valuetext")).toContain(
        "09:11:00 Bogotá · Pinned",
    );
    await user.selectOptions(
        screen.getByLabelText("Research candidate"),
        fixture().candidates[1].id,
    );
    expect(trace.getByText("Required M1 coverage unavailable")).toBeTruthy();
    expect(
        trace.queryByRole("button", { name: "Show associated candle" }),
    ).toBeNull();
    expect(screen.queryByRole("button", { name: "Recorded level" })).toBeNull();
});

it("bounds zoom and ranges and keeps the frozen receipt until Latest", async () => {
    const user = userEvent.setup();
    const view = fixture();
    const { rerender } = render(
        <MarketSurface view={view} state="Available" />,
    );
    await user.click(screen.getByRole("button", { name: "Zoom in" }));
    await user.click(screen.getByRole("button", { name: "Previous range" }));
    expect(
        screen.getByRole<HTMLButtonElement>("button", { name: "Next range" })
            .disabled,
    ).toBe(false);
    await user.click(screen.getByRole("button", { name: "Next range" }));
    const chart = screen.getByRole("slider");
    chart.focus();
    await user.keyboard("{End}{Enter}");
    await act(async () =>
        rerender(
            <MarketSurface
                view={{ ...view, scope: "new", receipt: 13, series: {} }}
                state="Available"
            />,
        ),
    );
    expect(screen.getByText("#12")).toBeTruthy();
    expect(screen.getByRole("slider").getAttribute("aria-valuetext")).toContain(
        "Pinned",
    );
    await user.click(screen.getByRole("button", { name: "Latest" }));
    expect(screen.getByText("#13")).toBeTruthy();
    expect(screen.queryByRole("slider")).toBeNull();
});

it("distinguishes a verified empty series from a missing OHLC contract", () => {
    const view = fixture();
    view.series = { M5: [] };
    render(<MarketSurface view={view} state="Available" />);
    expect(
        screen.getByText("No closed candles in this published series."),
    ).toBeTruthy();
    expect(
        screen.getByRole<HTMLButtonElement>("button", { name: "5M" }).disabled,
    ).toBe(false);
    expect(
        screen.getByRole<HTMLButtonElement>("button", {
            name: "4H unavailable",
        }).disabled,
    ).toBe(true);
});
