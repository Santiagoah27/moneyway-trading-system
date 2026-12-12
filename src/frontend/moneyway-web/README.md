# MoneyWay UI 1.0 · Development

From this directory, run `npm run dev -- --host 127.0.0.1 --port 5188 --strictPort` and open `http://127.0.0.1:5188/#overview`. The shell is self-contained and renders without the API or Worker.

UI-01 uses the existing hash navigation. The root workspace and its original Demo and research fragments stay available. The new Overview route links to that workspace and directly to the conditional Demo. Market, Operations and Strategies show an unavailable state with relevant links to existing views. The environment dialog links to the pending System Monitor and Settings routes. The observation badge identifies the environment, with service status available only through the existing evidence views.

The existing conditional Demo at `#nasdaq-conditional-demo` uses its original API and polling contract. It needs a reachable API that allows the actual frontend origin. The backend's Development CORS policy allows `http://localhost:5173`. The isolated shell preview on port 5188 does not require changing that policy or stopping a running instance.

Use the tokens in `src/shell/tokens.css` for subsequent views. The official mark and WOFF faces were copied from the approved MoneyWay UI 1.0 package. The font licenses are included in `public/licenses`. The header follows the prototype; route bodies are limited to availability and navigation for this milestone. Existing views retain their original styling until their respective migrations.

Validation uses `npm run lint`, `npm run test:run` and `npm run build`. The build includes TypeScript checking.
