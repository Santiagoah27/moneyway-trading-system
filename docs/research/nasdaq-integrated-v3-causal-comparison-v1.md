# Nasdaq Integrated V3 · comparación causal experimental V1

**Resultado técnico reproducible. Evidencia económica insuficiente.** En las dos
configuraciones de Integrated V2, el filtro F descarta las dos posiciones modeladas
del control, ambas ganadoras, y no evita ninguna pérdida observada. De las 136
claves, 25 superan H4 y dos alcanzan geometría en la misma fecha. Compiten por
una reserva que el simulador rechaza. La rama filtrada carece de operaciones
para estimar expectativa o drawdown. Se desaconseja promover el filtro o abrir
una validación independiente con este candidato.

`EXP-NQ-INTEGRATED-V3-CAUSAL-COMPARISON-V1` · estado `candidate` · Development
US100 · 21 de diciembre de 2026 · base dev `732ace01e6c632171d7c4b2308bcaf36ea1492d4`.

[Protocolo congelado](nasdaq-integrated-v3-causal-comparison-v1-protocol.md) ·
[Decisiones y métricas reproducibles](nasdaq-integrated-v3-causal-comparison-v1.ndjson) ·
[Control V2](nasdaq-integrated-development-v2.ndjson) ·
[Implementación](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqIntegratedComparisonV3.cs).

## Autoridad y alcance

La [especificación auditada](../strategies/nasdaq/strategy-specification.md)
§§ 6–18 y ADR 0020–0024 respaldan distinguir giro, pertenencia, ruptura por
cierre corporal, ancla de protección y pérdida de vigencia. El detector automático
del grupo y la priorización entre perfiles siguen siendo experimentales.
La [investigación de membresía](nasdaq-h4-causal-structural-turn-membership-v1.md)
explica los límites de transferencia y la distinción entre lo confirmado y las
hipótesis de MoneyWay. Esta tarea bajo ADR 0027–0030 mantiene el modelo temporal
de Development y deja intacta la admisión prospectiva. La autorización del
propietario cubre la comparación. No se modifica ningún hecho del mentor.

### Auditoría de la integración real

| Capa | Comportamiento efectivo en el control | Límite |
|---|---|---|
| Datos | `CanonicalMultiTimeframeReplayCursor` fusiona cierres H4/H1/M5/M1. `ExecuteCanonical` y `NasdaqIntegratedLifecycleEvidence.FromDevelopment` suministran prefijos visibles. | El uso del cursor canónico no autentica el reloj nominal ni abre admisión estratégica. |
| H4 | `NasdaqIntegratedCausalLifecycle` calcula preparación, ventana y episodio del [contexto anterior](nasdaq-causal-h4-directional-compatibility-v1.md). Registra incompatibilidades y siempre `H4/HumanDirectionRequired`. | Estos bloqueos impiden interpretar la traza como autorización. El recorrido documental contrafactual continúa. `DocumentaryReady` depende de la confirmación y del arbitraje, sin filtrar por el nuevo F. |
| Liquidez y estructura | [Cruce observable](nasdaq-observable-liquidity-crossing-v1.md), [vínculo M5](nasdaq-causal-crossing-m5-binding-v1.md), [seguimiento](nasdaq-causal-crossing-confirmation-follow-up-v1.md) y [vigencia](nasdaq-causal-candidate-validity-anchor-replacement-v1.md). Primer cruce demostrado por referencia, disponibilidad estructural B, sustituciones originales. | Los excesos previos por sí solos no son tomas válidas. Mantener el orden incierto y las cancelaciones. |
| Disparador | Comparación SC/IFVG del lifecycle, una sola afirmación compatible y arbitraje resuelto para continuar. | El [estudio de ramas simultáneas](nasdaq-arbitration-resolution-v1.md) sigue en Research. SC conserva `ScInvalidationUndefined` e IFVG depende de su origen. |
| Objetivo y continuación | `NasdaqIntegratedExperimentV2` reproduce selección de objetivo, veto por contacto, [FVG, retroceso y realineación](nasdaq-integrated-causal-downstream-fvg-m1-v1.md) con PullbackRangeReclaim. | No se habilitan nuevos intentos tras una invalidación ni se elige otra señal por el desenlace. |
| Entrada | [Geometría documental](nasdaq-integrated-causal-entry-structural-protection-v1.md), SL estructural A y TP B con las mismas referencias, empates e invalidaciones. | Una geometría no equivale a posición. Contrato V2 [predeclarado](nasdaq-integrated-development-v2-protocol.md). |
| Simulación | [Reserva y desenlace](nasdaq-integrated-causal-trade-outcome-v1.md) mediante `NasdaqIntegratedTradeOutcome.Evaluate`. Una reserva cronológica, espera de un minuto, validación y salida según evidencia M1. | Sin reentrada después del rechazo ni prioridad inventada en una colisión. |
| Investigación reciente | [Vigencia](nasdaq-h4-scenario-structural-validity-v1.md), [linaje](nasdaq-h4-structural-reference-lineage-v1.md) y membresía se ejecutan en la capa nueva. | No son parte del V2 congelado, del lifecycle desplegado ni de una estrategia ACTIVE. No se modificaron esos sistemas. |

