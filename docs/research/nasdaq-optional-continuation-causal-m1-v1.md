# Nasdaq · Continuación opcional y progresión causal M1

**El ancla cambia qué oportunidad se observa. La obligatoriedad decide si
la primera oportunidad puede continuar.** El control y la ruta opcional
no conservan ninguna posición idéntica. El efecto económico incluye
sustituciones y pérdidas de oportunidades anteriores.

[Protocolo previo](nasdaq-optional-continuation-causal-m1-v1-protocol.md) ·
[75 fechas y métricas](nasdaq-optional-continuation-causal-m1-v1.ndjson) ·
[Comparador](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqOptionalContinuation.cs) ·
[Pruebas de borde](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqOptionalContinuationTests.cs) ·
[Reproducción](../../tests/integration/MoneyWay.IntegrationTests/NasdaqOptionalContinuationDevelopmentTests.cs)

## Alcance y autoridad

La corrección humana del 13 de octubre en la [sección 13](../strategies/nasdaq/strategy-specification.md)
rige sobre el texto anterior que exigía siempre NQ-FVG-001 y 002. El
[catálogo](../strategies/nasdaq/rule-catalog.md) establece como requisito
de NQ-M1-001 el disparador de Step 4. SC o IFVG debe ser el primero
demostrado tras la toma. Su identidad se conserva. Step 5 puede aportar
otra zona. Step 6 observa retroceso y posterior realineación. Una selección
rechazada, conflictiva, inválida o sin cobertura impide tratar el caso como
ausencia limpia. Los paquetes de barras no contienen juicios humanos de
calidad. Ninguna geometría inferida acredita aprobación humana.

La comparación conserva los detectores y el criterio temporal experimental
más estricto para la zona (no usa una zona simultánea al disparador).
Se apoya en [Optional Path V2](nasdaq-m5-to-m1-optional-fvg-path-v2.md),
`NasdaqOptionalFvgPathResearch`, `NasdaqTriggerAnchoredDownstreamResearch`
y el [contraste de confirmación](nasdaq-fvg-confirmation-comparison-v1.md).
El instrumento es US100, proveedor OANDA Demo MT5. Se mantienen UTC+3
condicional, disponibilidad modelada al cierre y límites Bogotá. Los
resultados pertenecen a Development. No acreditan recepción en vivo,
orden intravela, ejecución, rentabilidad ni admisión canónica.

## Contratos observados

- En A, `NasdaqIntegratedDownstream.Assess` devuelve
  `WaitingForContinuationFvg` con zona nula. `Scan` se ancla a su
  `FormationUtc`. `NasdaqIntegratedEntry` exige la zona y un intento
  iniciado a partir de ella. La comprobación al abrir y el contrato de
  consolidación también presuponen identidad FVG.
- B y C consumen los mismos cortes M1/M5 del control, incluida la evidencia
  incremental, sin usar su clasificación terminal para elegir la señal.
  La primera M1 admisible abre desde la disponibilidad del disparador y
  cierra después. Se distinguen el primer retroceso y el que realmente se
  realinea. Se usa `PullbackRangeReclaim` en ambos. La primera realineación
  cierra la búsqueda aunque falte objetivo, stop o soporte.
- Se verifica el ancla activa tras sustituciones y se sigue la zona original
  de IFVG. SC conserva `ScInvalidationUndefined`. Se detiene el recorrido
  ante contacto del objetivo, toma opuesta, invalidación, inversión de la
  continuación seleccionada o insuficiencia de evidencia. Las colisiones
  materiales no permiten elegir orden. Los eventos futuros del control se
  registran aparte para atribución. No se usan en la decisión.
- B requiere una continuación elegible estrictamente anterior a la primera
  realineación y aún vigente. Puede formarse después de empezar el retroceso.
  C admite ausencia limpia. Ninguna de las primeras realineaciones de estas
  rutas tuvo soporte disponible. El caso con soporte se cubre de forma
  sintética en la evaluación del corte.
