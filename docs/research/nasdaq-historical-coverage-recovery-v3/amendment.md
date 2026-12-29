# Historical Coverage Contract & Replication Recovery V3

Enmienda autorizada por Santiago el 28/12/2026 sobre `77fc59cfa343dc0b7bda24fddbba4124d223111c`. Vigencia para V3 antes de abrir resultados económicos. Ya se conocían los problemas de cobertura de V2. Se conserva su [veredicto histórico](../nasdaq-independent-directional-replication-v2/README.md), sin recalificarlo. Siguen vigentes [población, ventanas y estadística](../nasdaq-independent-directional-replication-v2/amendment.md), [estabilidad](../nasdaq-opening-range-directional-replication-v1-execution/amendment.md) y [separación funcional](../nasdaq-opening-range-directional-replication-v1-execution/clearance.md). No se ha identificado exposición económica nueva de estas fechas. Sigue sin existir independencia organizativa. Bloquear si aparece evidencia incompatible.

## Tres controles distintos

1. Disponibilidad. Registrar filas M1 recibidas y su actividad observable por lado en la cuadrícula de JForex. No inferir de una marca de tiempo que exista una cotización activa.
2. Custodia. Conservar la cuadrícula completa, incluso en sesiones no evaluables. El lector NQDirectionV2 y su plan no cambian. Revalidar las primeras siete solicitudes bajo el sello original y continuar en 8, Ask del bloque 4. Máximo 197 envíos nuevos, hasta el 204, sin repetir. Mantener permisos por envío, modo Demo local, control de volumen de datos, integridad temporal, OHLCV, cruces, huellas anteriores y cadena de recibos. El archivo completo exige 102 parejas selladas y 5.262.540 filas. Sin corte por insuficiencia estadística. Los fallos técnicos o de recursos sí detienen el flujo. Guardas iniciales de disco, RAM y margen de compromiso de 16/3,5/6,5 GiB, continuas de 10/3/6 GiB y crecimiento privado de JForex máximo de 512 MiB.
3. Admisión económica. Solo tras cotejar el archivo completo, las 14 referencias NO_FILTER de C1 y las 44 máscaras técnicas solapadas. Sin liberación de resultados parciales. Si pasan el umbral y las demás guardas, ejecutar una medición y una reproducción de integridad. Exigir hashes iguales antes de publicar.

## Denominadores

Una fecha de cierre programado carece de ocasión para observar la ventana de contado. Penalizar la disponibilidad del proveedor por ese cierre eleva el porcentaje efectivo de sesiones abiertas exigido y lo hace depender de la composición del calendario. El mínimo V3 es el entero superior de 95 % de las sesiones abiertas según el calendario ET congelado. Nunca inferir apertura o cierre por presencia de precios. Conservar cierres breves, interrupciones parciales, sesiones sin evidencia y anomalías dentro del denominador abierto. Los cierres completos programados permanecen en el inventario y en los bloques estadísticos. No se modifica el conjunto de filas que se habría observado con las mismas máscaras.

| Diciembre–noviembre | Nominales | Cierres | Abiertas | Mínimo V3 | Mínimo nominal V2 |
|---|---:|---:|---:|---:|---:|
| 2013–14 | 260 | 9 | 251 | 239 | 247 |
| 2014–15 | 261 | 9 | 252 | 240 | 248 |
| 2015–16 | 262 | 9 | 253 | 241 | 249 |
| 2016–17 | 261 | 9 | 252 | 240 | 248 |
| 2017–18 | 261 | 9 | 252 | 240 | 248 |
| Global | 1.305 | 45 | 1.260 | 1.197 | 1.240 |

Se exigen a la vez todos los mínimos V3. En conjunto los cinco mínimos suman 1.200. Publicar las dos tasas con idéntico numerador. El valor nominal sobre el archivo nuevo es un diagnóstico adicional, sin sustituir el corte previo de V2.

## Actividad y dependencias

[IBar.getVolume](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/IBar.html) agrega volúmenes asociados a los mejores precios de cada tick. No constituye un conteo de operaciones ni acredita la ejecutabilidad. [NO_FILTER](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/Filter.html) conserva registros que pueden incluir barras planas durante pausas. El comportamiento de otros filtros no autentica retrospectivamente la causa de un intervalo. OHLC constante con actividad positiva es admisible. Un cero no prueba ausencia de cotizaciones, corrupción, cierre ni suspensión. Marcar la actividad como indeterminada sin evidencia bilateral causal suficiente. No reconstruir precios. Mantener los controles técnicos originales sobre la consistencia de filas y la máscara bilateral positiva para la medición. Distinguir una interrupción de actividad observada de su causa, que permanece sin atribuir salvo evidencia independiente.

Exigir las 30 M1 de la apertura de contado actual y de la precedente inmediata, y la M1 final de contado (15:59 o 12:59 ET). Conservar el 29/11/2013 solo como apertura de contexto. Saltar únicamente cierres completos del calendario. Una apertura indeterminada afecta también al siguiente día de contado, incluso entre ciclos. Un cierre indeterminado censura la etiqueta cuando existe estado, sin cancelar el estado ni alterar la apertura del día siguiente. Un intervalo posterior interior sin evidencia no invalida extremos observables. Contabilizar la unión por fecha, además de las causas concurrentes. Los desconocidos no valen cero.

Sin cambios en el contraste firmado High menos Reference, corte al 01/06/2016, límites básicos 5/10 con 49.999 réplicas, referencias incondicionales, vetos económicos, retiradas y diagnósticos anuales. Ninguna promoción financiera, negociación, variante ni acceso a poblaciones protegidas.
