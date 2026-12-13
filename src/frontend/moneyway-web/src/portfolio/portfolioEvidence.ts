import { atMost, timeKey } from "../research/observation/sessionEvidence";
import {
    validOperationId,
    type OperationRecord,
} from "../operations/operationEvidence";
import { money, percent } from "./financialFormat";

export const unavailable = "Unavailable";
export type Range = { from: string; to: string };
type Ratio = number | "not-applicable";

// Presentation input only. Amounts are integer minor units of the single source currency.
export type FinancialScope = Range & {
    portfolio: string;
    strategy: string;
    label: string;
    currency: string;
    minorDigits: number;
    source: string;
    methodology?: string;
    calendarZone: string;
    mode: "Recorded" | "Paper";
    cutoff: string;
    coverage: "complete" | "partial";
    days: readonly FinancialDay[];
    equityHistory?: {
        basis: "Closed equity";
        priorPeak: number;
        available: string;
    };
    capitalBasis?: CapitalCut["basis"];
    summaries?: readonly (Range & {
        available: string;
        coverage: "complete" | "partial";
        net?: number;
        cumulativeReturn?: Ratio;
        operations?: number;
        wins?: number;
        losses?: number;
        breakeven?: number;
        winRate?: Ratio;
        profitFactor?: Ratio;
        winStreak?: number;
        lossStreak?: number;
    })[];
    snapshots?: readonly CapitalCut[];
};

export type FinancialDay = {
    date: string;
    available: string;
    equity?: { amount: number; valuedAt: string };
    result?: {
        net: number;
        settledAt: string;
        operationIds?: readonly string[];
    };
};

export type Risk = {
    valuedAt: string;
    availableCapital?: number;
    reservedCapital?: number;
    exposure?: number;
    positions?: number;
    unrealized?: number;
    margin?: number;
    buyingPower?: number;
    sizing?: string;
    limits?: string;
};

export type CapitalCut = {
    date: string;
    at: string;
    available: string;
    basis: "Cash balance" | "Account balance" | "Equity";
    opening?: number;
    closing: number;
    return?: Ratio;
    movements?: Partial<
        Record<
            | "Gross profit"
            | "Gross loss"
            | "Trading costs"
            | "Deposits"
            | "Withdrawals"
            | "Other reconciled movements",
            number
        >
    >;
    risk?: Risk;
};

export type FinancialData =
    | { status: "unavailable" | "loading" | "error"; message: string }
    | {
          status: "available";
          scopes: readonly FinancialScope[];
          operationDetails?: readonly OperationRecord[];
      };

export const missingPortfolio: FinancialData = {
    status: "unavailable",
    message:
        "No verified portfolio ledger or valuation snapshots are available.",
};

export function validDate(date: string) {
    return (
        /^\d{4}-\d{2}-\d{2}$/.test(date) &&
        Number.isFinite(Date.parse(date)) &&
        new Date(date).toISOString().startsWith(date)
    );
}

function utc(value: string) {
    return (
        /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|\+00:00)$/.test(
            value,
        ) &&
        validDate(value.slice(0, 10)) &&
        Number.isFinite(Date.parse(value))
    );
}

function by(value: string, cutoff: string) {
    return utc(value) && utc(cutoff) && atMost(value, cutoff);
}

export function scopesOf(data: FinancialData) {
    return data.status === "available"
        ? data.scopes.filter(
              (scope) =>
                  !!scope.portfolio &&
                  !!scope.strategy &&
                  !!scope.source &&
                  !!scope.calendarZone &&
                  validRange(scope) &&
                  utc(scope.cutoff) &&
                  /^[A-Z]{3}$/.test(scope.currency) &&
                  Number.isInteger(scope.minorDigits) &&
                  scope.minorDigits >= 0 &&
                  scope.minorDigits <= 6 &&
                  data.scopes.filter(
                      ({ strategy }) => strategy === scope.strategy,
                  ).length === 1,
          )
        : [];
}

export function validRange({ from, to }: Range) {
    return validDate(from) && validDate(to) && from <= to;
}

export function inRange(date: string, { from, to }: Range) {
    return date >= from && date <= to;
}

export function monthRange(month: string): Range {
    const first = new Date(month + "-01T00:00:00Z");
    first.setUTCMonth(first.getUTCMonth() + 1, 0);
    return { from: month + "-01", to: first.toISOString().slice(0, 10) };
}

export function coveredRange(a: Range, b: Range): Range {
    return {
        from: a.from > b.from ? a.from : b.from,
        to: a.to < b.to ? a.to : b.to,
    };
}

export function cash(
    value: number | undefined,
    scope: FinancialScope | undefined,
    signed = false,
) {
    return scope && value !== undefined && Number.isSafeInteger(value)
        ? money(
              value / 10 ** scope.minorDigits,
              scope.currency,
              signed,
              scope.minorDigits,
          )
        : unavailable;
}

export function ratio(
    value: Ratio | undefined,
    kind: "percent" | "factor",
    signed = false,
) {
    if (value === "not-applicable") return "N/A";
    if (value === undefined || !Number.isFinite(value)) return unavailable;
    return kind === "percent" ? percent(value, signed) : value.toFixed(2);
}

export function count(value?: number) {
    return value !== undefined && Number.isSafeInteger(value) && value >= 0
        ? value.toLocaleString("en-US")
        : unavailable;
}

