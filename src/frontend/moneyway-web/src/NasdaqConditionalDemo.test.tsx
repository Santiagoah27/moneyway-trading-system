import { act, fireEvent, render, screen, within } from "@testing-library/react";
import { afterEach, expect, it, vi } from "vitest";
import { NasdaqConditionalDemo } from "./NasdaqConditionalDemo";

const api = "http://localhost:5080";
const route = api + "/api/nasdaq/conditional-demo";
const candidates = ["V2", "V3"].map(
    (v) => "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-" + v,
);
const prepared = "2026-12-11T13:00:07.02831+00:00";
const latestReceipt = "2026-12-11T16:29:08.318061+00:00";
const recorded = {
    session_date: "2026-12-11",
    boundary: { sequence: 13081 },
    receipts_consumed: 589,
    progress: candidates.map((candidate_id) => ({
        candidate_id,
        receipt_sequence: 12874,
        observed_at_host_utc_candidate: prepared,
        state: "Prepared",
        reason: "CompletePreparation",
        outcome: null,
    })),
    latest: {
        observed_through_host_utc_candidate: latestReceipt,
        preparation: { as_of_utc: prepared },
        blocker: null,
        closure: {
            native_minus_utc_seconds: 7200,
            modeled_closure_start_utc: "2026-12-10T22:00:00+00:00",
            modeled_closure_end_utc: "2026-12-10T23:00:00+00:00",
            unresolved_evidence: ["ExactDemoQuoteScheduleNotVerified"],
        },
        lanes: candidates.map((candidate_id) => ({
            lifecycle: {
                candidate_id,
                blocker: "RequiredM1CoverageUnavailable",
                nominal_projection: {
                    state: "InsufficientEvidence",
                    reason: "RequiredM1CoverageUnavailable",
                },
                steps: [],
                bracket: null,
            },
            simulation: null,
            outcome_observed_by_host_utc_candidate: null,
        })),
    },
};

function synthetic(status: "Incomplete" | "TakeProfit" | "StopLoss") {
    const open = status === "Incomplete";
    const sequence = open ? 2 : 3;
    const observed = open ? "2026-10-21T13:53:03Z" : "2026-10-21T13:55:03Z";
    const outcome = {
        status,
        reason: open
            ? "NoExitBeforeDatasetCutoff"
            : status === "TakeProfit"
              ? "TargetOnlyInMinute"
              : "StopOnlyInMinute",
        direction: "Bullish",
        entry_utc: "2026-10-21T13:52:00Z",
        entry_price: 105,
        stop: 94,
        target: 120,
        exit_evidence_close_utc: open ? null : "2026-10-21T13:55:00Z",
        exit_price: open ? null : status === "TakeProfit" ? 120 : 94,
        gross_r: open ? null : status === "TakeProfit" ? 15 / 11 : -1,
    };
    return {
        session_date: "2026-10-21",
        boundary: { sequence },
        receipts_consumed: sequence,
        progress: candidates.map((candidate_id) => ({
            candidate_id,
            receipt_sequence: sequence,
            observed_at_host_utc_candidate: observed,
            state: open ? "Open" : status,
            reason: outcome.reason,
            outcome,
        })),
        latest: {
            observed_through_host_utc_candidate: observed,
            preparation: { as_of_utc: "2026-10-21T13:00:02Z" },
            blocker: null,
            closure: null,
            lanes: candidates.map((candidate_id) => ({
                lifecycle: {
                    candidate_id,
                    blocker: null,
                    nominal_projection: {
                        state: "EligibleForProtectionAndReservationEvaluation",
                        reason: "FirstEligibleRealignmentObserved",
                    },
                    steps: [
                        {
                            nominal_transition: {
                                at_utc: "2026-10-21T13:51:00Z",
                                reason: "FirstEligibleRealignmentObserved",
                            },
                            evidence: {
                                discovery_host_utc_candidate:
                                    "2026-10-21T13:51:02Z",
                                candle: { sequence: 2 },
                            },
                        },
                    ],
                    bracket: { structurally_eligible: true, blocker: null },
                },
                simulation: {
                    reserved_at_utc: "2026-10-21T13:51:00Z",
                    outcome,
                },
                outcome_observed_by_host_utc_candidate: observed,
            })),
        },
    };
}

function openView(source: string) {
    const view = render(
        <NasdaqConditionalDemo apiBaseUrl={api} evidenceSource={source} />,
    );
    fireEvent.click(
        screen.getByRole("button", { name: "Ver simulación por recibos" }),
    );
    return view;
}

afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
    history.replaceState(null, "", "/");
});

