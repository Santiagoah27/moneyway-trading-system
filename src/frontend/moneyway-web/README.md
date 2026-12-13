# MoneyWay UI 1.0 · Development

From this directory, run `npm run dev -- --host 127.0.0.1 --port 5188 --strictPort` and open `http://127.0.0.1:5188/#overview`. If that port already hosts the development app, open it as-is. The shell, portfolio unavailable states, and schedule render without the API or Worker.

The shell uses the existing hash navigation. Overview links to the original Demo and research workspace. Market, Operations, Strategies and the contextual future destinations show availability states. The observation badge identifies the environment. Service status belongs to the existing evidence views.

The existing conditional Demo at `#nasdaq-conditional-demo` uses its original API and polling contract. It needs a reachable API that allows the actual frontend origin. The backend's Development CORS policy allows `http://localhost:5173`. The isolated shell preview on port 5188 does not require changing that policy or stopping a running instance.

Use the tokens in `src/shell/tokens.css` for subsequent views. The official mark and WOFF faces come from the approved MoneyWay UI 1.0 package. The font licenses are included in `public/licenses`. The Overview follows the approved 58.8/41.2 split and preserves unavailable areas at their intended positions. Existing views retain their styling. The [Overview evidence contract](../../../docs/ui/moneyway-overview-v1.md) describes the source limits and the optional isolated preview with the published report.

Validation uses `npm run lint`, `npm run test:run` and `npm run build`. The build includes TypeScript checking.

Market Workspace is at `#market`. The [Market evidence contract](../../../docs/ui/moneyway-market-v1.md) documents the receipt scope and the dependencies for a populated OHLC chart.
