import {
    useEffect,
    useId,
    useRef,
    useState,
    type KeyboardEvent,
    type PointerEvent,
} from "react";
import { atMost } from "../research/observation/sessionEvidence";
import {
    useDisplayFormat,
    usePresentation,
} from "../utilities/PresentationPreferences";
import {
    admittedAnnotations,
    admittedCandles,
    frames,
    frameLabel,
    layers,
    type Candle,
    type Frame,
    type Layer,
    type MarketView,
} from "./marketEvidence";

const layerPreference = {
    Liquidity: "liquidity",
    "Structural change": "structure",
    FVG: "fvg",
    IFVG: "ifvg",
} as const;
const width = 1100,
    right = 1088,
    bottom = 288,
    top = 12;

export function CandlestickChart({
    view,
    candidate,
    state,
    target,
    onEvidence,
    onPin,
    executionMarkers,
    initialTimeframe,
    onTimeframe,
}: {
    view: MarketView | null;
    candidate?: MarketView["candidates"][number];
    state: string;
    target?: { candle: Candle };
    onEvidence?: (id: string) => void;
    onPin?: (pinned: boolean) => void;
    initialTimeframe?: Frame;
    onTimeframe?: (frame: Frame) => void;
    executionMarkers?: readonly {
        id: string;
        kind: "Entry" | "Exit";
        candleId: string;
        price: number;
    }[];
}) {
    const initialFrame =
        initialTimeframe ??
        (view?.series.M5
            ? "M5"
            : (frames.find((frame) => view?.series[frame]) ?? "M5"));
    const [frame, setFrame] = useState<Frame>(initialFrame);
    const [rangeEnd, setRangeEnd] = useState<number | null>(null);
    const [density, setDensity] = useState(49);
    const [hover, setHover] = useState<string | null>(null);
    const [pin, setPin] = useState<string | null>(null);
    const [pinInstant, setPinInstant] = useState<string | null>(null);
    const [price, setPrice] = useState<number | null>(null);
    const { values, update } = usePresentation();
    const format = useDisplayFormat();
    const [localOutline, setOutline] = useState(false);
    const outline = update ? values.bearish === "outline" : localOutline;
    const [localLayers, setVisibleLayers] = useState<readonly Layer[]>(layers);
    const visibleLayers = update
        ? layers.filter((layer) => values[layerPreference[layer]])
        : localLayers;
    const plot = useRef<HTMLDivElement>(null);
    const menu = useRef<HTMLDetailsElement>(null);
    const descriptionId = useId();
    const titleId = useId();
    const candles = view ? admittedCandles(view, frame) : null;
    const annotations =
        view && candles ? admittedAnnotations(view, candidate, candles) : [];
    const size = candles?.length ?? 0;
    const end = Math.min(rangeEnd ?? size, size);
    const start = Math.max(0, end - density);
    const visible = candles?.slice(start, end) ?? [];
    const picked =
        visible.find((candle) => candle.closed === pin) ??
        (!pin
            ? (visible.find((candle) => candle.id === hover) ?? visible.at(-1))
            : undefined);
    const minimum = Math.min(...visible.map((candle) => candle.low));
    const maximum = Math.max(...visible.map((candle) => candle.high));
    const padding = Math.max((maximum - minimum) * 0.08, 0.01);
    const lower = minimum - padding,
        upper = maximum + padding;
    const span = upper - lower;
    const slot = (right - 12) / Math.max(visible.length, 5);
    const x = (index: number) => 12 + (index + 0.5) * slot;
    const y = (value: number) =>
        top + ((upper - value) / span) * (bottom - top);

    useEffect(() => {
        if (!target || !view) return;
        const rows = admittedCandles(view, target.candle.frame);
        const index =
            rows?.findIndex((candle) => candle.id === target.candle.id) ?? -1;
        if (index < 0) return;
        setFrame(target.candle.frame);
        setRangeEnd(index + 1);
        setPin(target.candle.closed);
        setPinInstant(target.candle.closed);
        setPrice(null);
        setHover(null);
        plot.current?.focus();
    }, [target, view]);

    function clearPin() {
        setPin(null);
        setPinInstant(null);
        setHover(null);
        setPrice(null);
        onPin?.(false);
    }

    function selectFrame(next: Frame) {
        if (next === frame || !view) return;
        const rows = admittedCandles(view, next) ?? [];
        const candle =
            pinInstant &&
            rows.findLast((bar) => atMost(bar.closed, pinInstant));
        setFrame(next);
        onTimeframe?.(next);
        setRangeEnd(candle ? rows.indexOf(candle) + 1 : null);
        setHover(null);
        setPrice(null);
        if (pinInstant) setPin(candle ? candle.closed : pinInstant);
        // An unmatched pinned time remains explicit and can be cleared with Escape or Latest.
    }

    function locate(event: PointerEvent<HTMLDivElement>) {
        const rect =
            plot.current?.querySelector("svg")?.getBoundingClientRect() ??
            event.currentTarget.getBoundingClientRect();
        const index = Math.floor(
            (((event.clientX - rect.left) / rect.width) * width - 12) / slot,
        );
        const pointerY = Math.max(
            top,
            Math.min(bottom, ((event.clientY - rect.top) / rect.height) * 318),
        );
        return {
            candle: visible[index],
            price: upper - ((pointerY - top) / (bottom - top)) * span,
        };
    }

    function pinCandle(candle: Candle, guidePrice: number | null = null) {
        if (pin === candle.closed) {
            clearPin();
            return;
        }
        setPin(candle.closed);
        setPinInstant(candle.closed);
        setPrice(guidePrice);
        onPin?.(true);
    }

    function inspect(event: KeyboardEvent<HTMLDivElement>) {
        const index = picked ? visible.indexOf(picked) : visible.length - 1;
        let next: number;
        switch (event.key) {
            case "ArrowLeft":
            case "ArrowDown":
                next = index - 1;
                break;
            case "ArrowRight":
            case "ArrowUp":
                next = index + 1;
                break;
            case "Home":
                next = 0;
                break;
            case "End":
                next = visible.length - 1;
                break;
            case " ":
            case "Enter":
                if (picked) pinCandle(picked);
                event.preventDefault();
                return;
            case "Escape":
                clearPin();
                event.preventDefault();
                return;
            default:
                return;
        }
        event.preventDefault();
        const candle = visible[Math.max(0, Math.min(visible.length - 1, next))];
        if (!candle) return;
        setPrice(null);
        if (pin) {
            setPin(candle.closed);
            setPinInstant(candle.closed);
        } else setHover(candle.id);
    }

    const unavailable =
        candles === null
            ? "Closed OHLC unavailable for this receipt."
            : size === 0
              ? view?.series[frame]?.length
                  ? "No eligible candles at this cut."
                  : "No closed candles in this published series."
              : "";
    const cursor = picked
        ? format.time(picked.closed) + " " + format.label
        : "";
    const readings = picked
        ? [
              ["O", picked.open],
              ["H", picked.high],
              ["L", picked.low],
              ["C", picked.close],
          ]
              .map(
                  ([label, value]) => label + " " + format.price(Number(value)),
              )
              .join(" · ")
        : "";
    const direction = picked
        ? picked.close > picked.open
            ? "Up"
            : picked.close < picked.open
              ? "Down"
              : "Flat"
        : "";
    const selectedX = picked ? x(visible.indexOf(picked)) : 0;
    const selectedY = picked ? y(price ?? picked.close) : 0;
    const gaps = visible.flatMap((candle, index) =>
        index > 0 &&
        Date.parse(visible[index - 1].closed) < Date.parse(candle.opened)
            ? [index]
            : [],
    );

    return (
        <section className="mw-market-chart-section" aria-labelledby={titleId}>
            <h2 className="mw-visually-hidden" id={titleId}>
                Price Action
            </h2>
            <div className="mw-market-toolbar mw-mono">
                <div
                    role="group"
                    aria-label="Timeframe"
                    className="mw-market-frames"
                >
                    {frames.map((item) => (
                        <button
                            key={item}
                            type="button"
                            aria-pressed={frame === item}
                            disabled={!view?.series[item]}
                            aria-label={
                                frameLabel[item] +
                                (view?.series[item] ? "" : " unavailable")
                            }
                            onClick={() => selectFrame(item)}
                        >
                            {frameLabel[item]}
                        </button>
                    ))}
                </div>
                <div className="mw-chart-tools">
                    <span>
                        {visible.length
                            ? "Closed through " +
                              format.clock(visible.at(-1)!.closed) +
                              (view?.series[frame] &&
                              view.series[frame].length > size
                                  ? " · Partial coverage"
                                  : "") +
                              (state.startsWith("Pinned") ||
                              state.includes("failed")
                                  ? " · " + state
                                  : "")
                            : state}
                    </span>
                    <details
                        className="mw-chart-menu"
                        ref={menu}
                        onKeyDown={(event) => {
                            if (event.key !== "Escape") return;
                            event.preventDefault();
                            event.stopPropagation();
                            if (menu.current) menu.current.open = false;
                            menu.current?.querySelector("summary")?.focus();
                        }}
                    >
                        <summary>Layers</summary>
                        <div className="mw-chart-layer-options">
                            {layers.map((layer) => (
                                <label key={layer}>
                                    <input
                                        type="checkbox"
                                        checked={visibleLayers.includes(layer)}
                                        disabled={
                                            !annotations.some(
                                                (note) => note.layer === layer,
                                            )
                                        }
                                        onChange={(event) =>
                                            update
                                                ? update(
                                                      layerPreference[layer],
                                                      event.target.checked,
                                                  )
                                                : setVisibleLayers(
                                                      event.target.checked
                                                          ? [
                                                                ...visibleLayers,
                                                                layer,
                                                            ]
                                                          : visibleLayers.filter(
                                                                (name) =>
                                                                    name !==
                                                                    layer,
                                                            ),
                                                  )
                                        }
                                    />
                                    {layer}
                                    {!annotations.some(
                                        (note) => note.layer === layer,
                                    ) && " · Unavailable"}
                                </label>
                            ))}
                            <label>
                                <input
                                    type="checkbox"
                                    checked={outline}
                                    onChange={(event) =>
                                        update
                                            ? update(
                                                  "bearish",
                                                  event.target.checked
                                                      ? "outline"
                                                      : "copper",
                                              )
                                            : setOutline(event.target.checked)
                                    }
                                />{" "}
                                Outline bearish candles
                            </label>
                        </div>
                    </details>
                </div>
            </div>
            <div className="mw-market-readout mw-mono">
                <p>
                    {picked
                        ? readings + " · " + direction
                        : "OHLC · Unavailable"}
                </p>
                <p>
                    {picked
                        ? (pin ? "Pinned · " : "") + cursor
                        : pin
                          ? "Pinned candle unavailable in this range"
                          : "No candle selected"}
                </p>
            </div>
            {visible.length > 0 ? (
                <>
                    <p id={descriptionId} className="mw-visually-hidden">
                        Arrow keys inspect visible candles. Home and End jump
                        within the range. Enter or Space pins the selection.
                        Escape clears it.
                    </p>
                    <div
                        className="mw-market-plot"
                        ref={plot}
                        role="slider"
                        tabIndex={0}
                        aria-labelledby={titleId}
                        aria-describedby={descriptionId}
                        aria-valuemin={1}
                        aria-valuemax={visible.length}
                        aria-valuenow={picked ? visible.indexOf(picked) + 1 : 1}
                        aria-valuetext={
                            picked
                                ? readings +
                                  " · " +
                                  cursor +
                                  (pin ? " · Pinned" : "")
                                : "Pinned candle unavailable"
                        }
                        onKeyDown={inspect}
                        onPointerMove={(event) => {
                            if (pin || event.pointerType === "touch") return;
                            const next = locate(event);
                            setHover(next.candle?.id ?? null);
                            setPrice(next.candle ? next.price : null);
                        }}
                        onPointerLeave={() => {
                            if (!pin) {
                                setHover(null);
                                setPrice(null);
                            }
                        }}
                        onPointerUp={(event) => {
                            const next = locate(event);
                            if (next.candle) {
                                plot.current?.focus();
                                pinCandle(next.candle, next.price);
                            }
                        }}
                    >
                        <svg
                            viewBox={`0 0 ${width} 318`}
                            preserveAspectRatio="none"
                            aria-hidden="true"
                        >
                            {[0, 1, 2, 3, 4].map((index) => {
                                const level =
                                    top + (index * (bottom - top)) / 4;
                                return (
                                    <path
                                        key={index}
                                        className="mw-market-gridline"
                                        d={`M12 ${level}H${right}`}
                                    />
                                );
                            })}
                            {gaps.map((index) => (
                                <path
                                    key={index}
                                    className="mw-market-gap"
                                    d={`M${x(index) - slot / 2} ${top}V${bottom}`}
                                />
                            ))}
                            {visible.map((candle, index) => {
                                const cx = x(index),
                                    body = Math.min(14, slot * 0.6);
                                return (
                                    <g
                                        key={candle.id}
                                        className="mw-market-candle"
                                        data-direction={
                                            candle.close < candle.open
                                                ? "down"
                                                : candle.close > candle.open
                                                  ? "up"
                                                  : "flat"
                                        }
                                        data-outline={
                                            candle.close < candle.open
                                                ? outline
                                                : candle.close > candle.open &&
                                                  values.bullish === "outline"
                                        }
                                    >
                                        <path
                                            d={`M${cx} ${y(candle.high)}V${y(candle.low)}`}
                                        />
                                        <rect
                                            x={cx - body / 2}
                                            width={body}
                                            y={y(
                                                Math.max(
                                                    candle.open,
                                                    candle.close,
                                                ),
                                            )}
                                            height={Math.max(
                                                1,
                                                Math.abs(
                                                    y(candle.open) -
                                                        y(candle.close),
                                                ),
                                            )}
                                        />
                                    </g>
                                );
                            })}
                            {executionMarkers?.map(
                                ({ id, kind, candleId, price }) => {
                                    const index = visible.findIndex(
                                        (bar) => bar.id === candleId,
                                    );
                                    if (
                                        index < 0 ||
                                        !Number.isFinite(price) ||
                                        price < lower ||
                                        price > upper
                                    )
                                        return null;
                                    const dx = x(index);
                                    const dy = y(price);
                                    return (
                                        <path
                                            key={id}
                                            className="mw-execution-marker"
                                            data-marker={kind}
                                            transform={`translate(${dx} ${dy})`}
                                            d={
                                                kind === "Entry"
                                                    ? "M0 -6L6 0L0 6L-6 0Z"
                                                    : "M-4 -4H4V4H-4Z"
                                            }
                                        />
                                    );
                                },
                            )}
                            {annotations
                                .filter((note) =>
                                    visibleLayers.includes(note.layer),
                                )
                                .map((note) => {
                                    const index = visible.findIndex(
                                        (bar) => bar.id === note.candleId,
                                    );
                                    if (
                                        index < 0 ||
                                        note.low > upper ||
                                        note.high < lower
                                    )
                                        return null;
                                    const from = Math.max(
                                        12,
                                        x(index) - slot / 2,
                                    );
                                    const high = y(Math.min(upper, note.high));
                                    const low = y(Math.max(lower, note.low));
                                    return (
                                        <g
                                            key={note.id}
                                            className="mw-market-annotation"
                                            onPointerUp={(event) => {
                                                event.stopPropagation();
                                                if (
                                                    pin !==
                                                    visible[index].closed
                                                )
                                                    pinCandle(visible[index]);
                                                onEvidence?.(note.evidenceId);
                                            }}
                                        >
                                            <rect
                                                x={from}
                                                y={high}
                                                width={Math.min(
                                                    right - from,
                                                    slot,
                                                )}
                                                height={Math.max(2, low - high)}
                                            />
                                            <text
                                                x={
                                                    from > right * 0.75
                                                        ? Math.min(
                                                              right,
                                                              from + slot,
                                                          )
                                                        : from
                                                }
                                                textAnchor={
                                                    from > right * 0.75
                                                        ? "end"
                                                        : "start"
                                                }
                                                y={Math.max(top + 10, high - 4)}
                                            >
                                                {note.label}
                                            </text>
                                        </g>
                                    );
                                })}
                            {picked && values.crosshair !== "hidden" && (
                                <path
                                    className="mw-market-crosshair"
                                    d={
                                        `M${selectedX} ${top}V${bottom}` +
                                        (values.crosshair === "both"
                                            ? ` M12 ${selectedY}H${right}`
                                            : "")
                                    }
                                />
                            )}
                        </svg>
                        <div
                            className="mw-market-price-axis mw-mono"
                            aria-hidden="true"
                        >
                            {[0, 1, 2, 3, 4].map((index) => (
                                <span
                                    key={index}
                                    style={{
                                        top:
                                            ((top +
                                                (index * (bottom - top)) / 4) /
                                                318) *
                                                100 +
                                            "%",
                                    }}
                                >
                                    {format.price(upper - (index * span) / 4)}
                                </span>
                            ))}
                            {picked && (
                                <span
                                    className="mw-market-cursor-price"
                                    style={{
                                        top: (selectedY / 318) * 100 + "%",
                                    }}
                                >
                                    {format.price(price ?? picked.close)}
                                </span>
                            )}
                        </div>
                        <div
                            className="mw-market-time-axis mw-mono"
                            aria-hidden="true"
                        >
                            {[
                                ...new Set([
                                    0,
                                    Math.floor(visible.length / 2),
                                    visible.length - 1,
                                ]),
                            ].map((index) => (
                                <span
                                    key={index}
                                    style={{
                                        left: `min(calc(100% - 34px), ${(x(index) / width) * 100}%)`,
                                    }}
                                >
                                    {format.clock(visible[index].closed)}
                                </span>
                            ))}
                        </div>
                    </div>
                    <nav
                        className="mw-chart-annotation-list"
                        aria-label="Visible chart annotations"
                    >
                        {annotations
                            .filter(
                                (note) =>
                                    visibleLayers.includes(note.layer) &&
                                    visible.some(
                                        (bar) => bar.id === note.candleId,
                                    ) &&
                                    note.low <= upper &&
                                    note.high >= lower,
                            )
                            .map((note) => (
                                <button
                                    type="button"
                                    key={note.id}
                                    onClick={() => {
                                        const candle = visible.find(
                                            (bar) => bar.id === note.candleId,
                                        );
                                        if (candle && pin !== candle.closed)
                                            pinCandle(candle);
                                        onEvidence?.(note.evidenceId);
                                    }}
                                >
                                    {note.label}
                                </button>
                            ))}
                    </nav>
                </>
            ) : (
                <div
                    className="mw-market-plot mw-market-placeholder"
                    role="status"
                >
                    {unavailable}
                </div>
            )}
            <div className="mw-market-underplot mw-mono">
                <p>
                    {visible.length
                        ? format.time(visible[0].closed) +
                          " → " +
                          format.time(visible.at(-1)!.closed) +
                          " " +
                          format.label
                        : "Range unavailable"}
                </p>
                {gaps.length > 0 && (
                    <p>
                        {gaps.length} gap{gaps.length === 1 ? "" : "s"} between
                        published candles
                    </p>
                )}
                <div role="group" aria-label="Chart range">
                    <button
                        type="button"
                        aria-label="Previous range"
                        disabled={start === 0}
                        onClick={() =>
                            setRangeEnd(
                                Math.max(
                                    Math.min(density, size),
                                    end - Math.max(1, Math.floor(density / 2)),
                                ),
                            )
                        }
                    >
                        ←
                    </button>
                    <button
                        type="button"
                        aria-label="Next range"
                        disabled={end >= size}
                        onClick={() =>
                            setRangeEnd(
                                Math.min(
                                    size,
                                    end + Math.max(1, Math.floor(density / 2)),
                                ),
                            )
                        }
                    >
                        →
                    </button>
                    <button
                        type="button"
                        aria-label="Zoom out"
                        disabled={density >= size}
                        onClick={() => setDensity(Math.min(size, density + 12))}
                    >
                        −
                    </button>
                    <button
                        type="button"
                        aria-label="Zoom in"
                        disabled={visible.length <= 5}
                        onClick={() =>
                            setDensity(Math.max(5, visible.length - 12))
                        }
                    >
                        +
                    </button>
                    <button
                        type="button"
                        disabled={!size}
                        onClick={() => {
                            setRangeEnd(null);
                            clearPin();
                        }}
                    >
                        Latest
                    </button>
                </div>
            </div>
        </section>
    );
}
