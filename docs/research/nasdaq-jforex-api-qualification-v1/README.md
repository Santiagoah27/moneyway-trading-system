# JForex · Calificación histórica mediante API V1

**GO para el sondeo privado y acotado. NO GO para la adquisición completa.** El procedimiento documentado por el proveedor respalda las lecturas de calificación por su API. Se separan autorización de uso, preparación técnica e historial efectivamente recibido.

[Manifiesto](manifest.json) · [Registro de cobertura](coverage.tsv) · [Sello de las 34 lecturas](../nasdaq-jforex-20200114-qualification-v1/qualification-manifest.json)


## Estado del sondeo

Al corte documental, el monitor esperaba el inicio en JForex Desktop. Cero solicitudes de mercado enviadas, cero respuestas de la API, 17 fechas sin sondear. La compilación de referencia y la preparación de las guardas son verificables. Falta iniciar el lector local en la sesión Demo del propietario. No se abrió otro cliente ni se accedió a credenciales. Las fechas pendientes cuentan como no medidas, sin clasificarlas como vacíos del proveedor.

| Año | Fechas fijadas | Con par de lados observado | Prefijo M1/M5 íntegro observado | Pendientes |
|---|---:|---:|---:|---:|
| 2017 | 1 | 0 | 0 | 1 |
| 2018 | 4 | 0 | 0 | 4 |
| 2019 | 4 | 0 | 0 | 4 |
| 2020 | 4 | 1 | 1 | 3 |
| 2021 | 5 | 0 | 0 | 5 |

La única fecha con datos es el 14/01/2020 UTC. El 14/04, 14/07 y 13/10 de 2020 siguen pendientes. La muestra tiene 1.335 aperturas por lado, 267 M5 completas y prefijo estricto íntegro incluso al apartar dos minutos Bid planos. Se reconfirmaron los dos hashes de origen. No usar una fecha como estimación de las 1.043.

## Reanudación

Directorio externo de la estación `C:/MoneyWay/session/nq-jforex-qualification-v1-efa075b3`. El lector y el monitor quedan fuera de MoneyWay. El monitor espera hasta veinte minutos desde su arranque. Antes de iniciar comprobar que esté activo, que el PID corresponda a la única sesión JForex4 Demo y que la carpeta NQ17_8504ae38 bajo Strategies/files siga vacía. Si expira, volver a armarlo con el PID verificado antes de abrir el lector. Si ya hay marcas, revisar el registro, sin lanzar otro proceso ni borrar el directorio.

