import { useState, type Ref } from "react";
import {
    amount,
    execution,
    money,
    unavailable,
    validOperationId,
    type OperationHistory,
    type OperationRecord,
} from "./operationEvidence";
import { OperationDetail } from "./OperationDetail";
import type { MarketView } from "../market/marketEvidence";
import "./OperationsWorkspace.css";

const noHistory: OperationHistory = {
    status: "unavailable",
    message:
        "Operation history is unavailable. The existing observation and research sources do not publish a verified operations ledger.",
};
const emptyFilters = { search: "", direction: "", outcome: "" };
type Sort = { field: "date" | "net"; ascending: boolean };

export type OperationHeading = {
    heading?: Ref<HTMLHeadingElement>;
    titleId?: string;
};

function availableRecords(history: OperationHistory) {
    if (history.status !== "available" || history.coverage === "aggregate-only")
        return [];
    return history.records.filter(
        ({ id }) =>
            validOperationId(id) &&
            history.records.filter((row) => row.id === id).length === 1,
    );
}

function sortValue(record: OperationRecord, field: Sort["field"]) {
    return field === "date" ? record.session : execution(record).net?.amount;
}

function compare(
    left: OperationRecord,
    right: OperationRecord,
    { field, ascending }: Sort,
) {
    const a = sortValue(left, field);
    const b = sortValue(right, field);
    if (a === undefined) return b === undefined ? 0 : 1;
    if (b === undefined) return -1;
    return (a < b ? -1 : a > b ? 1 : 0) * (ascending ? 1 : -1);
}

function Net({ record }: { record: OperationRecord }) {
    const net = execution(record).net;
    const tone =
        net && net.amount !== 0
            ? net.amount > 0
                ? "positive"
                : "negative"
            : undefined;
    return (
        <span className="mw-mono" data-tone={tone}>
            {money(net)}
        </span>
    );
}

