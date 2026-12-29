# Nasdaq · Independent Historical Replication Recovery V1

28/12/2026 · **Calificación técnica completada. Siete ciclos bloqueados con la evidencia actual. Cinco ciclos candidatos a una enmienda, pendientes de acreditar cobertura completa.** La asociación direccional sigue abierta. Sin evaluación económica, apertura de reservas ni descarga del archivo completo.

[Contrato anterior a las consultas](contract.md) · [Resultados completos por intervalo](coverage.tsv) · [Herramientas de verificación](../../../tools/research/directional_recovery/) · [Antecedente](../nasdaq-opening-range-directional-replication-v1-execution/README.md)

## Qué cambió en el diagnóstico

La primera parada obligaba a cerrar el manifiesto anterior por la regla de un solo envío. No determinaba la retención general del proveedor. Al volver a consultar el diario local `2026-12-28@10.30.58.log` ya aparecían los 19 segmentos del periodo y el mensaje de JForex «No bars loaded» a las 19:23:49,269 Bogotá. Coinciden USATECH.IDX/USD, Bid M1 NO_FILTER, el inicio UTC y la apertura de la última M1 inclusiva. Ningún error de autorización o transporte correlacionado en los registros consultados.

La respuesta de getBars precede a la creación del parcial. [Reproducción local](../../../tools/research/directional_recovery/diagnose.py) del método aislado, sin invocar el lector en JForex. Una lista vacía termina en la guarda de extensión y un nulo falla la comprobación previa al recorrido. Ambos dan IOException y cero bytes. El original carece de número de filas y traza interna. El diagnóstico mejor sustentado es una respuesta sin barras que la guarda convirtió en error genérico. La rama exacta sigue sin acreditarse. El nuevo lector distingue esas respuestas y nunca escribe OHLCV.

