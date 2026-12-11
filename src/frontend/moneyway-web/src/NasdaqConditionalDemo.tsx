import { useEffect, useState } from "react";

type Update = {
    candidate_id: string;
    receipt_sequence: number;
    observed_at_host_utc_candidate: string;
    state: string;
    reason: string | null;
    outcome: {
        entry_price: number | null;
        stop: number | null;
        target: number | null;
        exit_price: number | null;
        gross_r: number | null;
    } | null;
};

type Demo = {
    session_date: string;
    receipts_consumed: number;
    progress: Update[];
    latest: { blocker: string | null };
};

export function NasdaqConditionalDemo({ apiBaseUrl }: { apiBaseUrl: string }) {
    const [report, setReport] = useState<Demo | null>(null);
    const [requested, setRequested] = useState(false);
    const [status, setStatus] = useState<"loading" | "missing" | "error">(
        "loading",
    );

    useEffect(() => {
        if (!requested) return;
        const controller = new AbortController();
        void fetch(apiBaseUrl + "/api/nasdaq/conditional-demo", {
            signal: controller.signal,
        })
            .then(async (response) => {
                if (response.status === 404) return null;
                if (!response.ok)
                    throw new Error("Conditional report unavailable");
                return (await response.json()) as Demo;
            })
            .then((result) => {
                if (controller.signal.aborted) return;
                if (result) setReport(result);
                else setStatus("missing");
            })
            .catch(() => {
                if (!controller.signal.aborted) setStatus("error");
            });
        return () => controller.abort();
    }, [apiBaseUrl, requested]);

    if (!report)
        return (
            <section aria-labelledby="conditional-demo-heading">
                <h2 id="conditional-demo-heading">
                    Demo Nasdaq · Replay condicional
                </h2>
                {requested ? (
                    <p role="status">
                        {status === "loading" &&
                            "Cargando informe condicional…"}
                        {status === "missing" && "No hay un informe publicado."}
                        {status === "error" &&
                            "Informe condicional no disponible."}
                    </p>
                ) : (
                    <button type="button" onClick={() => setRequested(true)}>
                        Ver simulación por recibos
                    </button>
                )}
            </section>
        );
    const latest = new Map(
        report.progress.map((update) => [update.candidate_id, update]),
    );
    return (
        <section aria-labelledby="conditional-demo-heading">
            <h2 id="conditional-demo-heading">
                Demo Nasdaq · Replay condicional
            </h2>
            <p>
                {report.session_date} · {report.receipts_consumed} recibos ·
                Simulación hipotética OHLC, sin ejecución
            </p>
            {report.latest.blocker && <p>{report.latest.blocker}</p>}
            <div className="rules-table-wrapper">
                <table>
                    <thead>
                        <tr>
                            <th>Candidato</th>
                            <th>Estado</th>
                            <th>Entrada modelada</th>
                            <th>SL / TP</th>
                            <th>Salida</th>
                            <th>R bruto</th>
                        </tr>
                    </thead>
                    <tbody>
                        {[...latest.values()].map((row) => (
                            <tr key={row.candidate_id}>
                                <td>{row.candidate_id}</td>
                                <td>
                                    {row.state}{" "}
                                    {row.reason && <small>{row.reason}</small>}
                                </td>
                                <td>{row.outcome?.entry_price ?? "—"}</td>
                                <td>
                                    {row.outcome?.stop ?? "—"} /{" "}
                                    {row.outcome?.target ?? "—"}
                                </td>
                                <td>{row.outcome?.exit_price ?? "—"}</td>
                                <td>
                                    {row.outcome?.gross_r?.toFixed(4) ?? "—"}
                                </td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
            <details>
                <summary>Progresión por recibo</summary>
                <ul>
                    {report.progress.map((row) => (
                        <li key={row.candidate_id + "/" + row.receipt_sequence}>
                            {row.observed_at_host_utc_candidate} · #
                            {row.receipt_sequence} · {row.candidate_id} ·{" "}
                            {row.state}
                        </li>
                    ))}
                </ul>
            </details>
        </section>
    );
}
