# Nasdaq · Integrated V4 y validación emparejada en Development

**El límite de las 11:00 elimina cinco confirmaciones compatibles y
ninguna apertura en estas 75 fechas.** V4 reproduce C. Todas las posiciones
proceden de SC con invalidación indeterminada. Ninguna presenta un H4
clasificado como favorable por el filtro obligatorio. La evidencia permite
plantear una evaluación contrafactual separada. No permite promoción.

[Protocolo previo](nasdaq-integrated-v4-causal-lifecycle-v1-protocol.md) ·
[Evidencia por fecha](nasdaq-integrated-v4-causal-lifecycle-v1.ndjson) ·
[Entrada de V4](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqIntegratedV4.cs) ·
[Validación histórica](../../tests/integration/MoneyWay.IntegrationTests/NasdaqIntegratedV4DevelopmentTests.cs) ·
[Pruebas de límites](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqIntegratedV4Tests.cs)

## Contrato y fuentes

La [especificación Nasdaq](../strategies/nasdaq/strategy-specification.md)
establece el horario [08:30,11:00) de Bogotá para completar entradas y
exige dirección H4 compatible para la ruta Standard. La corrección humana
del 13 de octubre permite ausencia limpia de FVG de continuación. Sigue
siendo obligatoria la precedencia del primer SC o IFVG. Ver también el
[catálogo de reglas](../strategies/nasdaq/rule-catalog.md).

Los algoritmos de cruce, giro, selección, vigencia, geometría y simulación
son hipótesis experimentales de MoneyWay. H4 contextual permite observar
qué ocurriría sin el veto direccional. No sustituye el requisito humano.
Siguen pendientes la autenticación temporal, la validación de la geometría
autónoma, la invalidación de SC y las condiciones verificables de ejecución.
Se mantienen los límites de los ADR
[0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md),
[0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md) y
[0030](../decisions/0030-authorize-retrospective-development-datasets.md).

### Composición

1. `NasdaqIntegratedV4.Replay` recibe un día US100 de OANDA Demo con
   calentamiento, identificador de dataset, huella del paquete, ventana y
   corte UTC. El cargador autorizado verifica los paquetes y fuentes.
   El cursor `CanonicalMultiTimeframeReplayCursor` construye los cortes.
   `CreateStrategyReplayContextUseCase` crea el contexto de cada minuto.
   El proyector de Development existente conserva identidades y reloj.
   La API presupone ese cargador autorizado. Una huella aislada no concede
   autorización de acceso.
2. Con UTC+3 condicional se declara disponibilidad al cierre nominal.
   Se exige H1 estricto desde 15 horas antes de las 08:00 y M1/M5
   desde las 02:00. Se conserva el histórico H4 autorizado, con sus
   carencias. Se validan identidad de velas, unicidad y disponibilidad
   en cada prefijo. La vía de recibos condicionales sigue aislada.
   No hay consumo de la Demo, datos prospectivos ni reserva independiente.
3. `NasdaqIntegratedCausalLifecycle` reconstruye niveles, penetraciones
   previas, cruce demostrado, sustituciones, colisiones e invalidaciones.
   Las 08:30 cierran la última M1 previa. El primer cierre de la ventana
   es 08:31. Se congela H4 al cruce con `NasdaqIntegratedComparisonV3`
   y `NasdaqH4CausalStructuralTurnMembership`. El informe conserva
   escenarios, rupturas, perfiles, linaje, vigencia y oposición.
4. `NasdaqM5CausalMemory` reconstruye las referencias del prefijo y
   documenta IFVG independientemente de SC. `NasdaqArbitrationResolution`
   decide únicamente cuando el primer disparador está demostrado. Una
   inversión sin prefijo SC completo no se promueve.
5. La ruta C reutiliza los cortes de `NasdaqIntegratedDownstream` y la
   primera realineación `PullbackRangeReclaim` desde la disponibilidad del
   disparador. Se conserva el origen IFVG separado del soporte. No se
   recicla una continuación invertida, conflictiva o con datos insuficientes.
   No se busca una segunda señal por falta de objetivo, SL o TP.
