import { useState, type ReactNode } from "react";
import {
    Fields,
    Heading,
    Mast,
    type PortfolioHeading,
} from "../portfolio/PortfolioPresentation";
import {
    useDisplayFormat,
    usePresentation,
    type Preferences,
} from "./PresentationPreferences";

function PreferenceRow({
    label,
    note,
    children,
}: {
    label: string;
    note: string;
    children: ReactNode;
}) {
    return (
        <label className="mw-preference-row">
            <span>
                <strong>{label}</strong>
                <small>{note}</small>
            </span>
            {children}
        </label>
    );
}

export function Settings({ heading, titleId }: PortfolioHeading) {
    const { values, storage, update, reset } = usePresentation();
    const [feedback, setFeedback] = useState("");
    function select<K extends keyof Preferences>(
        key: K,
        label: string,
        note: string,
        choices: readonly (readonly [Preferences[K], string])[],
    ) {
        return (
            <PreferenceRow label={label} note={note}>
                <select
                    aria-label={label}
                    value={String(values[key])}
                    onChange={(e) => {
                        const choice = choices.find(
                            ([value]) => value === e.target.value,
                        );
                        if (choice) update?.(key, choice[0]);
                        setFeedback("");
                    }}
                >
                    {choices.map(([value, text]) => (
                        <option key={String(value)} value={String(value)}>
                            {text}
                        </option>
                    ))}
                </select>
            </PreferenceRow>
        );
    }
    function check(
        key:
            | "animations"
            | "notifications"
            | "liquidity"
            | "structure"
            | "fvg"
            | "ifvg",
        label: string,
    ) {
        return (
            <input
                aria-label={label}
                checked={values[key]}
                type="checkbox"
                onChange={(e) => {
                    update?.(key, e.target.checked);
                    setFeedback("");
                }}
            />
        );
    }
    return (
        <>
            <Mast
                heading={heading}
                titleId={titleId}
                title="Settings"
                eyebrow="Workspace / Preferences"
                context="Appearance · Charts · Accessibility"
                label="Presentation preferences"
                value={
                    storage === "unavailable"
                        ? "Session only"
                        : "Stored locally"
                }
            />
            <div className="mw-utilities-reset">
                <button
                    type="button"
                    onClick={() => {
                        reset?.();
                        setFeedback(
                            "Default presentation preferences restored.",
                        );
                    }}
                >
                    Reset preferences
                </button>
                <p role="status">
                    {feedback ||
                        (storage === "invalid"
                            ? "Unsupported stored preferences use defaults."
                            : storage === "unavailable"
                              ? "Local storage unavailable. Changes apply in this page."
                              : "")}
                </p>
            </div>
            <div className="mw-utilities-grid">
                <div>
                    <Heading>Appearance &amp; Accessibility</Heading>
                    {select(
                        "density",
                        "Interface density",
                        "Spacing in operational lists",
                        [
                            ["comfortable", "Comfortable"],
                            ["compact", "Compact"],
                        ],
                    )}
                    <PreferenceRow
                        label="Interface animations"
                        note="Presentation effects"
                    >
                        {check("animations", "Interface animations")}
                    </PreferenceRow>
                    {select(
                        "motion",
                        "Reduced motion",
                        "Applies across the workspace",
                        [
                            ["system", "Follow system"],
                            ["reduce", "Reduce"],
                        ],
                    )}
                    <Heading>Chart Appearance</Heading>
                    {select("bullish", "Bullish candles", "Sage Green", [
                        ["solid", "Solid sage"],
                        ["outline", "Sage outline"],
                    ])}
                    {select("bearish", "Bearish candles", "Muted Copper", [
                        ["copper", "Solid copper"],
                        ["outline", "Copper outline"],
                    ])}
                    {select("crosshair", "Crosshair", "Inspection guides", [
                        ["both", "Both guides"],
                        ["vertical", "Vertical only"],
                        ["hidden", "Hide guides"],
                    ])}
                    <fieldset className="mw-preference-layers">
                        <legend>Chart annotations</legend>
                        {(
                            [
                                ["liquidity", "Liquidity"],
                                ["structure", "Structure"],
                                ["fvg", "FVG"],
                                ["ifvg", "IFVG"],
                            ] as const
                        ).map(([key, label]) => (
                            <label key={key}>
                                {check(key, label)} {label}
                            </label>
                        ))}
                    </fieldset>
                    <Heading>Data &amp; Notifications</Heading>
                    {select("zone", "Display timezone", "Formatting only", [
                        ["America/Bogota", "America/Bogota"],
                        ["UTC", "UTC"],
                        ["local", "Browser timezone"],
                    ])}
                    {select(
                        "precision",
                        "Price precision",
                        "Chart and operation prices",
                        [
                            ["2", "2 decimals"],
                            ["4", "4 decimals"],
                        ],
                    )}
                    <PreferenceRow
                        label="Incident highlights"
                        note="Emphasis in System Monitor"
                    >
                        {check("notifications", "Incident highlights")}
                    </PreferenceRow>
                </div>
                <div>
                    <Heading aside="Illustrative geometry">
                        Chart Preview
                    </Heading>
                    <Preview />
                    <Heading aside="Read-only">Environment Information</Heading>
                    <Fields
                        rows={[
                            ["Workspace", "Demo — Observation"],
                            ["Application build version", undefined],
                            ["Audited Nasdaq timezone", "America/Bogota"],
                            ["Preparation", "08:00 Bogotá"],
                            ["Audited baseline entry", "[08:30, 11:00) Bogotá"],
                            [
                                "Standard 11:30 candidate",
                                "[08:30, 11:30) Bogotá · Candidate_NotActivated",
                            ],
                        ]}
                    />
                </div>
            </div>
        </>
    );
}

