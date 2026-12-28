# Nasdaq · Consumo de oportunidad estructural y geometría de entrada V1

**Se propone investigar exclusivamente el momento de confirmación M1.** La principal limitación observada aparece antes de reservar. En 40 de las 56 aperturas con recompensa inferior al riesgo, la propia frontera que debía recuperar la señal ya se encontraba más allá del punto medio entre SL y TP. En otras nueve, el cierre de realineación terminó al otro lado de ese punto. Solo siete entraron en esa condición durante la espera. Ninguna de estas mediciones acredita una entrada anterior.

[73 operaciones y atribución por fecha](attribution.tsv) · [Evaluación original](../nasdaq-structural-resumption-economic-v1/README.md) · [Libro de 782 fechas](../nasdaq-structural-resumption-economic-v1/sessions.tsv) · [Cálculo reproducible](../../../tools/research/StructuralResumption/attribute_geometry.py).

## Alcance e identificación

Development exploratorio. Santiago autorizó el diagnóstico sobre las trazas de EXP-NQ-STRUCTURAL-RESUMPTION-V1 1.0.0, Bid de USATECH.IDX/USD, JForex Demo, diciembre de 2018 a noviembre de 2021. Base `e561f19ad8ed503293372e38a508cd7274b36b44`. Se preservan 738 prefijos completos, 44 parciales, 666 abstenciones demostradas, 43 decisiones desconocidas y 73 cierres conocidos (35 BUY, 38 SELL). Ninguna posición censurada. Seleccionar únicamente las aperturas realizadas condiciona estas distribuciones. No se infieren resultados de señales descartadas ni de fechas sin evidencia.

La [implementación congelada](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqStructuralResumption.cs) determina qué identifica cada evento. Las horas en la matriz son de Bogotá. La tabla privada registra UTC, identificador original de cuatro pivotes, evento y disponibilidad por separado.

| Etapa | Precio registrado | Qué puede calcularse |
|---|---|---|
| Confirmación M5 | Cierre N/D en las 73 trazas | Tercer pivote TP y cuarto SL confirmados. Cierre estrictamente interior por el camino aceptado. Distancias desde ese cierre y consumo hasta el retroceso N/D. |
| Primera M1 contraria | Máximo BUY o mínimo SELL, sin apertura ni cierre del cuerpo | Extremo P observable al cierre. Solo acota la posición del cierre. |
| Congelación del rango | Frontera F tras extensiones | Nivel que se debe superar estrictamente. Se conserva como hito auxiliar. |
| Realineación M1 | Cierre S | Geometría exacta y momento de señal. |
| Reserva | Mismo S, misma hora | Latencia y cambio de precio desde realineación iguales a cero. |
| Apertura modelada | Bid O de la M1 posterior al minuto de espera | Apertura nominal S+1 min. Evidencia al cerrar esa M1 en S+2 min. |

Las 73 identidades de TP y SL se conservaron desde la confirmación hasta la apertura. Las columnas `targetPivot` y `stopPivot` identifican la apertura de las velas extremas. Cada extremo está confirmado diez minutos después de abrir su M5. No se atribuye a un instante anterior su disponibilidad. El precio en la confirmación ocurrió en el mercado pero falta en el registro. Tampoco se puede equiparar el extremo de la primera M1 contraria a su cierre.

| Latencia observable en minutos | Mínimo | Mediana | Máximo |
|---|---:|---:|---:|
| Confirmación → primer cuerpo contrario conocido | 1 | 1 | 4 |
| Primer cuerpo contrario → congelación | 1 | 1 | 3 |
| Congelación → realineación | 0 | 1 | 3 |
| Primer cuerpo contrario → realineación | 1 | 2 | 6 |
| Confirmación → apertura nominal | 3 | 5 | 9 |

En 30 operaciones la congelación y la realineación coincidieron. Los tiempos reflejan el modelo de barras, sin evidencia de latencia del broker.

## Qué explica la pérdida

Los 42 aciertos generaron +24,0896 R y las 31 pérdidas −31 R. El saldo conocido fue **−6,9104 R**, equivalente a −0,09466 R por cierre. Se necesitaban 0,7381 R por acierto para compensar las pérdidas y se obtuvieron 0,5736 R.

| Medida en la apertura | 42 ganadoras | 31 perdedoras | Todas |
|---|---:|---:|---:|
| Distancia media al TP en puntos | 11,508 | 14,506 | 12,781 |
| Distancia media al SL en puntos | 24,933 | 18,676 | 22,276 |
| Recompensa/riesgo media disponible | 0,5736 | 1,2076 | 0,8428 |
| Recompensa/riesgo mediana disponible | 0,3567 | 0,8544 | 0,5339 |
| Mediana del ratio en la reserva | 0,4412 | 0,7738 | 0,6106 |
| Aperturas con recompensa menor al riesgo | 36 | 20 | 56 |