6. Cada objetivo dispone de su propia selección, SL A, TP B y reserva.
   Se reutilizan `NasdaqSessionObjective`, `NasdaqStructuralExit`,
   `NasdaqConvergentSetupReservation` y `NasdaqResearchTradeSimulation`.
   La protección y la apertura diferida se verifican bajo el contrato de C.
   Se preserva el rechazo por identidad incompleta, sin reentrada.
7. Las ventanas recortan el cursor de adquisición antes de construir los
   estados. Hay 209 pasos de lifecycle hasta las 11:29 o 179 hasta las
   10:59. El límite también alcanza la reserva y la apertura diferida,
   incluida la ruta con soporte. La API expone `AcquisitionClosed` y
   `Expired` sin destruir el último estado observable. Solo la gestión
   puede consumir M1 posteriores. El horizonte se reconstruye desde la
   serie continua original hasta el primer hueco o límite autorizado.
   En 73 fechas termina a las 16:00 Bogotá y en dos a las 11:59.

La adaptación compartida de `NasdaqOptionalContinuation` admite el
límite explícito y los contextos calculados en V4. Las llamadas anteriores
siguen utilizando las 11:30. Los ficheros de resultados se leen solo para
verificar identidades y decisiones en las pruebas.

## Comparación

La base emparejada es la vía integrada previa con H4 contextual, FVG
obligatorio y M1 anclada a C3. Permite separar el cambio de continuación
del filtro H4. Se incluye también el control de H4 obligatorio de V3
con la reserva convergente posterior y el control de contradicción.
Fuentes [64 originales](nasdaq-h4-contextual-vs-mandatory-filter-v1.ndjson)
y [11 adicionales](nasdaq-extended-development-h4-policy-replication-v1.ndjson).
El [estudio C](nasdaq-optional-continuation-causal-m1-v1.md) y V4-Research
coinciden en las rutas resueltas y resultados por fecha y objetivo.

Las parejas expresan objetivo de sesión A / B. Las claves son asociaciones
de liquidez. Una posición consolidada se cuenta una vez. Los conteos de
realineaciones con objetivo se separan de los movimientos M1 sin objetivo.

| Política | Claves retenidas | Estructura | Compatibles | Resueltas | Pullback | Realin. con objetivo | Geometría | Reservas | Posiciones |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| H4 obligatorio previo | 25 | 20 | 17 | 12 | 4 | 2/2 | 2/2 | 1/1 | 1/1 |
| Solo veto contrario previo | 116 | 83 | 68 | 41 | 19 | 9/10 | 6/7 | 4/5 | 3/4 |
| Integrado contextual previo | 152 | 102 | 87 | 51 | 26 | 11/14 | 8/9 | 5/6 | 3/4 |
| C publicado | 152 | 102 | 87 | 51 | 50 | 21/31 | 10/11 | 7/8 | 4/5 |
| V4-Research | 152 | 102 | 87 | 51 | 50 | 21/31 | 10/11 | 7/8 | 4/5 |
| V4-Audited-Window | 152 | 102 | 82 | 47 | 46 | 21/31 | 10/11 | 7/8 | 4/5 |

### Poblaciones y eventos

P es el control integrado contextual, R corresponde a C y V4-Research,
y W a V4-Audited-Window. U es el número de realineaciones distintas
con objetivo por dirección y cierre. No sumar las dos políticas de objetivo.

| Fechas | Ruta | Cruces | Estructura | Confirm. | Arbitrajes pendientes | Resueltas | Pullback | Realin. | U | Geometría | Reservas | Rechazos |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 64 | P | 136 | 87 | 74 | 28 | 46 | 23 | 11/13 | 7/8 | 8/8 | 5/5 | 2/2 |
| 64 | R | 136 | 87 | 74 | 28 | 46 | 45 | 19/27 | 13/19 | 10/10 | 7/7 | 3/3 |
| 64 | W | 136 | 87 | 70 | 27 | 43 | 42 | 19/27 | 13/19 | 10/10 | 7/7 | 3/3 |
| 11 | P | 16 | 15 | 13 | 8 | 5 | 3 | 0/1 | 0/1 | 0/1 | 0/1 | 0/0 |
| 11 | R | 16 | 15 | 13 | 8 | 5 | 5 | 2/4 | 2/4 | 0/1 | 0/1 | 0/0 |
| 11 | W | 16 | 15 | 12 | 8 | 4 | 4 | 2/4 | 2/4 | 0/1 | 0/1 | 0/0 |

