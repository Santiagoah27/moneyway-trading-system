import { createContext, useContext, useState, type ReactNode } from "react";

export const storageKey = "moneyway:appearance:v1";
const options = {
    density: ["comfortable", "compact"],
    motion: ["system", "reduce"],
    bullish: ["solid", "outline"],
    bearish: ["copper", "outline"],
    crosshair: ["both", "vertical", "hidden"],
    zone: ["America/Bogota", "UTC", "local"],
    precision: ["2", "4"],
} as const;
type Choices = { [K in keyof typeof options]: (typeof options)[K][number] };
export type Preferences = Choices &
    Record<
        | "animations"
        | "liquidity"
        | "structure"
        | "fvg"
        | "ifvg"
        | "notifications",
        boolean
    >;
export const defaults: Preferences = {
    density: "comfortable",
    motion: "system",
    animations: true,
    bullish: "solid",
    bearish: "copper",
    crosshair: "both",
    liquidity: true,
    structure: true,
    fvg: true,
    ifvg: true,
    zone: "America/Bogota",
    precision: "2",
    notifications: true,
};

type State = {
    values: Preferences;
    storage: "available" | "invalid" | "unavailable";
};
type Presentation = State & {
    update?: <K extends keyof Preferences>(
        key: K,
        value: Preferences[K],
    ) => void;
    reset?: () => void;
};
const Context = createContext<Presentation>({
    values: defaults,
    storage: "available",
});
export const usePresentation = () => useContext(Context);

function initialState(): State {
    let raw: string | null;
    try {
        raw = window.localStorage.getItem(storageKey);
    } catch {
        return { values: defaults, storage: "unavailable" };
    }
    if (raw === null) return { values: defaults, storage: "available" };
    try {
        const parsed: unknown = JSON.parse(raw);
        if (!parsed || typeof parsed !== "object" || Array.isArray(parsed))
            throw Error("Invalid preferences");
        const values = { ...defaults };
        let invalid = false;
        for (const [key, value] of Object.entries(parsed)) {
            if (!Object.hasOwn(defaults, key)) continue;
            const name = key as keyof Preferences;
            const choices = options[name as keyof Choices] as
                readonly unknown[] | undefined;
            if (
                choices ? choices.includes(value) : typeof value === "boolean"
            ) {
                Object.assign(values, { [name]: value });
            } else invalid = true;
        }
        return { values, storage: invalid ? "invalid" : "available" };
    } catch {
        return { values: defaults, storage: "invalid" };
    }
}

export function PresentationProvider({ children }: { children: ReactNode }) {
    const [state, setState] = useState(initialState);
    function persist(values: Preferences, reset = false) {
        let storage: State["storage"] = "available";
        try {
            if (reset) window.localStorage.removeItem(storageKey);
            else
                window.localStorage.setItem(storageKey, JSON.stringify(values));
        } catch {
            storage = "unavailable";
        }
        setState({ values, storage });
    }
    return (
        <Context.Provider
            value={{
                ...state,
                update: (key, value) =>
                    persist({ ...state.values, [key]: value }),
                reset: () => persist(defaults, true),
            }}
        >
            {children}
        </Context.Provider>
    );
}

export function useDisplayFormat() {
    const { values } = usePresentation();
    const zone =
        values.zone === "local"
            ? new Intl.DateTimeFormat().resolvedOptions().timeZone
            : values.zone;
    const label = zone === "America/Bogota" ? "Bogotá" : zone;
    const full = new Intl.DateTimeFormat("sv-SE", {
        timeZone: zone,
        year: "numeric",
        month: "2-digit",
        day: "2-digit",
        hour: "2-digit",
        minute: "2-digit",
        second: "2-digit",
        hourCycle: "h23",
    });
    const prices = new Intl.NumberFormat("en-US", {
        minimumFractionDigits: Number(values.precision),
        maximumFractionDigits: Number(values.precision),
    });
    return {
        label,
        time: (value: string) =>
            Number.isFinite(Date.parse(value))
                ? full.format(new Date(value))
                : "Unavailable",
        clock: (value: string) =>
            Number.isFinite(Date.parse(value))
                ? full.format(new Date(value)).slice(11, 16)
                : "Unavailable",
        price: (value: number | undefined) =>
            value !== undefined && Number.isFinite(value)
                ? prices.format(value)
                : "Unavailable",
    };
}
