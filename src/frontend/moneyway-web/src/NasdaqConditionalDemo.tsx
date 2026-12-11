import { useEffect, useState } from "react";
import { bogotaTime } from "./research/observation/sessionEvidence";

type Outcome = {
    status: string;
    reason: string;
    direction: string;
    entry_utc: string | null;
    entry_price: number | null;
    stop: number | null;
    target: number | null;
    exit_evidence_close_utc: string | null;
    exit_price: number | null;
    gross_r: number | null;
};

type Update = {
    candidate_id: string;
    receipt_sequence: number;
    observed_at_host_utc_candidate: string;
    state: string;
    reason: string | null;
    outcome: Outcome | null;
};

type Lane = {
    lifecycle: {
        candidate_id: string;
        blocker: string | null;
        nominal_projection: { state: string; reason: string } | null;
        steps: {
            nominal_transition: {
                at_utc: string;
                state: string;
                reason: string;
            };
            evidence: {
                discovery_host_utc_candidate: string;
                candle: { sequence: number };
            };
        }[];
        bracket: {
            structurally_eligible: boolean;
            blocker: string | null;
        } | null;
    };
    simulation: {
        reserved_at_utc: string | null;
        outcome: Outcome | null;
    } | null;
    outcome_observed_by_host_utc_candidate: string | null;
};

type Demo = {
    session_date: string;
    boundary: { sequence: number };
    receipts_consumed: number;
    progress: Update[];
    latest: {
        observed_through_host_utc_candidate: string;
        preparation: { as_of_utc: string };
        blocker: string | null;
        closure: {
            native_minus_utc_seconds: number;
            modeled_closure_start_utc: string;
            modeled_closure_end_utc: string;
            unresolved_evidence: string[];
        } | null;
        lanes: Lane[];
    };
};

const sectionId = "nasdaq-conditional-demo";
const refreshMs = 5000;
const candidates = ["V2", "V3"].map((version) => ({
    id: "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-" + version,
    label: "Lifecycle " + version,
}));

const states: Record<string, string> = {
    Abstained: "Abstención",
    Prepared: "Preparada",
    WaitingForLiquidityTake: "Esperando toma de liquidez",
    WaitingForM5Confirmation: "Esperando confirmación M5",
    WaitingForM1Realignment: "Esperando realineamiento M1",
    EligibleForProtectionAndReservationEvaluation: "Realineada",
    InsufficientEvidence: "Evidencia insuficiente",
    SessionTerminated: "Sesión terminada",
    Invalidated: "Invalidada",
    Open: "Abierta",
    TakeProfit: "Cerrada por TP",
    StopLoss: "Cerrada por SL",
    Unresolved: "Resultado sin resolver",
    Incomplete: "Incompleta",
    Rejected: "Rechazada",
};

const reasons: Record<string, string> = {
    RequiredM1CoverageUnavailable: "Falta la cobertura M1 requerida.",
    CompletePreparation: "Preparación completa.",
    DecisiveTakeAndTargetFixed: "Toma de liquidez y objetivo fijado.",
    CompatibleSweepAnchorRevised: "Ancla de barrido actualizada.",
    UniqueM5TriggerObserved: "Confirmación M5 observada.",
    PullbackObserved: "Pullback observado.",
    FirstEligibleRealignmentObserved: "Realineamiento M1 observado.",
    NoExitBeforeDatasetCutoff: "Sin salida observada al último corte.",
    MissingPostEntryMinute: "Falta evidencia M1 posterior a la entrada.",
    BothLevelsSameMinuteOrderUnknown: "Orden intravela sin resolver.",
};

function stamp(value?: string | null) {
    return value ? (
        <time dateTime={value} title={value}>
            {bogotaTime(value)}
        </time>
    ) : (
        "—"
    );
}

function reason(code?: string | null) {
    if (!code) return null;
    return reasons[code] ? (
        <span title={code}>{reasons[code]}</span>
    ) : (
        <code>{code}</code>
    );
}

