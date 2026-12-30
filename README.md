# MoneyWay Trading System

## Project

MoneyWay Trading System.

## Purpose

Plataforma supervisada, auditable y versionada de análisis y decisión económica para investigar una ventaja sostenible después de costes y con riesgo controlado. El objetivo no es predecir cada movimiento ni copiar al mentor como fin último, sino aprender a seleccionar y gestionar oportunidades con evidencia causal. El conocimiento auditado de Nasdaq y Forex permanece separado; Nasdaq es el foco inmediato de investigación.

Consultar el [mandato estratégico de MoneyWay — ADR 0034](docs/decisions/0034-adopt-economic-decision-system-mandate.md). Su aceptación no autoriza nuevas reglas operativas, acceso a datos protegidos, ejecución real ni promoción de modelos candidatos.

## Initial capabilities

- Strategy documentation.
- Assisted market analysis.
- Deterministic rule evaluation.
- Historical replay.
- Backtesting.
- Shadow mode.
- Paper trading.
- Supervised demo execution.
- Trade evaluation.
- Failure diagnosis.
- Candidate strategy improvements subject to human approval.

## Explicit non-goals for the initial stages

- Real-money trading.
- Live broker credentials.
- Autonomous modification of active strategies.
- LLM-generated order execution.
- Automatic use of unresolved rules.
- Production deployment.

## Repository status

El repositorio incluye evaluadores deterministas, replay histórico y una vista local de reportes canónicos Nasdaq. La ejecución de órdenes permanece deshabilitada.

## Flujo de desarrollo y releases

| Rama | Uso |
| --- | --- |
| `dev` | Base del trabajo habitual, incluidas las tareas de Codex, investigación Nasdaq, desarrollo Forex, UX/UI y mejoras operativas. |
| `main` | Código estable, validado y aprobado por una persona para despliegue controlado. |
| `feature/*` | Rama temporal opcional para cambios que convenga aislar. Se integra en `dev` tras su validación. |
| `hotfix/*` | Corrección crítica de una release desplegada. Parte de su base estable verificada y se reconcilia con `main` y `dev`. |