## Contrato A/B/C

Se conservan como estratos independientes **V2 sesión A** (antiguo brazo B)
y **V2 sesión B** (antiguo brazo C), ambos con TP B y SL A. El antiguo brazo A
es Integrated V1 y se conserva en su regresión. No se mezclan brazos ni se
cuentan las mismas operaciones dos veces.

- **A, control.** Proyección completa del archivo de V2 fijada por SHA-256.
  Conserva cronología de objetivos, sustituciones, disponibilidad, obstáculos,
  transición, reserva, desenlace y excursión.
- **B, diagnóstico.** Reconstrucción desde las velas autorizadas con el motor
  V2 sin cambios. Se adjuntan a la sesión la preparación sin sonda, los giros D,
  referencias E, relaciones F y diagnósticos por corte. Se serializa la
  proyección V2 con su codificación original y se exige igualdad exacta de cada
  brazo y fecha. **128 de 128 proyecciones idénticas**, incluidos valores nulos,
  rechazos y resultados. Se comparte la representación `ab` para ambas ramas.
- **C, filtro.** Se congelan las decisiones por primera disponibilidad del
  cruce antes de ejecutar la simulación de control. El cruce es la primera
  dirección de sonda observable que admite el contrato. Este momento del filtro
  es una hipótesis MoneyWay. Solo el soporte explícito de F en episodio sin
  alternativa opuesta material permite seguir el recorrido experimental.
  Se conserva el lado bruto incluso ante un veto. Falta de cobertura, conflicto,
  indeterminación, contradicción y ambigüedad tienen razones distintas.

`Freeze` lee únicamente la primera aparición de cada identidad en el prefijo
canónico. La puerta no recibe operaciones ni precios posteriores. Una alternativa
material requiere F de un solo lado y al menos una ruta contraria múltiple o de
orden insuficiente sin pérdida corporal visible. Un mero extremo sin ruta no
activa ese veto. Los cortes de confirmación, FVG, retroceso, realineación,
decisión, reserva, primera evidencia de apertura y salida son diagnósticos.
Una nueva observación nunca reabre una decisión terminal.

Hasta la reserva, las rutas se calculan por clave sobre el mismo mercado.
`Select` conserva íntegramente las rutas admitidas y mantiene en A/B las demás.
Un cruce filtrado sigue siendo un hecho observable para la invalidación de
otro candidato. No se elimina de la serie ni del prefijo compartido. C vuelve
a evaluar la reserva y el simulador con todos sus competidores supervivientes.
En esta muestra ninguna reserva cambió de titular. Para cada clave retenida se
comprueban todos los campos previos a la reserva. Los resultados de A/B no se
importan a la simulación C. En las tres ramas permanecen denegadas ejecución,
autorización estratégica y admisión canónica.

## Inventario, tiempo y trazas

Se conservaron las 64 sesiones Development con los doce pares de hashes
originales y metadatos, 136 identidades en 63 fechas y el 20 de agosto sin
candidato. Las 64 fechas satisfacen 15 H1, 114 M5 y 570 M1 en UTC+3 nominal.
Los controles UTC+0 y UTC+2 fallan el mínimo H1 en las 64. Los datos al cierre
son condicionales. El historial no autentica recepción ni disponibilidad real.
Preparación 08:00, ventana experimental [08:30,11:30) Bogotá, 210 prefijos y
209 pasos. El primer cierre M1 elegible es 08:31. Se preserva la frontera
humana de las 11:00. El horizonte posterior de cada fecha es el congelado.

