# Nasdaq · Integrated V2 y contraste emparejado de Development

**Resultado.** TP B recupera una apertura el 7 de octubre. El objetivo de sesión B añade dos realineaciones sin protección el 19 de agosto. En ambas variantes solo hay dos posiciones modeladas, ambas con SC sin vigencia definida y sin dirección H4 demostrada. Ningún brazo está listo para congelarse para validación independiente. No se ha medido rentabilidad neta.

## Contrato y reproducción del control

Base 99742136a16dd3c31112981e2ad0accd4137ebc4. [Protocolo previo](nasdaq-integrated-development-v2-protocol.md) SHA-256 LF `1a38ac1c718380aba591530daffd8b47db54e9c999e5f82632e7f87ad7ade913`. La matriz es A = sesión A, TP A, SL A (Integrated V1), B = sesión A, TP B, SL A y C = sesión B, TP B, SL A. El motor de investigación NasdaqIntegratedExperimentV2 conserva el contrato de dirección E diagnóstico y los límites de ADR 0027–0030. Ningún brazo concede autorización operativa.

Se verificaron los paquetes de 21, 21 y 22 fechas, registro del Worker, doce pares de hashes de origen y metadata, [inventario de V1](nasdaq-integrated-development-v1-sessions.ndjson) y ambos conjuntos locales de 64 trazas. La primera pasada reconstruye A desde las velas. Se serializa la traza completa de cada día, incluidos estados, rutas, entradas, simulación y ambos controles históricos, hacia un flujo gzip con SHA-256. Las 64 huellas coinciden con el [índice congelado](nasdaq-directional-models-v1-stages.ndjson). También coinciden las claves, el orden, el horizonte y la economía. La puerta exige el embudo y el resultado originales antes de la segunda pasada. Se evitan otras copias de 590 MB.

La segunda pasada reconstruye desde preparación el prefijo común inmutable con el cursor canónico. B y C consumen la misma evidencia sin intercambiar resultados. Se conserva el universo original de confirmaciones y cancelaciones tal como exige [Session Target V1](nasdaq-session-target-v1-protocol.md). La selección C al cierre del cruce es un diagnóstico temprano incluso si después no hay estructura o arbitraje único. No reactiva cancelaciones, no crea confirmaciones y no deshace reservas. Se aplica el veto por contacto hasta confirmar y después el seguimiento original. El contacto posterior se incluye en la traza como diagnóstico, no como información disponible antes de su hora. El primer cierre M1 elegible fija la geometría y el minuto de espera mantiene los controles originales. Un cambio de precio del TP sin SL puede quedar documentado sin crear un intento.

UTC+0 y UTC+2 carecen del inventario estricto H1 en las 64 fechas cada una. UTC+3 conserva 64/64 coberturas nominales hasta el corte exclusivo de 11:30 Bogotá. Disponibilidad modelada al cierre, sin autenticar reloj, recepción o ejecutabilidad. Se conserva el límite humano de 11:00. El seguimiento posterior usa el horizonte continuo de cada día de V1. Diciembre permanece separado. Sin acceso a muestras independientes.

## Embudo

Cada celda expresa candidatos / fechas distintas. La selección del objetivo ocurre en instantes diferentes. Las reservas y posiciones se cuentan por fecha.

| Etapa | A | B | C |
|---|---:|---:|---:|
| Cruce demostrado | 136 / 63 | 136 / 63 | 136 / 63 |
| Confirmación M5 | 74 / 46 | 74 / 46 | 74 / 46 |
| Arbitraje único | 46 / 32 | 46 / 32 | 46 / 32 |
| FVG | 27 / 18 | 27 / 18 | 27 / 18 |
| Retroceso | 23 / 16 | 23 / 16 | 23 / 16 |
| Realineación documental | 11 / 7 | 11 / 7 | 13 / 8 |
| Geometría con SL y TP | 3 / 2 | 8 / 5 | 8 / 5 |
| Reservas / rechazadas | 2 / 1 | 5 / 3 | 5 / 3 |
| Entradas / resueltas | 1 / 1 | 2 / 2 | 2 / 2 |

A y B seleccionan 39 objetivos, 22 de ellos en candidatos resueltos. C selecciona 107, incluidos 34 en resueltos. Los 68 adicionales en 46 fechas incluyen 42 sin evaluación original y 26 con contacto anterior a la selección original. De los 42, 40 conservan el bloqueo estructural y dos el de orden. C conserva 18 ausencias de nivel y 11 vetos por contacto operativo. No se perdieron objetivos seleccionados. En C las 13 realineaciones tienen TP B con precio pero solo ocho tienen SL. En A cinco de los ocho candidatos protegidos carecían de TP intacto. Ninguna de las tres geometrías de A se pierde.

