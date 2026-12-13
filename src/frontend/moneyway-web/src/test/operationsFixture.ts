import type { Candle, MarketView } from "../market/marketEvidence";
import type {
    OperationHistory,
    OperationRecord,
} from "../operations/operationEvidence";

const time = (minute: number) =>
    new Date(Date.UTC(2026, 7, 6, 12, minute)).toISOString();
const scope = "Isolated synthetic receipt";
const candles: Candle[] = Array.from({ length: 38 }, (_, i) => {
    const open = 22000 + i * 0.6 + Math.sin(i * 0.31) * 20;
    const close = open + Math.cos(i * 0.87) * 8;
    return {
        id: "m5-" + i,
        scope,
        frame: "M5",
        opened: time(i * 5),
        closed: time((i + 1) * 5),
        available: time((i + 1) * 5),
        open,
        close,
        high: Math.max(open, close) + 5,
        low: Math.min(open, close) - 5,
    };
});
export const fixtureMarket: MarketView = {
    scope,
    cutoff: time(190),
    session: "2026-08-06",
    receipt: 8,
    receiptHash: "a".repeat(64),
    prefix: "b".repeat(64),
    instrument: "US100",
    provider: "Synthetic QA source",
    series: { M5: candles },
    candidates: [],
};

export const fixtureRecords: OperationRecord[] = [
    {
        id: "QA-92",
        instrument: "US100",
        session: "2026-08-06",
        strategy: "Nasdaq",
        version: "Synthetic QA",
        direction: "Buy",
        mode: "Recorded",
        source: "Synthetic fixture",
        scope: "Isolated test portfolio",
        cutoff: time(190),
        detail: true,
        openObservation: { entryId: "entry-a", available: time(60) },
        terms: {
            stop: 22001,
            target: 22090,
            size: "1 contract",
            available: time(60),
        },
        events: [
            {
                id: "evidence-a",
                kind: "Strategy evidence",
                label: "Published setup",
                at: time(52),
                available: time(55),
                source: "Synthetic setup evidence",
            },
            {
                id: "entry-a",
                kind: "Entry",
                label: "Opening event",
                at: time(59),
                available: time(60),
                price: candles[11].close,
                candleId: candles[11].id,
                source: "Synthetic journal event",
            },
            {
                id: "exit-a",
                kind: "Exit",
                label: "Closing event",
                at: time(154),
                available: time(155),
                price: candles[30].close,
                candleId: candles[30].id,
                source: "Synthetic journal event",
            },
        ],
        settlement: {
            exitId: "exit-a",
            available: time(156),
            outcome: "Loss",
            net: { amount: -12.5, currency: "USD" },
            costs: { amount: 1, currency: "USD" },
            portfolio: "Isolated test portfolio",
        },
        market: fixtureMarket,
        chart: fixtureMarket,
    },
    {
        id: "QA-86",
        instrument: "USTEC",
        session: "2026-08-05",
        detail: false,
        strategy: "Nasdaq",
        direction: "Sell",
        mode: "Recorded",
        source: "Synthetic fixture",
        scope: "Isolated test portfolio",
        cutoff: time(190),
        events: [
            {
                id: "exit-b",
                kind: "Exit",
                label: "Closing event",
                at: time(100),
                available: time(101),
                source: "Synthetic journal event",
            },
        ],
        settlement: {
            exitId: "exit-b",
            available: time(102),
            outcome: "Win",
            net: { amount: 18, currency: "USD" },
            portfolio: "Isolated test portfolio",
        },
    },
];

export const fixtureHistory: Extract<
    OperationHistory,
    { status: "available" }
> = {
    status: "available",
    coverage: "partial",
    scope: "Synthetic portfolio summary · August sample",
    records: fixtureRecords,
    aggregate: {
        count: 9,
        winRate: 0.55,
        net: { amount: 31, currency: "USD" },
    },
};