El archivo NDJSON contiene 64 líneas de fecha y una línea de resumen.
`day`, `datasetId`, `hash` y `horizon` identifican la población. Para una clave
de `gates`, usar `cross.closeUtc` en `contexts` y el índice `link` de cada giro.
Los índices locales de velas remiten a `sources` y sus identidades nominales.
La [traza H4 fijada](nasdaq-h4-causal-structural-turn-membership-v1.ndjson)
aporta OHLC y perfiles completos. En cada giro se separan pivote, disponibilidad,
pertenencia, cronología, referencias corporales, anclas, pérdidas y alternativas.
En estas fechas todos los hitos observados de una sesión comparten cierre H4.
Se vuelven a consultar los prefijos al tiempo de cada hito.

`arms[].configuration` usa el nombre original de V2. Consultar `ab.rows` y
`c.rows` para rutas ejecutadas, `pairs` para terminales y tiempos por clave,
`firstDivergenceUtc` y `firstReasons` para la primera separación del día.
Los diagnósticos posteriores marcados AB de una ruta detenida son estrictamente
contrafactuales para C. `tradeChange` compara identidad, instante, precio y
protección. Se conservaron los 385 cortes H4 previos en la verificación,
incluyendo preparación sin sonda. Los cortes adicionales se registran únicamente
cuando existen. Un campo de contacto posterior no interviene en decisiones
anteriores. Ningún dato del holdout, diciembre o replay no validado alimentó
la comparación.

## Embudo comparativo

H4 cubre 51 de 64 fechas y 109 de 136 claves. La compatibilidad bruta de F
es 28 compatibles, 38 contradictorias, 31 indeterminadas, 12 conflictivas y
27 sin cobertura. De las cinco alternativas opuestas, tres proceden del grupo
compatible y dos del contradictorio. La regla de prioridad evita doble conteo.

| Decisión al cruce | Claves | % de 136 | Fechas con el motivo |
|---|---:|---:|---:|
| Supera H4 | 25 | 18,38 | 16 |
| Dirección contraria | 36 | 26,47 | 22 |
| Indeterminación | 31 | 22,79 | 14 |
| Conflicto | 12 | 8,82 | 5 |
| Sin cobertura | 27 | 19,85 | 13 |
| Alternativa opuesta irresuelta | 5 | 3,68 | 4 |

C modifica la primera decisión documental de 111 claves en 58 fechas por
configuración. En 47 fechas con cruces no pasa ninguna clave. En 11 pasan
algunas y se detienen otras. En cinco fechas pasan todas las claves y en una
no hay cruce. Se conservan las 64 fechas. Ambos controles mantienen 62 fechas
sin posición, C tiene 64. Los controles tienen abstención estratégica en
todas por las guardas transversales, incluso cuando existe posición modelada.

### Volumen y pérdida marginal

Cada celda contiene claves restantes y fechas distintas. La columna de pérdida
indica cuántas claves se quedan en el escalón y el porcentaje del volumen
inmediatamente anterior. La primera pareja de columnas de control se aplica a
A y B, que coinciden. Las dos variantes de C coinciden en el embudo.

| Escalón alcanzado | A/B sesión A | Pérdida | A/B sesión B | Pérdida | C ambas | Pérdida |
|---|---:|---:|---:|---:|---:|---:|
| Cruce demostrado | 136 / 63 | — | 136 / 63 | — | 136 / 63 | — |
| Continúa después de H4 | 136 / 63 | 0 | 136 / 63 | 0 | 25 / 16 | 111 (81,62 %) |
| Estructura M5 disponible | 87 / 49 | 49 (36,03 %) | 87 / 49 | 49 (36,03 %) | 20 / 15 | 5 (20 %) |
| Confirmación M5 | 74 / 46 | 13 (14,94 %) | 74 / 46 | 13 (14,94 %) | 17 / 13 | 3 (15 %) |
| Arbitraje único | 46 / 32 | 28 (37,84 %) | 46 / 32 | 28 (37,84 %) | 12 / 9 | 5 (29,41 %) |
| FVG de continuación | 27 / 18 | 19 (41,30 %) | 27 / 18 | 19 (41,30 %) | 4 / 3 | 8 (66,67 %) |
| Retroceso | 23 / 16 | 4 (14,81 %) | 23 / 16 | 4 (14,81 %) | 4 / 3 | 0 |
| Realineación M1 | 11 / 7 | 12 (52,17 %) | 13 / 8 | 10 (43,48 %) | 2 / 1 | 2 (50 %) |
| Geometría | 8 / 5 | 3 (27,27 %) | 8 / 5 | 5 (38,46 %) | 2 / 1 | 0 |