## Atribución por sesión

[Resultados emparejados completos](nasdaq-integrated-development-v2-metrics.json) en paired.AB, paired.BC y paired.AC, con 64 fechas por par, claves, hora UTC de primera divergencia, campos cambiados, motivo anterior y posterior, reservas, aperturas y R. [Trazas](nasdaq-integrated-development-v2.ndjson) en el mismo orden de fechas. Las horas siguientes son Bogotá.

| Fecha | Primer cambio relevante | Consecuencia |
|---|---|---|
| 24 jul AL | A→B 10:11, TP 28316,4 → 28343 | Sin SL |
| 13 ago LH y AH | A→B 10:37, TP 29815,3 → 29778,8 | Dos geometrías, una reserva rechazada por identidades distintas |
| 19 ago LL y AL | B→C 08:50 y 08:52, objetivo 29688,7 | Señal 09:54 sin SL, antes del evento opuesto 09:57 que detenía el seguimiento sin objetivo |
| 21 ago AH | B→C 08:32, precio 29310,7 frente a 29204,8 seleccionado por A a las 08:35 | Persiste arbitraje pendiente |
| 24 ago AL y LL | Sin cambio de reserva | Conflicto a las 10:10 en los tres brazos |
| 26 ago LH y AH | A→B 09:46, TP 29148,2 → 29101,9 | Ambas sin SL |
| 2 oct LH | Señal común 10:03 | Misma venta y salida |
| 7 oct LL | A→B 09:32, TP consumido 31052,8 → intacto 31097,3 | Única nueva compra y TP |
| 29 oct LL y AL | A→B 09:33, TP 29473,7 → 29484,9 | Dos geometrías, una reserva rechazada por conflicto |

- A→B cambia TP en ocho candidatos de cinco fechas y el desenlace documental en cinco de tres fechas. Permanecen 130 bloqueos y la venta original. En 59 fechas no hay diferencias de decisión.
- B→C cambia la selección, estado u hora del objetivo en 132 candidatos de 63 fechas. Además de 68 altas hay un cambio de identidad y 63 cambios solo de estado u hora. Solo dos cambian de bloqueo terminal. Permanecen 132 bloqueos y ambas operaciones. Las ocho geometrías coinciden, sin deterioro ni pérdidas adicionales.
- A→C combina cinco geometrías y dos realineaciones adicionales. Cambian siete decisiones terminales en cuatro fechas, 128 bloqueos permanecen iguales. Tres reservas adicionales, dos conflictos nuevos y una entrada nueva. Sin remociones ni adelantos o retrasos de aperturas comparables.

## Economía bruta

| Medida | A | B | C |
|---|---:|---:|---:|
| Frecuencia en 64 | 1,5625 % | 3,125 % | 3,125 % |
| TP / SL / incompletas / ambiguas | 1 / 0 / 0 / 0 | 2 / 0 / 0 / 0 | 2 / 0 / 0 / 0 |
| R acumulado | +0,290248 | +1,116269 | +1,116269 |
| Media resuelta y media ganadora | +0,290248 | +0,558134 | +0,558134 |
| R bruto por fecha evaluada | +0,004535 | +0,017442 | +0,017442 |
| Mediana RR previsto de todas las geometrías | 0,465728 | 0,465728 | 0,465728 |

Acierto observado 100 % y drawdown de cierres 0 R en cada brazo. Media perdedora y factor de beneficio indefinidos. R sin resolución, costes y neto desconocidos. Las geometrías nuevas del 13 de agosto y 29 de octubre tienen RR de 3,085651 y 0,181729 respectivamente, con reserva fallida en ambos extremos. No se demuestra mejora general de calidad. Los precios OHLC son referencias experimentales.

| Fecha | Dirección y apertura | SL / TP | RR señal / apertura | MFE / MAE parcial | Tiempo a cierre de salida |
|---|---|---|---|---|---|
| 2 oct A/B/C | SELL 10:04 a 30920,1 | 31049,3 / 30882,6 | 0,359706 / 0,290248 | 36,9 / 5,3 | 5 min |
| 7 oct B/C | BUY 09:33 a 31042,7 | 30976,6 / 31097,3 | 0,709632 / 0,826021 | 49,3 / 51,0 | 63 min |

