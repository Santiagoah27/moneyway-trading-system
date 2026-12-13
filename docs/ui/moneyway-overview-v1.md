# MoneyWay UI-02 · Overview evidence contract

The Overview is a read-only view of the latest conditional report reachable through the existing API. Its orbit is a representation of the modeled market cut against the Bogotá schedule. The browser clock supplies no evidence and advances neither the orbit nor the evaluated state.

| Overview field                                  | Existing contract and scope                                                                                                                                                                                           | Availability and next dependency                                                                                                                                            |
| ----------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Receipt and discovery                           | `GET /api/nasdaq/conditional-demo`, schema `moneyway.nasdaq-conditional-demo.v1`. Session date, boundary sequence/hash and `latest.observed_through_host_utc_candidate` identify one published prefix.                | Integrated. Discovery is the recorded candidate host label, unauthenticated as broker UTC.                                                                                  |
| Market close and preparation                    | `latest.evidence[ ].nominal_close`, `available_by`, receipt sequence, and `latest.preparation.as_of_utc`. The newest evidenced close must fit the enclosing boundary, and preparation shows its actual discovery cut. | Integrated conditionally. The close remains a hypothesis, independent of receipt discovery and browser retrieval.                                                           |
| Instrument and lifecycle versions               | `latest.lanes[].lifecycle` with the projected US100 instrument, candidate IDs and versions.                                                                                                                           | Integrated as conditional lane details. The Nasdaq strip selects the observation context. Forex is planned.                                                                 |
| Current Verdict                                 | Manual evaluation and historical demo routes can expose verdicts at their own cuts. The conditional receipt report publishes lifecycle state and blockers.                                                            | Unavailable. A verified verdict explicitly linked to this receipt and decision scope is required. Historical and manual evaluations do not populate it.                     |
| Decision evidence                               | Receipt-bound lane steps, their nominal transitions and discovery links, and continuation FVG identities at observed realignment.                                                                                     | Integrated where present. H4 context remains unavailable on this feed. Missing stages stay unavailable. Strategy definitions describe rules and supply no runtime status.   |
| Capital, currency, return and as-of             | Hypothetical operations and gross R are available within the conditional report. No verified portfolio snapshot or equity basis covers its observation scope.                                                         | Unavailable. Needs an authoritative equity snapshot, starting basis, currency and coherent portfolio scope/period.                                                          |
| Capital Journey                                 | No series published for the portfolio scope.                                                                                                                                                                          | Unavailable. The SVG chart accepts a verified ordered equity history with currency and timestamp per point. Loading, failure and verified empty are separate presentations. |
| Net P&L, win rate, profit factor and operations | The current conditional report is a receipt simulation, and backtests and historical artifacts have distinct scopes.                                                                                                  | Unavailable. Needs a reconciled realized ledger, costs, period and denominators. N/A applies only to a ratio explicitly undefined within a verified scope.                  |

The Overview and existing conditional Demo share the same five-second retrieval hook and endpoint. Requests are sequential and abort on departure. Lower receipt sequences, regressing discovery labels and conflicting hashes at the same sequence do not replace the accepted snapshot. A failed refresh retains the previous report and discloses the failure. The current stable deployment and its environment are separate.

## Inspect the published report from an isolated frontend

Run from `src/frontend/moneyway-web`. Use a free port; the example leaves the stable Demo and the existing dev server untouched. The optional proxy runs only in this preview process and forwards the existing conditional read endpoint to the existing local API.

```powershell
@'
import { createServer } from "vite";
process.env.VITE_API_BASE_URL = "";
const server = await createServer({
    cacheDir: process.env.TEMP + "/moneyway-ui02-preview-cache",
    server: {
        host: "127.0.0.1", port: 5189, strictPort: true,
        proxy: { "^/api/nasdaq/conditional-demo$": "http://localhost:5080" }
    }
});
await server.listen();
server.printUrls();
'@ | node --input-type=module -
```

Open `http://127.0.0.1:5189/#overview`. The preview needs the existing API only for receipt-backed observations. No Worker launch is needed to read a report that has already been published. Stop the preview with Ctrl+C in its own console. The existing workspace's other API routes retain their original deployment and CORS requirements.