Las 152 claves representan 147 combinaciones de dirección y cierre de
cruce. A las 11:30 hay 24 SC y 27 IFVG únicas por candidato. Deduplicar
por identificador de evento deja 40 disparadores (35 y 5). A las 11:00
hay 21 SC y 26 IFVG en 37 eventos (33 y 4). Las confirmaciones compatibles
con SC, IFVG y ambas clases son 56, 61 y 30 en R y 52, 59 y 29 en W.
P y C mantienen las mismas decisiones M5 de R. Hay 49 claves con memoria
reutilizable en ambas ventanas. R registra 287 sustituciones en 70 claves
y W registra 276 en 68. Las inversiones sin orden SC pasan de 42 (41 y 1)
a 38 (37 y 1). Ninguna habilita M1.

### Diferencias entre ventanas

Las horas son de Bogotá. Cada fila identifica un cambio real en la
evidencia de adquisición. Los horarios de la tercera columna solo son
observables en la ventana larga.

| Fecha | Clave | Evento tardío | Efecto de cerrar a las 11:00 |
|---|---|---|---|
| 03/07 | LH y AH | IFVG diagnósticas 11:15 | Dos inversiones menos sin precedencia |
| 09/07 | AH | Seguimiento hasta 11:25 | Expira con revisión de ancla, sin confirmación en ambas |
| 28/07 | LH | Arbitraje pendiente 11:10 | Expira antes del empate |
| 05/08 | LL y AL | SC 11:25 | Dos claves expiran antes del disparador |
| 14/08 | AL | SC 11:00 | El propio límite queda fuera. Realineación a las 11:11 sin objetivo en R |
| 14/09 | AH | IFVG 11:05 | No se llega al disparador ni a su invalidación de las 11:20 |
| 16/10 | AL | IFVG diagnóstica 11:15 | Sin confluencia posterior |
| 21/10 | AH | IFVG diagnóstica 11:05 | Sin confluencia posterior |

También varía el número de penetraciones posteriores de algunas claves.
Ninguna constituye una nueva adquisición. Seis búsquedas quedan pendientes
al último prefijo de W y expiran al corte. En R expiran una búsqueda de
confirmación y dos esperas de realineación. Las reservas son idénticas.
La pérdida del 18 de septiembre se observa al cierre M1 de las 11:00,
después de abrir a las 10:01. No es un cierre forzado.

### Bloqueos materiales y protección

En las dos ventanas hay 48 ausencias de estructura y dos casos sin orden
entre M1 y M5. Entre quienes alcanzan estructura se conservan ocho
colisiones materiales, cuatro tomas opuestas y dos conflictos de orden de
objetivo. Los arbitrajes irresueltos son distintos de los diagnósticos sin
precedencia. En R, de 51 disparadores hay siete invalidaciones de origen,
una toma opuesta, un objetivo alcanzado y dos esperas sin realineación.
En W, de 47 hay seis invalidaciones, una toma opuesta y un objetivo
alcanzado.

R observa 40 realineaciones en 30 eventos distintos. W observa 39 en 29.
Sin objetivo quedan 19/9 claves en R y 18/8 en W. En ambas ventanas
quedan 21/31 alineadas con objetivo (15/23 eventos únicos). **11/20 carecen
de SL estructural activo**. No se sustituye el stop ni se espera una nueva
señal. Las 10/11 geometrías originan 7/8 reservas. Tres reservas de dos
orígenes cada una se rechazan por `ConflictingSetupEvidence`, sin segunda
oportunidad. Ninguna posición incorpora continuación FVG disponible en la
primera realineación. El caso con soporte válido dispone de evidencia
sintética de secuencia, sin validación económica histórica en esta muestra.