it("opens from the Demo link and shows the sealed December session without an entry", async () => {
    const fetchMock = vi.fn().mockResolvedValue(Response.json(recorded));
    vi.stubGlobal("fetch", fetchMock);
    history.replaceState(null, "", "/#nasdaq-conditional-demo");
    render(
        <NasdaqConditionalDemo apiBaseUrl={api} evidenceSource="recorded" />,
    );
    expect(screen.getByRole("status").textContent).toContain("Cargando");
    expect(await screen.findByText("#13081 · 589 recibos")).toBeTruthy();
    expect(fetchMock).toHaveBeenCalledWith(
        route,
        expect.objectContaining({ cache: "no-store" }),
    );
    expect(screen.getByText(/Recibos de mercado grabados/)).toBeTruthy();
    expect(
        screen.getByText("2026-12-11 11:29:08").getAttribute("datetime"),
    ).toBe(latestReceipt);
    expect(
        screen.getAllByText("Falta la cobertura M1 requerida."),
    ).toHaveLength(2);
    expect(
        screen.getByText("Sin entradas hipotéticas en este corte."),
    ).toBeTruthy();
    expect(screen.getByText("ExactDemoQuoteScheduleNotVerified")).toBeTruthy();
});

it.each(["TakeProfit", "StopLoss"] as const)(
    "refreshes an open synthetic position to %s and stops refreshing on unmount",
    async (outcome) => {
        vi.useFakeTimers();
        const fetchMock = vi
            .fn()
            .mockImplementationOnce(async () =>
                Response.json(synthetic("Incomplete")),
            )
            .mockImplementation(async () => Response.json(synthetic(outcome)));
        vi.stubGlobal("fetch", fetchMock);
        const view = openView("synthetic");
        await act(async () => {});
        expect(screen.getByText(/Demostración sintética/)).toBeTruthy();
        const position = within(
            screen
                .getByRole("heading", { name: "Lifecycle V2 · Abierta" })
                .closest("article")!,
        );
        expect(position.getByText("94 / 120")).toBeTruthy();
        expect(position.getByText(/BUY 105/)).toBeTruthy();
        expect(position.getByText("2026-10-21 08:52:00")).toBeTruthy();
        const step = screen.getAllByText("2026-10-21 08:51:02")[0];
        expect(step.getAttribute("datetime")).toBe("2026-10-21T13:51:02Z");

        await act(async () => vi.advanceTimersByTimeAsync(5000));
        const closed = within(
            screen
                .getByRole("heading", {
                    name:
                        "Lifecycle V2 · Cerrada por " +
                        (outcome === "TakeProfit" ? "TP" : "SL"),
                })
                .closest("article")!,
        );
        expect(
            closed.getByText(
                outcome === "TakeProfit" ? "120 / 1.3636" : "94 / -1.0000",
            ),
        ).toBeTruthy();
        expect(closed.getByText("2026-10-21 08:55:00")).toBeTruthy();
        expect(closed.getByText("2026-10-21 08:55:03")).toBeTruthy();
        expect(
            screen.queryByRole("heading", { name: "Lifecycle V2 · Abierta" }),
        ).toBeNull();

        const signal = fetchMock.mock.calls[1][1].signal as AbortSignal;
        view.unmount();
        expect(signal.aborted).toBe(true);
        await act(async () => vi.advanceTimersByTimeAsync(5000));
        expect(fetchMock).toHaveBeenCalledTimes(2);
    },
);

it("retries unpublished or unavailable data and marks the last known report on failure", async () => {
    vi.useFakeTimers();
    vi.stubGlobal(
        "fetch",
        vi
            .fn()
            .mockResolvedValueOnce(new Response(null, { status: 404 }))
            .mockResolvedValueOnce(new Response(null, { status: 503 }))
            .mockResolvedValueOnce(Response.json(recorded))
            .mockRejectedValue(new TypeError("Network unavailable")),
    );
    openView("recorded");
    await act(async () => {});
    expect(screen.getByRole("status").textContent).toContain(
        "No hay un informe publicado.",
    );
    await act(async () => vi.advanceTimersByTimeAsync(5000));
    expect(screen.getByRole("status").textContent).toContain(
        "Informe condicional no disponible.",
    );
    await act(async () => vi.advanceTimersByTimeAsync(5000));
    expect(screen.getByText("#13081 · 589 recibos")).toBeTruthy();
    await act(async () => vi.advanceTimersByTimeAsync(5000));
    expect(screen.getByRole("status").textContent).toContain(
        "Se muestra el último informe disponible.",
    );
    expect(screen.getByText("#13081 · 589 recibos")).toBeTruthy();
});