export function NasdaqConditionalDemo({
    apiBaseUrl,
    evidenceSource,
}: {
    apiBaseUrl: string;
    evidenceSource?: string;
}) {
    const [report, setReport] = useState<Demo | null>(null);
    const [requested, setRequested] = useState(
        () => location.hash === "#" + sectionId,
    );
    const [status, setStatus] = useState<
        "loading" | "missing" | "error" | "ready"
    >("loading");

    useEffect(() => {
        function activate() {
            if (location.hash === "#" + sectionId) setRequested(true);
        }
        window.addEventListener("hashchange", activate);
        return () => window.removeEventListener("hashchange", activate);
    }, []);

    useEffect(() => {
        if (!requested) return;
        const controller = new AbortController();
        let timer: number;

        async function refresh() {
            try {
                const response = await fetch(
                    apiBaseUrl + "/api/nasdaq/conditional-demo",
                    {
                        signal: controller.signal,
                        cache: "no-store",
                    },
                );
                if (controller.signal.aborted) return;
                if (response.status === 404) {
                    setStatus("missing");
                    return;
                }
                if (!response.ok)
                    throw new Error("Conditional report unavailable");
                const snapshot = (await response.json()) as Demo;
                if (controller.signal.aborted) return;
                setReport(snapshot);
                setStatus("ready");
            } catch {
                if (!controller.signal.aborted) setStatus("error");
            } finally {
                if (!controller.signal.aborted)
                    timer = window.setTimeout(refresh, refreshMs);
            }
        }

        void refresh();
        return () => {
            controller.abort();
            window.clearTimeout(timer);
        };
    }, [apiBaseUrl, requested]);

    return (
        <section id={sectionId} aria-labelledby="conditional-demo-heading">
            <h2 id="conditional-demo-heading">
                Demo Nasdaq · Investigación condicional
            </h2>
            <p>Simulación hipotética OHLC, sin ejecución.</p>
            {!requested ? (
                <button type="button" onClick={() => setRequested(true)}>
                    Ver simulación por recibos
                </button>
            ) : (
                <>
                    <p role="status">
                        {status === "loading" &&
                            "Cargando informe condicional…"}
                        {status === "missing" && "No hay un informe publicado."}
                        {status === "error" &&
                            "Informe condicional no disponible."}
                        {status !== "ready" &&
                            report &&
                            " Se muestra el último informe disponible."}
                    </p>
                    {report && (
                        <Session
                            report={report}
                            evidenceSource={evidenceSource}
                        />
                    )}
                </>
            )}
        </section>
    );
}