- Se calcula SL A y TP B con los componentes estructurales existentes.
  El primer cupo geométrico queda consumido incluso al rechazar B, según
  el contraste previo. Las geometrías de B sin FVG solo cuantifican el
  veto. Se reutilizan `SessionReservation`, `EvaluateLane` y `CheckStop`.
  Al faltar continuación, el adaptador comprueba origen, objetivo, toma
  opuesta, protección y cobertura sin crear una zona ficticia. La reserva
  con soporte mantiene la consolidación existente. Sin identidad completa
  se conserva el conflicto entre orígenes. Se mantiene el retraso de un
  minuto y el horizonte de salida de cada control.

## Resultados emparejados

Se verificaron 64 fechas originales y 11 de septiembre, incluidas las
sesiones sin cruce. De 152 claves hubo 87 confirmaciones compatibles,
36 arbitrajes pendientes y 51 primeros disparadores únicos (24 SC, 27
IFVG). En 43 de las 51 claves hubo al menos una revisión del ancla. Las
42 inversiones diagnósticas sin precedencia siguen fuera de progresión.

Cada pareja indica objetivo de sesión A / B. Se distingue la primera
geometría M1 observable de la realineación con objetivo establecido.
Único agrupa por dirección y cierre UTC. Una misma señal puede pertenecer
a más de una referencia.

| Medida | A · zona obligatoria | B · disparador y zona obligatoria | C · disparador y zona opcional |
|---|---:|---:|---:|
| Candidatos | 51 | 51 | 51 |
| Pullback | 26 | 50 | 50 |
| Realineación con objetivo | 11/14 | 21/31 | 21/31 |
| Eventos únicos con objetivo | 7/9 | 15/23 | 15/23 |
| Mediana desde disparador, min | 37/34 | 7/6 | 7/6 |
| Media desde disparador, min | 38,91/38,71 | 9/7,87 | 9/7,87 |
| Rango en minutos | 18–61 / 18–66 | 2–37 / 2–37 | 2–37 / 2–37 |
| Geometría completa antes del veto | 8/9 | 10/11 | 10/11 |
| Geometría que satisface la política FVG | 8/9 | 0/0 | 10/11 |
| Reservas | 5/6 | 7/8 | 7/8 |
| Rechazos | 2/2 | 7/8 | 3/3 |
| Posiciones | 3/4 | 0/0 | 4/5 |

En B y C hay 40 realineaciones observables en 30 eventos distintos.
Falta objetivo en 19/9 claves y SL activo en otras 11/20. De las once
sin realineación, siete pierden la IFVG original, una consume el objetivo,
una registra una toma opuesta y dos esperan al corte. Para las 30 claves
donde A registra FVG, el primer recorrido desde el disparador ya se había
detenido o decidido antes de esa formación. No es válido añadir la zona
a la primera decisión ni reintentar con otra realineación.

### Atribución de las 21 claves sin continuación en A

Horas Bogotá. El disparador coincide con su disponibilidad declarada y
primer corte evaluable. Pull indica apertura y primer cierre del retroceso.
M1 es la primera realineación observable desde el disparador, incluso sin
objetivo. Fin indica invalidación del origen IFVG salvo el 21 de julio,
cuando se consume el objetivo. Un guion en Fin indica espera de FVG en A.
Las últimas dos columnas describen el primer bloqueo o SL / TP de C por
objetivo de sesión. B comparte la observación M1, sin soporte para habilitar
una apertura. El detalle por clave del archivo NDJSON incluye el estado del
objetivo, contacto, SL y TP parciales, orígenes y desenlace de cada reserva.

