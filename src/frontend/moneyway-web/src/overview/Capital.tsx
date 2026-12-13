import { useId, useState, type KeyboardEvent } from "react";
import { bogotaTime } from "../research/observation/sessionEvidence";

type EquityPoint = { at: string; equity: number };
type EquitySeries =
    | { status: "unavailable" | "loading" | "error" }
    | { status: "available"; points: readonly EquityPoint[]; currency: string };

type PortfolioSnapshot = {
    equity: number;
    currency: string;
    at: string;
    scope: string;
    period: string;
    accumulatedReturn: number | null;
    netPnl: number | null;
    winRate: number | "not-applicable" | null;
    profitFactor: number | "not-applicable" | null;
    operations: number | null;
};

const money = (value: number, currency: string, signed = false) =>
    new Intl.NumberFormat("en-US", {
        style: "currency",
        currency,
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
        signDisplay: signed ? "exceptZero" : "auto",
    }).format(value);

const percent = (value: number, signed = false) =>
    new Intl.NumberFormat("en-US", {
        style: "percent",
        minimumFractionDigits: signed ? 2 : 1,
        maximumFractionDigits: signed ? 2 : 1,
        signDisplay: signed ? "exceptZero" : "auto",
    }).format(value);

const unavailable = "Unavailable";

export function Capital({
    snapshot,
    history,
}: {
    snapshot: PortfolioSnapshot | null;
    history: EquitySeries;
}) {
    const title = useId();
    const ratio = (
        value: number | "not-applicable" | null,
        format: (value: number) => string,
    ) =>
        value === "not-applicable"
            ? "N/A"
            : value === null
              ? unavailable
              : format(value);
    const metrics = [
        [
            "Net P&L",
            snapshot?.netPnl == null
                ? unavailable
                : money(snapshot.netPnl, snapshot.currency, true),
        ],
        ["Win rate", ratio(snapshot?.winRate ?? null, percent)],
        [
            "Profit factor",
            ratio(snapshot?.profitFactor ?? null, (v) => v.toFixed(2)),
        ],
        [
            "Operations",
            snapshot?.operations?.toLocaleString("en-US") ?? unavailable,
        ],
    ];
    return (
        <section className="mw-capital" aria-labelledby={title}>
            <h2 className="mw-label mw-overview-label" id={title}>
                Portfolio / Equity
            </h2>
            <div className="mw-capital-hero">
                <p className="mw-balance" data-unavailable={!snapshot}>
                    {snapshot
                        ? money(snapshot.equity, snapshot.currency)
                        : unavailable}
                </p>
                <span className="mw-capital-divider" aria-hidden="true" />
                <div className="mw-return">
                    <strong>
                        {snapshot?.accumulatedReturn == null
                            ? unavailable
                            : percent(snapshot.accumulatedReturn, true)}
                    </strong>
                    <span className="mw-label">Accumulated</span>
                </div>
            </div>
            <p className="mw-capital-scope">
                {snapshot ? (
                    <>
                        {snapshot.scope} · {snapshot.period} ·{" "}
                        {snapshot.currency} ·{" "}
                        <time dateTime={snapshot.at}>
                            {bogotaTime(snapshot.at)} Bogotá
                        </time>
                    </>
                ) : (
                    "No verified portfolio ledger is available."
                )}
            </p>
            <CapitalJourney series={history} />
            <dl className="mw-financial-metrics mw-mono">
                {metrics.map(([label, value]) => (
                    <div key={label}>
                        <dt>{label}</dt>
                        <dd>{value}</dd>
                    </div>
                ))}
            </dl>
        </section>
    );
}

function CapitalJourney({ series }: { series: EquitySeries }) {
    const title = useId();
    const hasPoints = series.status === "available" && series.points.length > 0;
    const message =
        series.status === "available"
            ? "No observations in this period."
            : series.status === "loading"
              ? "Loading equity history…"
              : series.status === "error"
                ? "Equity history could not be loaded."
                : "Equity history unavailable";
    return (
        <figure className="mw-journey" aria-labelledby={title}>
            <div className="mw-journey-heading">
                <figcaption className="mw-label" id={title}>
                    Capital Journey
                </figcaption>
                <nav aria-label="Portfolio views">
                    <a href="#performance">Performance Analytics</a>
                    <a href="#capital">Capital &amp; Risk</a>
                </nav>
            </div>
            {hasPoints ? (
                <EquityPlot
                    points={series.points}
                    currency={series.currency}
                    title={title}
                />
            ) : (
                <div className="mw-journey-placeholder" role="status">
                    {message}
                </div>
            )}
        </figure>
    );
}