La unidad cambia a sesiones en la reserva. Las ocho geometrías del control
convergen en cinco reservas. Tres son rechazadas (60 %). Las dos geometrías C
convergen en una reserva rechazada (100 %). A/B abren y resuelven dos posiciones.
C no abre ninguna. La reducción de claves por agrupación no es una pérdida de
operaciones independientes.

### Motivos terminales por tramo

| Tramo | A/B | C |
|---|---|---|
| Antes de estructura | 47 sin disponibilidad estructural y dos sin orden | Cinco sin disponibilidad |
| Antes de confirmación | Seis eventos simultáneos, cuatro tomas opuestas, dos órdenes de objetivo irresueltos y una espera | Un evento simultáneo, una toma opuesta y un orden de objetivo irresuelto |
| Arbitraje | 28 sin resolver. Quedan 24 IFVG y 22 SC | Cinco sin resolver. Quedan ocho IFVG y cuatro SC |
| Antes de FVG | 13 contextos invalidados, cinco esperas y un objetivo alcanzado | Seis contextos invalidados y dos esperas |
| Antes de retroceso | Tres tomas opuestas y un objetivo alcanzado | Ninguno |
| Antes de realineación | Cuatro sin objetivo, tres inversiones, dos objetivos alcanzados y un contexto invalidado. Sesión A añade dos tomas opuestas | Un objetivo ausente y una inversión |
| Antes de geometría | Faltan tres SL activos en sesión A y cinco en sesión B | Ninguno |
| Tras reserva | Tres conflictos de identidad | Un conflicto de identidad |

H4 es el bloqueo de mayor volumen en C. Dentro de los supervivientes, el
mayor descenso por cantidad de claves sucede entre arbitraje y FVG. El límite
inmediato para **abrir** en la única fecha con geometría es la identidad
de la reserva. Son problemas diferentes. Los cambios de porcentaje entre
poblaciones filtradas no implican que haya mejorado una regla downstream.

### Minutos desde la disponibilidad del cruce

Mediana entre quienes llegan, con mínimo y máximo entre paréntesis.
La reserva coincide con la geometría en estas claves.

| Hito | A/B sesión A | A/B sesión B | C ambas |
|---|---:|---:|---:|
| Confirmación | 29 (1–92) | 29 (1–92) | 26 (3–91) |
| Confirmación con arbitraje único | 38 (6–91) | 38 (6–91) | 40 (12–91) |
| FVG | 76 (45–135) | 76 (45–135) | 66,5 (51–113) |
| Retroceso | 79 (46–137) | 79 (46–137) | 68,5 (52–117) |
| Realineación | 79 (54–125) | 74 (54–125) | 60 (59–61) |
| Geometría | 88,5 (54–125) | 88,5 (54–125) | 60 (59–61) |

## Contabilidad económica emparejada

Cada columna representa **una** configuración por separado. Ambas selecciones
de objetivo producen las mismas dos operaciones en A/B y ninguna en C.

| Métrica | A y B, cada una | C |
|---|---:|---:|
| Sesiones | 64 | 64 |
| Posiciones / resueltas / incompletas | 2 / 2 / 0 | 0 / 0 / 0 |
| Ganadoras / perdedoras / equilibrio | 2 / 0 / 0 | 0 / 0 / 0 |
| Frecuencia sobre 64 | 3,125 % | 0 % |
| Acierto entre cierres | 100 % (2/2) | N/A |
| R bruto total | +1,116269 | N/A |
| Esperanza empírica o media por cierre | +0,558134 | N/A |
| Mediana | +0,558134 | N/A |
| Ganancia media | +0,558134 | N/A |
| Pérdida media | N/A | N/A |
| Profit Factor | N/A | N/A |
| Drawdown máximo sobre cierres | 0 R | N/A |
| R observado / 64 fechas | +0,017442 | N/A |
| Neto | No disponible | No disponible |

