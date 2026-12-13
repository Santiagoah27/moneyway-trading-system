import { useRef, useState, type KeyboardEvent } from "react";
import { EquityTrace } from "./EquityTrace";
import {
    DivergentBar,
    DrawdownFields,
    Fields,
    Heading,
    Mast,
    monthLabel,
    PanelState,
    type PortfolioHeading,
} from "./PortfolioPresentation";
import {
    cash,
    count,
    coveredRange,
    daysAt,
    detailLinks,
    equityTrace,
    inRange,
    monthRange,
    periodSummary,
    ratio,
    recovery,
    summariesAt,
    unavailable,
    validRange,
    type FinancialData,
    type FinancialDay,
    type FinancialScope,
    type Range,
} from "./portfolioEvidence";

type Summary = NonNullable<ReturnType<typeof periodSummary>>;

function monthsOf(scope: FinancialScope) {
    return [
        ...new Set([
            ...daysAt(scope).map(({ date }) => date.slice(0, 7)),
            ...summariesAt(scope)
                .filter(({ from, to }) => from.slice(0, 7) === to.slice(0, 7))
                .map(({ from }) => from.slice(0, 7)),
        ]),
    ].sort();
}

function ResultsCalendar({
    scope,
    month,
    months,
    range,
    days,
    selected,
    pinned,
    chooseMonth,
    select,
}: {
    scope?: FinancialScope;
    month: string;
    months: string[];
    range: Range;
    days: FinancialDay[];
    selected?: FinancialDay;
    pinned: boolean;
    chooseMonth: (month: string) => void;
    select: (date: string, pinned: boolean) => void;
}) {
    const grid = useRef<HTMLDivElement>(null);
    const first = month ? new Date(month + "-01T00:00:00Z") : null;
    const cells = first ? Number(monthRange(month).to.slice(-2)) : 0;
    const padding = first ? (first.getUTCDay() + 6) % 7 : 0;

    function move(event: KeyboardEvent<HTMLButtonElement>, date: string) {
        const steps: Record<string, number> = {
            ArrowLeft: -1,
            ArrowRight: 1,
            ArrowUp: -7,
            ArrowDown: 7,
        };
        const buttons = [
            ...(grid.current?.querySelectorAll<HTMLButtonElement>(
                "button:enabled",
            ) ?? []),
        ];
        let next: HTMLButtonElement | undefined;
        if (event.key === "Home") next = buttons[0];
        else if (event.key === "End") next = buttons.at(-1);
        else if (Object.hasOwn(steps, event.key)) {
            const nextTime = Date.parse(date) + steps[event.key] * 86_400_000;
            next =
                steps[event.key] > 0
                    ? buttons.find(
                          (button) =>
                              Date.parse(button.dataset.date!) >= nextTime,
                      )
                    : buttons.findLast(
                          (button) =>
                              Date.parse(button.dataset.date!) <= nextTime,
                      );
        } else return;
        event.preventDefault();
        next?.focus();
        if (next?.dataset.date) select(next.dataset.date, true);
    }

    return (
        <>
            <Heading
                aside={
                    <select
                        aria-label="Calendar month"
                        value={month}
                        disabled={!months.length}
                        onChange={(e) => chooseMonth(e.target.value)}
                    >
                        {!months.length && (
                            <option value="">Unavailable</option>
                        )}
                        {months.map((value) => (
                            <option key={value} value={value}>
                                {monthLabel(value)}
                            </option>
                        ))}
                    </select>
                }
            >
                Results Calendar
            </Heading>
            {!first ? (
                <PanelState>Daily results unavailable.</PanelState>
            ) : (
                <div
                    ref={grid}
                    className="mw-portfolio-calendar"
                    role="group"
                    aria-label={monthLabel(month)}
                >
                    {["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"].map(
                        (label) => (
                            <span key={label}>{label}</span>
                        ),
                    )}
                    {Array.from({ length: padding }, (_, index) => (
                        <span key={index} aria-hidden="true" />
                    ))}
                    {Array.from({ length: cells }, (_, index) => {
                        const date =
                            month + "-" + String(index + 1).padStart(2, "0");
                        const day = days.find(
                            (candidate) => candidate.date === date,
                        );
                        const value = day?.result?.net;
                        const label = cash(value, scope, true);
                        const tone =
                            value === undefined
                                ? undefined
                                : value > 0
                                  ? "gain"
                                  : value < 0
                                    ? "loss"
                                    : "flat";
                        return (
                            <button
                                key={date}
                                type="button"
                                data-date={date}
                                data-result={tone}
                                aria-label={`${date}, ${inRange(date, range) ? label : "outside selected period"}`}
                                aria-pressed={selected?.date === date}
                                data-pinned={pinned && selected?.date === date}
                                disabled={!day}
                                onClick={() => select(date, true)}
                                onKeyDown={(event) => move(event, date)}
                            >
                                <span>{index + 1}</span>
                                <small>
                                    {label === unavailable ? "—" : label}
                                </small>
                            </button>
                        );
                    })}
                </div>
            )}
            {selected && (
                <p
                    className="mw-portfolio-foot"
                    aria-live={pinned ? "polite" : "off"}
                >
                    <span>
                        {selected.date} · Daily net P&amp;L{" "}
                        {cash(selected.result?.net, scope, true)}
                    </span>
                </p>
            )}
        </>
    );
}