**La recompensa se concentra en los casos que menos la materializan.** Con W indicador de acierto y Q el ratio disponible en la apertura, los 73 cierres cumplen R = W(1+Q) − 1. La media se descompone exactamente en media(W) × (1 + media(Q)) − 1 = +0,06024 R y covarianza descriptiva entre W y Q, con divisor 73, de −0,15491 R. Juntas arrojan −0,09466 R. El primer término es algebraico. No representa una operación alternativa ni rendimiento realizable. La asociación adversa entre pago y acierto explica el signo de la media. Identificar qué regla lo provoca requeriría un contraste causal independiente.

### A y B · Objetivo y protección

Se orienta cada estructura hacia TP con d = +1 para BUY y −1 para SELL. Su amplitud fija es L = d × (TP − SL). En una referencia v, la distancia al SL es x = d × (v − SL), la distancia al TP es L − x y Q = (L − x)/x. La mediana de L fue 29,70 puntos. Cada punto de avance hacia el TP reduce en uno la recompensa pendiente y aumenta en uno el riesgo. Sumar ambos como puntos consumidos duplicaría el movimiento.

Para separar los términos sin simular entradas, se usa la identidad Δln Q = Δln(distancia TP) − Δln(distancia SL). Estos valores son logaritmos naturales de cocientes, sin unidades. La comparación ganadoras menos perdedoras de las medias de ln Q al abrir fue −0,75882. De esa diferencia, −0,41665 corresponde al menor espacio hasta el objetivo y −0,34217 al mayor riesgo hasta la protección. Ambos pesan. La diferencia ya era −0,45364 en el extremo P y −0,55310 en la reserva. La clasificación por desenlace se usa solo después de medir la geometría.

No se identifican efectos económicos independientes de **elegir** el tercer pivote o **elegir** el cuarto. Ambas selecciones permanecen constantes dentro de cada trayectoria. El diagnóstico tampoco puede demostrar que otro objetivo se habría alcanzado o que una protección más cercana habría sobrevivido.

### C y D · Consumo anterior y posterior a la reserva

Se conoce la distancia orientada desde el extremo P hasta S. Para BUY el cierre del primer cuerpo contrario es estrictamente inferior a su máximo. Para SELL es estrictamente superior a su mínimo. El avance neto desde ese cierre hasta S supera estrictamente d × (S − P). Esta cota no identifica la trayectoria, el precio al iniciar el cuerpo, ni la variación desde la confirmación M5.

| Movimiento | Media en puntos | Media como % de L por operación | Mediana como % de L | Término TP medio | Término SL medio |
|---|---:|---:|---:|---:|---:|
| Extremo P → reserva S | +2,631 | +8,37 % | +6,23 % | −0,24118 | −0,15129 |
| Reserva S → apertura O | +0,296 | +0,80 % | +1,08 % | −0,08667 | +0,00695 |

La frontera F avanzó respecto a P solo en dos casos, un promedio de 0,033 puntos porcentuales de L entre los 73. El cierre de realineación excedió F en los 73, con una mediana de 1,51 puntos y 6,23 % de L. El desplazamiento desde P es una cota inferior del consumo desde el cierre contrario, mientras que S → O es exacto. La diferencia de magnitud media pone el foco en la etapa anterior a la reserva.

En las **40 esperas con deterioro**, 28 ya tenían Q inferior a uno, siete cruzaron a esa condición y cinco conservaron Q superior a uno. El avance mediano fue 2,529 puntos, 8,10 % de L. Hubo 26 aciertos, 14 pérdidas y −3,9219 R observadas. En las 33 esperas con mejora hubo 16 aciertos, 17 pérdidas y −2,9885 R. Ningún empate. El movimiento puede ser material por operación, pero ambos grupos perdieron. El efecto económico de suprimir el retraso queda N/D.

En el agregado la mediana de Q bajó de 0,6106 a 0,5339, aunque su media subió de 0,7599 a 0,8428. La mejora media del ratio fue +0,0205 entre las ganadoras y +0,1675 entre las perdedoras. Las diferencias de medias y medianas obedecen a una distribución asimétrica. Ninguna es P&L incremental.

### Reconciliación exhaustiva

Y significa recompensa inferior al riesgo en una referencia. En P se evalúa el extremo que deberá recuperarse, sin asignar ese precio al cierre del retroceso. La clasificación es descriptiva y ajena a la selección operativa.

| P / S / O | Operaciones | Ganadoras | Perdedoras | Esperas con deterioro | Suma realizada R |
|---|---:|---:|---:|---:|---:|
| YYY | 40 | 27 | 13 | 23 | −4,4842 |
| NYY | 9 | 5 | 4 | 5 | −1,4398 |
| NNY | 7 | 4 | 3 | 7 | −0,1548 |
| YYN | 3 | 2 | 1 | 0 | +3,0023 |
| NYN | 4 | 2 | 2 | 0 | +1,1611 |
| NNN | 10 | 2 | 8 | 5 | −4,9950 |

