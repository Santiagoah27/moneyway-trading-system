# Nasdaq · Resultado de la calificación JForex V1

**28/12/2026 · Sondeo terminado. NO GO para el lote de 1.043 sesiones.** El canal devuelve ambos lados de USATECH.IDX/USD en todas las fechas fijadas. En el primer ciclo, solo tres de cinco días tienen volumen positivo continuo desde las 02:00 de Bogotá hasta el último cierre previo a las 11:00. Falta establecer qué representa el inicio tardío de las primeras series.

[Manifiesto](acquisition-manifest.json) · [Detalle por fecha](coverage.tsv) · [Recibos de API](receipts.tsv) · [Plan original](../nasdaq-jforex-20200114-qualification-v1/qualification-manifest.json) · [Lector R2](../nasdaq-jforex-api-qualification-v1/reader-r2.md)

## Evidencia y custodia

El propietario ejecutó R2 en JForex Demo local. Entre 11:44:41.776 y la marca de finalización de las 11:44:50.421 de Bogotá hubo 34 envíos y 34 respuestas en orden, sin reintentos. Las 68 entradas del monitor concuerdan con las solicitudes y resultados. Se verificaron secuencia, plan, fechas UTC, lados, autorizaciones, máscaras de minutos y sellos de la estación. El intento anterior queda separado con cero envíos. No relanzar el lector.

IHistory.getBars con NO_FILTER devolvió 48.960 filas M1, 1.440 por día y lado. En 3.323 minutos ambos lados son planos con volumen cero. El [CSV del 14/01/2020](../nasdaq-jforex-20200114-qualification-v1/sample.json) aporta 1.335 por lado, con hashes originales revalidados y sin repetir la consulta. No hay aperturas desemparejadas ni cruces observados entre componentes OHLC homólogos. Esto no prueba sincronía de ticks. El CSV omite [21:15,23:00) UTC y los tres pares API de 2020 conservan planos sin volumen en [20:15,22:00). Fechas distintas impiden atribuir esa diferencia al filtro. Las cuatro fechas de 2020 ausentes en el sondeo OANDA están presentes en Dukascopy. Las poblaciones siguen separadas.

El diario y 139 marcas originales tienen una copia local verificada en `sealed-results-v1` bajo la estación R2. Los hashes de archivo se calculan sobre bytes originales. El lector calculó los hashes OHLCV en memoria sobre apertura en milisegundos y valores Double.toString separados por comas con LF. Se cotejaron los hashes declarados contra el diario. Sin precios API persistidos por el lector no se pueden recalcular desde los recibos. El hash JFX identifica el archivo local observado, sin atestación del ejecutable cargado.

## Cobertura observada

Cada fecha cuenta una vez. El prefijo exige 539 M1 y 107 M5 desde las 07:00 UTC con cierre anterior a las 16:00 UTC. Las columnas de volumen y de rango son diagnósticos de sensibilidad. La segunda aparta además minutos con máximo igual al mínimo en cualquier lado. Ninguna redefine elegibilidad ni autoriza descartar sesiones.

| Año | Fechas | Prefijo con ambos lados | Prefijo con volumen positivo bilateral | También con rango bilateral | Decisión con 149 cierres |
|---|---:|---:|---:|---:|---:|
| 2017 | 1 | 1 | 0 | 0 | 1 |
| 2018 | 4 | 4 | 3 | 3 | 4 |
| 2019 | 4 | 4 | 4 | 2 | 4 |
| 2020 | 4 | 4 | 4 | 4 | 4 |
| 2021 | 5 | 5 | 4 | 4 | 5 |
| Total | 18 | 18 | 15 | 13 | 18 |

La API aporta 14/17 prefijos con volumen y 12/17 también con rango. El CSV aporta 1/1 en ambos diagnósticos. El total describe los expedientes disponibles sin asumir equivalencia de filtros. Las 150 aperturas de [13:30,16:00) UTC tienen volumen y rango en ambos lados en todas las fechas. Solo 149 cierran antes del límite. Los cuatro ciclos diciembre–noviembre presentan 3/5, 4/4, 4/4 y 4/5 prefijos con volumen.