Excursiones en puntos sobre 4 y 62 minutos completos previos a la vela de salida. Se desconoce el orden intrabar de esa última vela. En ambos casos la preparación y la ventana H4 son indeterminadas. El episodio contradice la venta y presenta evidencia conflictiva en la compra. Dos de dos posiciones distintas carecen de respaldo direccional y ambas mantienen invalidación SC sin definir.

| Mes | Fechas | Geometrías A/B/C | Reservas A/B/C | Entradas A/B/C | R A/B/C |
|---|---:|---|---|---|---|
| Julio | 21 | 0/0/0 | 0/0/0 | 0/0/0 | —/—/— |
| Agosto | 21 | 2/4/4 | 1/2/2 | 0/0/0 | —/—/— |
| Octubre | 22 | 1/4/4 | 1/3/3 | 1/2/2 | +0,290248/+1,116269/+1,116269 |

## Bloqueos y regresiones

Los tres mayores motivos terminales en los tres brazos son disponibilidad estructural estricta (47 candidatos, 38 fechas), arbitraje sin resolver (28, 20) e invalidación de contexto (14, 11). En C siguen toma opuesta (7, 5), sucesos materiales simultáneos (6, 5), conflicto de reserva (6, 3), ausencia de SL (5, 3) y espera de FVG (5, 3). Las fechas se solapan. Por última etapa alcanzada sin entrada, C tiene una fecha sin cruce, 17 sin confirmación, 14 sin arbitraje único, 14 sin FVG, dos sin retroceso, ocho sin señal, tres sin geometría y tres con reserva rechazada. El 20 de agosto no tuvo cruce. La falta de soporte H4 en preparación afecta transversalmente a 130 candidatos en 61 fechas y los 136 requieren validación humana. En los 46 arbitrajes resueltos hay 22 SC sin vigencia definida y 24 IFVG.

Se cotejan las 47 claves del [inventario de igualdad](nasdaq-structural-equality-audit-v1.ndjson), incluidas las regresiones de 3 y 8 de julio, 14 de agosto y 6 de octubre. Se preserva AH del 20 de julio con cierre compartido y sin reserva. De los seis casos del [estudio de SL](nasdaq-stop-synchronization-v1.md), cinco llegan a ausencia de SL en C y AL del 27 de julio queda aguas arriba por arbitraje. La pérdida del 14 de agosto de −1 R a las 11:26 pertenece al control diagnóstico E de objetivo, fuera del horario humano y separada de dirección E. No se añade como cuarta configuración. Los [controles históricos](nasdaq-integrated-development-v1.md) permanecen separados, Lifecycle V2 con dos entradas, una incompleta y +0,472603 R resuelto, V3 con nueve entradas, dos incompletas y −4,244732 R resuelto. No se alteran evidencias ni decisiones del 14–18 de diciembre.

**Única acción propuesta.** Revisión humana ciega de la dirección H4 en los cortes de ambas señales de octubre, ocultando TP, SL y desenlace y exigiendo trazabilidad al material original. Determinar si alguna posición tiene soporte estratégico antes de dedicar una muestra independiente. La mejora económica depende por completo de un solo caso añadido. Sin promover ni elegir un brazo por rentabilidad.

## Reproducción técnica

SHA-256 con LF, [trazas](nasdaq-integrated-development-v2.ndjson) `31bb3ae05e22e46854d6422c734e65d42438ac1f673ce5a7a3e9101aa9a20c79`, [métricas](nasdaq-integrated-development-v2-metrics.json) `4fb57cf40e4d9c462ca99099dc1f69d60d45e71d48019d00f9a0249f1d61f98b`. Los hashes de protocolo, paquetes y fuentes están en el protocolo V2 y su referencia V1. Cada línea enlaza día y digest V1 con la cronología completa, sin duplicar las velas. El índice de brazo y key identifican cada rama. objective.status describe la selección, contact el primer alcance posterior observado antes del límite. terminal registra la decisión documental, transitions puede contener seguimiento diagnóstico posterior. attempt identifica participantes de la primera reserva, no reservas independientes. El resultado común se consulta en outcome. Las excursiones son parciales. Los vectores de distribución indican n, mínimo, mediana y máximo.

Desde la raíz en PowerShell, con los paquetes autorizados en sus rutas originales y sin MONEYWAY_STUDY_OUTPUT ni variables de exportación. Para crear una copia inicial se puede definir MONEYWAY_PAIRED_EXPORT solo durante la primera invocación de la prueba emparejada con un archivo nuevo. Por defecto se comprueba el resultado versionado.