| Clave | Disparador | Pull | M1 | Fin | Obj. A | Obj. B |
|---|---|---|---|---|---|---|
| 07/07 AL | IFVG 08:45 | 08:45 / 08:46 | - | 08:50 | Invalidada | Invalidada |
| 15/07 AL | IFVG 10:10 | 10:10 / 10:11 | - | 10:15 | Invalidada | Invalidada |
| 15/07 LL | IFVG 09:05 | 09:05 / 09:06 | 09:07 | 09:20 | Sin objetivo | Sin SL |
| 21/07 LH | IFVG 08:55 | 08:57 / 08:58 | - | 09:06 | Consumido | Consumido |
| 29/07 AL | SC 10:05 | 10:05 / 10:06 | 10:17 | - | 27432.5 / 27536.5 | 27432.5 / 27536.5 |
| 29/07 LL | SC 10:05 | 10:05 / 10:06 | 10:17 | - | 27432.5 / 27536.5 | 27432.5 / 27536.5 |
| 30/07 LH | IFVG 09:10 | 09:11 / 09:12 | - | 09:25 | Invalidada | Invalidada |
| 03/08 AH | IFVG 10:30 | 10:30 / 10:31 | 10:38 | 10:45 | Sin objetivo | Sin objetivo |
| 03/08 LH | IFVG 10:30 | 10:30 / 10:31 | 10:38 | 10:45 | Sin objetivo | Sin objetivo |
| 05/08 AL | SC 11:25 | 11:27 / 11:28 | - | - | Espera | Espera |
| 05/08 LL | SC 11:25 | 11:27 / 11:28 | - | - | Espera | Espera |
| 06/08 LH | IFVG 09:30 | 09:30 / 09:31 | - | 09:35 | Invalidada | Invalidada |
| 12/08 LH | SC 10:05 | 10:05 / 10:06 | 10:11 | - | 29841.4 / 29752.3 | 29841.4 / 29752.3 |
| 17/08 AL | IFVG 08:50 | 08:50 / 08:51 | 08:52 | 09:05 | Sin objetivo | Sin SL |
| 17/08 LL | IFVG 08:50 | 08:50 / 08:51 | 08:52 | 09:05 | Sin objetivo | Sin SL |
| 27/08 LL | IFVG 08:45 | 08:46 / 08:47 | - | 08:50 | Invalidada | Invalidada |
| 14/09 AH | IFVG 11:05 | 11:05 / 11:06 | - | 11:20 | Invalidada | Invalidada |
| 21/09 LH | IFVG 09:45 | 09:46 / 09:47 | 09:54 | 09:55 | Sin SL | Sin SL |
| 15/10 LH | IFVG 10:30 | 10:32 / 10:33 | 10:34 | 11:00 | Sin objetivo | Sin objetivo |
| 23/10 LH | IFVG 10:05 | 10:05 / 10:06 | 10:10 | 10:35 | Sin objetivo | Sin objetivo |
| 28/10 AL | IFVG 09:05 | 09:05 / 09:06 | - | 09:10 | Invalidada | Invalidada |

De las 15 invalidaciones, ocho tienen realineación anterior y siete se
detienen antes de ella. De esas ocho, solo 1/4 tienen objetivo establecido
y todas las que lo tienen carecen de stop activo. Ninguna permite entrada.
El objetivo consumido del 21 de julio tampoco. De las cinco esperas, dos
no se realinean y tres alcanzan geometría. El 29 de julio hay dos
orígenes sin identidad consolidable bajo el contrato actual. El 12 de
agosto queda una venta individual en C.

En las 51 claves, 25 realineaciones anteceden a un evento de cancelación
o inversión posterior en A. De ellas 11/20 tienen objetivo y 4/5 geometría.
Dos geometrías corresponden al mismo conflicto del 29 de octubre. Se abren
2/3 posiciones en C dentro de ese subconjunto. La inversión de una zona
que aún no existía en la decisión de C carece de efecto retroactivo.

### Desglose del recorrido

P cuenta claves con retroceso, R realineaciones con objetivo, U eventos
únicos y G geometrías antes de aplicar el veto de B. Cada bloque agrupa las
mismas 51 claves por mes, lado o referencia. AH y AL son los extremos de
Asia, LH y LL los de Londres. No sumar U entre referencias.