El propietario abre View → Strategies → Open en [JForex4](https://wiki.dukascopy.com/en/manuals/jforex4-desktop/strategies). Si la versión requiere Import a JCloud, revisar el código y decidir sobre la importación exclusiva de NQ17Probe.java. Contiene las fechas y el identificador del plan, sin precios ni secretos. Elegir Local run y Start una sola vez. No habilitar acceso total. La alternativa es Historical Data Manager desde Tools, exclusivamente para las fechas que sigan sin intento. Usar los mismos días UTC, M1 y ambos lados, preservando CSV y filtros. Reconciliar el estado antes de cambiar de vía para no duplicar consultas.

## Permisos y alcance de la decisión

El propietario confirmó la aceptación de las condiciones generales de Demo y autorizó las 34 consultas selladas para investigación privada. La lectura conjunta de las instrucciones del proveedor da fundamento para usar el mecanismo oficial autenticado de JForex en Demo y guardar evidencia técnica local de esta calificación. No se identificó una prohibición específica de ese flujo. No se afirma una licencia ilimitada para construir, redistribuir, comercializar o mantener indefinidamente una base de precios. La autorización de adquisición de cuatro años queda fuera de esta decisión.

| Evidencia oficial revisada el 28/12/2026 | Aplicación |
|---|---|
| [Condiciones del sitio, §3 Restrictions on Use](https://www.dukascopy.com/swiss/english/legal-pages/terms-of-use/) | Restringen el uso del contenido del sitio para bases de datos y la extracción automática del sitio sin consentimiento previo escrito. El sondeo no descarga cotizaciones por la web, ni usa su widget ni raspa una página. |
| [JForex API](https://www.dukascopy.com/swiss/english/forex/api/jforex-api/) y [SDK](https://wiki.dukascopy.com/en/development/get-started-api/use-jforex-sdk/download-jforex-sdk/) | Dukascopy documenta aplicaciones Java autenticadas e históricos. Para aprovechar la sesión existente se eligió Desktop local. No se necesita iniciar otra sesión SDK ni ejecutar el tester. |
| [Write bars in CSV](https://wiki.dukascopy.com/en/development/strategy-api/practices/write-bars-in-csv) | Ejemplo explícito de escritura local de barras en GMT mediante onBar. Es evidencia de uso previsto. Para recuperar fechas pasadas se requiere IHistory. Se descarta la solicitud de acceso total del ejemplo. |
| [IHistory en Demo](https://wiki.dukascopy.com/en/development/strategy-api/historical-data/overview-historical-data/) y [getBars](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/IHistory.html) | El histórico que entrega Demo procede del histórico del proveedor. No se requiere una cuenta real. Primera y última apertura son inclusivas. El histórico no acredita el precio ejecutable de Demo. |
| [Historical Data Service](https://wiki.dukascopy.com/en/development/strategy-api/historical-data/historical-data-service) | IDataService permite consultar el inicio de disponibilidad de una serie. No demuestra continuidad. Se omitió esa llamada adicional. |
| [Historical Price Data](https://wiki.dukascopy.com/en/development/data-export/) | Documenta programación y almacenamiento mediante S3 Requester Pays, un canal separado. Sin consultas, credenciales ni cargos de AWS. |

Inspección local limitada a avisos y firmas públicas de la instalación. JForex4 4.9.16 Demo, API 4.9.8. Los archivos LICENSE y NOTICE del lanzador identifican componentes Apache, QOS y otros terceros. No licencian los precios. Los encabezados de IContext e IHistory reservan los derechos de Dukascopy y remiten a las condiciones aplicables. Los JAR de API, fuentes y Desktop revisados no contienen un documento independiente de licencia de datos identificable por nombre ni una autorización comercial. No se leyó el almacén de acceso. El contrato particular de la cuenta no está acreditado por esos JAR. La autorización del propietario para consultar no sustituye los derechos del proveedor.

## Ejecución acotada

La herramienta externa `NQ17Probe.java` usa el ciclo IStrategy de JForex únicamente como entrada local al servicio histórico. Comprueba DEMO y LOCAL. El único método de consulta de barras es IHistory.getBars para USATECH.IDX/USD, Period.ONE_MIN, BID y ASK, 00:00–23:59 UTC. Sin suscripciones nuevas, lectura de cuenta, órdenes, reloj de negociación, ticks solicitados, backtests ni acceso de red propio. Eventos de mercado y de cuenta sin procesamiento. Se detiene a sí misma al terminar. La compilación de comprobación usó el compilador ECJ incluido y la API local. Esto no compila MoneyWay.

Se usó IContext.getFilesDir, previsto por las interfaces locales para archivos sin RequiresFullAccess. El monitor independiente verifica el hash del lector y de [remaining.tsv](../nasdaq-jforex-20200114-qualification-v1/remaining.tsv), secuencia, día y lado antes de entregar cada permiso. Solo acepta un directorio nuevo o vacío. Exige reservas de 10/3/6 GiB en disco, RAM y margen de compromiso y limita el crecimiento privado del proceso a 512 MiB en los controles por lectura. Ninguna llamada puede avanzar por falta de permiso. Durante una llamada en curso el monitor puede detener las siguientes, sin interrumpir el terminal. La reserva superior de 16/3,5/6,5 GiB corresponde al inventario completo. No se autoriza ese paso.

Cada respuesta se reduce localmente a SHA-256 de tiempo, OHLC y volumen con representación Double.toString, comas y LF, recuento y mapas de minutos. Sin archivo de cotizaciones del lector ni publicación de precios. El cliente del proveedor puede usar su propia caché. Una marca sent consume el intento antes de invocar getBars. Sin reintentos ni repetición de enero. Ante fallo conservar el estado y conciliar los intentos antes de preparar los pendientes.

## Lectura de la cobertura

La [muestra manual](../nasdaq-jforex-20200114-qualification-v1/README.md) conserva su procedencia. El [filtro NO_FILTER](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/Filter.html) conserva planos. La tabla distingue presencia conjunta de ambas series y una sensibilidad conservadora que separa minutos planos, volumen cero o lados cruzados. Un minuto plano con volumen positivo requiere revisión. No es por sí mismo una pérdida de cobertura. Las dos lecturas no son reglas nuevas de selección.

Cada grupo completo UTC exige todos los minutos del bloque contiguo de 5, 60 o 240. El prefijo de decisión requiere 539 M1 y 107 M5 con cierres anteriores a 16:00 UTC. Contar aparte las 149 M1 que abren desde las 13:30 y cierran antes de las 16:00. Huecos en minutos UTC desde medianoche con fin exclusivo. ND denota ausencia de medición. El primer minuto faltante desde las 15:59 sirve para estudiar la gestión. La jornada UTC sola no acredita las 15 H1 de preparación, 40 horas H4, ni toda la gestión hasta las 05:00 UTC siguientes. Sin extrapolar elegibilidad, equiparar proveedores, unir porcentajes de filtros desconocidos ni imputar costes de ejecución a partir de cierres.

Se mantiene la exigencia del [protocolo](../nasdaq-strategic-discovery-v1/README.md) de 95 % global y en cada ciclo, sin pérdida estacional sistemática. Mínimos nominales 991/1.043 y 248/261, 247/260, 248/261 y 248/261. Las 18 fechas no acreditan por sí solas ese umbral. No se abrieron Validation ni HeldOut. Sin cambios en Demo MoneyWay, MT5, collector, ACTIVE, Integrated V4/V5, broker o admisión canónica.

## Recursos y tiempo

La muestra manual ocupa 160.395 bytes lógicos por par. Si se conservaran CSV equivalentes, los 17 pares sumarían aproximadamente 2,60 MiB. Para el sondeo por API se retienen solo registros técnicos, con presupuesto de 64 MiB más la caché de JForex. Con 1–10 s hipotéticos por lectura, 34 lecturas consumirían 34–340 s más arranque y guardas. No es una medición de latencia.

Para 1.469 días UTC incluyendo márgenes, prever 50 particiones mensuales secuenciales. Hasta 5.165.004 filas en ambos lados y cuatro marcos, 0,289–0,616 GiB a 60–128 bytes por fila y reserva de 6 GiB físicos sin ticks. Si se leyera un día por lado, serían hasta 2.938 llamadas, 49–490 min bajo el mismo supuesto. Medir el primer lote y confirmar la licencia de conservación antes de comprometer recursos. No se autorizó esta adquisición.
