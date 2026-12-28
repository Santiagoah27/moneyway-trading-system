# Nasdaq · Contrato semántico de datos históricos y dependencias V1

28/12/2026 · America/Bogota · Desarrollo exploratorio C2–C4 · Dukascopy USATECH.IDX/USD · Base `d10fada6cc55e4412a837096cd99ab9391d2c38a`.

**Conservar las 782 fechas en el diseño. Adquisición y evaluación bloqueadas por ahora.** El 0/782 mide actividad ininterrumpida durante 40 horas de reloj y es incompatible con las pausas ordinarias. Eliminar ese diagnóstico como supuesto veto no recupera ninguna de las 44 incidencias del candidato. El contrato vigente ya separa las dependencias de señal. Se propone modificar exclusivamente la condición de acceso al archivo bruto.

[782 sesiones](sessions.tsv) · [Intervalos UTC](residuals.tsv) · [Propuesta de archivo](archive.md) · [Decisión para revisión](proposal.json)

## Mandato y evidencia

La instrucción del propietario autoriza esta auditoría sin adquisición, señales ni cambios de motor. Continúan vigentes [Discovery V1 §§2–6](../nasdaq-strategic-discovery-v1/README.md), [enmienda V2](../nasdaq-strategic-discovery-v2/README.md), [manifiesto](../nasdaq-strategic-discovery-v2/manifest.json) y [decisión anterior](../nasdaq-strategic-discovery-v2-results/decision.json). La proyección de calendario es una inferencia diagnóstica. Los estados y la separación de permisos propuestos requieren aprobación. Ningún resultado financiero interviene.

Se comprobó por SHA-256 el índice local sellado y sus entradas, los 491 marcadores, 244 registros, 122 recibos, intervalos y máscaras por lado, junto a 12 días API reutilizados y el CSV bilateral del 14/01/2020. Se reprodujeron 782 filas, 48 agregados y 44 incidencias. Las máscaras permiten auditar presencia, actividad y planas, sin recalcular el OHLC ni los hashes de precios originales. No se abrió el histórico de precios.

## 1. Qué significa una barra

[IBar.getVolume](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/IBar.html) suma por tick los volúmenes en los mejores precios. El valor no mide transacciones, número de ticks, disponibilidad de ambos lados en el mismo instante ni capacidad de ejecución. [Filter](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/Filter.html) describe filtrado de planas. NO_FILTER puede retenerlas. WEEKENDS no autentica el motivo de cada una.

Conservar siempre por separado observación cruda, estado atribuido, fuente, versión, lado, intervalo, momento de disponibilidad y aptitud para el uso concreto. La ausencia de una fila en un canal filtrado tiene significado distinto de una omisión probada. Contradicciones materiales quedan sin resolver hasta conciliarlas.

| Estado propuesto | Evidencia mínima y tratamiento |
|---|---|
| ValidMarketData | Barra comprobada para el uso declarado, procedencia, lado, reloj, OHLC, integridad y actividad acreditados. Una plana positiva se inspecciona. Este inventario solo permite preselección técnica. |
| ScheduledMarketClosure | Calendario oficial fechado aplicable al CFD y tramo. Conservar las filas originales, sin crear velas ni exigir cotización durante el cierre. Solo cierres completos acreditados pueden afectar el denominador antes de señales. |
| ConfirmedMarketInterruption | Interrupción extraordinaria acreditada para instrumento e intervalo. Preservar estrés y censurar si corta evidencia necesaria. No asimilar a festivo. |
| NoQuoteActivity | Fuente primaria que acredite ausencia de actualización de cotización con canal íntegro en ese tramo. No utilizar un precio anterior como ejecutable. |
| MissingMarketData | Falta demostrada de información esperada, por ejemplo pérdida de una barra cuya existencia confirma una fuente autorizada del mismo canal. Sin imputación. |
| UnresolvedDataAvailability | Evidencia insuficiente, conflicto, plana cero sin causa acreditada o ausencia sin semántica confirmada. Si resulta necesaria, devolver data_unavailable y dejar el desenlace N/D. |

El cierre conocido se aplica solo al tramo probado. Un aviso de régimen o una coincidencia horaria no promueve un intervalo. No generar contactos, órdenes, fills, stops ni resultados en ausencia de cotización ejecutable. La información posterior solo sirve para auditar integridad, nunca para anticipar una decisión.

