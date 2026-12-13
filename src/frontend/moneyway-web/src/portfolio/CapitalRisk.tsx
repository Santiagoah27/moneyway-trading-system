import { useState } from "react";
import {
    DivergentBar,
    DrawdownFields,
    Fields,
    Heading,
    Mast,
    PanelState,
    type PortfolioHeading,
} from "./PortfolioPresentation";
import {
    bridge,
    capitalCuts,
    cash,
    count,
    daysAt,
    equityTrace,
    ratio,
    recovery,
    riskAt,
    unavailable,
    type CapitalCut,
    type FinancialData,
    type FinancialScope,
} from "./portfolioEvidence";

export function CapitalRisk({
    data,
    scope,
    heading,
    titleId,
}: PortfolioHeading & {
    data: FinancialData;
    scope?: FinancialScope;
}) {
    const [selection, setSelection] = useState("");
    const cuts = scope ? capitalCuts(scope) : [];
    const current = cuts.at(-1);
    const cut = cuts.find(({ at }) => at === selection) ?? current;
    const risk = riskAt(cut);
    const change =
        cut?.opening === undefined ? undefined : cut.closing - cut.opening;
    const evidenceDays =
        scope && cut
            ? daysAt(scope, cut.at).filter(({ date }) => date <= cut.date)
            : [];
    const trace =
        scope && cut ? equityTrace(scope, evidenceDays, cut.date, cut.at) : [];
    const drawdown = recovery(
        trace,
        trace,
        trace.length === evidenceDays.length,
    );
    const max = Math.max(
        0,
        ...cuts.map((row) =>
            row.opening === undefined ? 0 : Math.abs(row.closing - row.opening),
        ),
    );
    const status =
        data.status !== "available"
            ? data.message
            : !cut
              ? "No capital snapshots are available for this scope."
              : scope?.coverage === "partial"
                ? "Partial portfolio coverage."
                : undefined;

    return (
        <>
            <Mast
                heading={heading}
                titleId={titleId}
                title="Capital & Risk"
                label={
                    cut && cut !== current
                        ? "Historical capital"
                        : "Capital at latest published cut"
                }
                value={cash(cut?.closing, scope)}
                context={
                    scope
                        ? `${scope.portfolio} · ${scope.mode} · ${scope.currency} · ${scope.source}`
                        : "Portfolio valuation evidence unavailable"
                }
                note={
                    cut
                        ? `${cut.basis} · ${ratio(scope?.methodology ? cut.return : undefined, "percent", true)} return`
                        : undefined
                }
            />
            <div className="mw-portfolio-filters mw-mono">
                <label>
                    Statement cutoff
                    <select
                        value={cut?.at ?? ""}
                        disabled={!cuts.length}
                        onChange={(event) => setSelection(event.target.value)}
                    >
                        {!cuts.length && <option value="">Unavailable</option>}
                        {cuts.map((row) => (
                            <option key={row.at} value={row.at}>
                                {row.at}
                                {row === current && " · Latest published"}
                            </option>
                        ))}
                    </select>
                </label>
                {cut && (
                    <span className="mw-portfolio-provenance">
                        Valued <time dateTime={cut.at}>{cut.at}</time> ·
                        Available{" "}
                        <time dateTime={cut.available}>{cut.available}</time>
                    </span>
                )}
            </div>
            {status && (
                <p
                    className="mw-portfolio-status"
                    role={data.status === "error" ? "alert" : "status"}
                >
                    {status}
                </p>
            )}
            <div className="mw-portfolio-grid">
                <div>
                    <Heading aside={cut?.basis}>Capital Composition</Heading>
                    <Composition cut={cut} />
                    <Fields
                        className="mw-portfolio-readings"
                        rows={[
                            ["Starting capital", cash(cut?.opening, scope)],
                            ["Closing capital", cash(cut?.closing, scope)],
                            ["Net change", cash(change, scope, true)],
                            ["Currency", scope?.currency],
                        ]}
                    />
                    <Heading aside={scope?.currency}>Capital Bridge</Heading>
                    <CapitalBridge cut={cut} scope={scope} />
                </div>
                <div>
                    <Heading aside={cut?.date}>Exposure &amp; Risk</Heading>
                    <Fields
                        rows={[
                            [
                                "Available capital",
                                cash(risk?.availableCapital, scope),
                            ],
                            [
                                "Reserved capital",
                                cash(risk?.reservedCapital, scope),
                            ],
                            ["Open exposure", cash(risk?.exposure, scope)],
                            ["Open positions", count(risk?.positions)],
                            [
                                "Unrealized P&L",
                                cash(risk?.unrealized, scope, true),
                            ],
                            ["Margin", cash(risk?.margin, scope)],
                            ["Buying power", cash(risk?.buyingPower, scope)],
                            ["Position sizing", risk?.sizing],
                            ["Risk limits", risk?.limits],
                        ]}
                    />
                </div>
            </div>
            <div className="mw-portfolio-grid">
                <div>
                    <Heading aside={scope?.currency}>Capital Evolution</Heading>
                    {cuts.length ? (
                        cuts.map((row) => {
                            const net =
                                row.opening !== undefined
                                    ? row.closing - row.opening
                                    : undefined;
                            return (
                                <button
                                    className="mw-portfolio-bar-row"
                                    type="button"
                                    key={row.at}
                                    aria-pressed={row === cut}
                                    onClick={() => setSelection(row.at)}
                                >
                                    <span>
                                        <time dateTime={row.at}>
                                            {row.date}
                                        </time>
                                        <small>
                                            {cash(net, scope, true)} change
                                        </small>
                                    </span>
                                    <DivergentBar value={net} max={max} />
                                    <span>{cash(row.closing, scope)}</span>
                                </button>
                            );
                        })
                    ) : (
                        <PanelState>
                            Historical capital cuts unavailable.
                        </PanelState>
                    )}
                </div>
                <div>
                    <Heading>Drawdown &amp; Recovery</Heading>
                    <DrawdownFields
                        scope={scope}
                        result={drawdown}
                        point={trace.at(-1)}
                    />
                    {trace.length > 0 && (
                        <p className="mw-portfolio-foot">
                            Closed equity through {trace.at(-1)?.date}
                        </p>
                    )}
                    <a className="mw-portfolio-link" href="#performance">
                        Inspect Drawdown Trace <span aria-hidden="true">→</span>
                    </a>
                </div>
            </div>
        </>
    );
}