export function PerformanceAnalytics({
    data,
    scopes,
    initial,
    heading,
    titleId,
}: PortfolioHeading & {
    data: FinancialData;
    scopes: FinancialScope[];
    initial?: FinancialScope;
}) {
    const [strategy, setStrategy] = useState(initial?.strategy ?? "Nasdaq");
    const [period, setPeriod] = useState("all");
    const [custom, setCustom] = useState<Range>(
        initial ? { from: initial.from, to: initial.to } : { from: "", to: "" },
    );
    const [calendar, setCalendar] = useState("");
    const [cursor, setCursor] = useState<{ date: string; pinned: boolean }>();
    const scope = scopes.find((item) => item.strategy === strategy);
    const months = scope ? monthsOf(scope) : [];
    const range =
        period === "custom"
            ? custom
            : scope
              ? period === "all"
                  ? scope
                  : coveredRange(scope, monthRange(period))
              : { from: "", to: "" };
    const invalid = !!scope && !validRange(range);
    const evidenceDays =
        scope && !invalid
            ? daysAt(scope).filter(({ date }) => date <= range.to)
            : [];
    const days = evidenceDays.filter(({ date }) => inRange(date, range));
    const allTrace = scope && !invalid ? equityTrace(scope, evidenceDays) : [];
    const trace = allTrace.filter(({ date }) => inRange(date, range));
    const result = recovery(
        allTrace,
        trace,
        evidenceDays.length === allTrace.length &&
            !!scope &&
            range.to <= scope.to,
    );
    const selected =
        days.find(({ date }) => date === cursor?.date) ?? days.at(-1);
    const pinned = cursor?.pinned === true && selected?.date === cursor.date;
    const point = trace.find(({ date }) => date === selected?.date);
    const summary = scope && !invalid ? periodSummary(scope, range) : undefined;
    const displayedMonths = months.filter((month) =>
        validRange(coveredRange(monthRange(month), range)),
    );
    const displayedMonth = displayedMonths.includes(calendar)
        ? calendar
        : selected && displayedMonths.includes(selected.date.slice(0, 7))
          ? selected.date.slice(0, 7)
          : (displayedMonths.at(-1) ?? "");
    const links =
        scope && data.status === "available"
            ? detailLinks(selected, scope, data.operationDetails ?? [])
            : [];
    const comparisons =
        scope && !invalid
            ? scopes.filter(
                  (item) =>
                      item === scope ||
                      (!!scope.methodology &&
                          item.methodology === scope.methodology &&
                          item.portfolio === scope.portfolio &&
                          item.currency === scope.currency &&
                          item.mode === scope.mode &&
                          item.cutoff === scope.cutoff &&
                          item.coverage === "complete" &&
                          scope.coverage === "complete" &&
                          periodSummary(item, range)?.coverage === "complete" &&
                          summary?.coverage === "complete"),
              )
            : [];
    const status =
        data.status !== "available"
            ? data.message
            : !scope
              ? "Performance data unavailable for the selected strategy."
              : invalid
                ? "Enter an inclusive date range with the start on or before the end."
                : !days.length &&
                    summary?.operations === 0 &&
                    summary.coverage === "complete"
                  ? "No settlements in this verified period."
                  : !days.length && !summary
                    ? "No published observations match the selected period. Financial coverage is unavailable for this range."
                    : scope.coverage === "partial" ||
                        summary?.coverage === "partial" ||
                        !inRange(range.from, scope) ||
                        !inRange(range.to, scope)
                      ? "Partial coverage for the selected period."
                      : "";

    function resetCursor() {
        setCursor(undefined);
        setCalendar("");
    }
    function select(date: string, pinned: boolean) {
        setCursor({ date, pinned });
        setCalendar(date.slice(0, 7));
    }

    const monthly = scope
        ? displayedMonths.map((month) => {
              const monthPeriod = monthRange(month);
              const requested = coveredRange(
                  coveredRange(monthPeriod, range),
                  scope,
              );
              const item = periodSummary(scope, requested);
              return {
                  month,
                  value: item?.net,
                  partial:
                      scope.coverage === "partial" ||
                      item?.coverage === "partial" ||
                      monthPeriod.from !== requested.from ||
                      monthPeriod.to !== requested.to,
              };
          })
        : [];
    const maximum = Math.max(
        0,
        ...monthly.map(({ value }) => Math.abs(value ?? 0)),
        Math.abs(selected?.result?.net ?? 0),
    );

    return (
        <>
            <Mast
                heading={heading}
                titleId={titleId}
                title="Performance Analytics"
                label="Cumulative return"
                value={ratio(summary?.cumulativeReturn, "percent", true)}
                context={
                    scope
                        ? `${scope.portfolio} · ${scope.mode} · ${scope.currency} · ${scope.calendarZone} · ${scope.source} · Evidence cutoff ${scope.cutoff}`
                        : "Portfolio financial evidence unavailable"
                }
                note={
                    scope && !invalid
                        ? `${range.from} — ${range.to}`
                        : undefined
                }
            />
            <div className="mw-portfolio-filters mw-mono">
                <label>
                    Period
                    <select
                        value={period}
                        disabled={!scope}
                        onChange={(e) => {
                            setPeriod(e.target.value);
                            if (e.target.value === "custom")
                                setCustom({ from: range.from, to: range.to });
                            resetCursor();
                        }}
                    >
                        <option value="all">All history</option>
                        {months.map((month) => (
                            <option key={month} value={month}>
                                {monthLabel(month)}
                            </option>
                        ))}
                        <option value="custom">Custom range</option>
                    </select>
                </label>
                <label>
                    From
                    <input
                        type="date"
                        value={range.from}
                        disabled={!scope}
                        aria-invalid={invalid}
                        onChange={(e) => {
                            setCustom({ from: e.target.value, to: range.to });
                            setPeriod("custom");
                            resetCursor();
                        }}
                    />
                </label>
                <label>
                    To
                    <input
                        type="date"
                        value={range.to}
                        disabled={!scope}
                        aria-invalid={invalid}
                        onChange={(e) => {
                            setCustom({ from: range.from, to: e.target.value });
                            setPeriod("custom");
                            resetCursor();
                        }}
                    />
                </label>
                <label>
                    Strategy
                    <select
                        value={strategy}
                        onChange={(e) => {
                            setStrategy(e.target.value);
                            setPeriod("all");
                            resetCursor();
                        }}
                    >
                        {!scopes.some(
                            ({ strategy }) => strategy === "Nasdaq",
                        ) && <option>Nasdaq</option>}
                        {scopes.map((item) => (
                            <option key={item.strategy} value={item.strategy}>
                                {item.label}
                            </option>
                        ))}
                        {!scopes.some(
                            ({ strategy }) => strategy === "Forex",
                        ) && <option value="Forex">Forex · Planned</option>}
                    </select>
                </label>
            </div>
            {status && (
                <p
                    className="mw-portfolio-status"
                    role={
                        data.status === "error" || invalid ? "alert" : "status"
                    }
                >
                    {status}
                </p>
            )}
            <div className="mw-portfolio-grid">
                <div>
                    <Heading
                        aside={trace.length ? "Shared date cursor" : undefined}
                    >
                        Equity &amp; Drawdown Trace
                    </Heading>
                    <EquityTrace
                        scope={scope}
                        trace={trace}
                        days={days}
                        selected={selected}
                        pinned={pinned}
                        select={select}
                        clear={resetCursor}
                    />
                    <DrawdownFields
                        compact
                        scope={scope}
                        result={result}
                        point={point}
                    />
                </div>
                <div>
                    <Heading aside={scope?.currency}>
                        Monthly Performance
                    </Heading>
                    {monthly.length ? (
                        monthly.map(({ month, partial, value }) => (
                            <button
                                className="mw-portfolio-bar-row"
                                type="button"
                                key={month}
                                aria-pressed={displayedMonth === month}
                                onClick={() => setCalendar(month)}
                            >
                                <span>
                                    {monthLabel(month)}
                                    {partial && <small>Partial</small>}
                                </span>
                                <DivergentBar value={value} max={maximum} />
                                <span>{cash(value, scope, true)}</span>
                            </button>
                        ))
                    ) : (
                        <PanelState>Monthly results unavailable.</PanelState>
                    )}
                    <Heading aside={scope?.currency}>Daily Performance</Heading>
                    {selected ? (
                        <div className="mw-portfolio-bar-row">
                            <span>{selected.date}</span>
                            <DivergentBar
                                value={selected.result?.net}
                                max={maximum}
                            />
                            <span>
                                {cash(selected.result?.net, scope, true)}
                            </span>
                        </div>
                    ) : (
                        <PanelState>Daily results unavailable.</PanelState>
                    )}
                    <Heading>Result Distribution</Heading>
                    <Distribution summary={summary} />
                </div>
            </div>
            <Fields
                className="mw-portfolio-rail"
                rows={[
                    ["Net P&L", cash(summary?.net, scope, true)],
                    ["Win rate", ratio(summary?.winRate, "percent")],
                    ["Profit factor", ratio(summary?.profitFactor, "factor")],
                    ["Operations", count(summary?.operations)],
                ]}
            />
            <div className="mw-portfolio-grid">
                <div>
                    <ResultsCalendar
                        scope={scope}
                        month={displayedMonth}
                        months={displayedMonths}
                        range={range}
                        days={days}
                        selected={selected}
                        pinned={pinned}
                        chooseMonth={setCalendar}
                        select={select}
                    />
                    {links.map((id) => (
                        <a
                            className="mw-portfolio-link"
                            key={id}
                            href={`#operations/${id}`}
                        >
                            View operation {id}
                        </a>
                    ))}
                </div>
                <div>
                    <Heading aside="Selected period">
                        Strategy Comparison
                    </Heading>
                    <nav
                        className="mw-context-nav"
                        aria-label="Strategy profiles"
                    >
                        <a href="#strategies/nasdaq">Nasdaq · US100</a>
                        <a href="#strategies/forex">Forex</a>
                    </nav>
                    <Fields
                        rows={[
                            ...comparisons.map(
                                (item) =>
                                    [
                                        item.label,
                                        ratio(
                                            periodSummary(item, range)
                                                ?.cumulativeReturn,
                                            "percent",
                                            true,
                                        ),
                                    ] as const,
                            ),
                            ...(!comparisons.some(
                                ({ strategy }) => strategy === "Nasdaq",
                            )
                                ? [
                                      [
                                          "Nasdaq",
                                          "Experimental observation",
                                      ] as const,
                                  ]
                                : []),
                            ...(!scopes.some(
                                ({ strategy }) => strategy === "Forex",
                            )
                                ? [
                                      [
                                          "Forex",
                                          "Planned · Performance unavailable",
                                      ] as const,
                                  ]
                                : []),
                        ]}
                    />
                    <p className="mw-portfolio-foot">
                        A comparison requires compatible valuation, currency,
                        coverage and methodology.
                    </p>
                </div>
            </div>
        </>
    );
}

function Distribution({ summary }: { summary?: Summary }) {
    const groups = [
        ["Wins", summary?.wins],
        ["Losses", summary?.losses],
        ["Break-even", summary?.breakeven],
    ] as const;
    const scale = Math.max(0, ...groups.map(([, value]) => value ?? 0));
    return (
        <>
            <dl className="mw-portfolio-distribution">
                {groups.map(([label, value]) => (
                    <div key={label} data-label={label}>
                        <dt>{label}</dt>
                        <span aria-hidden="true">
                            {scale > 0 && value !== undefined && value >= 0 && (
                                <i
                                    style={{
                                        width: (value / scale) * 100 + "%",
                                    }}
                                />
                            )}
                        </span>
                        <dd>{count(value)}</dd>
                    </div>
                ))}
            </dl>
            <p className="mw-portfolio-foot">
                <span>Longest win streak {count(summary?.winStreak)}</span>
                <span>Longest loss streak {count(summary?.lossStreak)}</span>
            </p>
        </>
    );
}
