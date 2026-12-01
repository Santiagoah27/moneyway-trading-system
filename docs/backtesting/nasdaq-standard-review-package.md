# Nasdaq Standard · Expediente y runbook del 2 de diciembre de 2026

## Antes de las 08:00 Bogotá

Usa el flujo local Development de [preparación prospectiva](nasdaq-prospective-preparation.md#first-authentic-session-runbook).
Si API y frontend ya están abiertos con tu directorio de evidencia, reutilízalos.
Si hace falta, arranca el API desde el repositorio y conserva el mismo directorio.

~~~powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5097'
$env:NasdaqExecutionEvidence__Directory = Join-Path $env:LOCALAPPDATA 'MoneyWay/supervised-execution-evidence'
dotnet run --no-launch-profile --project src/backend/MoneyWay.Api
~~~

En otra terminal desde el repositorio, con las dependencias frontend instaladas:

~~~powershell
Set-Location src/frontend/moneyway-web
$env:VITE_API_BASE_URL = 'http://localhost:5097'
npm run dev -- --host localhost --port 5173
~~~

Abre http://localhost:5173/#nasdaq-historical-demo. La captura programada del
2 de diciembre sigue su propio plan. Este runbook funciona con el código
publicado en main y no necesita otro capturador.

## De 08:00 a 08:30 Bogotá

La preparación transcurre en **[08:00, 08:30)**, **[13:00, 13:30) UTC**. A las
08:30 empieza la ventana publicada de Standard **[08:30, 11:00)**. La candidata
de las 11:30 está inactiva.

1. Abre o recupera **Standard** para el **2026-12-02**. Comprueba el proveedor y
   el símbolo originales en la fuente. Si el plan usa oanda-global-markets-mt5-demo
   / US100, conserva esos identificadores exactos. Mantén otras fuentes por separado.
2. En **Preparación**, registra qué H4 cerrada revisaste, la hora de apertura
   según el reloj original, ese dominio y la precisión disponible. Marca dirección
   y contexto con las opciones existentes. Para cada ancla o zona conserva
   las velas que la sustentan, sus roles y la referencia de origen. Mantén la
   zona con dos límites y su precisión. Deja irresuelto lo que no puedas decidir.
3. Registra los extremos Asia/London y referencias estructurales 1H/4H que
   realmente revisaste, con rol, precio o límites, fuente e identidad de vela.
   Marca cada parte como acabada solo si la completaste. Si completaste ambas,
   guarda esa revisión **antes de las 08:30** y registra la hora real de
   finalización con su fuente. Las velas por sí solas no prueban finalización.
4. Conserva el ID, número y hash de revisión, recibo UTC de la aplicación y
   hora de registro. Preserva el archivo original sin editar. Usa **Artefactos
   originales** → **Preservar adjunto en nueva revisión**, verifica con
   **Inspeccionar original** y conserva el ID y SHA-256 del adjunto. Un adjunto
   posterior conserva su propio recibo y vínculo a la revisión.
5. Si falla el UI, escribe una nota local en el momento. Incluye fecha/hora,
   reloj y precisión, revisor, proveedor, instrumento, fuentes y pendientes.
   Guarda los originales. Al transcribir, conserva la hora del registro
   original y la de la transcripción. Si el primer registro aparece después
   de las 08:30, identifica el retraso y deja sin cerrar la preparación
   contemporánea.

El reloj de la app documenta recepción y registro. La hora eficaz del evento,
la disponibilidad original y la anotación tienen significados separados.
Conserva el tiempo nativo y su dominio cuando falte una conversión respaldada.
El producto indica admisión pendiente aunque el expediente esté completo.

## Observaciones posteriores

Usa un registro nuevo por evento realmente revisado. Conserva el original en
el momento, su identidad y el vínculo al evento anterior. Una nota fechada y
los adjuntos originales funcionan aunque la feature siga sin fusionarse. Si
hay un frame Standard disponible, conserva su referencia en el diagnóstico
existente. Si falta, continúa con el registro documental.

| Si ocurre o se revisa | Qué conservar |
| --- | --- |
| Toma y aplicabilidad | Referencia alta o baja exacta, prueba de toma, fuente y tiempo, revisión de H4 y preparación, y clasificación de rama para esa toma. Conserva tomas posteriores por separado. Si compiten o quedan irresueltas, indícalo. |
| Primer SC o IFVG M5 | Toma revisada, vela de confirmación y swing o zona. Si comparten cierre, registra la evidencia de orden si existe. OHLC puede dejarlo indeterminado. |
| FVG de continuación | Si seleccionaste uno, identifica C1/C2/C3, zona, trigger y revisión de calidad. Deja constancia de ausencia limpia si la revisaste. Conserva por separado conflicto, rechazo o fuente indisponible. |
| Pullback y realineación M1 | Velas, swing correctivo, confirmación y vínculos al trigger y al pullback exactos. Conserva soporte FVG aprobado y disponible al revisarlos. |
| SL, TP y riesgo documentados | Ancla M5 y precio de SL si se revisaron explícitamente, referencia seleccionada del objetivo y su precio documentado, pérdida planificada, base y moneda según su fuente. Deja los faltantes. |
| Ejecución o cierre propios, si realmente ocurrieron | Usa [captura de ejecución](nasdaq-supervised-execution-capture.md) y [sesión supervisada](nasdaq-supervised-session-termination.md). Conserva IDs, revisión, hash y evidencia de cada evento. Una sesión sin setup válido puede concluir con el bloqueo documentado. |

Para corregir, conserva el original y agrega una versión con motivo y fecha
real. Si un dato aparece solo en una revisión posterior, conserva esa
procedencia. DataUnavailable y NotEvaluated son resultados válidos del ensayo.

## Exportación opcional con la rama de la feature

El comando lee un JSON local y publica review-package.json y
review-package.sha256. Una repetición idéntica puede usar la misma carpeta.
Usa otra carpeta para un corte o revisión diferente. El paquete guarda
localizadores y hashes suministrados. Conserva los originales con el flujo
existente. El comando comprueba referencias de inventario y no abre ni descarga
los originales citados.

~~~powershell
dotnet run --no-launch-profile --project src/backend/MoneyWay.Worker -- nasdaq-standard-review --request 'C:\MoneyWay\review\request.json' --output 'C:\MoneyWay\review\2026-12-02-cut-1'
~~~

Campos del [contrato JSON](../../src/backend/MoneyWay.Application/Strategies/Nasdaq/MentorSessions/NasdaqStandardReviewPackage.cs):

- packageId identifica el expediente. scope incluye strategyId moneyway-nasdaq,
  strategyVersion nasdaq-0.1.0-draft, providerId, symbol y tradingDay. Usa
  path Standard y asOfUtc con UTC explícito. Puedes empezar con sources y
  records vacíos. El primer faltante será Preparation.
- Cada source incluye id, providerId, symbol, reference (note: o HTTPS),
  recordedAtUtc y sha256 cuando exista. Conserva la hora real de cada fuente.
- Cada record incluye id, stage, kind, disposition, reviewer, annotatedAtUtc,
  sourceIds y dependsOn. Usa Original para el registro levantado en el momento,
  RetrospectiveAnnotation para una nota creada después y Correction para una
  corrección con supersedesId y reason. Conserva originalObservedAtUtc y
  effectiveAtUtc si los respectivos instantes están establecidos. Puedes
  indicar originalTime y originalClockDomain sin convertirlos.
- Cada candle conserva sourceId, timeframe, la apertura nativa y su reloj, o
  la pareja exacta openTimeUtc/closeTimeUtc. details conserva el contenido
  documental restante. direction, h4Context, reviewedPath y fvgQuality usan
  el vocabulario existente.
- Para Preparation, copia preparation del campo record.evidence de la
  revisión guardada. preparationReceipt puede conservar recordId, revision,
  revisionHash, receivedAtUtc y registeredAtUtc. El endpoint GET es el
  documentado en la [guía de preparación](nasdaq-prospective-preparation.md#receipt-and-persistence).
  Conserva un adjunto como fuente distinta cuando su recibo sea posterior.
  Serializa los instantes con UTC explícito.
- LiquidityTake vincula Preparation y H4Context. BranchApplicability vincula
  LiquidityTake. M5Trigger vincula LiquidityTake y BranchApplicability.
  ContinuationFvg y M1Pullback vinculan M5Trigger. FvgQuality vincula
  ContinuationFvg cuando hay una selección. Para ausencia explícita usa
  CleanAbsence en ContinuationFvg, con vínculo al trigger y sin velas ni
  confirmación. M1Realignment vincula M1Pullback. StructuralStopLoss vincula
  la realineación que precedería a la elegibilidad derivada. TakeProfit y
  RiskExposure vinculan el SL. Para varios recorridos, conserva las alternativas
  y usa un expediente por recorrido seleccionado.
- Si dos eventos comparten cierre, sameCandleOrder admite
  TakeBeforeTriggerConfirmation para M5Trigger y
  pullbackBeforeRealignmentAtSameClose admite true para M1Realignment, solo con
  respaldo explícito. Conserva ese respaldo entre las fuentes y en details.
- diagnosticLink es opcional. Conserva reference (sessionKey, reportSha256,
  frameStep y asOfUtc del frame ya registrado) y recordedAtUtc de la asociación.

Lee firstUnmetDependency y luego dependencies. Documented describe el
inventario y sus enlaces al corte. La evaluación, los hechos y el veredicto
pertenecen al replay canónico. Un expediente completo todavía lleva
PendingTemporalAdmission y las banderas de admisión y señal en false.