### Mes, dirección y liquidez

E indica transición estructural. Confirmaciones y disparadores resueltos
se muestran por ventana R/W. Pull muestra P/R/W. Las columnas siguientes
usan objetivo A/B. Real. cuenta claves alineadas con objetivo, U agrupa por
evento y G cuenta geometrías. Las últimas cuatro columnas son iguales en
C y ambas V4. Las particiones no se suman entre sí. AH y AL corresponden a
Asia, LH y LL a Londres.

| Grupo | Cruces | E | Conf. R/W | Res. R/W | Pull P/R/W | Real. P | G P | Real. V4 | U V4 | Sin SL V4 | G V4 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 07 | 44 | 30 | 21/20 | 13/13 | 6/13/13 | 1/1 | 0/0 | 5/7 | 3/5 | 3/5 | 2/2 |
| 08 | 46 | 33 | 31/28 | 22/19 | 11/22/19 | 6/8 | 4/4 | 8/14 | 5/9 | 4/10 | 4/4 |
| 09 | 16 | 15 | 13/12 | 5/4 | 3/5/4 | 0/1 | 0/1 | 2/4 | 2/4 | 2/3 | 0/1 |
| 10 | 46 | 24 | 22/22 | 11/11 | 6/10/10 | 4/4 | 4/4 | 6/6 | 5/5 | 2/2 | 4/4 |
| Buy | 82 | 55 | 50/47 | 32/29 | 19/32/29 | 6/9 | 5/6 | 13/22 | 9/16 | 5/13 | 8/9 |
| Sell | 70 | 47 | 37/35 | 19/18 | 7/18/17 | 5/5 | 3/3 | 8/9 | 6/7 | 6/7 | 2/2 |
| AH | 31 | 16 | 12/11 | 5/4 | 3/5/4 | 2/2 | 1/1 | 3/3 | 3/3 | 3/3 | 0/0 |
| AL | 37 | 28 | 26/24 | 15/13 | 8/15/13 | 3/4 | 2/2 | 6/9 | 6/9 | 2/5 | 4/4 |
| LH | 39 | 31 | 25/24 | 14/14 | 4/13/13 | 3/3 | 2/2 | 5/6 | 5/6 | 3/4 | 2/2 |
| LL | 45 | 27 | 24/23 | 17/16 | 11/17/16 | 3/5 | 3/4 | 7/13 | 7/13 | 3/8 | 4/5 |

## Economía contrafactual

PF es el factor de beneficio y DD el drawdown máximo de cierres en R.
Todas las posiciones tienen desenlace observado bajo el modelo. Cero
planas y cero incompletas. Sin pérdida no se define PF. Sin operaciones
no se imputa un R de cero. Neto N/D. El denominador de frecuencia incluye
todas las fechas. C/R/W comparten valores por verificación de cada reserva,
apertura, geometría y resultado, sin acumular las tres variantes.

| Días | Ruta | Objetivo | Posiciones | G/P | R bruto | Media R | PF | DD R | R por fecha |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| 64 | P | A | 3 (4,69%) | 3/0 | 1,277466 | 0,425822 | - | 0 | 0,019960 |
| 64 | P | B | 3 (4,69%) | 3/0 | 1,277466 | 0,425822 | - | 0 | 0,019960 |
| 64 | C/R/W | A | 4 (6,25%) | 4/0 | 1,979031 | 0,494758 | - | 0 | 0,030922 |
| 64 | C/R/W | B | 4 (6,25%) | 4/0 | 1,979031 | 0,494758 | - | 0 | 0,030922 |
| 11 | P | A | 0 (0,00%) | 0/0 | - | - | - | - | - |
| 11 | P | B | 1 (9,09%) | 0/1 | -1,000000 | -1,000000 | 0,000000 | 1 | -0,090909 |
| 11 | C/R/W | A | 0 (0,00%) | 0/0 | - | - | - | - | - |
| 11 | C/R/W | B | 1 (9,09%) | 0/1 | -1,000000 | -1,000000 | 0,000000 | 1 | -0,090909 |
| 75 | P | A | 3 (4,00%) | 3/0 | 1,277466 | 0,425822 | - | 0 | 0,017033 |
| 75 | P | B | 4 (5,33%) | 3/1 | 0,277466 | 0,069366 | 1,277466 | 1 | 0,003700 |
| 75 | C/R/W | A | 4 (5,33%) | 4/0 | 1,979031 | 0,494758 | - | 0 | 0,026387 |
| 75 | C/R/W | B | 5 (6,67%) | 4/1 | 0,979031 | 0,195806 | 1,979031 | 1 | 0,013054 |