| Grupo | Claves | A P | A R | A U | A G | B/C P | B/C R | B/C U | B/C G |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 07 | 13 | 6 | 1/1 | 1/1 | 0/0 | 13 | 5/7 | 3/5 | 2/2 |
| 08 | 22 | 11 | 6/8 | 3/4 | 4/4 | 22 | 8/14 | 5/9 | 4/4 |
| 09 | 5 | 3 | 0/1 | 0/1 | 0/1 | 5 | 2/4 | 2/4 | 0/1 |
| 10 | 11 | 6 | 4/4 | 3/3 | 4/4 | 10 | 6/6 | 5/5 | 4/4 |
| Buy | 32 | 19 | 6/9 | 4/6 | 5/6 | 32 | 13/22 | 9/16 | 8/9 |
| Sell | 19 | 7 | 5/5 | 3/3 | 3/3 | 18 | 8/9 | 6/7 | 2/2 |
| AH | 5 | 3 | 2/2 | 2/2 | 1/1 | 5 | 3/3 | 3/3 | 0/0 |
| AL | 15 | 8 | 3/4 | 3/4 | 2/2 | 15 | 6/9 | 6/9 | 4/4 |
| LH | 14 | 4 | 3/3 | 3/3 | 2/2 | 13 | 5/6 | 5/6 | 2/2 |
| LL | 17 | 11 | 3/5 | 3/5 | 3/4 | 17 | 7/13 | 7/13 | 4/5 |

## Economía por 75 fechas

Las tres posiciones del control con objetivo A, y las cuatro con objetivo
B, tienen FVG. En C las cuatro o cinco posiciones carecen de soporte en el
corte de decisión. B no abre posiciones. Sin costes verificables, sin
cálculo neto y sin asignar cero a operaciones inexistentes. PF carece de
denominador sin pérdidas. DD usa cierres. Los dos objetivos son escenarios
alternativos sobre la misma población.

| Ruta | Objetivo | Ganadas/perdidas | Planas/incompletas | R bruto | R por fecha | Expectativa R | PF | DD R |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| A | A | 3/0 | 0/0 | +1,277466 | 0,017033 | 0,425822 | — | 0 |
| A | B | 3/1 | 0/0 | +0,277466 | 0,003700 | 0,069366 | 1,277466 | 1 |
| B | A o B | 0/0 | 0/0 | — | — | — | — | — |
| C | A | 4/0 | 0/0 | +1,979031 | 0,026387 | 0,494758 | — | 0 |
| C | B | 4/1 | 0/0 | +0,979031 | 0,013054 | 0,195806 | 1,979031 | 1 |

### Comparación por fecha y procedencia

Se muestra hora de entrada y R bruto, u hora del rechazo. El 4 y el 18
de septiembre solo tienen reserva con objetivo B. El resto aplica a ambos
objetivos. Para la hipótesis B se mantienen los tres conflictos de C. Las
otras 4/5 reservas de B se rechazan por ausencia de FVG anterior.

| Día | Referencia | Lado | A | C |
|---|---|---|---|---|
| 29/07 | AL+LL | Buy | — | 10:17 conflicto |
| 12/08 | LH | Sell | — | 10:12 +0,368664 |
| 13/08 | AH+LH | Sell | 10:37 conflicto | — |
| 24/08 | AL+LL | Buy | 10:10 conflicto | 09:29 conflicto |
| 31/08 | LL | Buy | — | 09:56 +0,767606 |
| 04/09 | LL | Buy | 11:22 -1,000000 | — |
| 18/09 | LL | Buy | — | 10:01 -1,000000 |
| 02/10 | LH | Sell | 10:04 +0,290248 | 09:52 +0,403035 |
| 07/10 | LL | Buy | 09:33 +0,826021 | — |
| 21/10 | AL | Buy | — | 08:58 +0,439726 |
| 29/10 | AL+LL | Buy | 09:34 +0,161197 | 09:15 conflicto |

Respecto de A, B descarta 3/4 posiciones y C conserva cero idénticas,
sustituye una, descarta 2/3 e incorpora 3/4 fechas nuevas. La sustitución
del 2 de octubre adelanta la venta doce minutos. El 7 de octubre no hay
SL a las 08:57. El 29 de octubre las dos referencias de las 09:15 no
pueden probar la identidad de continuación que permitía consolidar a las
09:33 en A. No se atribuye una ganancia a ese conflicto. El 4 de septiembre
se conserva la pérdida de A. En C la primera realineación fue a las 10:29,
sin SL. El 18 de septiembre aparece otra pérdida, en una fecha distinta.
Todas las aperturas de C proceden de SC, con vigencia estructural aún
sujeta a validación humana. El incremento observado es +0,701565 R en
ambos escenarios, con muestra pequeña y composición diferente.

### Frontera de las 11:00