Se calcula la esperanza como media aritmética de cierres resueltos y el
drawdown como caída máxima desde el máximo previo de R acumulado, empezando
en cero. El control no tiene pérdidas para calcular el factor de beneficio.
El drawdown nulo sobre dos cierres ganadores no mide la excursión intrabar.
La frecuencia usa sesiones como denominador, por lo que sí es cero en C.
No se imputa 0 R a una abstención, rechazo o desenlace desconocido.
No hay modelo verificable de costes, spread, comisión o deslizamiento.
La señal documental, la apertura modelada y el cierre que permite observarla
son hechos distintos. No hay cotización ejecutable ni orden intrabar inferido.

### Distribución mensual

| Mes | Fechas / H4 completas | Cruces | Superan H4 / fechas | Geometrías A/B → C | Operaciones A/B → C | R bruto A/B → C |
|---|---:|---:|---:|---:|---:|---:|
| Julio | 21 / 17 | 44 | 4 / 3 | 0 → 0 | 0 → 0 | N/A → N/A |
| Agosto | 21 / 16 | 46 | 11 / 7 | 4 → 0 | 0 → 0 | N/A → N/A |
| Octubre | 22 / 18 | 46 | 10 / 6 | 4 → 2 | 2 → 0 | +1,116269 → N/A |

Octubre tiene frecuencia de control 2/22 (9,09 %) y +0,050739 R bruto por
fecha de muestra. Los otros dos meses no tienen cierres. La última línea del
archivo reproduce todas las métricas mensuales sin anualización.

### Atribución por fecha de reserva

Horas Bogotá. Los precios de señal y apertura son distintos.

| Fecha | Claves y hora de reserva A/B | Señal / SL / TP | A/B | C |
|---|---|---|---|---|
| 13 ago | LH y AH 10:37 | 30056,2 / 30146,1 / 29778,8 | Conflicto de identidades | Ambas contrarias, sin reserva |
| 24 ago | AL y LL 10:10 | 28993,3 / 28886,8 / 29042,9 | Conflicto de identidades | Sin cobertura para ambas |
| 2 oct | LH 10:03 | 30926,7 / 31049,3 / 30882,6 | SELL 30920,1 a las 10:04, TP observable 10:09, +0,290248 R | Indeterminada desde 08:44 |
| 7 oct | LL 09:32 | 31047,2 / 30976,6 / 31097,3 | BUY 31042,7 a las 09:33, TP observable 10:36, +0,826021 R | Alternativa opuesta desde 08:38 |
| 29 oct | LL y AL 09:33 | 29466,4 / 29364,6 / 29484,9 | Conflicto de identidades | Mismo rechazo |

Balance por configuración de 62 fechas sin posición en ambas, dos operaciones
descartadas, cero retenidas o nuevas, cero pérdidas evitadas y cero resultados
abiertos. Las ganancias excluidas suman **1,116269 R**. La contribución firmada
de retirar esas operaciones es **−1,116269 R** y la frecuencia cae 3,125 puntos
porcentuales. El retorno, la expectativa y el drawdown de una serie vacía no
permiten calcular diferencias de esas métricas entre carteras. No hay evidencia
de ventaja informativa ni reducción estimable del riesgo. Los dos cierres
dependen de SC sin vigencia determinada y sin autorización H4 humana. Los dos
casos se concentran en octubre y uno explica aproximadamente el 74 % del R.

## Casos obligatorios

### 2 de octubre

La clave SELL `20261002/LH/M1/1790959380` se conoce a las 08:44 Bogotá.
A0/A/B/C del estudio H4 previo conservan BUY contrario. E/F son indeterminados.
El mínimo 30304,1 y la protección adicional 30279,7 siguen documentados como
geometría BUY. Se perdió la protección 30409,2. El cierre 30792,4 de las 04:00
ya había superado el borde corporal 30756,5. El de las 08:00, 30944,8 sobre
30922,2, acredita el evento geométrico posterior. No se le atribuye de nuevo
la primera ruptura corporal. No se demuestra una estructura SELL independiente.

C se detiene al cruce por falta de apoyo explícito. A/B mantienen los cambios
de ancla, SC a las 09:45, FVG a las 10:00, retroceso a las 10:02,
realineación y geometría a las 10:03. La apertura se modela a las 10:04 y
se conoce al cierre de las 10:05. El resultado original se conserva en la
tabla de reservas. Su exclusión cuesta 0,290248 R bruto contrafactual. No se
adapta el criterio para recuperarlo.

