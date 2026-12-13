import { useEffect, useState, type ReactNode } from "react";
import { getSystemStatus } from "../api/systemApi";
import { useConditionalDemo } from "../api/useConditionalDemo";
import {
    marketReceiptIdentity,
    projectMarketReport,
} from "../market/marketEvidence";
import {
    Fields,
    Heading,
    Mast,
    type PortfolioHeading,
} from "../portfolio/PortfolioPresentation";
import type { SystemStatus } from "../types/system";
import { useDisplayFormat, usePresentation } from "./PresentationPreferences";

type Event = {
    id: string;
    at: string;
    component: string;
    label: string;
    source: string;
    kind: "Observation" | "Check" | "Incident";
    detail?: string;
};
type Service = { state: string; source: string; detail?: string };
const components = [
    "API service",
    "Observation Worker",
    "Market data adapter",
    "Market data coverage",
    "Strategy engine",
    "PostgreSQL",
    "Evidence publication",
    "Replay capability",
    "Backtesting capability",
    "Data integrity",
    "Temporal admission",
] as const;

export function SystemMonitor({
    api,
    heading,
    titleId,
}: PortfolioHeading & { api: string }) {
    const [system, setSystem] = useState<SystemStatus>();
    const [health, setHealth] = useState<Service>({
        state: "Loading",
        source: "GET /health",
    });
    const [bootstrap, setBootstrap] = useState("Loading");
    const { report, status } = useConditionalDemo(api, true);
    useEffect(() => {
        const controller = new AbortController();
        const signal = controller.signal;
        void getSystemStatus(api, signal)
            .then((value) => {
                if (!signal.aborted) {
                    setSystem(value);
                    setBootstrap("Published configuration");
                }
            })
            .catch(() => {
                if (!signal.aborted) setBootstrap("Query failed");
            });
        void fetch(api + "/health", { signal, cache: "no-store" })
            .then(async (response) => {
                const body = (await response.text()).trim();
                if (signal.aborted) return;
                const state =
                    response.ok && body === "Healthy"
                        ? "Healthy"
                        : response.ok && body === "Degraded"
                          ? "Degraded"
                          : response.status === 503 && body === "Unhealthy"
                            ? "Unhealthy"
                            : response.status === 404
                              ? "Unavailable"
                              : "Query failed";
                setHealth({
                    state,
                    source: "GET /health · API self-check",
                    detail: "This endpoint reports the API health check. Worker, broker, storage and engine health require separate evidence.",
                });
            })
            .catch(() => {
                if (!signal.aborted)
                    setHealth({ state: "Query failed", source: "GET /health" });
            });
        return () => controller.abort();
    }, [api]);

    const view =
        report &&
        Number.isSafeInteger(report.boundary?.sequence) &&
        Array.isArray(report.latest?.lanes)
            ? projectMarketReport(report)
            : null;
    const digest = /^[a-f0-9]{64}$/i;
    const receipt =
        view &&
        view.receipt > 0 &&
        Number.isFinite(Date.parse(view.cutoff)) &&
        digest.test(view.receiptHash ?? "") &&
        digest.test(view.prefix ?? "")
            ? view
            : null;
    const receiptSource =
        status === "ready"
            ? "Published conditional report"
            : "Last published report retained";
    const events: Event[] = receipt
        ? [
              {
                  id: receipt.scope,
                  at: receipt.cutoff,
                  component: "Evidence publication",
                  label: "Published receipt #" + receipt.receipt,
                  source: receiptSource,
                  kind: "Observation",
                  detail: "Recorded host discovery label (candidate). Historical evidence; current activity and canonical admission require separate evidence.",
              },
          ]
        : [];
    const publication = receipt
        ? { state: "Historical evidence", source: receiptSource }
        : {
              state:
                  status === "loading"
                      ? "Loading"
                      : status === "error"
                        ? "Query failed"
                        : "Unavailable",
              source: "GET /api/nasdaq/conditional-demo",
          };
    return (
        <MonitorSurface
            heading={heading}
            titleId={titleId}
            events={events}
            services={{
                "API service": health,
                "Evidence publication": publication,
            }}
            observation={receipt?.cutoff}
            cutoff={receipt?.cutoff}
            configuration={
                system
                    ? [
                          ["Application status", system.status],
                          ["Execution mode", system.executionMode],
                          [
                              "Real-money trading",
                              system.realMoneyTradingEnabled === false
                                  ? "Disabled"
                                  : undefined,
                          ],
                      ]
                    : [["Application status", bootstrap]]
            }
            trace={
                receipt && report ? (
                    <>
                        <Heading>Observation Trace</Heading>
                        <Fields
                            rows={[
                                ["Receipt", "#" + receipt.receipt],
                                ["Receipt SHA-256", receipt.receiptHash],
                                ["Prefix manifest", receipt.prefix],
                                ["Session date", receipt.session],
                                ["Instrument", receipt.instrument],
                                [
                                    "Coverage blocker",
                                    report.latest.blocker ?? undefined,
                                ],
                                ...report.latest.lanes.map(
                                    ({ lifecycle }) =>
                                        [
                                            lifecycle.candidate_id +
                                                " · " +
                                                (lifecycle.version ??
                                                    "Unavailable"),
                                            lifecycle.blocker ??
                                                lifecycle.nominal_projection
                                                    ?.reason,
                                        ] as const,
                                ),
                            ]}
                        />
                        <nav
                            className="mw-context-nav"
                            aria-label="Receipt diagnostics"
                        >
                            <a
                                href={`#market@${Date.parse(receipt.cutoff)}?${new URLSearchParams({ receipt: marketReceiptIdentity(receipt) })}`}
                            >
                                Inspect matching Market receipt
                            </a>
                            <a href="#nasdaq-conditional-demo">
                                Conditional Demo
                            </a>
                        </nav>
                    </>
                ) : undefined
            }
        />
    );
}

