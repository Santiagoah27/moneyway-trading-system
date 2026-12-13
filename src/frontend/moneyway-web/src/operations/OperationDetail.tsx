import { useState, type ReactNode } from "react";
import { useDisplayFormat } from "../utilities/PresentationPreferences";
import { CandlestickChart } from "../market/CandlestickChart";
import type { Candle, MarketView } from "../market/marketEvidence";
import {
    amount,
    eventCandle,
    execution,
    marketHref,
    money,
    operationChart,
    retrospectiveDiagnostic,
    unavailable,
    type OperationRecord,
} from "./operationEvidence";
import type { OperationHeading } from "./OperationsWorkspace";

function Field({ label, children }: { label: string; children?: ReactNode }) {
    return (
        <div>
            <dt>{label}</dt>
            <dd>{children ?? unavailable}</dd>
        </div>
    );
}

function DisplayTime({ value }: { value?: string }) {
    const format = useDisplayFormat();
    return value ? (
        <time dateTime={value}>
            {format.time(value)} {format.label}
        </time>
    ) : (
        unavailable
    );
}

export function OperationDetail({
    record,
    message,
    heading,
    titleId,
    publishedMarket,
}: OperationHeading & {
    record?: OperationRecord;
    message: string;
    publishedMarket: MarketView | null;
}) {
    const format = useDisplayFormat();
    const [target, setTarget] = useState<{ candle: Candle }>();
    const summary = record ? execution(record) : undefined;
    const {
        entry,
        exit,
        settlement,
        net,
        state,
        terms,
        events = [],
    } = summary ?? {};
    const diagnostic = record && retrospectiveDiagnostic(record);
    const chart = record ? operationChart(record) : null;
    const market = record && marketHref(record, publishedMarket);
    const outcome = settlement?.outcome;
    const modeledR =
        record?.mode === "Conditional model" &&
        Number.isFinite(settlement?.modeledR)
            ? amount(settlement?.modeledR) + " R · gross modeled"
            : undefined;
    const seconds =
        entry && exit
            ? (Date.parse(exit.at) - Date.parse(entry.at)) / 1000
            : undefined;
    const markers = [entry, exit].flatMap((event) => {
        if (
            !event ||
            event.price === undefined ||
            (event.kind !== "Entry" && event.kind !== "Exit")
        )
            return [];
        const candle = eventCandle(event, chart);
        return candle
            ? [
                  {
                      id: event.id,
                      candleId: candle.id,
                      kind: event.kind,
                      price: event.price,
                  },
              ]
            : [];
    });

    return (
        <>
            <nav
                className="mw-context-nav mw-operation-back"
                aria-label="Operation navigation"
            >
                <a href="#operations">
                    <span aria-hidden="true">←&nbsp;</span> Back to Operations
                </a>
            </nav>
            <header className="mw-operations-mast mw-operation-detail-mast">
                <div>
                    <p className="mw-operations-kicker">
                        Operation detail{record && " / " + record.id}
                    </p>
                    <h1 ref={heading} id={titleId} tabIndex={-1}>
                        {record
                            ? [record.strategy, record.instrument]
                                  .filter(Boolean)
                                  .join(" · ")
                            : "Operation Detail"}
                    </h1>
                    {record && (
                        <p className="mw-operation-subtitle">
                            {[
                                record.version,
                                record.candidateId,
                                record.session,
                                record.direction,
                                record.mode,
                            ]
                                .filter(Boolean)
                                .join(" · ")}
                        </p>
                    )}
                </div>
                <div
                    className="mw-operation-result"
                    data-tone={
                        outcome === "Win"
                            ? "positive"
                            : outcome === "Loss"
                              ? "negative"
                              : undefined
                    }
                >
                    <span className="mw-operations-kicker">
                        Result · {outcome ?? unavailable}
                    </span>
                    <strong>
                        {net ? money(net) : (modeledR ?? unavailable)}
                    </strong>
                </div>
            </header>
            {!record && (
                <p className="mw-operation-state" role="status">
                    {message}
                </p>
            )}
            <div className="mw-operation-grid">
                <section
                    className="mw-execution-chart"
                    aria-labelledby="operation-chart-heading"
                >
                    <header className="mw-execution-heading">
                        <h2 id="operation-chart-heading">Execution chart</h2>
                        <div className="mw-context-nav">
                            {market ? (
                                <a href={market}>
                                    Open in Market{" "}
                                    <span aria-hidden="true">&nbsp;→</span>
                                </a>
                            ) : (
                                <p>
                                    Open in Market unavailable · No matching
                                    Market snapshot.
                                </p>
                            )}
                        </div>
                    </header>
                    {chart ? (
                        <>
                            <CandlestickChart
                                view={chart}
                                state="Operation evidence"
                                target={target}
                                executionMarkers={markers}
                            />
                            {markers.length > 0 && (
                                <ul
                                    className="mw-execution-key"
                                    aria-label="Execution markers"
                                >
                                    {markers.map((marker) => (
                                        <li
                                            key={marker.id}
                                            data-marker={marker.kind}
                                        >
                                            <span aria-hidden="true">
                                                {marker.kind === "Entry"
                                                    ? "◆"
                                                    : "□"}{" "}
                                            </span>
                                            {marker.kind} ·{" "}
                                            {format.price(marker.price)}
                                        </li>
                                    ))}
                                </ul>
                            )}
                        </>
                    ) : (
                        <div className="mw-operations-chart-empty">
                            <span>Unavailable</span>
                            <p>
                                Closed OHLC linked to this operation is
                                unavailable.
                            </p>
                        </div>
                    )}
                </section>
                <section aria-labelledby="operation-ledger-heading">
                    <h2 id="operation-ledger-heading">Execution ledger</h2>
                    <dl className="mw-operation-ledger">
                        <Field label="Entry">
                            {format.price(entry?.price)}
                            {entry && (
                                <small>
                                    <DisplayTime value={entry.at} />
                                </small>
                            )}
                        </Field>
                        <Field label="Exit">
                            {format.price(exit?.price)}
                            {exit && (
                                <small>
                                    <DisplayTime value={exit.at} />
                                </small>
                            )}
                        </Field>
                        <Field label="Stop loss">
                            {format.price(terms?.stop)}
                        </Field>
                        <Field label="Take profit">
                            {format.price(terms?.target)}
                        </Field>
                        <Field label="Position size">{terms?.size}</Field>
                        <Field label="Duration">
                            {seconds === undefined
                                ? undefined
                                : seconds % 60 === 0
                                  ? `${amount(seconds / 60)} min`
                                  : `${amount(seconds)} s`}
                        </Field>
                        <Field label="Status">{state}</Field>
                        <Field label="Net P&L">{money(net)}</Field>
                        <Field label="Currency">{net?.currency}</Field>
                        <Field label="Costs">
                            {money(
                                record?.mode === "Recorded"
                                    ? settlement?.costs
                                    : undefined,
                            )}
                        </Field>
                    </dl>
                </section>
                <section aria-labelledby="operation-timeline-heading">
                    <h2 id="operation-timeline-heading">Decision timeline</h2>
                    {events.length ? (
                        <ol className="mw-operation-timeline">
                            {events.map((event) => {
                                const candle = eventCandle(event, chart);
                                return (
                                    <li key={event.id}>
                                        <div>
                                            <strong>
                                                {event.kind} · {event.label}
                                            </strong>
                                            <div>
                                                <DisplayTime value={event.at} />
                                            </div>
                                            <small>
                                                Available{" "}
                                                <DisplayTime
                                                    value={event.available}
                                                />{" "}
                                                · {event.source} · {event.id}
                                            </small>
                                        </div>
                                        <button
                                            type="button"
                                            disabled={!candle}
                                            aria-label={
                                                candle
                                                    ? `Inspect candle for ${event.label}`
                                                    : `Candle unavailable for ${event.label}`
                                            }
                                            onClick={() =>
                                                candle && setTarget({ candle })
                                            }
                                        >
                                            {candle
                                                ? "Inspect candle"
                                                : "Candle unavailable"}
                                        </button>
                                    </li>
                                );
                            })}
                        </ol>
                    ) : (
                        <p className="mw-operation-note">
                            Recorded timeline evidence unavailable.
                        </p>
                    )}
                </section>
                <section aria-labelledby="operation-diagnostics-heading">
                    <h2 id="operation-diagnostics-heading">Diagnostics</h2>
                    <p className="mw-operation-note">
                        Diagnostic classifications require supporting evidence
                        independent of the result.
                    </p>
                    {diagnostic ? (
                        <dl className="mw-operation-ledger">
                            <Field label="Retrospective classification">
                                {diagnostic.category}
                            </Field>
                            <Field label="Explanation">
                                {diagnostic.explanation}
                            </Field>
                            <Field label="Diagnostic source">
                                {diagnostic.source}
                            </Field>
                            <Field label="Published">
                                <DisplayTime value={diagnostic.available} />
                            </Field>
                        </dl>
                    ) : (
                        <p className="mw-operation-note">
                            Diagnostic evidence unavailable.
                        </p>
                    )}
                    <dl className="mw-operation-ledger mw-operation-provenance">
                        <Field label="Source">{record?.source}</Field>
                        <Field label="Scope">{record?.scope}</Field>
                        <Field label="Evidence cutoff">
                            <DisplayTime value={record?.cutoff} />
                        </Field>
                        <Field label="Receipt">
                            {record?.market?.receipt && chart
                                ? record.market.receipt
                                : undefined}
                        </Field>
                    </dl>
                </section>
            </div>
        </>
    );
}