### Las cinco alternativas materiales

Todas terminan en `OppositeAlternative` en C en las dos configuraciones,
incluidas las dos que F ya contradecía. Las referencias se indican como
precio corporal / ancla. La oposición está definida respecto al lado F.

| Clave | Hora | Sonda y F | Alternativa | Resultado A/B observable |
|---|---|---|---|---|
| 20261007/LL/M1/1791391020 | 08:38 | BUY compatible | SELL sin orden | SC 08:55, FVG 09:25, retroceso 09:26, realineación 09:32, TP +0,826021 R |
| 20261008/AL/M1/1791477300 | 08:36 | BUY compatible | SELL sin orden | Estructura M5 indisponible |
| 20261008/LH/M1/1791480000 | 09:21 | SELL contradicha por BUY | SELL sin orden | Estructura M5 indisponible |
| 20261009/LL/M1/1791563400 | 08:31 | BUY compatible | SELL sin orden | Estructura M5 indisponible |
| 20261016/AL/M1/1792168500 | 08:36 | BUY contradicha por SELL | BUY múltiple | Estructura M5 indisponible |

El 7–9, BUY 0 con 30771,8 / 30735,8 sigue vivo desde el 5 a las 12:00.
SELL 2 con 31315,6 / 31400,7 es observable desde el 7 a las 08:00 pero
`OrderingUnresolved` impide demostrar precedencia. Ningún precio OHLC
justifica ordenar los extremos. La ambigüedad quita una posición documentada
y anticipa tres abstenciones del control.

El 16, dos perfiles reflejan SELL vigente 30681,4 / 30704,6. El BUY 2
observable desde las 00:00 tiene giro 29865,6 / 29785,6 y dos orígenes
[23,24] y [22,23], con bordes 29930,0 y 29906,7. Ninguno puede preferirse
sin una regla adicional. La alternativa favorable a la sonda tampoco habilita
una operación. Los cuatro casos sin estructura M5 carecen de posición
contrafactual y de R.

### Conflictos históricos conservados

Los cruces del 10, 16, 22 y 29 de julio y 7, 23 y 30 de octubre se contrastan
contra el archivo H4 fijado sin recalificar el pasado desde el desenlace.
Se conservan el veto por independencia del 23 de julio y la oposición del
30–31 de julio, así como los seis controles del 3 y 29 de julio, 7 y 26 de
agosto, 2 y 7 de octubre. Los doce conflictos de F se distribuyen en cinco
fechas de julio. No se alteran los casos de regresión de diciembre.

## Decisión y siguiente implementación

- **Técnica.** V3 es reproducible como candidato experimental. La comparación
  exacta A/B permite aislar la incorporación de diagnóstico. Las decisiones
  del filtro se toman sin desenlaces futuros.
- **Económica.** Resultado observado desfavorable para C por exclusión de las
  dos ganancias. Veredicto de inferencia `insufficient_evidence`. Dos cierres
  frente a ninguno, un solo mes activo, sin costes verificados ni pérdidas,
  impiden estimar ventaja o generalización.
- **Estratégica.** Sin aprobación del filtro F como regla del mentor, de la
  precedencia ante alternativas, de la vigencia SC ni de la unificación
  de candidatos. Permanecen las guardas temporales y humanas. No se recomienda
  abrir el holdout ni validar independientemente una configuración sin entradas.

**Única siguiente acción propuesta.** Implementar una comparación causal
aislada de la identidad de setups convergentes en la primera reserva, frente
al rechazo actual `ConflictingSetupEvidence`. El 13 y 24 de agosto y el 29
de octubre, parejas de claves distintas comparten evento IFVG, FVG,
retroceso, señal, geometría, SL y TP. Representan tres de cinco reservas de
A/B y la única de C. El 29 de octubre los dos candidatos BUY, LL 08:32 y AL
08:34, comparten confirmación 09:05, FVG 09:25, retroceso 09:26 y señal 09:33.
El instante de selección del objetivo de sesión B difiere el 13 de agosto y
el 29 de octubre aunque su precio coincide. Por ello la igualdad de geometría
no basta para declarar equivalencia. Predeclarar comprobación de vigencia y
dependencias visibles, preservar las dos procedencias y el veto ante cualquier
diferencia material. No calcular aquí resultados para esas señales rechazadas.
La política actual es deliberadamente conservadora. No se ha demostrado un
defecto ni se ha modificado esa política.