function Session({
    report,
    evidenceSource,
}: {
    report: Demo;
    evidenceSource?: string;
}) {
    const { latest, progress } = report;
    const updates = new Map(
        progress.map((update) => [update.candidate_id, update]),
    );
    const lanes = new Map(
        latest.lanes.map((lane) => [lane.lifecycle.candidate_id, lane]),
    );
    const models = candidates.map(({ id, label }) => {
        const lane = lanes.get(id);
        const update = updates.get(id);
        return {
            id,
            label,
            lane,
            update,
            outcome: lane?.simulation?.outcome ?? update?.outcome,
        };
    });
    const positions = models.filter(({ outcome }) => outcome?.entry_utc);
    const disclosure =
        evidenceSource === "synthetic"
            ? "Demostración sintética"
            : evidenceSource === "recorded"
              ? "Recibos de mercado grabados"
              : "Origen sin declarar";

    return (
        <>
            <p>Evidencia · {disclosure}. Horas en America/Bogota.</p>
            <dl className="status-grid">
                <div>
                    <dt>Sesión</dt>
                    <dd>
                        <time dateTime={report.session_date}>
                            {report.session_date}
                        </time>
                    </dd>
                </div>
                <div>
                    <dt>Último recibo procesado</dt>
                    <dd>
                        #{report.boundary.sequence} · {report.receipts_consumed}{" "}
                        recibos
                    </dd>
                </div>
                <div>
                    <dt>Descubrimiento del último recibo</dt>
                    <dd>{stamp(latest.observed_through_host_utc_candidate)}</dd>
                </div>
                <div>
                    <dt>Preparación observada</dt>
                    <dd>{stamp(latest.preparation.as_of_utc)}</dd>
                </div>
            </dl>
            {latest.blocker && (
                <p>
                    Evaluación de sesión en abstención ·{" "}
                    {reason(latest.blocker)}
                </p>
            )}
            <h3>Evaluación por candidato</h3>
            <div className="cards">
                {models.map(({ id, label, lane, update, outcome }) => {
                    const lifecycle = lane?.lifecycle;
                    const state =
                        lifecycle?.nominal_projection?.state ??
                        (latest.blocker || lifecycle?.blocker
                            ? "Abstained"
                            : update?.state);
                    const diagnostic =
                        lifecycle?.blocker ??
                        latest.blocker ??
                        lifecycle?.nominal_projection?.reason ??
                        update?.reason;
                    return (
                        <article key={id}>
                            <h4>{label}</h4>
                            <p>
                                {state
                                    ? (states[state] ?? state)
                                    : "Sin evaluación"}{" "}
                                {reason(diagnostic)}
                            </p>
                            {lifecycle?.bracket && (
                                <p>
                                    Protección estructural ·{" "}
                                    {lifecycle.bracket.structurally_eligible
                                        ? "Elegible"
                                        : (reason(lifecycle.bracket.blocker) ??
                                          "Sin observación")}
                                </p>
                            )}
                            {lane?.simulation?.reserved_at_utc && (
                                <p>
                                    Reserva modelada ·{" "}
                                    {stamp(lane.simulation.reserved_at_utc)}
                                </p>
                            )}
                            {outcome && !outcome.entry_utc && (
                                <p>
                                    Intento sin entrada ·{" "}
                                    {states[outcome.status] ?? outcome.status}{" "}
                                    {reason(outcome.reason)}
                                </p>
                            )}
                            {!!lifecycle?.steps.length && (
                                <details>
                                    <summary>
                                        Transiciones del modelo y descubrimiento
                                    </summary>
                                    <ul>
                                        {lifecycle.steps.map(
                                            (
                                                {
                                                    nominal_transition: step,
                                                    evidence,
                                                },
                                                index,
                                            ) => (
                                                <li
                                                    key={
                                                        step.reason +
                                                        "/" +
                                                        index
                                                    }
                                                >
                                                    {reason(step.reason)} Modelo{" "}
                                                    {stamp(step.at_utc)} ·
                                                    Descubrimiento{" "}
                                                    {stamp(
                                                        evidence.discovery_host_utc_candidate,
                                                    )}{" "}
                                                    · Recibo #
                                                    {evidence.candle.sequence}
                                                </li>
                                            ),
                                        )}
                                    </ul>
                                </details>
                            )}
                        </article>
                    );
                })}
            </div>
            <h3>Posiciones y resultados hipotéticos</h3>
            {positions.length === 0 ? (
                <p>Sin entradas hipotéticas en este corte.</p>
            ) : (
                <div className="cards">
                    {positions.map(({ id, label, lane, update, outcome }) => {
                        if (!outcome) return null;
                        const state =
                            outcome.status === "Incomplete"
                                ? "Open"
                                : outcome.status;
                        const observed =
                            lane?.outcome_observed_by_host_utc_candidate ??
                            update?.observed_at_host_utc_candidate;
                        return (
                            <article key={id}>
                                <h4>
                                    {label} · {states[state] ?? state}
                                </h4>
                                <p>{reason(outcome.reason)}</p>
                                <dl className="definition-summary">
                                    <div>
                                        <dt>Entrada modelada</dt>
                                        <dd>
                                            {outcome.direction === "Bullish"
                                                ? "BUY"
                                                : outcome.direction ===
                                                    "Bearish"
                                                  ? "SELL"
                                                  : outcome.direction}{" "}
                                            {outcome.entry_price ?? "—"} ·{" "}
                                            {stamp(outcome.entry_utc)}
                                        </dd>
                                    </div>
                                    <div>
                                        <dt>SL / TP</dt>
                                        <dd>
                                            {outcome.stop ?? "—"} /{" "}
                                            {outcome.target ?? "—"}
                                        </dd>
                                    </div>
                                    <div>
                                        <dt>Salida / R bruto</dt>
                                        <dd>
                                            {outcome.exit_price ?? "—"} /{" "}
                                            {outcome.gross_r?.toFixed(4) ?? "—"}
                                        </dd>
                                    </div>
                                    {outcome.exit_evidence_close_utc && (
                                        <div>
                                            <dt>
                                                Cierre de la vela de salida
                                                modelada
                                            </dt>
                                            <dd>
                                                {stamp(
                                                    outcome.exit_evidence_close_utc,
                                                )}
                                            </dd>
                                        </div>
                                    )}
                                    <div>
                                        <dt>Resultado observado por el host</dt>
                                        <dd>{stamp(observed)}</dd>
                                    </div>
                                </dl>
                            </article>
                        );
                    })}
                </div>
            )}
            <details>
                <summary>Progresión por recibo</summary>
                <ul>
                    {progress.map((update) => (
                        <li
                            key={
                                update.candidate_id +
                                "/" +
                                update.receipt_sequence
                            }
                        >
                            #{update.receipt_sequence} ·{" "}
                            {stamp(update.observed_at_host_utc_candidate)} ·{" "}
                            {candidates.find(
                                (candidate) =>
                                    candidate.id === update.candidate_id,
                            )?.label ?? "Sesión"}{" "}
                            · {states[update.state] ?? update.state}{" "}
                            {reason(update.reason)}
                        </li>
                    ))}
                </ul>
            </details>
            {latest.closure && (
                <details>
                    <summary>
                        Hipótesis temporal y diagnóstico de cobertura
                    </summary>
                    <p>
                        Desfase nativo supuesto · UTC+
                        {latest.closure.native_minus_utc_seconds / 3600}. Cierre
                        hipotético del proveedor ·{" "}
                        {stamp(latest.closure.modeled_closure_start_utc)} a{" "}
                        {stamp(latest.closure.modeled_closure_end_utc)}.
                    </p>
                    <ul>
                        {latest.closure.unresolved_evidence.map((item) => (
                            <li key={item}>{reason(item)}</li>
                        ))}
                    </ul>
                </details>
            )}
        </>
    );
}