export function OperationsWorkspace({
    route,
    history = noHistory,
    publishedMarket = null,
    heading,
    titleId,
}: OperationHeading & {
    route: string;
    history?: OperationHistory;
    publishedMarket?: MarketView | null;
}) {
    const [filters, setFilters] = useState(emptyFilters);
    const [sort, setSort] = useState<Sort>({ field: "date", ascending: false });
    const records = availableRecords(history);
    const filtered = Object.values(filters).some((value) => !!value.trim());
    const query = filters.search.trim().toLowerCase();
    const matching = records.filter(
        (row) =>
            (!query ||
                [
                    row.id,
                    row.session,
                    row.instrument,
                    row.strategy,
                    row.version,
                ].some((value) => value?.toLowerCase().includes(query))) &&
            (!filters.direction || row.direction === filters.direction) &&
            (!filters.outcome ||
                execution(row).settlement?.outcome === filters.outcome),
    );
    const comparable =
        new Set(
            records.flatMap((row) => {
                const { net, settlement } = execution(row);
                return net && settlement
                    ? [JSON.stringify([net.currency, settlement.portfolio])]
                    : [];
            }),
        ).size === 1;
    const activeSort =
        comparable || sort.field === "date"
            ? sort
            : ({ field: "date", ascending: false } as const);
    const rows = matching.sort((a, b) => compare(a, b, activeSort));

    if (route.startsWith("#operations/")) {
        const id = route.slice("#operations/".length);
        const record = records.find((row) => row.id === id && row.detail);
        const message = !validOperationId(id)
            ? "The operation identifier is malformed."
            : history.status === "available"
              ? "No supported detail is available for this operation identifier."
              : history.message;
        return (
            <OperationDetail
                key={id}
                record={record}
                message={message}
                heading={heading}
                titleId={titleId}
                publishedMarket={publishedMarket}
            />
        );
    }

    function changeSort(field: Sort["field"]) {
        setSort({
            field,
            ascending: activeSort.field === field && !activeSort.ascending,
        });
    }

    const aggregate =
        history.status === "available" && !filtered
            ? history.aggregate
            : undefined;
    const winRate = aggregate?.winRate;
    const count = aggregate?.count;
    const empty =
        history.status === "available" &&
        history.coverage === "complete" &&
        history.records.length === 0 &&
        (count === undefined || count === 0);
    const message =
        history.status !== "available"
            ? history.message
            : rows.length > 0
              ? ""
              : filtered
                ? "No matching records in the available detail."
                : empty
                  ? "No operations in the verified history."
                  : "No operation details are available for this scope.";
    const sortAria = (field: Sort["field"]) =>
        activeSort.field === field
            ? activeSort.ascending
                ? "ascending"
                : "descending"
            : undefined;
    const filtersDisabled = records.length === 0;

    return (
        <>
            <header className="mw-operations-mast">
                <div>
                    <p className="mw-operations-kicker">Operations</p>
                    <h1 ref={heading} id={titleId} tabIndex={-1}>
                        Operations Journal
                    </h1>
                </div>
                <div className="mw-operations-summary">
                    <dl>
                        <div>
                            <dt>Net P&amp;L</dt>
                            <dd>{money(aggregate?.net)}</dd>
                        </div>
                        <div>
                            <dt>Win rate</dt>
                            <dd>
                                {winRate !== undefined &&
                                winRate >= 0 &&
                                winRate <= 1
                                    ? new Intl.NumberFormat("en-US", {
                                          style: "percent",
                                          maximumFractionDigits: 2,
                                      }).format(winRate)
                                    : unavailable}
                            </dd>
                        </div>
                        <div>
                            <dt>Operations count</dt>
                            <dd>
                                {count !== undefined &&
                                Number.isSafeInteger(count) &&
                                count >= 0
                                    ? amount(count)
                                    : empty && !filtered
                                      ? "0"
                                      : unavailable}
                            </dd>
                        </div>
                    </dl>
                    <p>
                        {filtered
                            ? "Portfolio metrics unavailable for this filter."
                            : history.status === "available"
                              ? history.scope
                              : "Portfolio metrics unavailable."}
                    </p>
                </div>
            </header>
            <section
                className="mw-operation-filters"
                aria-label="Journal filters"
            >
                <label>
                    <span>Search operations</span>
                    <input
                        type="search"
                        placeholder="ID, instrument or date"
                        value={filters.search}
                        disabled={filtersDisabled}
                        onChange={(event) =>
                            setFilters({
                                ...filters,
                                search: event.target.value,
                            })
                        }
                    />
                </label>
                <label>
                    Direction
                    <select
                        value={filters.direction}
                        disabled={filtersDisabled}
                        onChange={(event) =>
                            setFilters({
                                ...filters,
                                direction: event.target.value,
                            })
                        }
                    >
                        <option value="">All</option>
                        <option>Buy</option>
                        <option>Sell</option>
                    </select>
                </label>
                <label>
                    Outcome
                    <select
                        value={filters.outcome}
                        disabled={filtersDisabled}
                        onChange={(event) =>
                            setFilters({
                                ...filters,
                                outcome: event.target.value,
                            })
                        }
                    >
                        <option value="">All</option>
                        <option>Win</option>
                        <option>Loss</option>
                        <option>Breakeven</option>
                    </select>
                </label>
                <button
                    type="button"
                    disabled={!filtered}
                    onClick={() => setFilters(emptyFilters)}
                >
                    Reset filters
                </button>
            </section>
            {history.status === "available" && (
                <p className="mw-operations-coverage" role="status">
                    {history.coverage === "partial"
                        ? "Partial coverage. Filters apply to available detail only. "
                        : history.coverage === "aggregate-only"
                          ? "Aggregate-only coverage. "
                          : ""}
                    Showing {rows.length} of {records.length} available detail
                    records.
                </p>
            )}
            <div
                className="mw-operation-table-scroll"
                role="region"
                aria-label="Operations table"
                tabIndex={0}
            >
                <table className="mw-operation-table">
                    <caption className="mw-visually-hidden">
                        Operations Journal records
                    </caption>
                    <thead>
                        <tr>
                            <th scope="col" aria-sort={sortAria("date")}>
                                <button
                                    type="button"
                                    disabled={filtersDisabled}
                                    onClick={() => changeSort("date")}
                                >
                                    Session date{" "}
                                    <span aria-hidden="true">
                                        {activeSort.field === "date"
                                            ? activeSort.ascending
                                                ? "↑"
                                                : "↓"
                                            : "↕"}
                                    </span>
                                </button>
                            </th>
                            <th scope="col">Instrument</th>
                            <th scope="col">Direction</th>
                            <th scope="col">Entry / Exit</th>
                            <th scope="col">Stop / Target</th>
                            <th scope="col">Result / Status</th>
                            <th
                                scope="col"
                                aria-sort={
                                    comparable ? sortAria("net") : undefined
                                }
                            >
                                <button
                                    type="button"
                                    disabled={!comparable}
                                    onClick={() => changeSort("net")}
                                >
                                    P&amp;L{" "}
                                    <span aria-hidden="true">
                                        {activeSort.field === "net"
                                            ? activeSort.ascending
                                                ? "↑"
                                                : "↓"
                                            : "↕"}
                                    </span>
                                </button>
                            </th>
                            <th scope="col">Detail</th>
                        </tr>
                    </thead>
                    <tbody>
                        {rows.map((record) => {
                            const { entry, exit, settlement, state, terms } =
                                execution(record);
                            return (
                                <tr key={record.id}>
                                    <th scope="row">
                                        <time dateTime={record.session}>
                                            {record.session}
                                        </time>
                                        <small>{record.id}</small>
                                    </th>
                                    <td>
                                        {record.instrument}
                                        <small>
                                            {record.strategy ?? unavailable}
                                            {record.version &&
                                                " · " + record.version}
                                        </small>
                                    </td>
                                    <td>{record.direction ?? unavailable}</td>
                                    <td className="mw-mono">
                                        {amount(entry?.price)}
                                        <small>{amount(exit?.price)}</small>
                                    </td>
                                    <td className="mw-mono">
                                        {amount(terms?.stop)}
                                        <small>{amount(terms?.target)}</small>
                                    </td>
                                    <td>
                                        <span
                                            data-tone={
                                                settlement?.outcome === "Win"
                                                    ? "positive"
                                                    : settlement?.outcome ===
                                                        "Loss"
                                                      ? "negative"
                                                      : undefined
                                            }
                                        >
                                            {settlement?.outcome ?? unavailable}
                                        </span>
                                        <small>
                                            {state} · {record.mode}
                                        </small>
                                    </td>
                                    <td>
                                        <Net record={record} />
                                    </td>
                                    <td>
                                        {record.detail ? (
                                            <a
                                                href={`#operations/${record.id}`}
                                                aria-label={`View operation ${record.id}`}
                                            >
                                                View{" "}
                                                <span aria-hidden="true">
                                                    →
                                                </span>
                                            </a>
                                        ) : (
                                            unavailable
                                        )}
                                    </td>
                                </tr>
                            );
                        })}
                    </tbody>
                </table>
            </div>
            {message && (
                <p
                    className="mw-operation-state"
                    role={history.status === "error" ? "alert" : "status"}
                >
                    {message}
                </p>
            )}
            <nav
                className="mw-context-nav mw-operation-links"
                aria-label="Research views"
            >
                <a href="#nasdaq-conditional-demo">Open Demo results</a>
            </nav>
        </>
    );
}
