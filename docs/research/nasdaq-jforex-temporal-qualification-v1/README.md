# Nasdaq · Calificación temporal JForex V1

**28/12/2026 · NO GO para adquirir precios. Aprobación solicitada solo para la etapa A.** El [protocolo congelado](../nasdaq-strategic-discovery-v1/README.md) exige 95 % global y por ciclo, sin pérdida estacional sistemática. El resultado poblacional es N/D. Se midieron 18 fechas, quedan 1.025 sin sondeo y no se consultó al proveedor desde el [cierre R2](../nasdaq-jforex-qualification-results-v1/README.md).

[Manifiesto de aprobación](approval.json) · [1.043 fechas](calendar-coverage.tsv) · [18 llamadas propuestas](stage-a.tsv) · [130 diferidas](stage-b-deferred.tsv)

## Calendario y filtros

El [contrato público Filter](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/Filter.html) concuerda con las fuentes instaladas de JForex API 4.9.8. NO_FILTER conserva lo entregado. WEEKENDS retira barras planas asociadas a fines de semana, pausas y festivos. ALL_FLATS está obsoleto y equivale a WEEKENDS. Ninguno certifica ticks. [IDataService](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/IDataService.html) describe intervalos offline de fin de semana, insuficientes para autenticar cada pausa intradía.