export function daysAt(scope: FinancialScope, cutoff = scope.cutoff) {
    const admitted = scope.days.filter(
        (day) =>
            validDate(day.date) &&
            inRange(day.date, scope) &&
            by(day.available, cutoff),
    );
    return admitted
        .filter(
            (day) =>
                admitted.filter(({ date }) => date === day.date).length === 1,
        )
        .map((day) =>
            day.result &&
            (!scope.methodology ||
                !by(day.result.settledAt, day.available) ||
                !Number.isSafeInteger(day.result.net))
                ? { ...day, result: undefined }
                : day,
        )
        .sort((a, b) => a.date.localeCompare(b.date));
}

export function summariesAt(scope: FinancialScope) {
    return (scope.summaries ?? []).filter(
        (summary) =>
            validRange(summary) &&
            inRange(summary.from, scope) &&
            inRange(summary.to, scope) &&
            by(summary.available, scope.cutoff),
    );
}

export function periodSummary(scope: FinancialScope, range: Range) {
    const summaries = summariesAt(scope).filter(
        ({ from, to }) => from === range.from && to === range.to,
    );
    return summaries.length === 1 && scope.methodology
        ? summaries[0]
        : undefined;
}

export function equityTrace(
    scope: FinancialScope,
    days: readonly FinancialDay[],
    through = scope.to,
    cutoff = scope.cutoff,
) {
    const preceding = scope.equityHistory?.priorPeak;
    let peak =
        scope.coverage === "complete" &&
        preceding !== undefined &&
        Number.isSafeInteger(preceding) &&
        preceding > 0 &&
        by(scope.equityHistory!.available, cutoff)
            ? preceding
            : undefined;
    return days
        .filter(({ date }) => date <= through)
        .flatMap((day) => {
            const equity = day.equity;
            if (
                !equity ||
                !Number.isSafeInteger(equity.amount) ||
                !by(equity.valuedAt, day.available)
            ) {
                peak = undefined;
                return [];
            }
            if (peak !== undefined) peak = Math.max(peak, equity.amount);
            return [
                {
                    date: day.date,
                    amount: equity.amount,
                    valuedAt: equity.valuedAt,
                    peak,
                    drawdown:
                        peak === undefined
                            ? undefined
                            : (equity.amount - peak) / peak,
                },
            ];
        });
}

export type Trace = ReturnType<typeof equityTrace>[number];

export function recovery(
    trace: readonly Trace[],
    selected: readonly Trace[],
    completeThrough = true,
) {
    if (
        !selected.length ||
        selected.some(({ drawdown }) => drawdown === undefined)
    )
        return undefined;
    const worst = selected.reduce((a, b) =>
        a.drawdown! <= b.drawdown! ? a : b,
    );
    if (worst.drawdown === 0) return { worst, status: "No drawdown in scope" };
    const tail = trace.filter(({ date }) => date > worst.date);
    const date = tail.find(
        (point) => point.amount >= worst.peak! && point.peak !== undefined,
    )?.date;
    return {
        worst,
        date,
        status: date
            ? "Recovered"
            : !completeThrough || tail.some(({ peak }) => peak === undefined)
              ? "Insufficient history"
              : "Open at evidence cutoff",
    };
}

export function capitalCuts(scope: FinancialScope) {
    const cuts = (scope.snapshots ?? []).filter(
        (cut) =>
            cut.basis === scope.capitalBasis &&
            validDate(cut.date) &&
            inRange(cut.date, scope) &&
            by(cut.at, cut.available) &&
            by(cut.available, scope.cutoff) &&
            Number.isSafeInteger(cut.closing),
    );
    return cuts
        .filter(
            (cut) =>
                cuts.filter(({ at }) => timeKey(at) === timeKey(cut.at))
                    .length === 1,
        )
        .sort((a, b) => timeKey(a.at).localeCompare(timeKey(b.at)));
}

export function riskAt(cut?: CapitalCut) {
    return cut?.risk &&
        by(cut.risk.valuedAt, cut.at) &&
        by(cut.at, cut.risk.valuedAt)
        ? cut.risk
        : undefined;
}

export function bridge(cut?: CapitalCut) {
    if (
        !cut?.movements ||
        cut.opening === undefined ||
        !Number.isSafeInteger(cut.opening)
    )
        return;
    const rows = Object.entries(cut.movements);
    const change = cut.closing - cut.opening;
    let running = 0;
    const steps = rows.flatMap(([label, value]) => {
        if (!Number.isSafeInteger(value)) return [];
        const from = running;
        running += value;
        return [{ label, from, to: running, value }];
    });
    if (
        steps.length > 0 &&
        steps.length === rows.length &&
        Number.isSafeInteger(change) &&
        steps.every(({ to }) => Number.isSafeInteger(to)) &&
        running === change
    ) {
        return [
            ...steps,
            { label: "Net change", from: 0, to: change, value: change },
        ];
    }
}

export function detailLinks(
    day: FinancialDay | undefined,
    scope: FinancialScope,
    records: readonly OperationRecord[],
) {
    return [...new Set(day?.result?.operationIds ?? [])].filter((id) => {
        if (!validOperationId(id)) return false;
        const matches = records.filter((record) => record.id === id);
        const record = matches[0];
        return (
            matches.length === 1 &&
            record.detail &&
            record.scope === scope.portfolio &&
            record.strategy === scope.strategy &&
            record.mode === scope.mode &&
            record.session === day?.date &&
            by(record.cutoff, scope.cutoff)
        );
    });
}