Antes de implementar, verifica la rama, su relación con el remoto y que el árbol
esté limpio con `git status --short --branch` y `git branch -vv`. Sigue las
[instrucciones del repositorio](AGENTS.md#git-and-release-governance).
Revisa el diff completo, ejecuta las validaciones aplicables y publica una
funcionalidad lógica en un commit y un push. Conserva el trabajo existente y
evita reescribir historial compartido.

La promoción a `main` requiere aprobación humana explícita sobre el cambio
validado. Los identificadores propuestos para las releases del producto son
`v1.0.0-demo`, `v1.1.0-demo`, `v1.2.0-demo` y los sucesivos que correspondan.
Crea tags anotados e inmutables, con fecha y propósito. Verifica el commit
exacto de la release y comprueba que el tag remoto resuelve a ese commit.
Si un tag ya existe y difiere, detén la publicación y conserva la referencia.

La aprobación de código, la activación de estrategias y el despliegue requieren
decisiones separadas. El push o merge nunca dispara automáticamente el
despliegue ni activa candidatos. Las versiones del producto son independientes
de las versiones de estrategia. Las versiones `ACTIVE` se mantienen
inmutables y toda activación sigue el
[ADR 0027](docs/decisions/0027-permit-isolated-experimental-strategy-hypotheses.md)
y el contrato aplicable.

Para desplegar, registra el commit, el tag, la configuración, la evidencia de
validación y los hashes de los artefactos. Obtén aprobación para el despliegue
y ejecútalo fuera de la ventana estratégica aplicable. Para la Demo Nasdaq
condicional, la ventana de entradas es `[08:30, 11:30)` en
`America/Bogota`. Respeta también los cortes y la preparación de la sesión
afectada. Verifica que no haya posiciones simuladas abiertas. Si las hay o no
puedes verificar su estado, aplaza el despliegue hasta poder comprobarlo o
contar con un procedimiento seguro aprobado explícitamente.

### Demo 1.0 local

La Demo del 11 de diciembre de 2026 corresponde al commit
`fd8c507caaee5fc71f3ddae11f6fdb745fc575d3`. La instalación local en
`C:/MoneyWay/demo/1.0` conserva sus propios binarios, archivos web,
manifiesto, recibos del colector y publicaciones. El archivo `LEEME.md` de la
instalación documenta los lanzadores. El
[procedimiento de publicación condicional](docs/research/nasdaq-end-to-end-conditional-receipt-simulation-v1.md#automatic-demo-publication)
describe los contratos de entrada y salida.

Antes de ejecutar desarrollo en paralelo, separa los puertos y los destinos
de lectura y escritura de cada entorno. Para la API, sigue el
[arranque aislado de DEV](#arranque-aislado-de-dev). Mantén los recibos
originales de MT5 como evidencia de solo lectura.

## Prerequisites

- .NET SDK 10.0.302, recorded in `global.json`.
- Node.js 24.19.0 LTS, recorded in `.nvmrc`.
- npm 11.17.0, recorded in the frontend `packageManager` field.

## Local development

Backend validation:

```powershell
dotnet restore MoneyWay.sln
dotnet build MoneyWay.sln --no-restore
dotnet test MoneyWay.sln --no-build
```

Run the API at `http://localhost:5080`:

```powershell
dotnet run --project src/backend/MoneyWay.Api
```

### Arranque aislado de DEV

Para inicializar o consultar una cuenta de capital simulado local, consulta el
[ledger interno de paper trading](docs/research/paper-trading-ledger-v1.md).

Con la Demo desplegada en el puerto 5080, inicia la API de DEV en otro puerto:

```powershell
dotnet run --project src/backend/MoneyWay.Api --launch-profile http -- --urls http://localhost:5081
```

Los perfiles `http` y `https` establecen `Development`. Para iniciar sin
perfil, establece `ASPNETCORE_ENVIRONMENT=Development` y asegura que
`DOTNET_ENVIRONMENT`, si existe, sea también `Development`. Sin la
selección de entorno, la API arranca en `Production` y las rutas de
evidencia supervisada de DEV quedan deshabilitadas.

La API en `Development` usa por defecto
`%LOCALAPPDATA%/MoneyWay/dev/supervised-execution-evidence`. La instalación
congelada de la Demo 1.0 usa
`%LOCALAPPDATA%/MoneyWay/supervised-execution-evidence` al iniciar sin
una ruta explícita. El Worker de publicaciones condicionales usa su propia
configuración y no consume este almacén.

La clave `NasdaqExecutionEvidence:Directory` admite una ruta local absoluta
dedicada. La línea de comandos tiene prioridad sobre
`NasdaqExecutionEvidence__Directory`, seguida por secretos locales de
desarrollo si se configuraron, `appsettings.Development.json`,
`appsettings.json` y el valor predeterminado. Los valores se leen como rutas
literales, por lo que conviene expandir las variables con PowerShell al
configurarlas. DEV rechaza una ruta que coincida con el almacén operativo por
defecto o que sea su ancestro o descendiente. El almacén rechaza enlaces y
junctions al acceder al disco. Para una ruta operativa personalizada, verifica
aparte que cualquier ruta explícita de DEV sea independiente.

Para ver la ruta efectiva, consulta la API de DEV con un identificador de
sesión sintético y revisa el mensaje `Development execution evidence directory`
en su log. La primera consulta puede crear el archivo de bloqueo en DEV.
Compara la ruta del log con la ruta operativa y comprueba que sus directorios
y ancestros no tengan el atributo `ReparsePoint`. Haz las comprobaciones
de lectura y escritura con dos directorios temporales, sin enviar datos a
la API de la Demo. Si usas el frontend de desarrollo, comprueba también
que su URL de API apunte a DEV.

Available bootstrap endpoints:

- `GET http://localhost:5080/health`
- `GET http://localhost:5080/api/system/status`
- Development OpenAPI document at `http://localhost:5080/openapi/v1.json`

Nasdaq historical demo: [configure an existing canonical report and open the read-only view](docs/backtesting/nasdaq-historical-demo-view.md). The Development-only endpoint is `GET /api/nasdaq/historical-demo`; the view is `http://localhost:5173/#nasdaq-historical-demo`.

Run the idle worker (execution remains disabled):

```powershell
dotnet run --project src/backend/MoneyWay.Worker
```

Frontend setup and validation:

```powershell
cd src/frontend/moneyway-web
npm ci
npm run format:check
npm run lint
npm run test:run
npm run build
npm run dev
```

Copy `.env.example` to a local `.env` only when the API URL must be customized. For a manual visual check, start the API and frontend in separate terminals, open `http://localhost:5173`, verify connected and disconnected states, and resize to 320 px. Do not enter credentials; this bootstrap has no broker or live configuration.

## Documentation map

- `docs/architecture`: diseño vigente y límites del sistema.
- `docs/decisions`: Architecture Decision Records (ADRs).
- `docs/roadmap`: fases, entregables y criterios de avance.
- `docs/strategies/forex`: especificaciones auditadas de MoneyWay Forex.
- `docs/strategies/nasdaq`: especificaciones auditadas de MoneyWay Nasdaq.
- `src`: ubicación reservada para componentes de aplicación y workers.
- `tests`: ubicación reservada para pruebas unitarias, de integración y backtesting.
- `infrastructure`: ubicación reservada para recursos de base de datos y contenedores.
- `samples`: fixtures pequeños, sanitizados y explícitamente versionados.

## Development principles

- Auditability.
- Deterministic evaluation.
- No future-data leakage.
- Human validation for subjective rules.
- Versioned strategies.
- Demo-first execution.
- Complete traceability.
