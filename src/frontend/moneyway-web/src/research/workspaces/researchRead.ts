import { useEffect, useState } from "react";
import {
    getNasdaqHistoricalReport,
    HistoricalReportError,
} from "../../api/nasdaqHistoricalDemoApi";
import { getStrategyDefinitions } from "../../api/strategyDefinitionsApi";
import type {
    NasdaqHistoricalReport,
    HistoricalRule,
} from "../../types/nasdaqHistoricalDemo";
import type { StrategyDefinition } from "../../types/strategyDefinitions";
import {
    admittedAnnotations,
    admittedCandles,
    admittedTraces,
    frames,
    type MarketView,
} from "../../market/marketEvidence";
import { atMost, sameTime } from "../observation/sessionEvidence";
import { validOperationId } from "../../operations/operationEvidence";

export type Strategy = "nasdaq" | "forex";
export type Mode = "backtesting" | "replay";
export function researchRoute(hash: string) {
    const match = /^#(backtesting|replay)(?:\/(nasdaq|forex))?$/.exec(hash);
    return match
        ? {
              mode: match[1] as Mode,
              strategy: (match[2] ?? "nasdaq") as Strategy,
          }
        : undefined;
}

const sha = (value: string) => /^[a-f\d]{64}$/i.test(value);
const utc = (value: string) =>
    /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|\+00:00)$/.test(
        value,
    ) && Number.isFinite(Date.parse(value));
const by = (value: string, cut: string) =>
    utc(value) && utc(cut) && atMost(value, cut);
export const validStep = (value: number | null | undefined): value is number =>
    typeof value === "number" && Number.isSafeInteger(value) && value > 0;

type Read =
    | { status: "loading" | "unavailable" | "error"; message: string }
    | { status: "ready"; report: NasdaqHistoricalReport };

export function useResearchReport(api: string, strategy: Strategy) {
    const [read, setRead] = useState<Read>({
        status: "loading",
        message: "Loading configured historical report…",
    });
    useEffect(() => {
        if (strategy !== "nasdaq") return;
        const controller = new AbortController();
        void getNasdaqHistoricalReport(api, controller.signal)
            .then((report) => {
                if (
                    report.strategyId !== "moneyway-nasdaq" ||
                    !report.strategyVersion ||
                    !sha(report.reportSha256)
                )
                    throw new Error("Invalid configured report identity");
                if (!controller.signal.aborted)
                    setRead({ status: "ready", report });
            })
            .catch((error: unknown) => {
                if (controller.signal.aborted) return;
                setRead(
                    error instanceof HistoricalReportError &&
                        error.status === 404
                        ? {
                              status: "unavailable",
                              message:
                                  "No configured Nasdaq historical report is available.",
                          }
                        : {
                              status: "error",
                              message:
                                  "The configured historical report could not be read or verified.",
                          },
                );
            });
        return () => controller.abort();
    }, [api, strategy]);
    return strategy === "forex"
        ? ({
              status: "unavailable",
              message:
                  "Forex is planned. No authorized historical report is available.",
          } as const)
        : read;
}

export function useResearchDefinitions(api: string, strategy: Strategy) {
    const [definitions, setDefinitions] = useState<StrategyDefinition[]>([]);
    useEffect(() => {
        const controller = new AbortController();
        void getStrategyDefinitions(api, controller.signal)
            .then((rows) => {
                if (!controller.signal.aborted && Array.isArray(rows))
                    setDefinitions(rows);
            })
            .catch(() => {});
        return () => controller.abort();
    }, [api]);
    return definitions.filter(
        (row) => row?.strategyId === "moneyway-" + strategy,
    );
}

export type ReplaySnapshot = {
    session: string;
    version: string;
    asOf: string;
    view?: MarketView;
    candidate?: { id: string; version: string };
    rules?: readonly HistoricalRule[];
    verdict?: string | null;
    diagnostic?: string | null;
    operation?: {
        id: string;
        available: string;
        outcome?: string;
        outcomeAvailable?: string;
    };
};

export function asOfSnapshot(snapshot: ReplaySnapshot) {
    const { view, asOf, session } = snapshot;
    if (!utc(asOf)) return undefined;
    const rules = (snapshot.rules ?? []).filter(({ evaluatedAtUtc }) =>
        by(evaluatedAtUtc, asOf),
    );
    const operation =
        snapshot.operation &&
        validOperationId(snapshot.operation.id) &&
        by(snapshot.operation.available, asOf)
            ? {
                  id: snapshot.operation.id,
                  outcome:
                      snapshot.operation.outcomeAvailable &&
                      by(snapshot.operation.outcomeAvailable, asOf)
                          ? snapshot.operation.outcome
                          : undefined,
              }
            : undefined;
    const scoped =
        view?.session === session &&
        utc(view.cutoff) &&
        sameTime(view.cutoff, asOf)
            ? view
            : null;
    if (!scoped)
        return {
            rules,
            operation,
            view: null,
            candidate: undefined,
            traces: [],
        };
    const series = Object.fromEntries(
        frames.flatMap((frame) => {
            const candles = admittedCandles(scoped, frame);
            return candles ? [[frame, candles]] : [];
        }),
    );
    const selected = scoped.candidates.filter(
        ({ id, version }) =>
            id === (snapshot.candidate?.id ?? snapshot.version) &&
            version === (snapshot.candidate?.version ?? snapshot.version),
    );
    const exact = selected.length === 1 ? selected[0] : undefined;
    const traces = admittedTraces(scoped, exact?.traces ?? []).filter(
        (trace) =>
            exact?.traces.filter(
                ({ id }) =>
                    id === trace.id && admittedTraces(scoped, [trace]).length,
            ).length === 1,
    );
    const candles = Object.values(series).flat();
    const candidate = exact
        ? {
              ...exact,
              traces,
              annotations: admittedAnnotations(
                  scoped,
                  { ...exact, traces },
                  candles,
              ),
          }
        : undefined;
    return {
        rules,
        operation,
        candidate,
        traces,
        view: { ...scoped, series, candidates: candidate ? [candidate] : [] },
    };
}

export function sameRun(a: NasdaqHistoricalReport, b: NasdaqHistoricalReport) {
    return (
        a.reportSha256.toLowerCase() === b.reportSha256.toLowerCase() &&
        a.strategyId === b.strategyId &&
        a.strategyVersion === b.strategyVersion &&
        a.sessionId === b.sessionId &&
        a.tradingDay === b.tradingDay &&
        a.symbol === b.symbol &&
        a.providerId === b.providerId
    );
}