function Preview() {
    const { values } = usePresentation();
    const format = useDisplayFormat();
    const at = "2000-01-01T14:30:00Z";
    const bodies = [
        [44, 61],
        [61, 79],
        [77, 89],
        [91, 85],
        [88, 68],
        [70, 63],
        [64, 78],
        [78, 73],
        [75, 62],
        [64, 54],
        [61, 44],
        [48, 33],
    ];
    return (
        <>
            <svg
                className="mw-settings-preview"
                viewBox="0 0 430 122"
                role="img"
                aria-label="Illustrative candle appearance, not market data"
            >
                {bodies.map(([open, close], index) => {
                    const x = 22 + index * 31;
                    const down = close > open;
                    return (
                        <g
                            className="mw-preview-candle"
                            key={index}
                            data-direction={down ? "down" : "up"}
                            data-outline={
                                down
                                    ? values.bearish === "outline"
                                    : values.bullish === "outline"
                            }
                        >
                            <line
                                x1={x}
                                x2={x}
                                y1={Math.min(open, close) - 5}
                                y2={Math.max(open, close) + 6}
                            />
                            <rect
                                x={x - 5}
                                y={Math.min(open, close)}
                                width={10}
                                height={Math.abs(close - open)}
                            />
                        </g>
                    );
                })}
                {values.crosshair !== "hidden" && (
                    <path className="mw-market-crosshair" d="M332 12V103" />
                )}
                {values.crosshair === "both" && (
                    <path className="mw-market-crosshair" d="M8 59H405" />
                )}
                {[
                    values.liquidity,
                    values.structure,
                    values.fvg,
                    values.ifvg,
                ].map(
                    (visible, index) =>
                        visible && (
                            <path
                                key={index}
                                className="mw-preview-mark"
                                d={`M${111 + index * 60} ${45 + index * 9}h38`}
                            />
                        ),
                )}
                <text x={12} y={119}>
                    {format.clock("2000-01-01T13:30:00Z")}
                </text>
                <text x={366} y={119}>
                    {format.clock(at)}
                </text>
            </svg>
            <Fields
                rows={[
                    ["Example time", `${format.time(at)} · ${format.label}`],
                    ["Example price", format.price(123.4567)],
                ]}
            />
        </>
    );
}