function EquityPlot({
    points,
    currency,
    title,
}: {
    points: readonly EquityPoint[];
    currency: string;
    title: string;
}) {
    const [inspection, setInspection] = useState<{
        at: string;
        pinned: boolean;
    } | null>(null);
    const instructions = useId();
    const fill = useId();
    const end = points.length - 1;
    const inspectedIndex = points.findIndex(
        (point) => point.at === inspection?.at,
    );
    const index = inspectedIndex < 0 ? end : inspectedIndex;
    const pinned = inspectedIndex >= 0 && inspection?.pinned === true;
    const startTime = Date.parse(points[0].at);
    const span = Date.parse(points[end].at) - startTime;
    const values = points.map((point) => point.equity);
    const floor = Math.min(...values);
    const ceiling = Math.max(...values);
    const positions = points.map((point) => ({
        x: span ? 16 + ((Date.parse(point.at) - startTime) / span) * 844 : 860,
        y:
            ceiling === floor
                ? 129
                : 234 - ((point.equity - floor) / (ceiling - floor)) * 210,
    }));
    const coordinates = positions.map(({ x, y }) => x + "," + y).join(" ");
    const selected = points[index];
    const { x, y } = positions[index];
    const selection =
        money(selected.equity, currency) +
        " · " +
        bogotaTime(selected.at) +
        " Bogotá";
    const select = (next: number, lock = pinned) =>
        setInspection({
            at: points[Math.max(0, Math.min(end, next))].at,
            pinned: lock,
        });

    function onKeyDown(event: KeyboardEvent<HTMLDivElement>) {
        switch (event.key) {
            case "ArrowLeft":
            case "ArrowDown":
                select(index - 1);
                break;
            case "ArrowRight":
            case "ArrowUp":
                select(index + 1);
                break;
            case "Home":
                select(0);
                break;
            case "End":
                select(end);
                break;
            case "Enter":
            case " ":
                select(index, !pinned);
                break;
            case "Escape":
                setInspection(null);
                break;
            default:
                return;
        }
        event.preventDefault();
    }

    function nearest(bounds: DOMRect, clientX: number) {
        const target = ((clientX - bounds.left) / bounds.width) * 876;
        return positions.reduce(
            (best, point, candidate) =>
                Math.abs(point.x - target) <
                Math.abs(positions[best].x - target)
                    ? candidate
                    : best,
            0,
        );
    }

    return (
        <>
            <p className="mw-visually-hidden" id={instructions}>
                Use arrow keys to inspect observations, Home and End to reach
                the first or last point, Enter to pin, and Escape to return to
                the latest point.
            </p>
            <div
                className="mw-equity-plot"
                role="slider"
                tabIndex={0}
                aria-labelledby={title}
                aria-describedby={instructions}
                aria-valuemin={1}
                aria-valuemax={points.length}
                aria-valuenow={index + 1}
                aria-valuetext={selection + (pinned ? " · Pinned" : "")}
                onKeyDown={onKeyDown}
                onPointerMove={(event) => {
                    if (!pinned && event.pointerType !== "touch")
                        select(
                            nearest(
                                event.currentTarget.getBoundingClientRect(),
                                event.clientX,
                            ),
                        );
                }}
                onPointerLeave={() => {
                    if (!pinned) setInspection(null);
                }}
                onClick={(event) => {
                    const next = nearest(
                        event.currentTarget.getBoundingClientRect(),
                        event.clientX,
                    );
                    select(next, next !== index || !pinned);
                }}
            >
                <svg
                    viewBox="0 0 876 258"
                    preserveAspectRatio="none"
                    aria-hidden="true"
                >
                    <defs>
                        <linearGradient id={fill} x2="0" y2="1">
                            <stop
                                offset="0"
                                stopColor="var(--sage)"
                                stopOpacity=".55"
                            />
                            <stop
                                offset="1"
                                stopColor="var(--sage)"
                                stopOpacity=".02"
                            />
                        </linearGradient>
                    </defs>
                    <path
                        className="mw-chart-grid"
                        d="M16 86H860 M16 172H860 M16 16V250H860"
                    />
                    <polygon
                        points={
                            coordinates + " 860,250 " + positions[0].x + ",250"
                        }
                        fill={"url(#" + fill + ")"}
                    />
                    <polyline points={coordinates} className="mw-chart-line" />
                    <path
                        className="mw-chart-crosshair"
                        d={`M${x} 0V250 M16 ${y}H860`}
                    />
                    <circle cx={x} cy={y} r="4" className="mw-chart-point" />
                </svg>
            </div>
            <p className="mw-chart-readout mw-mono">
                {selection}
                {pinned && " · Pinned"}
            </p>
        </>
    );
}