## Reproducción y auditoría

SHA-256 sobre UTF-8 LF. El [protocolo](nasdaq-integrated-v3-causal-comparison-v1-protocol.md)
fija los paquetes, el protocolo de V2 y los sellos históricos completos.

| Evidencia | SHA-256 LF |
|---|---|
| Control V2 | `31bb3ae05e22e46854d6422c734e65d42438ac1f673ce5a7a3e9101aa9a20c79` |
| H4 linaje | `08b1b9e26b1628ad6af48b5b5c56c7fc283f77d97504e063b362fb4fb43542ff` |
| H4 membresía | `0375e0875ad19941265e47b711c99dfdfaa9b82bc6d04eb36b1e8b64b5cdccf5` |
| Protocolo V3 | `564c04fd8f414df940847e32db5f16546aa8a27d70b41f4fef1d91ae493b1a69` |
| Comparación V3, 1246955 bytes | `b59e5a8c904cad97a1223e979405882f262e36ae5571b62530124e10743bc267` |

Desde la raíz en dev, observación cerrada y recursos comprobados antes y
después de cada comando. Ejecución secuencial, detener ante cualquier fallo.
La creación inicial exclusiva usó MONEYWAY_COMPARISON_EXPORT=1. Para verificar
dejar sin definir los indicadores de exportación y repetir el filtro de integración.

```powershell
$env:DOTNET_PROCESSOR_COUNT='1';$env:DOTNET_CLI_USE_MSBUILD_SERVER='0';$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT='C:/MoneyWay/session';$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path
dotnet restore MoneyWay.sln --disable-parallel -m:1 -v:q
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false -v:q
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --filter "FullyQualifiedName~NasdaqIntegratedComparisonV3Tests"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqIntegratedComparisonV3Tests --logger "console;verbosity=detailed"
dotnet test MoneyWay.sln --no-build -m:1
```

La primera comprobación detectó distinta codificación JSON del signo positivo
del desplazamiento UTC. Se corrigió la escritura de la proyección en la prueba
para reproducir la segunda serialización de V2 sin cambiar ningún precio,
instante, decisión o hipótesis. Compilación sin errores ni advertencias.
Las diez [pruebas unitarias](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqIntegratedComparisonV3Tests.cs) nuevas cubren los estados
del filtro, ambigüedad e invalidación, demora y frontera exacta, sufijo futuro,
abstención terminal, reserva y contabilidad sin cierre. La
[prueba integral](../../tests/integration/MoneyWay.IntegrationTests/NasdaqIntegratedComparisonV3Tests.cs) verificó el control por fecha y la
igualdad de dos ejecuciones completas. Una lectura adicional contrastó
las 128 proyecciones, 272 pares, 211 incidencias de giro, las horas y las
rutas supervivientes con las trazas congeladas.

La regresión completa pasó con 4997 aprobadas (228 dominio, 3502 aplicación,
1222 integración, 45 backtesting), cero fallos y 17 omisiones condicionadas
(13 de evidencia histórica local, tres de PostgreSQL aislado y una exportación
opcional V1). Se mantuvieron habilitados el contraste V1/V2, los controles H4
y las regresiones de diciembre. El replay sin validar se preservó con SHA-256
`b1bef3ef07bff61ae8f8c44c009ebbe462aaa6b5e97f8560482382868e31086f`.

| Momento | Disco libre GiB | RAM disponible MiB | Comprometida GiB | Margen GiB |
|---|---:|---:|---:|---:|
| Preflight | 11,00 | 5145 | 13,02 | 12,31 |
| Antes de regresión | 10,98 | 5686 | 13,07 | 12,26 |
| Fin de regresión | 10,83 | 5312 | 13,03 | 12,30 |

Mínimos muestreados de 10,79 GiB libres, 4556 MiB de RAM y 11,26 GiB de margen.
Las mediciones son globales y discretas. La sesión del lunes había cerrado
por límite horario con código 0. MT5 8056, Worker 5844, API 20388 y frontend
16804 conservaron identidad. Salud, estado y frontend HTTP 200. Recibo 21863
en run-000000020653 completo y estable, sonda y enlace previo verificados.
Se comprobaron el recibo final 21416, el diario, la publicación y el sello
H4 externo. Sin despliegue, órdenes, activación ni cambios de tareas.
