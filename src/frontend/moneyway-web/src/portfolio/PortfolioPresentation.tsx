import type { ReactNode, Ref } from "react";
import {
    cash,
    ratio,
    unavailable,
    type FinancialScope,
    type recovery,
} from "./portfolioEvidence";

const monthFormat = new Intl.DateTimeFormat("en-US", {
    month: "long",
    year: "numeric",
    timeZone: "UTC",
});
export const monthLabel = (month: string) =>
    monthFormat.format(new Date(month + "-01T00:00:00Z"));

export type PortfolioHeading = {
    heading?: Ref<HTMLHeadingElement>;
    titleId?: string;
};

export function Mast({
    heading,
    titleId,
    title,
    label,
    value,
    context,
    note,
    eyebrow,
}: PortfolioHeading & {
    title: string;
    label: string;
    value: string;
    context: string;
    note?: string;
    eyebrow?: string;
}) {
    return (
        <header className="mw-portfolio-mast">
            <div>
                <p className="mw-mono">
                    {eyebrow ??
                        (title === "Capital & Risk"
                            ? "Portfolio / Capital"
                            : "Portfolio / Performance")}
                </p>
                <h1 ref={heading} tabIndex={-1} id={titleId}>
                    {title}
                </h1>
                <p className="mw-portfolio-provenance">{context}</p>
            </div>
            <div className="mw-portfolio-mast-value mw-mono">
                <span>{label}</span>
                <strong data-missing={value === unavailable}>{value}</strong>
                {note && <small>{note}</small>}
            </div>
        </header>
    );
}

export function Heading({
    children,
    aside,
}: {
    children: ReactNode;
    aside?: ReactNode;
}) {
    return (
        <header className="mw-portfolio-section">
            <h2>{children}</h2>
            {aside && <div>{aside}</div>}
        </header>
    );
}

export function PanelState({
    children,
    className = "",
}: {
    children: ReactNode;
    className?: string;
}) {
    return <div className={"mw-portfolio-empty " + className}>{children}</div>;
}

export function Fields({
    rows,
    className = "",
}: {
    rows: readonly (readonly [string, ReactNode])[];
    className?: string;
}) {
    return (
        <dl className={"mw-portfolio-fields " + className}>
            {rows.map(([label, value]) => (
                <div key={label}>
                    <dt>{label}</dt>
                    <dd>{value ?? unavailable}</dd>
                </div>
            ))}
        </dl>
    );
}

export function DrawdownFields({
    scope,
    result,
    point,
    compact = false,
}: {
    scope?: FinancialScope;
    result?: ReturnType<typeof recovery>;
    point?: { peak?: number; amount: number; drawdown?: number };
    compact?: boolean;
}) {
    return (
        <Fields
            className={compact ? "mw-portfolio-readings" : undefined}
            rows={[
                ["Historical peak", cash(point?.peak, scope)],
                [
                    "Drawdown at selected date",
                    point?.peak === undefined
                        ? unavailable
                        : `${ratio(point.drawdown, "percent", true)} · ${cash(point.amount - point.peak, scope, true)}`,
                ],
                [
                    "Maximum drawdown",
                    ratio(result?.worst.drawdown, "percent", true),
                ],
                [
                    "Recovery",
                    result?.status ??
                        (point ? "Insufficient history" : unavailable),
                ],
                ["Recovery date", result?.date],
            ]}
        />
    );
}

export function DivergentBar({ value, max }: { value?: number; max: number }) {
    return (
        <span className="mw-portfolio-divergent" aria-hidden="true">
            {value !== undefined && Number.isSafeInteger(value) && max > 0 && (
                <i
                    data-negative={value < 0}
                    style={{ width: (Math.abs(value) / max) * 50 + "%" }}
                />
            )}
        </span>
    );
}
