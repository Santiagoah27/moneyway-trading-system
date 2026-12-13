import { useId, type KeyboardEvent } from "react";
import {
    cash,
    ratio,
    unavailable,
    type FinancialDay,
    type FinancialScope,
    type Trace,
} from "./portfolioEvidence";
import { PanelState } from "./PortfolioPresentation";

export function EquityTrace({
    scope,
    trace,
    days,
    selected,
    pinned,
    select,
    clear,
}: {
    scope?: FinancialScope;
    trace: Trace[];
    days: FinancialDay[];
    selected?: FinancialDay;
    pinned: boolean;
    select: (date: string, pinned: boolean) => void;
    clear: () => void;
}) {
    const help = useId();
    if (!scope || !trace.length || !selected) {
        return (
            <PanelState className="mw-portfolio-trace-empty">
                Equity and drawdown history unavailable.
            </PanelState>
        );
    }

    const index = days.indexOf(selected);
    const current = trace.find(({ date }) => date === selected.date);
    const prices = trace.flatMap(({ amount, peak }) =>
        peak === undefined ? [amount] : [amount, peak],
    );
    const low = Math.min(...prices);
    const high = Math.max(...prices);
    const floor = Math.min(
        -0.0001,
        ...trace.map(({ drawdown }) => drawdown ?? 0),
    );
    const start = Date.parse(days[0].date);
    const extent = Date.parse(days.at(-1)!.date) - start;
    const x = (date: string) =>
        extent ? 12 + ((Date.parse(date) - start) / extent) * 976 : 500;
    const equityY = (value: number) =>
        high === low ? 96 : 174 - (154 * (value - low)) / (high - low);
    const drawY = (value: number) => 205 + (value / floor) * 60;
    const points = (
        field: "amount" | "peak" | "drawdown",
        ordinate: (value: number) => number,
    ) =>
        trace.flatMap((point) =>
            point[field] === undefined
                ? []
                : [`${x(point.date)},${ordinate(point[field])}`],
        );
    const hasPeak = trace.every(({ peak }) => peak !== undefined);
    const joins = scope.coverage === "complete" && trace.length === days.length;
    const equity = points("amount", equityY);
    const drawdown = points("drawdown", drawY);
    const selectedX = x(selected.date);
    const stats = `${selected.date} · Equity ${cash(current?.amount, scope)} · Drawdown ${ratio(current?.drawdown, "percent", true)}`;
    const line = (values: string[], className: string) =>
        joins ? (
            <polyline className={className} points={values.join(" ")} />
        ) : (
            values.map((point) => {
                const [cx, cy] = point.split(",");
                return (
                    <circle
                        key={point}
                        className={className}
                        cx={cx}
                        cy={cy}
                        r="3"
                    />
                );
            })
        );

    function move(event: KeyboardEvent<HTMLDivElement>) {
        const key = event.key;
        if (key === "Escape") clear();
        else if (key === " " || key === "Enter")
            select(selected!.date, !pinned);
        else {
            const targets: Record<string, number> = {
                Home: 0,
                End: days.length - 1,
                ArrowLeft: index - 1,
                ArrowDown: index - 1,
                ArrowRight: index + 1,
                ArrowUp: index + 1,
            };
            if (!Object.hasOwn(targets, key)) return;
            select(
                days[Math.max(0, Math.min(days.length - 1, targets[key]))].date,
                pinned,
            );
        }
        event.preventDefault();
    }

    return (
        <>
            <p
                className="mw-portfolio-quote"
                aria-live={pinned ? "polite" : "off"}
            >
                <strong>{cash(current?.amount, scope)}</strong>
                {current && (
                    <span>
                        Valued{" "}
                        <time dateTime={current.valuedAt}>
                            {current.valuedAt}
                        </time>
                    </span>
                )}
                <span>
                    {selected.date} · Daily result{" "}
                    {cash(selected.result?.net, scope, true)}
                </span>
                <span>
                    Drawdown {ratio(current?.drawdown, "percent", true)}
                    {pinned && " · Pinned"}
                </span>
            </p>
            <p className="mw-visually-hidden" id={help}>
                Use arrow keys to inspect dates, Home or End to jump, Enter or
                Space to pin, and Escape to clear.
            </p>
            <div
                className="mw-portfolio-trace"
                role="slider"
                tabIndex={0}
                aria-label="Equity and drawdown date"
                aria-describedby={help}
                aria-valuemin={1}
                aria-valuemax={days.length}
                aria-valuenow={index + 1}
                aria-valuetext={stats + (pinned ? " · Pinned" : "")}
                onKeyDown={move}
                onPointerMove={(event) => {
                    if (pinned || event.pointerType === "touch") return;
                    const bounds = event.currentTarget.getBoundingClientRect();
                    if (!bounds.width) return;
                    const coordinate =
                        ((event.clientX - bounds.left) / bounds.width) * 1000;
                    const date = days.reduce((nearest, day) =>
                        Math.abs(x(day.date) - coordinate) <
                        Math.abs(x(nearest.date) - coordinate)
                            ? day
                            : nearest,
                    ).date;
                    select(date, false);
                }}
                onClick={(event) => {
                    const bounds = event.currentTarget.getBoundingClientRect();
                    const coordinate = bounds.width
                        ? ((event.clientX - bounds.left) / bounds.width) * 1000
                        : selectedX;
                    const date = days.reduce((nearest, day) =>
                        Math.abs(x(day.date) - coordinate) <
                        Math.abs(x(nearest.date) - coordinate)
                            ? day
                            : nearest,
                    ).date;
                    select(date, !pinned || date !== selected.date);
                }}
            >
                <svg
                    viewBox="0 0 1000 275"
                    preserveAspectRatio="none"
                    aria-hidden="true"
                >
                    <path
                        className="mw-portfolio-axis"
                        d="M12 20H988M12 96H988M12 174H988M12 205H988M12 265H988"
                    />
                    {joins && equity.length > 1 && (
                        <polygon
                            className="mw-equity-fill"
                            points={`${x(trace[0].date)},174 ${equity.join(" ")} ${x(trace.at(-1)!.date)},174`}
                        />
                    )}
                    {line(equity, "mw-equity-line")}
                    {hasPeak && (
                        <>
                            {line(points("peak", equityY), "mw-peak-line")}
                            {joins && drawdown.length > 1 && (
                                <polygon
                                    className="mw-drawdown-fill"
                                    points={`${x(trace[0].date)},205 ${drawdown.join(" ")} ${x(trace.at(-1)!.date)},205`}
                                />
                            )}
                            {line(drawdown, "mw-drawdown-line")}
                        </>
                    )}
                    <line
                        className="mw-portfolio-cursor"
                        x1={selectedX}
                        x2={selectedX}
                        y1="12"
                        y2="265"
                    />
                    {current && (
                        <circle
                            className="mw-portfolio-dot"
                            cx={selectedX}
                            cy={equityY(current.amount)}
                            r="4"
                        />
                    )}
                    {hasPeak && current?.drawdown !== undefined && (
                        <circle
                            className="mw-portfolio-dot"
                            cx={selectedX}
                            cy={drawY(current.drawdown)}
                            r="4"
                        />
                    )}
                </svg>
            </div>
            <p className="mw-portfolio-foot">
                <span>{days[0].date}</span>
                <span>
                    {hasPeak
                        ? "Closed-equity drawdown · Dashed historical peak"
                        : `Drawdown ${unavailable.toLowerCase()} · Insufficient peak history`}
                </span>
                <span>{days.at(-1)!.date}</span>
            </p>
        </>
    );
}