- **56 en apertura** = 40 con P más allá del punto medio + 9 cuyo cierre S lo supera desde una frontera anterior + 7 incorporadas durante la espera. En las 40, recuperar P estrictamente ya obliga a reservar con recompensa inferior al riesgo. En las nueve, el cierre contrario estaba de forma demostrable del lado del SL respecto al punto medio. En ninguna de las 40 se conoce cuándo cruzó el precio por primera vez.
- **49 persistentes** = 40 + 9, con 32 ganadoras, 17 pérdidas y −5,9240 R. También había 56 al reservar. Siete mejoraron hasta salir de esa condición y otras siete entraron. El recuento neto oculta 14 cambios.
- **Las 56 aperturas con Q inferior a uno** aportaron −6,0788 R y las otras 17 aportaron −0,8316 R, con seis ganadoras y once pérdidas. Sin casos de igualdad. La muestra no respalda convertir 1 R en filtro.

## Contraste con otras investigaciones

| Evidencia publicada | Coincidencia y límite |
|---|---|
| [Integrated V4/V5 · P1, 583 sesiones, 11:00](../nasdaq-entry-risk-invalidation-v1/results.md#1-diferencia-entre-v4-y-v5) | Trece pares con la misma entrada y SL aislaron un cambio de TP de −7,6995 R, el 79,83 % del deterioro. Cinco aciertos pasaron a pérdida. Aquí el TP permanece fijo y no existe ese contraste. Extenderlo carece de respaldo automático. |
| [Range Breakout Continuation · 75 sesiones](../nasdaq-range-breakout-continuation-v1/README.md) | 20 de 24 aperturas con recompensa inferior al riesgo, mediana 0,6560 R y −2,2515 R en 23 cierres. Coincide la insuficiencia de pago. Las referencias de Asia, la ruptura de Londres y la selección del SL son distintas. |
| [Formación y retest M5](../nasdaq-m5-formation-retest-entry-quality-v1.md#identidad-y-tiempos) · [solapamiento e inversión](../nasdaq-m5-inversion-candle-continuation-overlap-v1.md#formación-cancelaciones-y-protección) | Conservar el stop y esperar 12 o 17 minutos adicionales amplió el riesgo en dos casos. Adelantar la formación mediana de 25 a 5 minutos no anticipó las aperturas comunes. Cambiar la confirmación puede cambiar las oportunidades admitidas. Structural Resumption no exige esa formación FVG. |

Se conservan por separado los instrumentos, calendarios, poblaciones y presupuestos originales. Los estudios anteriores usan OANDA y tienen exposiciones compartidas. No constituyen replicaciones independientes del archivo JForex.

## Decisión única

**Priorizar el momento de entrada durante la realineación M1, antes de la reserva.** La pregunta para un eventual experimento es si el coste de confirmar la recuperación deja recompensa suficiente frente a la protección ya fijada. Sería necesario aislar el momento de confirmación, conservar las identidades estructurales, contabilizar también las oportunidades que cambien de estado y registrar los dos cierres faltantes. Ningún precio anterior a una confirmación válida sirve como fill. No se ha diseñado ni ejecutado una variante. La espera por sí sola explica solo siete de las 56 clasificaciones finales. Cambiar TP, acercar el SL o gestionar después de entrar introduciría atribuciones que estas trazas no identifican.

El resultado de V1 permanece NO GO. No hay promoción, autorización de nuevas evaluaciones ni cambio de umbral. La recomendación se limita a una pregunta de investigación.

## Custodia y reproducibilidad

- Se verificaron el sello previo, el libro completo y ambas trazas originales con SHA-256 común `b8b1f835ae824e22b4f648f66457b7ce31dc18a03def100075acbec8fe0562f0`. Se usó una sola copia para los cálculos. Sin lectura de OHLC originales, nuevas consultas, simulaciones ni cambios en las estrategias.
- Matriz derivada pública de 73 filas, SHA-256 UTF-8 LF `4b6e916b9eb2f0917e619e1e963c865f81b815baf3aaf7353f7e07689493aa1a`. Las distancias se expresan en puntos. Las columnas P, F, S y O corresponden a los prefijos firstEdge, frozenEdge, signal y open. `minAdvanceBound` es la cota inferior estricta desde el primer cierre contrario y `waitAdvance` es el cambio orientado posterior. Los dos términos logarítmicos de cada tramo se suman. `grossR` conserva el cierre original redondeado a diez decimales.
- Matriz privada local con referencias absolutas y 438 filas (seis hitos por apertura) en `C:/MoneyWay/session/nq-structural-opportunity-v1-e561f19a/stages.tsv`. SHA-256 `b6005fffc8ce62e97ddaa6b80136cd4e8cbe14c592aeffbb1433d4b7c94eee58`. En una estación con los archivos existentes, `python -B tools/research/StructuralResumption/attribute_geometry.py` verifica los archivos sin sobrescribirlos. Solo biblioteca estándar.
- [Pruebas focalizadas](../../../tests/tools/test_nasdaq_structural_geometry.py) de simetría, hitos, cotas, independencia del desenlace e inconsistencias de tiempo o nivel. Las cifras se contrastaron con las 73 aperturas y 782 filas originales. No se reabrieron Validation ni HeldOut.
