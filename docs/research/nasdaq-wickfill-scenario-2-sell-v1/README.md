# Nasdaq · Wickfill Scenario 2 SELL · Vía independiente V1

**Decisión del 27/12/2026.** La fuente humana respalda una vía contextual distinta de Standard. En Development se comprueba la cobertura de mercado, pero ninguna fecha trae la cadena de revisiones necesaria para acreditar elegibilidad. Frecuencia adicional y economía de la vía quedan N/D. Se cierra el alcance documental de `EXP-NQ-WICKFILL-SCENARIO-2-SELL-V1` sin implementar otro evaluador ni simular entradas.

## Contrato recuperado

Separar autoridad, estado y comportamiento implementado según [ADR 0026](../../decisions/0026-define-nasdaq-wickfill-scenario-2-applicability.md) y [especificación §9.7](../../strategies/nasdaq/strategy-specification.md#97-wickfill-scenario-2-pre-established-context). Se cotejaron por SHA-256 los 13 textos originales S1–S7 y S9–S14 contra el ADR. S8 es una revisión comunicada directamente, sin hash de captura disponible. Se utilizaron las decisiones humanas, sin nueva inspección audiovisual ni acceso al conjunto Validation.

| Alcance | Autoridad | Definición y límite |
|---|---|---|
| ConfirmedConcept | S1, S8–S9, ADR §§2, 2.7–2.8 | Previamente a 08:30 existe contexto Wickfill bajista y la corrección ascendente a la zona H4 pertinente ya se completó. El contexto no satisface el barrido. |
| ConfirmedConcept | S2, §2.1 | Un humano identifica LH o LL para el setup. El barrido de apertura debe corresponder a ese extremo. No sustituir por Asia, cualquier extremo estructural o el primero que se cruce. |
| DeterministicAlgorithmDefined | §9.7, §10, ADR 0028 | Con referencias conocidas, usar H1 cerradas, exceso estricto y prueba de identidad. El extremo escogido y la aplicabilidad no se deducen de OHLC. |
| ConfirmedConcept | S3–S4, §§2.2–2.3, vídeo 08:18–08:27 | Tras el barrido, el giro bajista revisado completa la elegibilidad estratégica SELL del caso. No se exige otra confirmación estratégica conocida. |
| DeterministicAlgorithmDefined | WF2-001, WF2-002 y §2.13 | Con hechos humanos únicos, disponibles y vinculados al mismo Start, la evaluación valida el giro y deriva elegibilidad de un hecho previo. Los selectores deterministas consumen evidencia suministrada. |
| ConfirmedConcept | S6–S7, §§2.5–2.6 | El SL inicial queda estrictamente por encima del máximo observable desde la primera excedencia válida de **London High** que inicia el setup hasta el tiempo efectivo del giro confirmado. Sin precio ni margen deducidos. |
| ContextSpecific | S5, S8–S14 | Replay #2 del 08/09/2026 documenta una selección humana, orden condicional, entrada y protección históricas. No define un detector, un tipo universal de orden ni una regla de BE. |
| ResearchDerivedCandidate | ADR 0027–0029, protocolo local | Los perfiles E/F y los cruces M1 de Development permiten auditar cobertura y orden relativo bajo reloj condicional. No generan hechos humanos. |
| Unresolved | §§2.6, 2.11–2.14 y 5 | Selección autónoma de zona, corrección, extremo y giro, duración del movimiento de apertura, orden y precios en límites intrabar, vía de protección para LL, entrada, TP y riesgo reproducibles sin intervención. |

### Qué se reutiliza y qué se mantiene separado

- Se reutilizan sesiones, reloj, extremos, presencia de datos y vínculos temporales. El contexto revisado debe preceder al barrido. La selección de la vía puede evidenciarse más tarde. Los terminales y la identidad exacta siguen siendo vinculantes.
- Standard conserva su progresión M5 y M1. En esta vía, la corrección macro preexistente y el giro posterior tienen semántica propia. No traducirlos a ruptura SC, IFVG, FVG, realineación M1 ni patrón M30. [Wickfill Context](../nasdaq-h4-wickfill-context-v1.md) y [Renewal](../nasdaq-h4-wickfill-renewal-v1.md) compararon hipótesis de geometría H4 bajo progresión Standard. Sus entradas no sirven como etiquetas WF2.
- [OpeningSweepContext](../../../src/backend/MoneyWay.Application/Strategies/Nasdaq/ReplayInputs/NasdaqWickfillScenario2OpeningSweepContext.cs) admite los dos extremos revisados. El [consumidor de SL](../../../src/backend/MoneyWay.Application/Strategies/Nasdaq/ReplayInputs/NasdaqHumanWickfillScenario2StopLossObservation.cs) exige expresamente el London High iniciador y el mismo propietario activo. La distinción preserva el alcance de S2 y S7. Un LL solo no acredita ese SL. Tampoco sirve un LH posterior de otro escenario.
- [WF2-001](../../../src/backend/MoneyWay.Application/Strategies/Nasdaq/ReplayEvaluators/MoneyWayNasdaqHumanWickfillScenario2ReversalEvaluator.cs) y [WF2-002](../../../src/backend/MoneyWay.Application/Strategies/Nasdaq/ReplayEvaluators/MoneyWayNasdaqWickfillScenario2PreEntryEligibilityEvaluator.cs) ya existen. Los consumidores de SL, TP y riesgo supervisados requieren evidencias propias. La tesis del mentor no autoriza importar la entrada, SL de pivote, TP-A/B o gestión de V5. Un máximo de vela que incluye precios posteriores al giro tampoco determina el pico protegido.

### Cronología humana de referencia, fuera de muestra

Los tres fotogramas descritos en S8 corresponden al gráfico H4 en los minutos 02:21, 06:58 y 08:08 del vídeo. Las horas siguientes son de Bogotá y pertenecen únicamente al ejemplo. Se consultó el [diagnóstico canónico publicado](../../backtesting/nasdaq-replay2-canonical-preentry-diagnostic.md), no los datos del replay.

| Evidencia | Tiempo efectivo o límite | Observabilidad y efecto |
|---|---|---|
| S9, contexto y corrección | 08:00 | Observado 08:27:42. |
| S10–S11, elección de la vía | A más tardar 08:30:37 | Visible a más tardar 08:30:42. El vínculo canónico conserva el Start de las 08:31. |
| S12, orden condicional | Tras el reconocimiento del barrido | Preparar una SELL STOP puede preceder a la confirmación del giro. Su activación histórica no prueba el giro. |
| S14, USTEC | Apertura histórica 08:32 a 29604,00 | SL inicial 29662,25. Faltan la referencia exacta del pico, tiempos de selección del stop y correspondencia nativa con US100. |
| S13, giro reconocido | 08:33:10 | Observado 08:33:10. WF2-001 pasa a las 08:34 y WF2-002 a las 08:35 en el diagnóstico existente. El SL aún espera. |

La elegibilidad conocida posteriormente no retroautoriza la apertura de las 08:32. El 08/09 queda fuera de las 75 sesiones y de todos los conteos. No se añadió una observación ni una etiqueta histórica a otra fecha.

## Inventario ciego y atribución

Se fijaron el [protocolo](protocol.md) y las [fuentes](freeze.json), luego [preparación](preparation.tsv), [observaciones](observations.tsv) e [inventario](inventory.tsv). El [sello previo al enlace](blind-seal.json) se generó antes de consultar los resultados del control en esta extracción. El analista ya conocía resultados de investigaciones anteriores. Es un cegamiento de campos y cortes reproducible dentro de una población expuesta, sin adjudicación humana nueva ni independencia estadística.

Los cinco paquetes Development US100 contienen 21+21+3+8+22 fechas y se verificaron contra los dos manifiestos de población. Disponibilidad nominal al cierre bajo UTC+3 condicional. Los tres cortes son preparación 08:00, último minuto anterior a la ventana cerrado a las 08:30 y último cierre admisible 10:59. El estudio de huellas a lo largo de la ventana no define qué minuto cuenta como movimiento de apertura. No se infiere el instante intrabar de un barrido.

| Evidencia principal | Conteo en 75 fechas |
|---|---:|
| H4 cerrado a las 08:00 | 75 |
| Diagnóstico F con cobertura insuficiente / especificación insuficiente / dirección indeterminada / contradicción | 16 / 33 / 19 / 7 |
| Corrección, zona y extremo elegido acreditados conjuntamente antes de abrir | 0 documentados |
| Algún extremo excedido entre fin de Londres y apertura | 24 |
| Excedencia estricta de Londres en ventana | 69 |
| Cruce documental de al menos un extremo | 67 |
| Solo LH / solo LL / ambos | 22 / 28 / 17 |
| Sin excedencia / excedencia sin cruce demostrado | 6 / 2 |
| Giro humano y protección causal enlazados al setup | 0 documentados |

El diagnóstico F es una lectura estructural de preparación sin propuesta de dirección. Sus 16 huecos subsisten aunque exista la última vela H4. No se interpreta una contradicción F como invalidación de un contexto humano. Sin etiquetas de corrección ni giro, el número verdadero de escenarios aplicables es desconocido.

Los 84 primeros cruces por extremo (39 LH y 45 LL) coinciden en fecha, lado y cierre con el inventario publicado. Se conservan 62 cruces nuevos y 22 de retorno, con cinco casos de orden previo incierto. En las 17 fechas con ambos extremos, LL cruza primero en 11 y LH en seis. Ese orden no selecciona retrospectivamente la liquidez. Las fechas 27/07 y 16/10 ya abren por debajo de LL y no demuestran un nuevo cruce. Sin excedencia quedan 08/07, 14/07, 07/08, 20/08, 07/09 y 17/09.

**Control de versión.** La configuración posterior del propietario en [ADR 0028](../../decisions/0028-define-candidate-nasdaq-session-windows.md) termina Londres a las 08:00. La versión histórica de §10 termina a las 07:00. Incluir la sexta H1 cambia al menos un precio de referencia en 45 fechas y el conjunto de extremos cruzados en diez. El perfil histórico produce 68 fechas con cruce, 59 fuera de las aperturas Standard. Se mantiene exclusivamente para trazabilidad. Ambos cortes de Londres conservan el límite WF2 de las 11:00.

## A, B y C por fechas distintas

| Mes de 2026 | Sesiones | A abre | Cruce observado | Cruce con A | Cruce sin A | LH sin A | Solo LL sin A |
|---|---:|---:|---:|---:|---:|---:|---:|
| Julio | 21 | 1 | 18 | 1 | 17 | 10 | 7 |
| Agosto | 21 | 4 | 19 | 4 | 15 | 8 | 7 |
| Septiembre parcial | 11 | 1 | 9 | 1 | 8 | 6 | 2 |
| Octubre | 22 | 3 | 21 | 3 | 18 | 11 | 7 |
| Total | 75 | 9 | 67 | 9 | 58 | 35 | 23 |

**A · Standard congelado.** TP-B registra 9 aperturas, 2,25 por mes representado y 2,40 por 20 fechas. Seis ganancias, dos pérdidas y una incompleta. Suma conocida +6,6982 R, media +0,8373 R por resuelta, +0,0893 R conocido por sesión, ganancia media +1,4497 R, pérdida media −1 R, PF 4,3491 y caída máxima de cierres conocidos 1 R. Sin la mejor quedan +3,0016 R. Julio −1 R, agosto +1,9008 R parcial, septiembre −1 R y octubre +6,7974 R. Costes y neto N/D.

**B · Scenario 2 SELL.** Entre las 58 fechas con cruce sin apertura A hay 18 solo LH, 17 con ambos y 23 solo LL. Las 35 con LH incluyen ocho con huecos de H4, nueve con excedencia previa y dos de esas nueve con orden previo incierto. No se restan grupos superpuestos. Ninguna de las 35 acredita por sí sola la selección anterior, giro y protección. No se modelaron operaciones B. La frecuencia verdadera, el incremento y R permanecen N/D.

**C · Unión documental.** Los nueve días con apertura A tienen algún cruce. La unión de fechas con apertura A o cruce es 67. Solapamiento de oportunidades elegibles, exclusividad de B y conflictos efectivos entre vías quedan N/D. Los 17 dobles cruces son ambigüedades de referencia. No demuestran conflicto entre estrategias. Se podría compartir un límite diario, pero combinar ejecuciones requeriría una decisión causal previa sobre propiedad, prioridad, simultaneidad y terminales.

**Límite de alcance.** Bajo estos precios, cortes y protección S7 basada en LH, incluso atribuir una apertura a cada una de las 35 fechas adicionales con excedencia LH dejaría 44/75 fechas conjuntas, equivalentes a 11,73 por 20. Es una cota aritmética de la cobertura de este contrato en la muestra. Ignora requisitos pendientes y no acredita nuevas operaciones, retornos ni una proyección mensual. No se justifica seguir ajustando Standard ni seleccionar otra variante Wickfill a partir de resultados.

## Lectura y verificación

- `preparation.tsv` conserva solo datos anteriores a la ventana. El identificador es el primer bloque de 16 caracteres hexadecimales del SHA-256 de identificador de estudio, separador vertical y fecha ISO. Los tiempos Native son segundos originales sin desplazar. La disponibilidad de Asia es 02:00 y la de Londres corresponde al fin de su perfil. H4Links conserva las identidades locales del diagnóstico. Los hashes de proyección y prefijo usan JSON compacto ordenado por clave, decimales como cadenas, con H4 cerrado desde el inicio del paquete y las 15 H1 en orden temporal.
- `observations.tsv` tiene una fila por fecha, perfil y extremo. HH:mm representa cierre observable de la primera vela correspondiente en Bogotá. `exactTouch` denota extremo igual al nivel. Los conteos acumulados, segundo cruce y resultados al cierre no intervienen en decisiones anteriores. `inventory.tsv` registra los dos perfiles, sin duplicar la población. ND indica ausencia de evidencia utilizable. El campo `eligibility` indica qué falta para adjudicar la ruta. No es una salida de estrategia.
- [Enlace posterior con Standard](standard-join.tsv) y [resumen mensual](monthly.tsv). Las columnas Proxy son comparaciones de cobertura. El manifiesto de la auditoría económica anterior tiene SHA-256 `44b27023665ac3ce7170b0d2b40b4926e898951b8ef5a037223127c22a85e2d6`. Se verificaron sus diez archivos. Control de calendario, aperturas y cruces contra [I/J](../nasdaq-target-identity-persistence-v1/results.md), [V4](../nasdaq-integrated-v4-causal-lifecycle-v1.md) y [V5](../nasdaq-integrated-v5-causal-lifecycle-v1.md).
- Los 300 niveles principales y sus velas propietarias coinciden con V4. Los 24 primeros excesos previos coinciden con V5. Cada fecha tiene 539 M1 cerradas desde Londres y 107 M5 completas conciliadas con sus cinco M1. Sin imputación ni uso de precios posteriores al cierre evaluado. No se ejecutó ningún runner económico ni se modificó software.

## Decisión y siguiente acción

| Indicador | Dictamen |
|---|---|
| WickfillScenarioContractDefined | Parcial. Está definido el contrato asistido. Falta la selección operativa autónoma. |
| IndependentOpportunityPathSupported | Sí como vía estratégica contextual. Incrementalidad empírica N/D. |
| AdditionalOpportunityDates | 0 acreditadas, total real N/D. |
| AdditionalModeledTrades | Ninguna simulada. |
| MonthlyFrequencyImpact | N/D. |
| EconomicImprovementObserved | No demostrada. |
| IntegratedV6CandidateSupported | No. |
| IndependentHoldoutPreserved | Sí. |
| DemoPromotionAuthorized | No. |

**Única acción recomendada.** Adjudicar a ciegas la puerta de entrada contextual en las 75 fechas usando solo prefijos anteriores a 08:30, sin consultar los archivos de ventana, enlace o resultados. Registrar por fecha zona H4, identidad y finalización de la corrección, LH/LL elegido, fuente, tiempo efectivo y tiempo de observación o bien ausencia, conflicto o insuficiencia. Sellar esas decisiones antes de mostrar barridos. Esto mide la disponibilidad del requisito inicial sin convertir un cruce posterior en criterio de selección.