La [documentación de la API](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/IHistory.html) confirma la semántica del intervalo. [IDataService](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/IDataService.html) informa de la primera vela por instrumento y periodo. El [histórico en Demo](https://wiki.dukascopy.com/en/development/strategy-api/historical-data/overview-historical-data/) se distingue de sus ticks en tiempo real. No se encontró una garantía oficial de continuidad M1 bilateral en todo el tramo. No se usaron canales alternativos.

## Calificación en JForex4 Demo Local Run

El servicio declaró la primera vela M1 el **19/09/2011 13:30 UTC**. No certifica todos los días siguientes. Hubo una lectura de metadatos y 64 consultas secuenciales de barras, sin reintento. De las 32 parejas, 29 devolvieron 1.830 filas por lado y tres devolvieron listas vacías en ambos. Se inspeccionaron en memoria 106.140 filas (53.070 por lado), con 37.000 minutos bilateralmente activos y válidos en los intervalos completos. El estado de la caché se inventarió antes y después. Se conservaron máscaras privadas, sin exportar cotizaciones.

| Ciclo dic–nov | Sondas compatibles | Pérdidas mínimas de pares si persisten los fallos | Techo sobre nominal | Mínimo 95 % |
|---|---:|---:|---:|---:|
| 2011–12 | 2/6 | 10 | 241/262 | 249 |
| 2012–13 | 2/4 | 5 | 246/260 | 247 |
| 2013–14 | 4/4 | 0 detectadas | 251/260 | 247 |
| 2014–15 | 4/4 | 0 detectadas | 252/261 | 248 |
| 2015–16 | 4/4 | 0 detectadas | 253/262 | 249 |
| 2016–17 | 4/4 | 0 detectadas | 252/261 | 248 |
| 2017–18, C1 | 6/6 | 0 detectadas | 252/261 | 248 |

Cada sonda exige 30 minutos bilaterales en cada apertura consecutiva y el último minuto del día objetivo. Los minutos interiores sin cotización no acreditan trayectoria. Una apertura ausente afecta al día y al siguiente de contado. El cierre ausente solo afecta al día. [Cálculo por unión de fechas](../../../tools/research/directional_recovery/bounds.py) para evitar doble conteo. Los máximos conceden todas las fechas no comprobadas. Se calculan con las nuevas sondas exclusivamente, sin arrastrar como ausentes las doce sesiones del envío consumido anterior. No se suman los dos diagnósticos.

- **2011.** Los objetivos 01/12, 14/12 y 21/12 dieron cero filas por ambos lados. En los dos primeros intervalos los ficheros Bid ya estaban vacíos, Ask carecía de fichero previo. En el tercero, 20–21/12, no existía caché previa en ninguno y las cuatro entradas nuevas quedaron a cero bytes. Los seis mensajes de ausencia del diario concuerdan. Esto debilita la explicación de caché previa como causa exclusiva y la de un fallo puntual de aquel bloque largo. No prueba una ausencia permanente en origen.
- **2012.** El 14/03 hay cuadrícula sin actividad en la apertura y cierre. El 11/12 solo 21 de 30 minutos activos impiden el precedente del 12/12. No se acredita una pausa por volumen cero.
- **2013.** Del 12 al 13/03 hubo 780 filas por lado incompatibles con la validación OHLCV, incluidas las aperturas y el extremo final. El código de máscara agrupa varias causas, incluida falta de planitud con volumen cero. No demuestra corrupción del proveedor ni identifica el campo. En ningún intervalo se detectaron cruces en las filas comparables.
- **Desde 12/06/2013 hasta 30/11/2018**, 24/24 puntos consecutivos compatibles, incluido el control de julio de 2018. Es el tramo más amplio respaldado por las sondas finales. La primera fecha compatible del tramo no determina el inicio exacto del histórico continuo. No hay medición diaria entre sondeos.

El primer ciclo por sí solo incumpliría incluso sin atribuir indisponibilidad a todo el bloque fallido. El segundo excede su holgura por un par bajo el validador vigente. El máximo global de 1.747/1.827 no salva los vetos anuales. Un error transitorio, diferencias de suministro y una caché negativa siguen siendo posibles en casos concretos. No se borró ni forzó la caché.

## Única propuesta de enmienda para revisión

Conservar cinco ciclos enteros diciembre de 2013–noviembre de 2018, con la apertura previa del **29/11/2013** solo como contexto. Las 22 sondas de esos ciclos pasaron. El contexto inicial no se verificó específicamente y sigue siendo obligatorio. Mantener las 1.305 fechas nominales, 1.260 de contado, mínimo 1.240 pares globales y 247, 248, 249, 248 y 248 por ciclo. Margen de 20 pérdidas abiertas, cuatro por ciclo. Las verificaciones de disponibilidad quedan registradas como exposición técnica. La [declaración y separación funcional](../nasdaq-opening-range-directional-replication-v1-execution/clearance.md) cubren este subconjunto sin solape económico identificado. No existe custodio humano independiente ni garantía sobre accesos no declarados.

| Escenario del plan | Potencia 5 pb | 7,5 pb | 10 pb | Efecto detectable al 80 % |
|---|---:|---:|---:|---:|
| Central | 18,8 % | 30,6 % | 44,9 % | 16,4 pb |
| Prudente | 13,9 % | 21,1 % | 30,1 % | 22,1 pb |

[Método original de planificación](../nasdaq-opening-range-directional-replication-v1/README.md), unilateral al 5 %, disponibilidad supuesta 0,95 de las abiertas, σ/D/p de 100/1,25/0,40 y 120/1,50/0,35. La disponibilidad para potencia no cambia el umbral formal. Frente al 55,9 % y 37,6 % originales a 10 pb, la capacidad de resolver efectos modestos baja. Uso posible como estimación histórica de precisión limitada. Sin confirmación financiera.

**Recomendación.** Someter a aprobación solo esa alternativa y la reducción mecánica de las mitades a 30 meses con corte 01/06/2016. Conservar los demás controles y congelar el nuevo alcance antes de adquisición completa. Primero calificar a ciegas todas las dependencias, incluidos precedentes, sin acceso a resultados. Mantener el protocolo original intacto si no se acepta la pérdida de potencia. Recuperar siete exigiría evidencia bilateral nueva para los fallos, sin reintento automático. Ninguna de esas acciones se inició.

## Trazabilidad

Estación privada `C:/MoneyWay/session/nq-history-check-v1-79fcdc1a`. Periodo de consultas de 19:57:10,453 a 19:57:39,824 Bogotá. Mínimos medidos de disco, RAM y margen de compromiso de 18,795, 3,937 y 9,376 GiB. Crecimiento privado máximo observado de JForex de 23,18 MiB. Permiso más antiguo al envío de 104 ms. Pruebas sintéticas de límites, máscaras y protocolo con JForex simulado. Relectura offline de los 65 permisos, envíos, respuestas y acuses, comparación de la tabla y comprobación independiente de los 61 minutos exigidos por intervalo.

| Artefacto | SHA-256 |
|---|---|
| contract.md LF | `25f50bc810edd2867cd547c809a6c961ca00345b7878078b271993eaca331c3e` |
| schedule.tsv | `737e832ab3485a0cf816279348a9f7d76963c3c16962a17d6f7496a1cbba4750` |
| manifest.json | `39d213accb2fd0b88fb870ccc5c6ada5af824b175ba01111cda2af936ba8ce34` |
| release.json | `84f75a27a10787e789251f6e226c342c3dc23369152e36657cded70139c63576` |
| receipts/complete.json | `edf5e5f7f66f74db0dc13794d09633f67100ddb0a850532d06da864a013a1dfb` |
| coverage.tsv LF | `4e9da597a0a3e63c610f10a8af35d2dc6dd7693ccda91e64053a66ffc5d4b164` |