| Fecha UTC | Observación dentro del prefijo | M1 y M5 completas con volumen |
|---|---|---:|
| 2017-12-01 | Primer volumen a las 07:05. Faltan cinco minutos de actividad al inicio. | 534 y 106 |
| 2018-01-09 | Primer volumen a las 07:05 y otros 25 minutos sin volumen. | 509 y 86 |
| 2019-01-08 | Ask plano con volumen a las 11:42, 11:43 y 11:46. | 539 y 107 |
| 2019-10-08 | Ask plano con volumen a las 08:30. | 539 y 107 |
| 2021-04-13 | Sin volumen a las 08:29 y 08:34. | 537 y 105 |

En coverage.tsv los intervalos son minutos desde medianoche UTC con fin exclusivo. El guion indica conjunto vacío. Las columnas positive exigen volumen en ambos lados y reviewFree exige también rango. positiveFirstGapFrom1559 es el primer minuto desde 15:59 UTC sin ese volumen conjunto. Los grupos M5, H1 y H4 parten de medianoche UTC y requieren todos sus minutos. Los 22.492 minutos con volumen permiten contar 4.475 grupos M5, 357 H1 y 79 H4. Son conteos de disponibilidad. Quedan sin demostrar la alineación de agregados para el adaptador, las 9 H1 de Asia y 6 H1 de Londres en conjunto, las 40 horas H4, la equivalencia del control +3 y la gestión hasta medianoche de Bogotá. Una posición sin resolución al primer hueco real queda censurada.

## Decisión y siguiente paso

El [protocolo](../nasdaq-strategic-discovery-v1/README.md) mantiene 95 % global y por ciclo, sin pérdida estacional sistemática. Los mínimos nominales son 991/1.043 y 248/261, 247/260, 248/261 y 248/261. Solo cierres completos documentados antes de revelar señales permiten ajustar el denominador. Si la apertura tardía impidiera formar el prefijo en 14 días computables de C1, quedarían como máximo 247 de 261. Las sondas no demuestran esa recurrencia ni permiten proyectar las 1.043 sesiones.

**Siguiente paso único.** Solicitar a Dukascopy el calendario histórico de USATECH.IDX/USD para 2017–2021, especialmente diciembre de 2017 a julio de 2018, y el significado de los minutos planos sin volumen de NO_FILTER dentro y fuera de horario. Precisar si 07:05 UTC era la apertura de invierno y si el cambio observado entre abril y julio de 2018 corresponde a una ampliación de sesión. No rellenar huecos ni desplazar la ventana.

La [revisión de permisos](../nasdaq-jforex-api-qualification-v1/README.md) cubre el sondeo privado. No acredita derechos de conservación masiva. Siguen pendientes escala histórica, contrato temporal y lado de señal, custodia y aprobación independiente del lote. La mediana de 3,39 puntos de diferencia entre cierres solo corresponde al CSV del 14 de enero. No se midieron costes ejecutables, comisiones ni deslizamiento. Sin ticks adicionales, backtests, acceso a Validation o HeldOut ni cambios operativos.

## Capacidad

El monitor observó mínimos de 16,860 GiB de disco, 3,541 GiB de RAM y 9,118 GiB de margen de compromiso. Las marcas y el diario suman 71.122 bytes lógicos antes de la copia. Los 3,599 s acumulados en getBars y 8,645 s hasta la marca final equivaldrían linealmente a 5,18 y 12,45 minutos para 2.938 llamadas. Son referencias con posible caché. El tiempo de adquisición en frío, persistencia y verificación sigue sin medirse.

El diseño anterior comprende 1.469 días UTC con márgenes, 50 particiones mensuales secuenciales y hasta 5.165.004 filas entre ambos lados y cuatro marcos. A 60–128 bytes por fila se estiman 0,289–0,616 GiB lógicos y se reservan 6 GiB físicos sin ticks. Exigir 16/3,5/6,5 GiB al inicio del inventario, 10/3/6 continuos y crecimiento privado máximo de 512 MiB. El lector R2 agotó su alcance y no sirve para iniciar ese lote.
