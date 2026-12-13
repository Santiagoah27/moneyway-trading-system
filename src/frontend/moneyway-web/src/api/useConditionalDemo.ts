import { useEffect, useState } from "react";
import { atMost } from "../research/observation/sessionEvidence";

type Outcome = {
    status: string;
    reason: string;
    direction: string;
    entry_utc: string | null;
    entry_price: number | null;
    stop: number | null;
    target: number | null;
    exit_evidence_close_utc: string | null;
    exit_price: number | null;
    gross_r: number | null;
};

type Update = {
    candidate_id: string;
    receipt_sequence: number;
    observed_at_host_utc_candidate: string;
    state: string;
    reason: string | null;
    outcome: Outcome | null;
};

type Lane = {
    lifecycle: {
        candidate_id: string;
        version?: string;
        blocker: string | null;
        nominal_projection: {
            state: string;
            reason: string;
            operating_date?: string;
            instrument?: string;
            provider?: string;
            as_of_utc?: string;
            optional_continuation_fvg_ids?: string[];
        } | null;
        steps: {
            nominal_transition: {
                at_utc: string;
                state: string;
                reason: string;
                evidence_ids?: string[];
            };
            evidence: {
                discovery_host_utc_candidate: string;
                candle: {
                    sequence: number;
                    timeframe?: string;
                    nominal_close?: string;
                    receipt_sha256?: string;
                    native_open?: { raw: number; display: string };
                };
            };
        }[];
        bracket: {
            structurally_eligible: boolean;
            blocker: string | null;
        } | null;
    };
    simulation: {
        reserved_at_utc: string | null;
        outcome: Outcome | null;
    } | null;
    outcome_observed_by_host_utc_candidate: string | null;
};

export type ConditionalDemo = {
    session_date: string;
    boundary: { sequence: number; record_sha256?: string };
    receipts_consumed: number;
    progress: Update[];
    latest: {
        observed_through_host_utc_candidate: string;
        preparation: { as_of_utc: string };
        blocker: string | null;
        prefix_manifest_sha256?: string | null;
        price_basis?: string;
        closure: {
            native_minus_utc_seconds: number;
            modeled_closure_start_utc: string;
            modeled_closure_end_utc: string;
            unresolved_evidence: string[];
        } | null;
        evidence?: {
            timeframe: string;
            nominal_close: string;
            available_by: string;
            sequence: number;
        }[];
        lanes: Lane[];
    };
};

export function useConditionalDemo(apiBaseUrl: string, requested: boolean) {
    const [report, setReport] = useState<ConditionalDemo | null>(null);
    const [status, setStatus] = useState<
        "loading" | "missing" | "error" | "ready"
    >("loading");

    useEffect(() => {
        if (!requested) return;
        const controller = new AbortController();
        let timer: number;

        async function refresh() {
            try {
                const response = await fetch(
                    apiBaseUrl + "/api/nasdaq/conditional-demo",
                    {
                        signal: controller.signal,
                        cache: "no-store",
                    },
                );
                if (controller.signal.aborted) return;
                if (response.status === 404) {
                    setStatus("missing");
                    return;
                }
                if (!response.ok)
                    throw new Error("Conditional report unavailable");
                const snapshot = (await response.json()) as ConditionalDemo;
                if (controller.signal.aborted) return;
                setReport((current) => {
                    if (!current) return snapshot;
                    const before = current.boundary;
                    const after = snapshot.boundary;
                    if (
                        snapshot.session_date < current.session_date ||
                        !atMost(
                            current.latest.observed_through_host_utc_candidate,
                            snapshot.latest.observed_through_host_utc_candidate,
                        )
                    )
                        return current;
                    if (snapshot.session_date === current.session_date) {
                        if (after.sequence < before.sequence) return current;
                        if (
                            after.sequence === before.sequence &&
                            after.record_sha256 &&
                            before.record_sha256 &&
                            after.record_sha256 !== before.record_sha256
                        )
                            return current;
                    }
                    return snapshot;
                });
                setStatus("ready");
            } catch {
                if (!controller.signal.aborted) setStatus("error");
            } finally {
                if (!controller.signal.aborted)
                    timer = window.setTimeout(refresh, 5000);
            }
        }

        void refresh();
        return () => {
            controller.abort();
            window.clearTimeout(timer);
        };
    }, [apiBaseUrl, requested]);

    return { report, status };
}