| Aviso del proveedor | Pausa anunciada para USATECH, UTC | Incidencia |
|---|---|---|
| [Thanksgiving 2017](https://www.dukascopy.com/europe/it/about/ournews/us-thanksgiving-holiday-trading-hours-dbl200902/) | 24/11 18:15 a 27/11 07:05 | Fuera de la población. Antecedente invernal. |
| [MLK 2018](https://www.dukascopy.com/swiss/pt/about/ournews/trading-breaks-on-mlk-day-dbl200928/) | 15/01 18:00 a 16/01 07:05 | Gestión del 15 y primeros cinco minutos de formación del 16. Día parcial computable. |
| [Memorial Day 2018](https://www.dukascopy.com/swiss/english/about/ournews/memorial-day-holiday-monday-28-may) | 28/05 17:00–22:00 | Gestión del 28. |
| [Independencia 2018](https://www.dukascopy.com/swiss/english/about/ournews/us-independence-day-on-wednesday-4th-july) | 03/07 17:15–22:00 y 04/07 17:00–22:00 | Gestión de ambos días. |

El 16/01/2018 queda marcado como incompatibilidad programada, pendiente de contraste con datos. No confundirlo con la sonda del 09/01. No se localizó un calendario ordinario fechado que demuestre la vigencia continua de las 07:05 ni la fecha del cambio. El [horario publicado actualmente](https://www.dukascopy.com/europe/english/cfd/range-of-markets/) solo permite comparar patrones. Los guiones en las columnas scheduled significan ausencia de coincidencia con los cuatro avisos revisados. No acreditan apertura.

## Diagnóstico previo a nuevas lecturas

| Evidencia observada | Clasificación |
|---|---|
| 01/12/2017 y 09/01/2018 con volumen desde 07:05 hasta antes de 21:00, y 10/04/2018 desde 06:05 hasta antes de 20:00 | 1.815 minutos planos sin volumen en los extremos de los tres días. Compatibles con horario antiguo. Causa ordinaria indeterminada. |
| 14 días API con bloques de 105 minutos desde 20:15 o 21:15 | 1.470 minutos sin volumen compatibles con pausa. Requieren contraste fechado. |
| Otros 38 minutos API planos sin volumen | 25 el 09/01/2018, 3 el 10/07/2018, 7 el 09/04/2019, 1 el 09/07/2019 y 2 el 13/04/2021. Ausencia de volumen reportado. No distingue inactividad, pérdida de datos o relleno. |
| CSV 14/01/2020 de 21:15 a 23:00 | 105 aperturas ausentes en ambos archivos. Sin atribuir el motivo al proveedor. |
| Planas con volumen dentro del prefijo | 14 minutos en al menos un lado. Conservar y revisar sin exclusión automática. |

Los 3.323 minutos API sin volumen están contabilizados una vez por par. De ellos, 37 están en el prefijo, distribuidos en 5, 30 y 2 minutos el 01/12/2017, 09/01/2018 y 13/04/2021. Ninguna barra vacía acredita actividad. No hay prueba independiente de síntesis ni de pérdida del feed. La comparación propuesta usa la misma apertura, instrumento y lado. Una plana eliminada es evidencia de filtrado por JForex. Para llamarla pausa oficial se exige además horario fechado. Si se conserva sin volumen, queda indeterminada. Ausencia bajo ambos filtros indica indisponibilidad en las respuestas. Ante cambios de máscara en minutos conservados, cruces, asimetría o desaparición de actividad positiva, detener la atribución. Una revisión histórica entre consultas también puede explicar diferencias.

## Cobertura medible

| Ciclo | Calendario | Mínimo nominal | Medidas | Londres 6 H1 | Formación inicial | Decisión | Prefijo M1/M5 | Sin medir |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| C1 | 261 | 248 | 5 | 3 | 3 | 5 | 3 | 256 |
| C2 | 260 | 247 | 4 | 4 | 4 | 4 | 4 | 256 |
| C3 | 261 | 248 | 4 | 4 | 4 | 4 | 4 | 257 |
| C4 | 261 | 248 | 5 | 4 | 4 | 5 | 4 | 256 |
| Total | 1.043 | 991 | 18 | 15 | 15 | 18 | 15 | 1.025 |

Conteos diagnósticos de volumen positivo en ambos lados. R2 y CSV conservan procedencia distinta. 9.665 de 9.702 minutos y 1.902 de 1.926 grupos M5 del prefijo cumplen ese diagnóstico. La unidad de aprobación es la fecha completa, nunca el porcentaje de minutos. El lado de señal y la admisión definitiva siguen sin fijar. Las máscaras conservan N/D para toda elegibilidad no demostrada.

- Preparación a las 13:00 UTC. Asia [22:00 D−1,07:00) y Londres [07:00,13:00). Solo tres de diez ranuras H4 UTC son observables en cada día aislado, con 44 grupos completos con volumen de 54 inspeccionables. Asia y calentamiento íntegros N/D. Medir 40 h desde las 20:00 D−2 hasta las 12:00 D, último cierre y continuidad. Agregación UTC diagnóstica, sin presumir equivalencia nativa ni del control +3.
- Formación y decisión por aperturas UTC. [07:00,13:30) contiene 390 M1 y 78 M5. Desde 13:30 cierran estrictamente antes de 16:00 otras 149 M1 y 29 M5. Los 539 y 107 cierres completos determinan el prefijo del candidato. H1/H4 son contexto y controles. No se desplazan límites.
- Gestión desde 15:59 UTC como diagnóstico de la cola hasta 05:00 D+1. Primera falta de actividad conjunta a las 20:00 en una fecha, 20:15 en once, 21:00 en dos y 21:15 en cuatro. La cobertura de una posición dependerá de su instante efectivo y del primer hueco. Censurar lo irresuelto, sin invalidar entradas anteriores. No se calcularon operaciones.

## Autorización escalonada

**A.** Primeras 14 fechas hábiles consecutivas, 01–20/12/2017. Bastan 14 fallos acreditados en fechas computables distintas de C1 para dejar como máximo 247/261. Con menos fallos el resultado puede seguir abierto. Identificar cierres completos mediante calendario externo antes del cómputo definitivo. Un día con actividad posterior demostrada no es cierre completo. No declarar fallos solo por volumen cero o por un error de adquisición. Conservar tanto el límite optimista como las incidencias sin resolver.

La primera etapa abarca [29/11/2017 20:00,21/12/2017 05:00) UTC, incluyendo calentamiento y colas. Cuatro lecturas NO_FILTER cubren los intervalos a ambos lados del 01/12, reutilizado de R2. Dos WEEKENDS cubren todo el intervalo. Doce WEEKENDS contrastan los seis días API de cambio de horario, ceros o planas de interés listados en el TSV. Máximo 137.520 filas procesadas en memoria y 30.780 por llamada. Las fechas auxiliares no amplían el denominador.

**B. Diferida y sin permiso.** El TSV reserva 130 lecturas NO_FILTER en tramos mensuales para completar hasta 01/12/2021 05:00 UTC. Reutilizar A y los 18 días anteriores sin duplicar minutos dentro de ese inventario. El CSV queda identificado y en duda hasta acreditar comparabilidad. El intervalo mínimo cubre todas las máscaras de las 1.043 fechas. La reserva más amplia de 1.469 días para originales permanece intacta. Detener antes de B si se demuestra imposibilidad. B exige nueva autorización y ejecutable propio. Resumir por fecha, mes, año, ciclo y régimen documentado con denominadores, causas, incertidumbre y censura. Separar los casos indeterminados de los fallos confirmados. Probar 95 % global y por ciclo más continuidad estacional antes de considerar adquirir originales.

**Alternativa condicional.** Solo si el fallo queda delimitado al régimen de C1, someter a un protocolo nuevo los tres ciclos completos C2–C4, diciembre de 2018 a noviembre de 2021, 782 fechas nominales y mínimo 743, además de los mínimos por ciclo. Menor horizonte y potencia. Requiere justificación temporal, nueva aprobación y congelación antes de medir economía. No sustituye el resultado V1.

## Estación y custodia

Directorio externo `C:/MoneyWay/session/nq-jforex-temporal-v1-3c7a7e97`. Derivación del [lector R2](../nasdaq-jforex-api-qualification-v1/reader-r2.md) para [IHistory.getBars](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/IHistory.html). Aperturas inclusivas en milisegundos, fin tabular exclusivo. Demo local, secuencial, sin órdenes, sin acceso total ni lectura de credenciales. Solo hashes, contadores, tiempos y máscaras. El cliente JForex puede almacenar su caché ordinaria. Sigue vigente el [alcance de permisos](../nasdaq-jforex-api-qualification-v1/README.md) para calificación privada acotada. No consta licencia para conservación masiva.

Santiago debe aprobar el SHA-256 de approval.json exclusivamente para A. Antes de iniciar, cotejar exposición y procedencia externas, permisos y recursos, compilar localmente en Desktop y sellar la huella JFX efectiva en el registro de liberación junto con el hash aprobado. La clase de referencia no sustituye el binario de Desktop. El monitor rechaza la ausencia del registro. Abrir el monitor solo entonces, esperar LISTO y lanzar una única vez en Local Run. Sin reintentos. Un intento consumido exige conciliación. Tras COMPLETE, ejecutar audit.py sin red y verificar la cadena antes de emitir veredicto.

Guardas en GiB de disco, RAM disponible y margen de compromiso, 16/3,5/6,5 al iniciar y 10/3/6 continuos. Incremento privado máximo 512 MiB. Una llamada a la vez y permiso fresco por fila. La espera de inicio es de 20 minutos y el límite para enviar es de 10 minutos. Conservar el último registro ante fallo. Sin acceso a Validation o HeldOut, backtests, adquisición de precios, cambios de Demo MoneyWay, MT5, ACTIVE, V4/V5 ni ejecución operativa.