Con filtro obligatorio previo y consolidación, solo se modeló la compra
conjunta del 29 de octubre (+0,161197 R en cada objetivo). El control de
veto exclusivo a contradicciones conserva la economía de P. No se
reinterpretan aquellas políticas con los resultados actuales.

### Atribución individual

Se indica hora de apertura y R bruto, u hora de la reserva rechazada.
Las fechas de septiembre aplican solo al objetivo B. Las restantes se
repiten en ambos objetivos y se cuentan una vez en cada uno.

| Fecha | Origen | Lado | P | C y ambas V4 | H4 al cruce de V4 |
|---|---|---|---|---|---|
| 29/07 | AL+LL | BUY | — | 10:17 conflicto | Conflicto |
| 12/08 | LH | SELL | — | 10:12 +0,368664 | Contrario |
| 13/08 | AH+LH | SELL | 10:37 conflicto | — | — |
| 24/08 | AL+LL | BUY | 10:10 conflicto | 09:29 conflicto | Cobertura insuficiente |
| 31/08 | LL | BUY | — | 09:56 +0,767606 | Cobertura insuficiente |
| 04/09 | LL | BUY | 11:22 −1,000000 | — | — |
| 18/09 | LL | BUY | — | 10:01 −1,000000 | Conflicto |
| 02/10 | LH | SELL | 10:04 +0,290248 | 09:52 +0,403035 | Indeterminado |
| 07/10 | LL | BUY | 09:33 +0,826021 | — | — |
| 21/10 | AL | BUY | — | 08:58 +0,439726 | Indeterminado |
| 29/10 | AL+LL | BUY | 09:34 +0,161197 | 09:15 conflicto | Favorable |

Frente a P hay 0/0 conservadas, 1/1 sustituidas, 3/4 fechas nuevas y 2/3
descartadas. El 2 de octubre cambia el instante de apertura. El 7 de
octubre y el 4 de septiembre la primera realineación carece de stop. El
29 de octubre el control consolidaba con soporte FVG. En V4, dos referencias
no pueden probar identidad completa a las 09:15. El 29 de julio y el 24
de agosto presentan el mismo impedimento de consolidación. Mantener ese
rechazo impide duplicar operaciones o seleccionar un origen por el resultado.
La pérdida del 4 de septiembre sigue en P. En C y V4 la del 18 corresponde
a otra operación. Frente a C ambas V4 conservan 4/5 posiciones con cero
sustituciones, nuevas o descartadas. La diferencia respecto de P es
+0,701565 R en cada objetivo. No es una estimación fuera de muestra.

## Interpretación y siguiente paso

Los 152 contextos H4 incluyen 25 favorables, 36 contrarios, 39 indeterminados,
31 sin cobertura, 16 conflictivos y 5 con alternativa opuesta. Ninguna
apertura de V4 pasa el filtro H4 obligatorio en su cruce. Una tiene H4
contrario, una carece de cobertura, dos son indeterminadas y la adicional
del objetivo B es conflictiva.

**Toda la economía observada está expuesta a `ScInvalidationUndefined`.**
Las 4/5 operaciones proceden de SC y no se conoce un criterio determinista
validado para demostrar su supervivencia. Ninguna operación IFVG resuelta
permite aislar una parte independiente de esa incertidumbre. No se asignó
una invalidación, se reabrió una oportunidad ni se eligió una política
por su rendimiento. El tamaño de muestra, el reloj condicional y la ausencia
de costes verificables limitan la inferencia.