## 2. Reloj, sesión y calentamiento

El diagnóstico original toma [20:00 UTC D−2, 12:00 UTC D) y diez grupos fijos de 240 M1. El alcance autorizado del control se mide hacia atrás desde 08:00 Bogotá (13:00 UTC), por tanto empieza a las 21:00 UTC D−2. Son cortes distintos. Las 782 fechas tienen alcance temporal para ambos. En 780 hay 2.400 filas bilaterales en el primer intervalo. Las otras dos, 15 y 16/01/2020, incluyen las 105 aperturas ausentes del CSV del día 14, en el horario de pausa proyectado. Sin completar esa diferencia de canal.

Se proyectó el [horario de USATECH](https://www.dukascopy.com/europe/english/cfd/range-of-markets/) sobre cada minuto UTC. Aperturas de domingo a jueves a las 22:00 y cierres de lunes a viernes a las 20:15 en verano estadounidense. En invierno, 23:00 y 21:15. El cambio se proyecta desde el segundo domingo de marzo hasta el primero de noviembre. Los avisos de [noviembre de 2020](https://www.dukascopy.com/europe/deutsch/about/ournews/daylight-savings-time-ends-in-the-us/) y [marzo de 2021](https://www.dukascopy.com/swiss/english/about/ournews/change-to-daylight-saving-time-2021-in-us/) respaldan el desplazamiento de USATECH. No autentican todas las fechas históricas. Se observan primeras pausas a las 20:15 el 30/10/2020 y a las 21:15 el 02/11, y el cambio inverso del 12 al 15/03/2021.

| Diagnóstico H4 sobre 40 h | C2 | C3 | C4 | Total |
|---|---:|---:|---:|---:|
| Alcance de transporte | 260 | 261 | 261 | 782 |
| Actividad bilateral en los 2.400 minutos | 0 | 0 | 0 | 0 |
| Última agrupación UTC de 4 h activa | 253 | 242 | 256 | 751 |
| Actividad en todos los minutos ordinarios proyectados | 152 | 192 | 228 | 572 |
| Proyección con cierre especial verificado del 17/02 | 152 | 193 | 228 | 573 |

Cada ventana intersecta entre 210 y 1.620 minutos de cierre proyectado. De las 409.087 incidencias minuto-ventana, 385.125 coinciden con cierres ordinarios y 23.962 quedan fuera. Las ventanas se solapan. No se observó actividad bilateral dentro de los cierres proyectados. El ajuste del 17/02 recupera el diagnóstico del 19/02. Quedan 209 ventanas con inactividad adicional. **573 es una sensibilidad de calendario. La equivalencia H4 nativa permanece N/D.**

[JForex4 desde 4.9.0](https://wiki.dukascopy.com/en/manuals/jforex4-desktop/trading-sessions-logic/) alinea velas a la apertura y acorta la última. M1 conserva la cuadrícula. Con 1.335 minutos ordinarios y apertura en hora exacta se proyectan 267 M5, 22 H1 más 15 minutos y cinco H4 más 135 minutos. Las H4 arrancarían a las 22:00 o 23:00 UTC. El ejemplo de USA500 del manual ilustra el algoritmo. No certifica la serie histórica de USATECH ni la semántica exacta de IHistory. Nunca convertir una parcial en cuatro horas completas, unir dos sesiones a través de la pausa ni sustituir las ranuras congeladas por las últimas diez disponibles.

**Reapertura y gestión.** Las 782 pausas proyectadas de 105 minutos carecen de actividad bilateral. En 742 son la primera incidencia desde las 15:59 UTC y en 40 hay una anterior. De 626 fechas de lunes a jueves, 617 muestran volumen desde la reapertura proyectada, el 25/12/2019 desde las 23:01 y ocho siguen sin actividad hasta el límite de observación de las 05:00 UTC. Los 156 viernes tampoco reabren antes de ese límite. El primer hueco tras una entrada censura el recorrido pendiente. No se usa la reapertura para resolverlo retrospectivamente.

## 3. Incidencias y estrés

Sin contar solapamientos, 1.577.340 minutos de transporte por lado cubren el rango. Hay 1.024.223 con volumen bilateral, 553.012 planas cero por lado y 105 ausencias bilaterales. No hubo duplicados ni aperturas desemparejadas según el lector. En horario ordinario proyectado quedan 20.107 minutos sin actividad en 401 intervalos.

El [aviso de Presidents’ Day](https://www.dukascopy.com/swiss/sk/about/ournews/market-closures-on-president-s-day-dbl201738/) acredita el 17/02/2020 de 18:00 a 23:00 UTC, coincidente con el registro. Aporta 195 minutos adicionales al cierre habitual de 105. El minuto de las 11:14 UTC sigue sin explicar. Tras esa atribución permanecen 19.912 minutos en 400 intervalos sin causa documentada en este contraste. No hay interrupciones extraordinarias, pérdidas de datos ni ausencias de actualizaciones individualmente certificadas en los 87 tramos que tocan el prefijo. Abarcan 6.448 minutos en 44 fechas. Se conservan las ocho sesiones proyectadas enteras de 1.335 minutos sin actividad, los días 25 de diciembre de 2018–2020, 1 de enero de 2019–2021 y 19/04/2019 y 10/04/2020. El patrón festivo requiere calendario fechado para descontarlas.

El [aviso de Dukascopy del 13/03/2020](https://www.dukascopy.com/swiss/english/about/ournews/low-liquidity-notice-on-cfd/) acredita riesgo de liquidez en CFD, especialmente índices y acciones estadounidenses. No identifica ventanas concretas ni explica por sí solo fechas anteriores o posteriores. En marzo hay 14/22 prefijos positivos y 23 intervalos afectados en las ocho fechas restantes.

| Marzo de 2020 | Minutos sin actividad en el prefijo | De ellos en decisión |
|---|---:|---:|
| 09 | 404 | 18 |
| 12 | 109 | 13 |
| 13 | 137 | 0 |
| 16 | 406 | 16 |
| 17 | 101 | 1 |
| 18 | 390 | 0 |
| 20 | 137 | 0 |
| 24 | 92 | 0 |
| Total | 1.776 | 48 |

El día 13 se observan [11:12,11:16) y [11:17,13:30) UTC. El día 18 se añade una incidencia de gestión [16:58,17:11) UTC. Mantener las 22 fechas, sin reiniciar estructura al volver la cotización. Aun acreditando los ocho prefijos, C3 llegaría a 245/261, por debajo de 248.

## 4. Dependencias y cobertura reconciliada

Horarios de estrategia en Bogotá. Preparación de controles a las 08:00. Ventana auditada [08:30,11:00). El corte exclusivo requiere cierres previos, 539 M1 y 107 M5 desde las 02:00. La otra ventana de los controles hasta las 11:30 exige 569/113 y queda fuera del contraste aprobado.

| Componente | Dependencia efectiva | Límite de interpretación |
|---|---|---|
| [Integrated V4](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqIntegratedV4.cs#L74), objetivo B | 15 H1 estrictas para los cuatro niveles, Asia [17:00 D−1,02:00) y Londres [02:00,08:00). M5 y M1 continuas desde 02:00, prefijos desde preparación y primera M1 de ventana al cierre 08:31. H4 alimenta contexto. | [Cribado](../../../src/backend/MoneyWay.Worker/NasdaqExposedBenchmark.cs#L25) comprueba 40 h de alcance, sin exigir diez velas activas. La [política contextual](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqH4PolicyComparison.cs#L44) conserva contradicciones y gaps sin veto direccional automático. |
| [Integrated V5](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqIntegratedV5.cs#L50), Session-B/SC-B1/P1T1/SL-A/TP-B | Reutiliza Replay de V4 y exige ventana cerrada. Persistencia, protección y objetivo usan la secuencia causal M5/M1 posterior disponible. | Mismo alcance y niveles. No hay una segunda exigencia de 40 horas activas. Ambos controles conservan el [horizonte original](../nasdaq-integrated-v5-exposed-benchmark-v1-protocol.md#L39). |
| EXP-NQ-STRUCTURAL-RESUMPTION-V1 | M5 cerradas desde 02:00 para cuatro pivotes consecutivos confirmados con vecina derecha. El cuarto se confirma en ventana. M1 vigila contactos desde los extremos relevantes, realineación desde confirmación, apertura diferida y gestión. | Sin H4, H1, Asia ni niveles de Londres. El nombre de pivote H1 no designa un marco temporal. El prefijo fijo sigue siendo la prueba de cobertura antes de observar señales. |

M1 anterior a los extremos no interviene necesariamente en un evento concreto. Los extremos dependen de los precios y no pueden usarse para recortar a posteriori la máscara. Incluso comprobar solo las 107 M5 completas da las mismas 738 fechas. Las 390 M1 iniciales están completas en 741 y las 149 de decisión en 765. Hay 27 incidencias solo iniciales, tres solo de decisión y 14 en ambas. No se concede tolerancia a los 15 casos de un minuto.

| Ciclo | Inventario bilateral | V2 original | Tras conciliación | Mínimo 95 % | Proxy común con H1 |
|---|---:|---:|---:|---:|---:|
| C2 | 260 | 247 | 247 (95,00 %) | 247 | 116 |
| C3 | 261 | 237 | 237 (90,80 %) | 248 | 151 |
| C4 | 261 | 254 | 254 (97,32 %) | 248 | 159 |
| Total | 782 | 738 | 738 (94,37 %) | 743 | 426 |

Ningún cierre ordinario proyectado ni la pausa verificada interceptan [07:00,15:59) UTC. El recuento de actividad no se convierte en fechas ejecutables. Una sensibilidad ya congelada sin planas positivas arroja 643, sin cambiar la decisión. Las ocho sesiones proyectadas sin actividad no equivalen a ocho días civiles vacíos. Cuatro tienen actividad en otro tramo del día de Bogotá. Incluso descontar hipotéticamente las ocho fechas daría 738/774 global (95,35 %) y 237/258 en C3 (91,86 %), nueve por debajo de 246. Se descontaron cero.

**Sesgo de los controles.** En las 272 fechas de invierno la primera hora de Asia [22:00,23:00) UTC cae enteramente antes de la reapertura proyectada. La máscara H1 estricta acredita 428 días y al intersectar con M1/M5 quedan 426, todos estivales. En contraste, el candidato acredita 247/272 invernales y 491/510 estivales. Este sesgo impide extrapolar el subconjunto común al año. Se exige además equivalencia +3 y de proveedor. V4 verifica literalmente OANDA y US100. No suplantar identidades de Dukascopy. Comparaciones V4 y V5 actualmente N/D.

En una futura evaluación autorizada mantener por separado la población propia de cada estrategia y cada intersección candidato/control, con igual horizonte, reloj autenticado y procedencia en cada par. Conservar censuras, causas y fechas no comparables. No imputar 0 R. No usar la cola posterior para invalidar una decisión previa. Mantener el presupuesto, costes, hipótesis y controles originales.

## 5. Reproducción sin precios

- Vincular el índice y los recibos de [V2](../nasdaq-strategic-discovery-v2-results/receipts.tsv) al diario. Decodificar por tramo y lado los bits de presencia, plana cero y plana total en orden de bit menos significativo primero. Insertar las 13 máscaras reutilizadas por apertura UTC sin solapes. El indicador observado vale uno cuando coinciden ambas aperturas y ninguna es plana cero. Las planas positivas quedan etiquetadas.
- Construir para cada minuto la proyección ordinaria descrita arriba. En [sesiones](sessions.tsv), `clockScope40h` mide alcance hasta preparación, `h4Rows2400` presencia en el intervalo de diez grupos UTC y `clockInactive` sus minutos inactivos. `allProjectedOpenOnly` exige igualdad exacta de la máscara de actividad y la proyección en ese intervalo. `projectedPlusFeb17` añade la excepción documentada. Estas dos columnas son sensibilidades.
- `candidateScreen` exige 539 M1 y 107 grupos de cinco íntegros. `jointScreen` agrega las 15 H1 por actividad bilateral. `prefixUnresolvedUTC` usa horas UTC de fin exclusivo. `firstPositiveAfterPauseUTCMinute` mide desde 00:00 UTC de la fecha, admite valores de 1.440 o más y usa guion si no se observa antes de las 05:00 siguientes.
- En [residuos](residuals.tsv), agrupar secuencias máximas de minutos proyectados abiertos sin actividad. Intersectar con la unión de los prefijos para contar minutos únicos. El cierre especial acreditado solo aparece por la porción adicional. Los otros intervalos permanecen abiertos a atribución. No hay base para transformar barras planas en operaciones.