```powershell
$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT='C:/MoneyWay/session'
$env:DOTNET_PROCESSOR_COUNT='1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path
Get-Date; dotnet restore MoneyWay.sln --disable-parallel -m:1; if ($LASTEXITCODE) {exit $LASTEXITCODE}; dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false; if ($LASTEXITCODE) {exit $LASTEXITCODE}
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 -p:UseSharedCompilation=false --filter "FullyQualifiedName~NasdaqIntegratedExperimentV2Tests|FullyQualifiedName~NasdaqResearchTradeSimulation|FullyQualifiedName~NasdaqSessionAttemptReservation|FullyQualifiedName~NasdaqConditionalH1TradeSimulation|FullyQualifiedName~NasdaqStopSynchronizationTests|FullyQualifiedName~NasdaqStructuralExitTests|FullyQualifiedName~NasdaqSessionObjectiveTests|FullyQualifiedName~NasdaqScInvalidationTests|FullyQualifiedName~NasdaqArbitrationResolutionTests|FullyQualifiedName~NasdaqDirectionalModelsTests|FullyQualifiedName~NasdaqStructuralEqualityAuditTests|FullyQualifiedName~M5StructuralStop|FullyQualifiedName~StructuralTarget|FullyQualifiedName~StructuralTakeProfit|FullyQualifiedName~ActiveStructural|FullyQualifiedName~ExecutableStructuralProtection|FullyQualifiedName~M5ContextualSequence|FullyQualifiedName~M1Realignment|FullyQualifiedName~M5Fvg|FullyQualifiedName~NasdaqIntegratedCausalLifecycleTests|FullyQualifiedName~NasdaqCausalCandidateValidityTests|FullyQualifiedName~H4DirectionalCompatibilityTests|FullyQualifiedName~NasdaqTradingWindowAlignment|FullyQualifiedName~NasdaqConditionalH1Lifecycle|FullyQualifiedName~H4MarketStructureCandidateTests|FullyQualifiedName~H4CausalContextResearchTests|FullyQualifiedName~H4ContextCandidateTests|FullyQualifiedName~NasdaqCrossingConfirmationFollowUpTests|FullyQualifiedName~NasdaqM5StructuralAvailabilityResearchTests|FullyQualifiedName~NasdaqCausalCrossingM5BindingTests|FullyQualifiedName~NasdaqSimultaneousConfirmationResearchTests|FullyQualifiedName~NasdaqLiquidityTakeEligibilityTests"
if ($LASTEXITCODE) {exit $LASTEXITCODE}
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter "FullyQualifiedName~NasdaqArbitrationResolutionDevelopmentTests|FullyQualifiedName~NasdaqStructuralEqualityDevelopmentTests|FullyQualifiedName~NasdaqConditionalH1CoverageTests|FullyQualifiedName~NasdaqCrossingBindingDevelopmentTests|FullyQualifiedName~NasdaqProspectiveClockResearchTests|FullyQualifiedName~NasdaqProspectiveLifecycleResearchTests" --logger "console;verbosity=detailed"
if ($LASTEXITCODE) {exit $LASTEXITCODE}
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqIntegratedPairedDevelopmentTests
if ($LASTEXITCODE) {exit $LASTEXITCODE}
$result = python -B tools/research/summarize_integrated_v2.py; if ($LASTEXITCODE -or $result -cne (Get-Content -Raw docs/research/nasdaq-integrated-development-v2-metrics.json).Trim()) {throw 'Mismatch'}; 'Metrics exact'
dotnet test MoneyWay.sln --no-build -m:1
if ($LASTEXITCODE) {exit $LASTEXITCODE}
git diff --check
```

La primera compilación se detuvo por el analizador xUnit2031. Se usó el predicado de Assert.Single en la puerta de A y se repitió desde restore. Sin cambios de hipótesis ni ejecuciones comparativas previas al sello. El resumen reutiliza las funciones de economía de TP V1 y verifica resultados y reservas contra sus tres pares congelados, además del control de pérdida y los inventarios de igualdad y SL. La generación y segunda reproducción del backtest coincidieron byte por byte tras normalizar LF.

Validación secuencial en dev. Restore correcto, build con cero advertencias y errores. 470 unitarias focalizadas y 27 de integración focalizadas aprobadas. Prueba emparejada aprobada en generación y verificación. Regresión completa con 4.949 aprobadas, cero fallos y 17 omitidas. Trece requieren la entrada validada del mentor, tres una base PostgreSQL explícita y aislada de paper ledger y una el directorio nuevo de exportación opcional de V1. El control emparejado verificó la representación íntegra de V1 en memoria sin activar esa exportación.
