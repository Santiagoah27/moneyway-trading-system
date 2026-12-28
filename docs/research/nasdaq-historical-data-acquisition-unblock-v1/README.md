# Historical Data Acquisition Unblock V1

28/12/2026 · Bogotá · base dev `f3e829b40b1f03379c4be055a03523d0fcc832a8`

**Pendiente del primer par de CSV. NO GO para los cuatro años.** El propietario informa que tampoco logró recuperar enero de 2020 manualmente en MT5. Se mantiene la [preselección](../nasdaq-strategic-discovery-v1/calendar.tsv). No existe aún un resultado empírico de Dukascopy para el 14 de enero. La ausencia de exportación no cuenta como fallo de cobertura del proveedor.

[Manifiesto de revisión](acquisition-manifest.json) · [Calificación previa](../nasdaq-alternative-historical-data-qualification-v1/README.md) · [Protocolo aprobado](../nasdaq-strategic-discovery-v1/README.md)

## A · Primer paso, JForex Demo

1. Entrar personalmente en [JForex de escritorio](https://www.dukascopy.com/swiss/english/platforms/jforex/) con la opción Demo gratuita. Revisar las condiciones de la cuenta y la exportación para uso privado. No compartir credenciales. El [manual de escritorio](https://wiki.dukascopy.com/en/manuals/jforex4-desktop/workspace) incluye Historical Data Manager en Tools. El [enlace web histórico](https://www.dukascopy.com/swiss/english/marketwatch/historical/) redirigió a inicio en esta revisión.
2. Elegir USATECH.IDX/USD, vela de tiempo de un minuto, UTC/GMT, solo 14/01/2020, desde 00:00 inclusive hasta el cierre del día. Si se pide última apertura inclusiva, 23:59. Si el final es exclusivo, 15/01 a las 00:00. Exportar Bid y Ask en CSV originales separados a Descargas. Conservar nombres y precisión, sin interpolar ni ocultar huecos. Guardar evidencia de selección, versión, zona y filtros sin identificadores de cuenta.
3. Comunicar ubicación y condiciones aplicables. La [exportación histórica](https://www.dukascopy.com/api/data/get/historical-data-export) contempla ambos lados. [Dukascopy](https://wiki.dukascopy.com/en/development/strategy-api/historical-data/overview-historical-data/) distingue el histórico servido en Demo del flujo en tiempo real. La función de descarga permite plantear la muestra privada. Falta acreditar uso local, conservación, copia, agregación y publicación de metadatos bajo el acuerdo aplicable. Sin redistribuir datos. Las [condiciones del sitio](https://www.dukascopy.com/swiss/english/legal-pages/terms-of-use/) limitan automatización y creación de bases de datos. No se automatizó ese sitio.

No se detectaron ficheros coincidentes en las ubicaciones locales de entrada revisadas ni una sesión JForex disponible. Se solicitó al propietario esta única exportación. Las otras 17 fechas quedan cerradas hasta comprobar la primera y el permiso para repetir sin costes.

### Verificador offline preparado

Directorio de estación `C:/MoneyWay/session/nq-historical-unblock-v1-f3e829b4/`. Contiene instrucciones, `check_jforex_20200114.py` y una carpeta de evidencia separada. El verificador de muestra es una utilidad local de lectura sin conexión, ajena al producto. Huella en el manifiesto. Con Python 3.13 para Windows recibe las rutas originales Bid y Ask por ese orden y emite metadatos por salida estándar. Es específico de la primera fecha y de CSV en inglés con hora UTC inequívoca. Otro esquema exige revisarlo antes de leer. No editar los originales.

- Verificar manualmente procedencia, símbolo, vigencia de la escala, lado y apertura frente a cierre. La coincidencia del nombre no autentica un CFD. Registrar SHA-256 de cada original, bytes lógicos, asignación de archivo en Windows, precisión decimal, hora y parámetros. Mantener los originales fuera de Git.
- Se comprobaron con datos sintéticos 1.440 minutos por lado, 539 M1 y 107 M5 del prefijo, un hueco, duplicados, una fecha incorrecta, zona distinta o ausente, OHLC incoherentes, lados invertidos, volumen cero y medición de bytes asignados. Los dos archivos temporales sintéticos tenían 61.958 bytes lógicos y 65.536 asignados cada uno. Estos números solo comprueban la herramienta.
- Separar ranuras comunes de minutos con volumen ausente o cero, precios planos o lados incoherentes. Revisarlos sin descartarlos automáticamente ni convertir rellenos en cotizaciones. La utilidad cuenta grupos temporales completos, sin calcular señales, beneficios ni velas de estrategia.

## B · Alternativa S3 con presupuesto limitado

La [guía oficial](https://wiki.dukascopy.com/en/development/data-export/) indica `cfg-public-proper-wallaby` en eu-west-1. [Requester Pays](https://docs.aws.amazon.com/AmazonS3/latest/userguide/RequesterPaysBuckets.html) exige solicitudes autenticadas y aceptación de facturación. Sin uso de AWS privado, sin consultas al bucket ni cargos. El código del instrumento en ese bucket sigue pendiente. No asumir que un catálogo de otro canal acredita su presencia.

**Si falla A**, el propietario puede autorizar primero una única consulta ListObjectsV2 al nivel raíz con delimitador /, sin paginación automática ni descargas. El propietario la ejecutaría desde su entorno autenticado. No hay que enviar claves. Confirmar que el prefijo pertenece al CFD exacto. Detener si no aparece, si se trunca el listado o si falta derecho de uso. Solo con autorización de cargos y uso, consultar tamaño y descargar la clave exacta `<prefijo>/2020/00/14_ticks.bi5`, máximo 10 MB decimales. Sin enumerar otros días. El mes parte de cero. El formato documentado es LZMA diario, registros big-endian de 20 bytes con milisegundos desde medianoche UTC, Ask, Bid y volúmenes. Comprobar divisor de precio y orden de eventos en una referencia autorizada antes de derivar M1. El verificador CSV no decodifica BI5.

Estimación conservadora de red pública, sin franquicias. El [catálogo regional AWS](https://pricing.us-east-1.amazonaws.com/offers/v1.0/aws/AmazonS3/current/eu-west-1/index.json) consultado indica 0,005 USD/1.000 LIST y 0,0004 USD/1.000 GET o HEAD estándar. Usamos 0,09 USD/GB en el [ejemplo oficial de salida a Internet desde Irlanda](https://aws.amazon.com/s3/pricing/). Los 0,02 USD/GB de la wiki no acreditan la tarifa del trayecto al portátil.

| Escenario sin reintentos | LIST | HEAD + GET | GB de datos supuestos | USD estimados |
|---|---:|---:|---:|---:|
| Solo prefijos | 1 | 0 | 0 | 0,000005 más respuesta |
| Una fecha | 2 | 2 | 0,010 | 0,000911 |
| 18 fechas en total | 19 | 36 | 0,180 | 0,01631 |
| 1.469 días a 0,1 MB/día | 51 | 2.938 | 0,1469 | 0,01465 |
| A 1 MB/día | 51 | 2.938 | 1,469 | 0,13364 |
| A 5 MB/día | 51 | 2.938 | 7,345 | 0,66248 |

Los ejemplos incluyen margen de solicitudes de listado. Excluyen respuestas de metadatos, impuestos, almacenamiento local y posibles recargos. La distribución de tamaños de USATECH es desconocida. Propuesta de límite interno de 0,01 USD para el primer día y 0,05 USD acumulados para los 18. No es una garantía de factura ni autorización de gasto. Revalidar precio, región, clase y derechos antes de actuar. Un bucket sin este CFD descarta la vía. No se ha demostrado superioridad de S3.

## C · Respaldo FXCM

Se hizo un HEAD sin cuerpo a la [ruta de muestra semanal](https://candledata.fxcorporate.com/m1/NAS100/2020/3.csv.gz) a las 15:14:59 UTC según fecha HTTP del 28/12/2026. Respondió 404. La [lista pública de velas](https://github.com/fxcm/MarketData) no incluye NAS100. No se descargó una semana ni se extrapoló ese 404 al servidor autenticado.

Solo si se descarta A y se decide usar FXCM, entrar en una cuenta Practice propia, suscribir NAS100 en Trading Station y abrir [Basic Historical Data Downloader](https://www.fxcmapps.com/en/apps/basic-historical-data-downloader) después de suscribirlo. Requiere formulario y clave de registro por correo. Según la [guía](https://assets.fxlib.app/hk/doc/fxcmapps/guide-basic-historical-data-downloader.pdf), elegir Demo, Data Parameters en UTC del mismo día, Instrument NAS100, Type of Data Bid and Ask, Time Interval 1 minute y salida CSV a directorio propio. Revisar licencia de la aplicación y [condiciones del sitio](https://www.fxcm.com/markets/legal/website-terms-and-conditions/) antes de conservar o reutilizar. No instalar otra plataforma mientras se intenta A.

La aplicación anuncia hasta diez años y uso en backtesting. Falta comprobar el símbolo en esa cuenta y la retención efectiva desde 2017. [FXCM](https://www.fxcm.com/markets/help/indices-nas100/) identifica como subyacente el futuro E-mini Nasdaq 100. Un punto representa 1,0 de precio. Un spread objetivo no aporta una trayectoria histórica. Calificar esta fuente por separado desde el primer día si se cambiara de canal.

## Decisión y lote posterior

Se mantienen los contratos de [replay multitemporal](../../../src/backend/MoneyWay.Application/MarketData/Replay/CanonicalMultiTimeframeReplayCursor.cs) y la [revisión de compatibilidad](../nasdaq-alternative-historical-data-qualification-v1/README.md). Un solo proveedor y símbolo por población, sin mezclar fuentes. Conservar coordenada de origen, UTC y Bogotá. Agregar intervalos cerrados por la izquierda por lado, con 5/60/240 componentes o marca de incompletitud. Disponibilidad modelada al cierre, respetar StrategyReplayContext.AsOfUtc. Ninguna evidencia de recepción prospectiva. Sin adaptador productivo.

En Bogotá el prefijo desde 02:00 y con cierre anterior a 11:00 requiere aperturas 07:00–15:58 UTC M1 y 07:00–15:50 UTC M5. Verificar el intervalo de decisiones desde 13:30 UTC. Separar H1 de Asia y Londres (9 y 6), diez H4 en 40 horas, equivalencia del anclaje de controles y gestión hasta primer hueco o 05:00 UTC siguiente. Una sola jornada UTC no acredita calentamiento ni gestión completa. Sin consultas adyacentes ni rellenos. Las barras por lado permiten estudiar precios agregados. Solo cotizaciones emparejadas por evento acreditan el diferencial simultáneo. Faltan además ejecución por tamaño, comisiones, deslizamiento, latencia, financiación, ajustes y divisa.

Si el día inicial es satisfactorio, verificar exclusivamente las otras 17 fechas selladas sin coste adicional y por la misma vía habilitada. El lote mayor requiere una aprobación distinta, 50 particiones mensuales UTC con extremos recortados y un proceso secuencial. Sellar originales y copia permitida, procesar en memoria por día, arrastrar contexto sin duplicarlo, comprobar hashes antes de reanudar. Máximo lógico OHLC de ambos lados 0,289–0,616 GiB. Reservar 6 GiB físicos sin ticks. Para S3 sumar al menos dos veces el volumen comprimido y espacio de proceso. Medir el primer bloque antes de seguir. Guardas del manifiesto obligatorias. El umbral del 95 % global y por ciclo y la ausencia de pérdidas estacionales sistemáticas siguen vigentes.

No se adquirieron precios, no se abrieron otras poblaciones ni se ejecutaron estrategias. Se preservan Validation, HeldOut, Demo, collector, MT5, main y las hipótesis congeladas. El estudio carece de admisión canónica y ejecución de broker.