function Composition({ cut }: { cut?: CapitalCut }) {
    const steps = bridge(cut);
    if (
        !cut ||
        !steps ||
        cut.opening === undefined ||
        cut.opening < 0 ||
        cut.closing < 0
    ) {
        return (
            <PanelState className="mw-composition-empty">
                Reconciled capital composition unavailable.
            </PanelState>
        );
    }
    const scale = Math.max(cut.opening, cut.closing);
    const change = cut.closing - cut.opening;
    const principal = scale
        ? (Math.min(cut.opening, cut.closing) / scale) * 100
        : 0;
    return (
        <div
            className="mw-capital-composition"
            data-negative={change < 0}
            aria-hidden="true"
        >
            <span style={{ width: principal + "%" }} />
            {scale > 0 && <span style={{ width: 100 - principal + "%" }} />}
        </div>
    );
}

function CapitalBridge({
    cut,
    scope,
}: {
    cut?: CapitalCut;
    scope?: FinancialScope;
}) {
    const steps = bridge(cut);
    if (!steps)
        return (
            <PanelState className="mw-portfolio-bridge-empty">
                {cut?.movements
                    ? "Published movements do not reconcile to closing capital."
                    : "Capital bridge unavailable."}
            </PanelState>
        );
    const low = Math.min(0, ...steps.map(({ to }) => to));
    const high = Math.max(0, ...steps.map(({ to }) => to));
    const y = (value: number) =>
        high === low ? 90 : 174 - ((value - low) / (high - low)) * 162;
    const stepWidth = 960 / steps.length;
    return (
        <figure className="mw-portfolio-bridge">
            <svg
                viewBox="0 0 1000 182"
                preserveAspectRatio="none"
                aria-hidden="true"
            >
                <line
                    className="mw-portfolio-axis"
                    x1="0"
                    x2="1000"
                    y1={y(0)}
                    y2={y(0)}
                />
                {steps.map(({ label, from, to, value }, index) => {
                    const x = 20 + index * stepWidth;
                    const end = x + stepWidth * 0.54;
                    return (
                        <g
                            key={label}
                            data-negative={value < 0}
                            data-net={label === "Net change"}
                        >
                            <rect
                                x={x}
                                y={Math.min(y(from), y(to))}
                                width={stepWidth * 0.54}
                                height={Math.abs(y(to) - y(from))}
                            />
                            {index + 1 < steps.length && (
                                <line
                                    className="mw-peak-line"
                                    x1={end}
                                    x2={x + stepWidth}
                                    y1={y(to)}
                                    y2={y(to)}
                                />
                            )}
                        </g>
                    );
                })}
            </svg>
            <figcaption>
                Reconciled change from opening capital ·{" "}
                {scope?.currency ?? unavailable}
            </figcaption>
            <Fields
                className="mw-portfolio-rail"
                rows={steps.map(({ label, value }) => [
                    label,
                    cash(value, scope, true),
                ])}
            />
        </figure>
    );
}