A partir de las 11:00 y antes de las 11:30 hubo cuatro disparadores únicos
del universo común. En A se observan seis continuaciones y cinco retrocesos
en el tramo. Solo el objetivo B tiene allí una decisión con geometría y una
entrada, el 4 de septiembre a las 11:21 y 11:22. La SC fue a las 10:15 y
el FVG a las 11:15. En B y C hay cuatro retrocesos tardíos. El 14 de
agosto la realineación de las 11:11 carece de objetivo. El 14 de septiembre
la IFVG se invalida a las 11:20. Dos claves del 5 de agosto esperan a las
11:29. Ninguna reserva o apertura de B o C cae en este tramo. Una posición
previa conserva su horizonte original, incluso al cruzar las 11:00.

## Decisión

Proponer C como candidata para Integrated V4 por fidelidad a la corrección
humana y por el orden causal. La comparación demuestra el efecto del cambio
de ancla bajo requisito fijo (A frente a B) y del veto bajo ancla fija
(B frente a C). No identifica el efecto de una cuarta combinación sin
evaluar. La propuesta debe mantener los bloqueos materiales, la abstención
en convergencias no demostradas, la primera reserva, H4 contextual y los
dos objetivos. Conservar el contraste con A y distinguir los horarios antes
de cualquier promoción. No se modificaron estrategias ni se autorizó operar.

## Reproducción y controles

El NDJSON usa UTC para los instantes. Cada fecha contiene dos bloques
`runs`, uno por objetivo. Las 152 identidades enlazan a la [evidencia M5](nasdaq-m5-causal-structural-memory-independent-trigger-v1.ndjson).
`routes[].a` reproduce el control. `triggerAnchored` es el recorrido común
a B y C hasta la geometría, con el veto individual en `routes[].b`.
Los objetos `a`, `b` y `c` de la sesión indican el resultado de la
reserva. `contact` y `cancellation` son datos de atribución del recorrido
completo, excluidos del nuevo cálculo de entrada. La última línea agrupa
objetivo/hipótesis. Se conservan los precios originales sin redondear en
el cálculo.

SHA-256 de UTF-8 LF

- Protocolo `cacb2d1ef9c2aa40b8ad0741a638a1dc4f6b4be2aeb1a190f9e7e77e702cf066`.
- Comparación `5ee8f96169dc87ae7323a0bbfdc58e7cda45b04e86d305184295b42b43a4c7d7`.

Utilizar los paquetes externos del [control extendido](nasdaq-extended-development-h4-policy-replication-v1.md),
con SDK .NET 10.0.302 y dependencias restauradas. Dejar sin definir
`MONEYWAY_CONTINUATION_EXPORT`. La exportación inicial con valor 1 solo
puede crear un archivo inexistente.

```powershell
$env:DOTNET_PROCESSOR_COUNT='1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT='C:/MoneyWay/session'
$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false --tl:off -v:q
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~NasdaqOptionalContinuationTests|FullyQualifiedName~NasdaqIntegratedCausalLifecycleTests|FullyQualifiedName~NasdaqConvergentSetupReservationTests|FullyQualifiedName~NasdaqM5CausalMemoryTests|FullyQualifiedName~NasdaqSessionAttemptReservation|FullyQualifiedName~NasdaqResearchTradeSimulationTests"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter FullyQualifiedName~OptionalContinuationDevelopment --logger "console;verbosity=detailed"
dotnet test MoneyWay.sln --no-build -m:1 --tl:off
```

Las dos evaluaciones focalizadas dieron el mismo sello. Se cotejaron las
150 descripciones del control y sus hitos por candidato, las 450
combinaciones de fecha, objetivo y ruta, el corte sin sufijo y la reserva
sin velas de salida. Las guardas adicionales de regresión comprueban el
rechazo de anclas ausentes, confirmaciones tardías y arbitraje no resuelto.

La compilación secuencial terminó sin errores ni advertencias. Pasaron
75 pruebas unitarias focalizadas. La regresión completa terminó con 5.036
aprobaciones (228 de dominio, 3.534 de aplicación, 1.229 de integración
y 45 de backtesting), 17 omisiones de integración y cero fallos.
