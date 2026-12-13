import {
    admittedCandles,
    frames,
    marketReceiptIdentity,
    type MarketView,
} from "../market/marketEvidence";
import { atMost } from "../research/observation/sessionEvidence";

export type Money = {
    amount: number;
    currency: string;
};

type Outcome = "Win" | "Loss" | "Breakeven";

export type OperationEvent = {
    id: string;
    kind: "Preparation" | "Strategy evidence" | "Entry" | "Exit" | "Lifecycle";
    label: string;
    at: string;
    available: string;
    source: string;
    price?: number;
    candleId?: string;
};

type OperationMarket = Pick<
    MarketView,
    | "scope"
    | "cutoff"
    | "session"
    | "receipt"
    | "receiptHash"
    | "prefix"
    | "instrument"
    | "provider"
>;

export type OperationRecord = {
    id: string;
    instrument: string;
    session: string;
    strategy?: string;
    version?: string;
    candidateId?: string;
    direction?: "Buy" | "Sell";
    mode: "Recorded" | "Paper" | "Conditional model";
    source: string;
    scope: string;
    cutoff: string;
    detail: boolean;
    events: readonly OperationEvent[];
    openObservation?: { entryId: string; available: string };
    terms?: {
        stop?: number;
        target?: number;
        size?: string;
        available: string;
    };
    settlement?: {
        exitId: string;
        available: string;
        outcome?: Outcome;
        net?: Money;
        costs?: Money;
        portfolio?: string;
        modeledR?: number;
    };
    diagnostic?: {
        category:
            | "valid_strategy_loss"
            | "rule_violation"
            | "execution_error"
            | "market_data_error"
            | "interpretation_error"
            | "risk_management_error"
            | "market_regime_mismatch"
            | "inconclusive";
        source: string;
        available: string;
        explanation?: string;
    };
    market?: OperationMarket;
    chart?: MarketView;
};

export type OperationHistory =
    | { status: "loading" | "unavailable" | "error"; message: string }
    | {
          status: "available";
          coverage: "complete" | "partial" | "aggregate-only";
          scope: string;
          records: readonly OperationRecord[];
          aggregate?: { count?: number; net?: Money; winRate?: number };
      };

export const unavailable = "Unavailable";
const amountFormat = new Intl.NumberFormat("en-US", {
    maximumFractionDigits: 8,
});

export function amount(value: number | undefined) {
    return value !== undefined && Number.isFinite(value)
        ? amountFormat.format(value)
        : unavailable;
}

export function money(value?: Money) {
    return value &&
        Number.isFinite(value.amount) &&
        /^[A-Z]{3}$/.test(value.currency)
        ? `${value.currency} ${value.amount > 0 ? "+" : ""}${amount(value.amount)}`
        : unavailable;
}

export function validOperationId(id: string) {
    return /^[A-Za-z0-9][A-Za-z0-9_-]{0,127}$/.test(id);
}

function isUtc(value: string) {
    return (
        /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|\+00:00)$/.test(
            value,
        ) && Number.isFinite(Date.parse(value))
    );
}

function by(value: string, cutoff: string) {
    return isUtc(value) && isUtc(cutoff) && atMost(value, cutoff);
}

export function execution(record: OperationRecord) {
    const visible = record.events.filter(
        (event) =>
            !!event.id &&
            !!event.source &&
            by(event.at, event.available) &&
            by(event.available, record.cutoff),
    );
    const events = visible
        .filter(
            (event) => visible.filter(({ id }) => id === event.id).length === 1,
        )
        .sort((a, b) => Date.parse(a.at) - Date.parse(b.at));
    const entries = events.filter(({ kind }) => kind === "Entry");
    const exits = events.filter(({ kind }) => kind === "Exit");
    const entry = entries.length === 1 ? entries[0] : undefined;
    const exit =
        exits.length === 1 && (!entry || by(entry.at, exits[0].at))
            ? exits[0]
            : undefined;
    const settlement =
        exit &&
        record.settlement?.exitId === exit.id &&
        by(exit.available, record.settlement.available) &&
        by(record.settlement.available, record.cutoff)
            ? record.settlement
            : undefined;
    const net =
        record.mode === "Recorded" &&
        settlement?.portfolio &&
        money(settlement.net) !== unavailable
            ? settlement.net
            : undefined;
    const state = exit
        ? "Closed"
        : entry &&
            exits.length === 0 &&
            record.openObservation?.entryId === entry.id &&
            by(entry.available, record.openObservation.available) &&
            by(record.openObservation.available, record.cutoff)
          ? "Open"
          : unavailable;
    const terms =
        record.terms && by(record.terms.available, record.cutoff)
            ? record.terms
            : undefined;
    return {
        events: events.filter((event) =>
            event.kind === "Entry"
                ? event === entry
                : event.kind === "Exit"
                  ? event === exit
                  : true,
        ),
        entry,
        exit,
        settlement,
        net,
        state,
        terms,
    };
}

export function retrospectiveDiagnostic(record: OperationRecord) {
    return record.diagnostic && by(record.diagnostic.available, record.cutoff)
        ? record.diagnostic
        : undefined;
}

function sameMarket(
    record: OperationRecord,
    view: MarketView | null | undefined,
) {
    const binding = record.market;
    return (
        !!binding &&
        !!view &&
        binding.session === record.session &&
        binding.instrument === record.instrument &&
        !!binding.provider &&
        binding.provider === view.provider &&
        binding.instrument === view.instrument &&
        binding.session === view.session &&
        binding.scope === view.scope &&
        binding.receipt === view.receipt &&
        !!binding.receiptHash &&
        binding.receiptHash === view.receiptHash &&
        binding.prefix === view.prefix &&
        (record.mode !== "Conditional model" ||
            (!!record.candidateId &&
                !!record.version &&
                view.candidates.some(
                    (candidate) =>
                        candidate.id === record.candidateId &&
                        candidate.version === record.version,
                ))) &&
        by(binding.cutoff, view.cutoff) &&
        by(view.cutoff, binding.cutoff) &&
        by(binding.cutoff, record.cutoff)
    );
}

export function operationChart(record: OperationRecord) {
    const view = record.chart;
    return view &&
        sameMarket(record, view) &&
        frames.some((frame) => admittedCandles(view, frame)?.length)
        ? view
        : null;
}

export function marketHref(
    record: OperationRecord,
    published: MarketView | null,
) {
    if (!published || !sameMarket(record, published)) return undefined;
    const epoch = Date.parse(published.cutoff);
    const context = new URLSearchParams({
        receipt: marketReceiptIdentity(published),
        operation: record.id,
    });
    if (
        record.mode === "Conditional model" &&
        record.candidateId &&
        record.version
    ) {
        context.set("candidate", record.candidateId);
        context.set("version", record.version);
    }
    return by(new Date(epoch).toISOString(), published.cutoff) &&
        by(published.cutoff, new Date(epoch).toISOString())
        ? `#market@${epoch}?${context}`
        : undefined;
}

export function eventCandle(event: OperationEvent, view: MarketView | null) {
    if (!view || !event.candleId || !by(event.available, view.cutoff))
        return undefined;
    const matches = frames.flatMap((frame) =>
        (admittedCandles(view, frame) ?? []).filter(
            (candle) =>
                candle.id === event.candleId &&
                by(candle.opened, event.at) &&
                by(event.at, candle.closed),
        ),
    );
    return matches.length === 1 ? matches[0] : undefined;
}
