# US100 · calificación preliminar y requisitos de adquisición V5

Corte documental del 23 de diciembre de 2026. Fuentes públicas técnicas y
metadatos Development autorizados. Cero consultas de histórico protegido,
descargas, precios independientes, conexiones a terminal o sondeos a proveedor.
No existe inventario definitivo. Aplican [ADR 0033, propuesto](../decisions/0033-propose-isolated-nasdaq-independent-evaluation.md)
y [calificación anterior](nasdaq-independent-historical-dataset-qualification-v1.md).

## Qué está acreditado

| Fuente | Identidad y acceso | Cobertura y uso permitido |
|---|---|---|
| Primaria | OANDA_Global-Demo-1, US100 CFD, MT5 Demo, sin credenciales nuevas | Cuatro marcos demostrados en Development. Retención 2022–2025, primera y última fecha útiles por marco, ticks, calendario fechado y contrato histórico desconocidos |
| REST | La [documentación v20](https://developer.oanda.com/rest-live-v20/introduction/) y el [cuadro de disponibilidad](https://developer.oanda.com/rest-live-v20/api-comparison/) excluyen Global Markets | Descartada para esta división. Ninguna prueba de conexión |
| Transferencia | Dukascopy [USATECH.IDX/USD, US 100 Tech Index](https://www.dukascopy.com/swiss/english/cfd/range-of-markets/) | Instrumento CFD candidato, sin confirmación del inicio por granularidad ni de continuidad. Nuevo expediente, exposición, reloj y costes separados |

El [exportador histórico](https://www.dukascopy.com/swiss/english/marketwatch/historical/?ibref=8507&lang=en)
describe CSV gratuito desde ticks hasta mensual en general. El
[componente de exportación](https://www.dukascopy.com/api/data/get/historical-data-export)
ofrece Bid, Ask y volumen. Verificar específicamente USATECH y cada año antes
de atribuirle granularidades. El cuadro de mercados publicado indica en GMT
22:00–20:15 en verano y 23:00–21:15 en invierno de domingo a viernes con
pausas diarias. Obtener calendarios y cambios históricos por separado.
Los [términos de uso](https://www.dukascopy.com/swiss/english/legal-pages/terms-of-use/)
restringen uso, transferencia y redistribución. Exigir confirmación de licencia
para automatización, custodia y divulgación. Acceso público no acredita licencia
comercial. Sin compra ni contratación. Como presupuesto de escala, dos lados
a 128 bytes/barra y las cuatro mallas completas ocuparían 0,615 GiB antes de
índices y caché. Ticks sin presupuesto ni autorización. Cambian formación del
CFD, mezcla de liquidez, sesiones, spread y ejecución. No empalmar ni rellenar
OANDA con esa fuente. El déficit material de ambas aún no está acreditado.
No se propone proveedor C, futuro, índice de contado ni ETF.

### Evidencia local de capacidad, sin inferir retención del servidor

Verificados los hashes de 20 metadatos y su enlace a los originales fijados
en la [configuración anterior](nasdaq-integrated-v4-independent-economics-v1-configuration.json).
Los cinco paquetes autorizados suman 14.665.850 bytes lógicos. En sus metadatos
hay 139.862 registros brutos, incluidos prefijos y solapes. Biblioteca 5.0.6231,
build 6246 o 6411 y límite observado de 100.000.000 barras en esas extracciones.
No acredita una configuración actual ni que esos registros estén todos retenidos.

| Marco | Julio | Agosto | Sept. 1 | Sept. 2 | Octubre | Primera apertura cruda en estos originales de 2026 | Primera disponible en H-RETRO-04 |
|---|---:|---:|---:|---:|---:|---|---|
| H4 | 137 | 144 | 23 | 53 | 162 | 01 jul 00:00 | N/D |
| H1 | 525 | 552 | 49 | 132 | 621 | 01 jul 01:00 | N/D |
| M5 | 6.300 | 6.624 | 450 | 1.200 | 7.452 | 01 jul 01:00 | N/D |
| M1 | 31.499 | 33.120 | 3.179 | 10.380 | 37.260 | 01 jul 01:00 | N/D |

Esas fechas crudas no definen el inicio autorizado de puntuación.
En el [contrato de series](https://www.mql5.com/en/docs/constants/tradingconstants/enum_series_info_integer)
SERIES_SERVER_FIRSTDATE es global al símbolo. Separar primera fecha local por
marco, caché del terminal y sincronización. [CopyRates](https://www.mql5.com/en/docs/series/copyrates)
puede tener límites de barras o devolver una adquisición parcial. Ni error ni
caché vacía prueban ausencia de mercado. El [acceso Python](https://www.mql5.com/en/docs/python_metatrader5/mt5copyratesrange_py)
incluye ambos extremos y documenta UTC. Conservar el entero original y acreditar
por separado su semántica real en esta cuenta antes de proyectar. El
[acceso a ticks](https://www.mql5.com/en/docs/series/copyticksrange)
permite rangos y cambios de cotización en milisegundos, sujeto a sincronización,
memoria y disponibilidad. No demuestra que se retengan cuatro años.

## Independencia y trazabilidad

[Calendario nominal](nasdaq-integrated-v5-independent-economics-v1-inventory.json)
de 260, 260, 262 y 261 fechas por año. H-RETRO-03 es subconjunto. Intervalo
nativo [2021-12-27 00:00, 2026-01-01 08:00). La unión civil conservadora
con Bogotá bajo desplazamientos 0, +2 y +3 abarca 26 dic 2021 a 1 ene 2026
inclusive. Usar más offsets si la historia los requiere.
La comprobación local de V4 incluye prefijos y resolución, Development de
julio a octubre 2026, las dos ampliaciones de septiembre, mentor del 29 jun y
8 sep, revisión 22, 24 y 26 jun, Development 23 jun, Validation y HeldOut
25 y 30 jun y reservas 23 y 24 nov. Se excluye desde noviembre todo el tramo
operativo, incluidos replays y las siete observaciones del 14–18, 21 y 22 dic.
Los cinco rangos exactos y las excepciones se conservan en el
[protocolo V4](nasdaq-integrated-v4-independent-economics-v1-protocol.md).
Sin intersección registrada. Contrastar además antes de consulta registros
externos, accesos humanos, gráficos del mentor, replays, exportaciones, cachés,
otros alias y fuentes, incluidos intervalos fuera de fechas puntuadas.
Una coincidencia o incertidumbre bloquea la fecha y todo tramo afectado por
su prefijo o gestión. Registrar la decisión sin selección por retorno.
Sin atestación completa, las 1.043 fechas siguen pendientes, no excluidas.

## Custodia solicitada

1. El propietario firma el [alcance de adquisición](nasdaq-integrated-v5-independent-economics-v1-custody-request.json)
   con identidad de custodio independiente, destino local exclusivo y sin
   sincronización, control de acceso, identidad y hash del exportador revisado,
   verificación de funciones separadas y aceptación del protocolo propuesto.
   Guardar firma y registro de accesos fuera de Development. La carpeta por sí
   sola no acredita separación. Detenerse si estos controles no existen.
2. Referencia procedural local de julio, archivo
   `C:/MoneyWay/session/nasdaq-retrospective-development-202607-202608-v1/2026-07/acquire.py`,
   SHA-256 `3240c3ac2e1830ec2da325c1a311a19de3fdb7b2d5715b49ad0a6e8a4da29b07`.
   Sus rutas, fechas y conexión son específicas de Development. No ejecutarlo
   sobre el tramo nuevo. El custodio verificará la versión acotada de
   copy_rates_range en su entorno ya autorizado y aislado. Sin iniciar otra
   terminal operativa ni tocar configuración, cuenta, observador o collector.
   Acreditar identidad Demo, proveedor, servidor, símbolo no personalizado,
   versión, sincronización y límites antes y después. No incorporar secretos.
3. Primero calificar extremos de retención por año y marco en cuarentena.
   Si se autoriza cada bloque en el mismo instrumento firmado, recorrer años
   cronológicamente por mes, un marco a la vez. Pedir desde inicio hasta
   fin exclusivo menos un segundo. Vigilar memoria, caché y disco físico.
   Detener ante una respuesta truncada, divergencia o consumo excesivo.
   Guardar un único original binario por tramo en creación exclusiva, sin
   pickle. Hash de bytes originales, metadatos firmados y paquete derivado
   reproducible. Reutilizar referencias al prefijo sin duplicar originales.
   No autorizar consultas fuera del intervalo, selección por señales ni ticks.
4. El custodio publicará exclusivamente inventario e integridad con cada fecha,
   incluso ausente, proveedor, instrumento, build, hash de herramienta, permisos,
   solicitud, span real, conteos, gaps, duplicados, calendario, cierres, versión
   del mapa temporal, controles de disponibilidad, warm-up y fin de gestión,
   exposición, clasificación y razones, hashes por tramo y globales, tamaños
   lógicos y asignados, fecha de adquisición, firmante y registro de accesos.
   Ningún OHLC, gráfico, candidato, conteo condicionado por estrategia o retorno.
   No sobrescribir este inventario preliminar. Emitir uno definitivo separado.
5. Una futura apertura exige autorización distinta del alcance, lector aislado
   revisado con pruebas negativas, registro externo vinculante de sellos de
   protocolo, motores, configuración, binario, transcripción e inventario,
   rol, fechas y límites. Denegar enlaces y sustituciones antes de E/S.
   Registrar consumo de liberación única antes de abrir, verificar integridad,
   ejecutar todo hasta el fin fijado y publicar atómicamente. Fallo técnico
   requiere revisión y entradas idénticas. No se ofrece comando independiente.

## Tiempo y precios ejecutables

La [guía regional de MT5](https://help.oanda.com/bvi/en/faqs/mt5-user-guide-bvi.htm)
describe cierre diario de Nueva York y servidor GMT+2 estándar, GMT+3 estival.
El [calendario regional](https://help.oanda.com/bvi/en/faqs/hours-of-operation.htm)
advierte de festivos y DST. No se halló en estos documentos una historia
autenticada por fecha de cada sesión US100 de 2022–2025. Exigir tablas de
vigencia por servidor e instrumento, cambios de definición, días especiales,
interrupciones, horas repetidas y correspondencia inequívoca UTC. Distinguir
DST de mercado del de servidor. Contrastar H4 con fronteras nativas y
[horario del símbolo](https://www.mql5.com/en/docs/marketinformation/symbolinfosessiontrade).
Una consulta del calendario vigente no certifica su historia.
Rechazar barras en formación, repetir índice sobre cada malla y preservar
ausencias. No inferir un cierre oficial de un silencio. Ni la hora del fichero
ni la hora de consulta autentican disponibilidad al cierre histórico.

| Nivel | Dato y tratamiento |
|---|---|
| Observado | Development acredita OHLC, volumen de ticks y geometría modelada. Coste contemporáneo completo ausente. La columna spread de un rate no es una trayectoria Bid/Ask ni un fill |
| Documentado | Según [ejecución OGM](https://help.oanda.com/bvi/en/faqs/trade-nonexecution-reasons.htm), compra abre Ask y sale Bid, venta abre Bid y sale Ask. Revisar por época [activación, spreads y saltos](https://help.oanda.com/bvi/en/faqs/market-conditions-spreads-impact.htm). La [financiación](https://www.oanda.com/bvi-en/cfds/financing-costs/) puede aplicar al cruzar 17:00 ET. Contrastar fecha, corte, instrumento y cargos antes de asumir siquiera cero |
| Sensibilidad | Escenarios 0,05 y 0,10 R por resuelta, sin nueva geometría, una deducción única, nunca calibrada al resultado |
| Desconocido | Spread intraminuto, secuencia, liquidez, deslizamiento, fills, comisiones, financiación y ajustes por fecha. No sustituir por una instantánea contemporánea de otra época |

Para una futura autorización verificar [especificaciones de símbolo](https://www.mql5.com/en/docs/constants/environment_state/marketinfoconstants)
y [contrato monetario](nasdaq-demo-execution-costs-v1.md). Vincular vigencia,
identidad, lado, tamaño y lotes mínimo, máximo y paso, capacidad, punto, tick,
valor de tick de ganancia y pérdida, tamaño de contrato y divisas de abono y
cargo. Valor por punto para el lote bajo cálculo lineal mediante valor de tick
por punto/tamaño de tick, verificando conversión y dirección. Usar el riesgo
inicial en moneda, sin confundir el valor por punto con el tamaño de tick.
R neto respaldado requiere beneficio conciliado de fills más flujos firmados,
dividido por riesgo monetario inicial. No volver a restar spread ya incorporado.
Un salto adverso, toque simultáneo o apertura fuera del bracket conserva la
semántica bruta congelada y se revisa por separado para ejecución. No inferir
precios ejecutables de la vela. Si no hay fills históricos de operaciones
contrafactuales, como máximo cabrá un escenario condicionado con modelo y
datos de cotización autorizados previamente. El actual lector deja NetR N/D.

## Presupuesto físico previo

Cota de calendario continuo para 1.466 días y 8 horas incluyendo extremos,
1.758 filas por día en los cuatro marcos, 2.577.814 filas. Los 5 días y 8 h
externos suman 9.376 filas, ya incluidos. Con el NPY observado de 60 bytes
por fila, 0,144 GiB. A 128 bytes, 0,307 GiB. Normalización al promedio
Development de 104,86 bytes por fila daría 0,252 GiB. Son estimaciones
lógicas. Los directorios, clústeres, caché y escritura temporal se miden
por variación física del volumen y asignación por artefacto en custodia.

| Partida | Reserva GiB | Control |
|---|---:|---|
| Originales e índices | 0,50 | 0,125 por lote anual con extremos incluidos |
| Derivados normalizados | 0,50 | 0,125 por año, producción diferida, nunca duplicar originales |
| Evidencia y cuaderno de custodia | 0,25 | Sin publicaciones por minuto |
| Caché de terminal y proveedor | 2,00 | Incremento físico máximo, puede crecer al sincronizar |
| Resultados compactos y trazas | 0,50 | 29.204 filas nominales, sin materializar todos los prefijos |
| Compilación futura | 1,50 | Reserva separada, nunca simultánea |
| Trabajo y margen de asignación | 0,75 | Un mes por marco, trazas por identidad, sin duplicar todo el intervalo |
| **Techo de planificación** | **6,00** | Exigir al menos 16 GiB físicos al inicio para mantener 10 GiB libres |

Presupuesto, no medición de utilización futura. Verificar volumen y ACL del
destino y caché, y saldo proyectado de cada uno antes de cada bloque.
Un mes de 31 días tiene como máximo 54.498 filas de los cuatro marcos,
6,66 MiB a 128 bytes por fila. Limitar el incremento de RAM privada del
proceso a 512 MiB en la prueba de capacidad, con al menos 3,5 GiB físicos
y 6,5 GiB de margen de compromiso al empezar. Medir también la caché ajena
al proceso. Si se proyecta menos de 10 GiB libres, 3 GiB de RAM disponible
o 6 GiB de margen de compromiso, detener en último bloque válido sin borrar.
Ante exceso usar almacenamiento local dedicado bajo custodia y nuevo alcance
firmado. Ticks excluidos. Para otra fase estimar por tramo como filas por
segundo × segundos × bytes por fila antes de incluirlos.