El candidato está preparado para una evaluación económica independiente
estrictamente contrafactual, sujeta a protocolo previo y autorización
separada. La única implementación siguiente propuesta es congelar ese
protocolo y su ejecutor antes de abrir la muestra independiente. Fijar
W por la autoridad del horario, conservar R como control y declarar
de antemano ambos objetivos, denominadores, censura, límites de inferencia
y atribución separada de SC. La promoción estratégica y operativa queda
bloqueada.

## Validación y reproducción

SHA-256 en UTF-8 LF

- Protocolo `f158f6a70a52699c7c334670d562594966ce95596bc7aa154d7bd032af255c22`.
- Control C `5ee8f96169dc87ae7323a0bbfdc58e7cda45b04e86d305184295b42b43a4c7d7`.
- Integrated V4 `4382b622288a20f8ba59ab307a25898796ed929aaa56953d055b3e6619546eac`.

Cada fecha NDJSON identifica paquete, horizonte, referencias y ambos
recorridos. `candidates` enlaza con `runs[].routes` mediante `key`.
`firstBlocker` identifica el impedimento experimental, separado de los
bloqueos estratégicos y del estado previo al corte. `slot` conserva
reserva, rechazo, evidencia de apertura y desenlace. La última línea
agrega por ventana y objetivo. Las claves completas y sus fuentes
permiten contrastar la [memoria M5](nasdaq-m5-causal-structural-memory-independent-trigger-v1.ndjson)
y las [rutas de C](nasdaq-optional-continuation-causal-m1-v1.ndjson).

Usar los paquetes externos autorizados, SDK .NET 10.0.302 y las
dependencias restauradas. Dejar sin definir las variables de exportación.
`MONEYWAY_V4_EXPORT=1` solo crea un archivo inexistente en la ejecución inicial.

```powershell
$env:DOTNET_PROCESSOR_COUNT='1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT='C:/MoneyWay/session'
$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false --tl:off -v:q
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~NasdaqIntegratedV4Tests|FullyQualifiedName~NasdaqCausalCrossingM5BindingTests|FullyQualifiedName~NasdaqOptionalContinuationTests|FullyQualifiedName~NasdaqH4PolicyComparisonTests|FullyQualifiedName~NasdaqIntegratedCausalLifecycleTests|FullyQualifiedName~NasdaqConvergentSetupReservationTests|FullyQualifiedName~NasdaqM5CausalMemoryTests|FullyQualifiedName~NasdaqSessionAttemptReservation|FullyQualifiedName~NasdaqResearchTradeSimulationTests"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter FullyQualifiedName~OptionalContinuationDevelopment --logger "console;verbosity=detailed"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter FullyQualifiedName~IntegratedV4Development --logger "console;verbosity=detailed"
dotnet test MoneyWay.sln --no-build -m:1 --tl:off
```

Se reprodujo el control C antes de evaluar V4. Las dos ejecuciones de
V4 coincidieron byte a byte en el informe normalizado. Se contrastaron
los 300 resultados por fecha, objetivo y ventana, los niveles de H4 al
cruce y las claves resueltas. En cada bloque se comparó un prefijo con y
sin sufijo. Se volvió a evaluar cada primera reserva de la ventana
auditada al instante de reserva, sin evidencia de apertura. Las pruebas
BUY y SELL cubren aperturas pendientes al límite, gestión posterior,
colisión intraminuto y censura. Se mantienen los casos de cobertura,
vigencia, orden, soporte y protección en la regresión anterior.

La compilación secuencial terminó sin errores ni advertencias. Pasaron
100 pruebas unitarias focalizadas. La regresión completa informó 228
aprobaciones de dominio, 3.539 de aplicación, 1.230 de integración y 45
de backtesting. En total, 5.042 aprobaciones, cero fallos y 17 omisiones
de integración. Una ejecución previa interrumpida por el monitor externo
no se incluye en estos totales. Tras terminar las cuatro suites, la
comprobación externa de frescura volvió a usar el umbral de mercado
abierto durante la pausa y devolvió error. La verificación independiente
del último recibo, su enlace y su evidencia fue satisfactoria. La pausa
no acredita por sí sola continuidad hasta la reapertura.