export function MonitorSurface({
    heading,
    titleId,
    services,
    events,
    observation,
    cutoff,
    trace,
    configuration = [],
}: PortfolioHeading & {
    services: Partial<Record<(typeof components)[number], Service>>;
    events: readonly Event[];
    observation?: string;
    cutoff?: string;
    trace?: ReactNode;
    configuration?: readonly (readonly [string, string | undefined])[];
}) {
    const [filter, setFilter] = useState("All events");
    const [selection, setSelection] = useState("API service");
    const { values } = usePresentation();
    const format = useDisplayFormat();
    const published = events
        .filter((event) => Number.isFinite(Date.parse(event.at)))
        .sort((a, b) => Date.parse(a.at) - Date.parse(b.at));
    const rows = published.filter(
        (event) => filter === "All events" || filter === event.kind,
    );
    const incident = published.filter((event) => event.kind === "Incident");
    const active = published.find(({ id }) => id === selection);
    const selectedService = components.find((item) => item === selection);
    const selected = selectedService ? services[selectedService] : undefined;
    const groups = [
        ...new Map(rows.map(({ at }) => [Date.parse(at), at])).entries(),
    ];
    const start = groups[0]?.[0];
    const end = groups.at(-1)?.[0];
    return (
        <>
            <Mast
                heading={heading}
                titleId={titleId}
                title="System Monitor"
                eyebrow="Operations / Observability"
                context="Demo workspace · Read-only evidence"
                label="Overall system status"
                value="Unavailable"
                note="Aggregate status contract unavailable"
            />
            <Fields
                className="mw-portfolio-rail mw-monitor-summary"
                rows={[
                    ["Operating posture", "Observation workspace"],
                    [
                        "Last published observation",
                        observation
                            ? `${format.time(observation)} · ${format.label}`
                            : undefined,
                    ],
                    ["Market data age", undefined],
                    [
                        "Host discovery cutoff (candidate)",
                        cutoff
                            ? `${format.time(cutoff)} · ${format.label}`
                            : undefined,
                    ],
                ]}
            />
            <Heading
                aside={
                    rows.length
                        ? `${rows.length} published event records`
                        : published.length
                          ? "No events match this filter"
                          : "Event source unavailable"
                }
            >
                MoneyWay Pulse
            </Heading>
            <div
                className="mw-monitor-pulse"
                aria-label="Published event timeline"
            >
                {groups.map(([time, at]) => {
                    const members = rows.filter(
                        (event) => Date.parse(event.at) === time,
                    );
                    const selectedEvent = members.find(
                        ({ id }) => id === selection,
                    );
                    const left =
                        start === end
                            ? "50%"
                            : 5 + ((time - start) / (end! - start)) * 90 + "%";
                    return (
                        <button
                            key={time}
                            type="button"
                            style={{ left }}
                            aria-pressed={!!selectedEvent}
                            aria-label={`${format.time(at)} · ${members.length} ${members.length === 1 ? "event" : "events"}`}
                            onClick={() => setSelection(members[0].id)}
                            data-kind={members[0].kind}
                        >
                            ◆
                        </button>
                    );
                })}
            </div>
            <p className="mw-portfolio-foot">
                {rows.length
                    ? "Recorded timestamps · Select a mark or event to inspect its source."
                    : published.length
                      ? "Try a different event filter."
                      : "Activity unavailable for this view."}
            </p>
            <div
                className="mw-utilities-grid"
                data-compact={values.density === "compact"}
            >
                <div>
                    <Heading aside="Select a signal to inspect">
                        Services &amp; Capabilities
                    </Heading>
                    {components.map((name) => {
                        const row = services[name];
                        return (
                            <button
                                className="mw-monitor-service"
                                type="button"
                                key={name}
                                aria-label={
                                    name + " " + (row?.state ?? "Unavailable")
                                }
                                aria-pressed={selection === name}
                                onClick={() => setSelection(name)}
                            >
                                <strong>{name}</strong>
                                <span data-state={row?.state}>
                                    {row?.state ?? "Unavailable"}
                                </span>
                                <small>
                                    {row?.source ?? "No status contract"}
                                </small>
                            </button>
                        );
                    })}
                    <Heading>Temporal qualification</Heading>
                    <Fields
                        rows={[
                            [
                                "Clock characterization",
                                "Sealed · Documented evidence",
                            ],
                            ["Timestamp authority", undefined],
                            [
                                "Host deviation, drift and validity guarantees",
                                "Pending · Documented policy",
                            ],
                            ["Canonical admission", undefined],
                            ["Ordinary admission", undefined],
                        ]}
                    />
                </div>
                <div>
                    <Heading
                        aside={
                            <select
                                aria-label="Event filter"
                                value={filter}
                                onChange={(e) => setFilter(e.target.value)}
                            >
                                <option>All events</option>
                                <option>Observation</option>
                                <option>Check</option>
                                <option>Incident</option>
                            </select>
                        }
                    >
                        Event Stream
                    </Heading>
                    {rows.length ? (
                        rows.map((event) => (
                            <button
                                className="mw-monitor-service"
                                key={event.id}
                                type="button"
                                aria-pressed={selection === event.id}
                                data-incident={
                                    event.kind === "Incident" &&
                                    values.notifications
                                }
                                onClick={() => setSelection(event.id)}
                            >
                                <time dateTime={event.at}>
                                    {format.clock(event.at)}
                                </time>
                                <strong>{event.label}</strong>
                                <small>{event.kind}</small>
                            </button>
                        ))
                    ) : (
                        <p className="mw-portfolio-foot">
                            No published events in this view.
                        </p>
                    )}
                    <Heading>Operational Incidents</Heading>
                    {incident.length ? (
                        incident.map((event) => (
                            <p className="mw-portfolio-foot" key={event.id}>
                                {event.label}
                            </p>
                        ))
                    ) : (
                        <p className="mw-portfolio-foot">
                            Incident history unavailable.
                        </p>
                    )}
                    <Heading>Diagnostic Details</Heading>
                    <h3>
                        {active?.label ?? selectedService ?? "Select evidence"}
                    </h3>
                    <Fields
                        rows={
                            active
                                ? [
                                      ["Component", active.component],
                                      [
                                          "Recorded time",
                                          `${format.time(active.at)} · ${format.label}`,
                                      ],
                                      ["Provenance", active.source],
                                      ["Details", active.detail],
                                  ]
                                : [
                                      ["Status", selected?.state],
                                      ["Provenance", selected?.source],
                                      ["Details", selected?.detail],
                                  ]
                        }
                    />
                    {trace}
                    <Heading>Application configuration</Heading>
                    <Fields rows={configuration} />
                </div>
            </div>
            <nav className="mw-context-nav" aria-label="Existing diagnostics">
                <a href="#status-heading">Existing system status</a>
                <a href="#nasdaq-historical-demo">Historical diagnostics</a>
            </nav>
        </>
    );
}
