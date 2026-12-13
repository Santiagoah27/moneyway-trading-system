import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import App from "../App";
import { CandlestickChart } from "../market/CandlestickChart";
import { snapshots } from "../test/researchWorkspaceFixture";
import {
    PresentationProvider,
    storageKey,
    useDisplayFormat,
} from "./PresentationPreferences";
import { Settings } from "./Settings";
import { MonitorSurface } from "./SystemMonitor";

afterEach(() => {
    history.replaceState(null, "", "/");
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
    localStorage.removeItem(storageKey);
    localStorage.removeItem("unrelated");
});

describe("Utilities", () => {
    it("uses the published receipt identity and separates historical evidence from operational health", async () => {
        vi.stubGlobal(
            "fetch",
            vi.fn(async (url: string) =>
                url.endsWith("/api/nasdaq/conditional-demo")
                    ? Response.json({
                          session_date: "2026-06-14",
                          boundary: {
                              sequence: 71,
                              record_sha256: "a".repeat(64),
                          },
                          latest: {
                              observed_through_host_utc_candidate:
                                  "2026-06-14T13:30:00Z",
                              prefix_manifest_sha256: "b".repeat(64),
                              lanes: [
                                  {
                                      lifecycle: {
                                          candidate_id: "UI08-QA-candidate",
                                          version: "7.0.0",
                                          blocker: "UI08-QA blocker",
                                          steps: [],
                                          nominal_projection: null,
                                      },
                                  },
                              ],
                          },
                      })
                    : new Response(null, { status: 500 }),
            ),
        );
        history.replaceState(null, "", "/#system-monitor");
        render(<App />);
        expect(
            await screen.findByText("UI08-QA-candidate · 7.0.0"),
        ).toBeTruthy();
        expect(
            screen.getByRole("button", {
                name: "Evidence publication Historical evidence",
            }),
        ).toBeTruthy();
        expect(
            screen.getByRole("button", { name: "API service Query failed" }),
        ).toBeTruthy();
        expect(
            screen
                .getByRole("link", { name: "Inspect matching Market receipt" })
                .getAttribute("href"),
        ).toMatch(/^#market@\d+\?receipt=/);
        expect(
            within(
                screen.getByLabelText("Published event timeline"),
            ).getAllByRole("button"),
        ).toHaveLength(1);
        expect(
            screen.getByText("Ordinary admission", { selector: "dt" })
                .nextElementSibling?.textContent,
        ).toBe("Unavailable");
    });

    it("shows API self-check independently of missing telemetry and maintains navigation", async () => {
        const fetch = vi.fn(async (url: string) =>
            url.endsWith("/health")
                ? new Response("Healthy")
                : url.endsWith("/api/system/status")
                  ? Response.json({
                        status: "bootstrap",
                        executionMode: "disabled",
                        realMoneyTradingEnabled: false,
                    })
                  : new Response(null, { status: 404 }),
        );
        vi.stubGlobal("fetch", fetch);
        history.replaceState(null, "", "/#system-monitor");
        render(<App />);
        expect(
            await screen.findByRole("button", { name: "API service Healthy" }),
        ).toBeTruthy();
        expect(
            screen.getByRole("button", {
                name: /Observation Worker Unavailable/,
            }),
        ).toBeTruthy();
        expect(
            screen.getByRole("button", { name: /PostgreSQL Unavailable/ }),
        ).toBeTruthy();
        expect(
            screen.getByText("Activity unavailable for this view."),
        ).toBeTruthy();
        expect(screen.getByText("Sealed · Documented evidence")).toBeTruthy();
        expect(
            screen.getByText("Canonical admission", { selector: "dt" })
                .nextElementSibling?.textContent,
        ).toBe("Unavailable");
        await userEvent.click(
            within(
                screen.getByRole("navigation", { name: "Workspace utilities" }),
            ).getByRole("link", { name: "Settings" }),
        );
        expect(await screen.findByRole("heading", { name: "Settings" })).toBe(
            document.activeElement,
        );
        expect(fetch).toHaveBeenCalledTimes(3);
    });

    it("renders and inspects isolated historical incidents without asserting current health", async () => {
        render(
            <MonitorSurface
                services={{
                    "Market data adapter": {
                        state: "Degraded",
                        source: "UI08-QA service",
                    },
                }}
                events={[
                    {
                        id: "ui08-fixture-event",
                        at: "2026-06-14T13:30:00Z",
                        kind: "Incident",
                        component: "Market data adapter",
                        label: "UI08-QA incident",
                        source: "UI08-QA event stream",
                    },
                ]}
            />,
        );
        expect(
            screen.getByRole("button", {
                name: /Market data adapter Degraded/,
            }),
        ).toBeTruthy();
        const pulse = within(screen.getByLabelText("Published event timeline"));
        await userEvent.click(
            pulse.getByRole("button", { name: /08:30:00.*1 event/ }),
        );
        expect(screen.getByText("UI08-QA event stream")).toBeTruthy();
        await userEvent.selectOptions(
            screen.getByLabelText("Event filter"),
            "Observation",
        );
        expect(pulse.queryByRole("button")).toBeNull();
        expect(screen.getByText("No events match this filter")).toBeTruthy();
        expect(screen.queryByText("Incident history unavailable.")).toBeNull();
    });
});

function PriceAndTime() {
    const format = useDisplayFormat();
    return (
        <time dateTime={snapshots[0].asOf}>
            {format.time(snapshots[0].asOf)} · {format.price(123.45678)}
        </time>
    );
}

describe("Presentation preferences", () => {
    it("persists shared chart styling and display labels across mounts and restores only its own storage", async () => {
        const user = userEvent.setup();
        const fetch = vi.fn();
        vi.stubGlobal("fetch", fetch);
        localStorage.setItem("unrelated", "keep");
        const view = snapshots[0].view!;
        const ui = (
            <PresentationProvider>
                <Settings />
                <PriceAndTime />
                <CandlestickChart view={view} state="Fixture A" />
                <CandlestickChart view={view} state="Fixture B" />
            </PresentationProvider>
        );
        const first = render(ui);
        expect(
            (screen.getByLabelText("Bearish candles") as HTMLSelectElement)
                .value,
        ).toBe("copper");
        const before = Array.from(
            first.container.querySelectorAll(".mw-market-candle rect"),
            (node) => node.getAttribute("y"),
        );
        await user.selectOptions(
            screen.getByLabelText("Bullish candles"),
            "outline",
        );
        await user.selectOptions(
            screen.getByLabelText("Display timezone"),
            "UTC",
        );
        await user.selectOptions(screen.getByLabelText("Price precision"), "4");
        await user.selectOptions(screen.getByLabelText("Crosshair"), "hidden");
        expect(
            first.container.querySelectorAll(
                ".mw-market-candle[data-outline=true]",
            ).length,
        ).toBeGreaterThan(1);
        expect(
            first.container.querySelectorAll(
                ".mw-market-plot .mw-market-crosshair",
            ),
        ).toHaveLength(0);
        expect(
            Array.from(
                first.container.querySelectorAll(".mw-market-candle rect"),
                (node) => node.getAttribute("y"),
            ),
        ).toEqual(before);
        expect(
            screen.getByText(/13:30:00 · 123.4568/).getAttribute("datetime"),
        ).toBe(snapshots[0].asOf);
        expect(screen.getByText("[08:30, 11:00) Bogotá")).toBeTruthy();
        first.unmount();
        render(ui);
        expect(
            (screen.getByLabelText("Display timezone") as HTMLSelectElement)
                .value,
        ).toBe("UTC");
        await user.click(
            screen.getByRole("button", { name: "Reset preferences" }),
        );
        expect(
            (screen.getByLabelText("Display timezone") as HTMLSelectElement)
                .value,
        ).toBe("America/Bogota");
        expect(localStorage.getItem(storageKey)).toBeNull();
        expect(localStorage.getItem("unrelated")).toBe("keep");
        expect(fetch).not.toHaveBeenCalled();
    });

    it("recovers from invalid values and blocked local storage", async () => {
        localStorage.setItem(
            storageKey,
            '{"zone":"invalid","bearish":"outline"}',
        );
        const view = render(
            <PresentationProvider>
                <Settings />
            </PresentationProvider>,
        );
        expect(screen.getByRole("status").textContent).toContain("Unsupported");
        expect(
            (screen.getByLabelText("Bearish candles") as HTMLSelectElement)
                .value,
        ).toBe("outline");
        view.unmount();
        vi.spyOn(Storage.prototype, "getItem").mockImplementation(() => {
            throw Error("Denied");
        });
        vi.spyOn(Storage.prototype, "setItem").mockImplementation(() => {
            throw Error("Denied");
        });
        render(
            <PresentationProvider>
                <Settings />
            </PresentationProvider>,
        );
        await userEvent.selectOptions(
            screen.getByLabelText("Bearish candles"),
            "outline",
        );
        expect(
            (screen.getByLabelText("Bearish candles") as HTMLSelectElement)
                .value,
        ).toBe("outline");
        expect(screen.getByRole("status").textContent).toContain(
            "Local storage unavailable",
        );
    });
});
