# Nasdaq · Economic Participation Attribution V1 · BUY Only

**Decisión B. Reformular el objetivo de participación.** En la muestra reciente el ahorro de 556,71 pb supera los 362,70 pb de ventaja frente a AlwaysBuy. A igual frecuencia, en cambio, las compras seleccionadas aportan 1.897,26 pb adicionales, casi íntegramente por el movimiento bruto de esas fechas. Esa asociación es positiva en ambas muestras. Su límite inferior reciente sigue siendo negativo. No recomiendo entrenar ahora un selector dedicado. Development retrospectivo, CoverageBlocked vigente. Sin promoción.

[Contrato previo](contract.md) · [Resultados mensuales](monthly.md) · [Métricas completas](periods.tsv) · [Descomposición](attribution.tsv) · [Controles](controls.tsv) · [Concentración](concentration.tsv) · [Exclusión de ciclos](omit.tsv) · [Incertidumbre](uncertainty.tsv) · [Sellos](evidence.json)

## Población y resultados

Las cifras en pb suman resultados de exposición unitaria de USATECH.IDX/USD con cruce bilateral modelado de 10:01 ET al cierre regular o anticipado. Sin capitalización, comisiones adicionales acreditadas, garantías de llenado ni rentabilidad ejecutable. Solo se contabiliza la compra si ReducedSide era BUY. Tanto las ventas como las abstenciones observadas implican exposición nula. Decisiones ausentes y compras sin etiqueta conservan el desconocimiento. La cobertura formal no cambia.

| Medida | Original dic. 2016–nov. 2021 | Reciente dic. 2021–nov. 2026 parcial |
|---|---:|---:|
| Conocidas / abiertas | 1.242 / 1.258 | 1.044 / 1.254 |
| Cobertura | 98,73 % | 83,25 % |
| Decisión ausente / compras censuradas | 16 / 0 | 210 / 0 |
| Abstenciones en esta atribución | 1.129 | 707 |
| Compras / sesiones comparables | 113 / 1.240 | 337 / 1.042 |
| Frecuencia en las comparables | 9,11 % | 32,34 % |
| Ganadoras / perdedoras / planas | 70 / 43 / 0 | 203 / 134 / 0 |
| Acierto | 61,95 % | 60,24 % |
| Profit Factor | 1,671 | 1,183 |
| Bruto | 2.281,544453018 | 2.727,818218540 |
| Cruces de las compras | 136,808627302 | 273,827982290 |
| Bilateral registrado | 2.144,735825716 | 2.453,990236244 |
| Por compra | 18,980 | 7,282 |
| Por sesión conocida | 1,727 | 2,351 |
| Por sesión comparable | 1,730 | 2,355 |
| Por sesión conocida con 1 / 2 pb extra | 1,636 / 1,545 | 2,028 / 1,705 |
| Saldo con 1 / 2 pb extra | 2.031,74 / 1.918,74 | 2.116,99 / 1.779,99 |
| Drawdown máximo aditivo | 471,43 | 1.314,73 |
| Trayectorias completas | 113 | 330 |
| MAE media / máxima | 65,25 / 519,20 | 82,10 / 708,89 |

En cada muestra hay dos abstenciones conocidas sin retorno de mercado para las comparaciones. La diferencia de denominadores no altera el saldo. MAE usa el peor cierre medio M1 desde la entrada, incluido cero. Las siete compras recientes sin trayectoria completa conservan su resultado por extremos y quedan fuera de MAE. El drawdown corresponde a saldos observados y no mide pérdidas intradía desconocidas. La barrera de decisión original de 2 pb se conserva implícita en las decisiones originales. Los escenarios adicionales se cargan una vez por compra sin volver a decidir.

## Las dos diferencias económicas

| En pb acumulados | Original | Reciente |
|---|---:|---:|
| Bruto conservado frente a AlwaysBuy | 109,75 % | 93,36 % |
| Bruto dejado pasar en jornadas omitidas | −202,65 | +194,02 |
| Ahorro de cruces | +1.600,45 | +556,71 |
| Coste de oportunidad bilateral en fechas SELL | +561,75 | −173,82 |
| Coste de oportunidad bilateral en abstenciones originales | −2.364,85 | −188,87 |
| **Diferencia frente a AlwaysBuy** | **+1.803,10** | **+362,70** |
| Saldo de referencia a igual frecuencia | −97,77 | +556,73 |
| Selección bruta | +2.242,48 | +1.897,86 |
| Aporte por diferencia de coste a igual frecuencia | +0,02 | −0,60 |
| **Diferencia frente a igual frecuencia** | **+2.242,51** | **+1.897,26** |

Un coste de oportunidad positivo representa una ganancia bilateral de comprar que se dejó pasar. Un valor negativo indica pérdida evitada. La diferencia frente a AlwaysBuy es el negativo de la suma de ambos costes de oportunidad. Equivale al ahorro menos el bruto omitido. En la muestra reciente las sesiones omitidas en conjunto tuvieron movimiento bruto positivo, insuficiente para cubrir sus cruces.

La otra comparación pregunta si comprar en las fechas observadas aportó más que distribuir la misma cantidad de compras uniformemente en cada ciclo. Las fechas escogidas tuvieron un cruce ligeramente mayor en la muestra reciente. Su asociación favorable con el retorno bruto no se explica por buscar días baratos. La referencia usa frecuencias conocidas al cierre del ciclo, no es ejecutable ni iguala riesgo. No sumar ambas diferencias. Ninguna identifica causalidad económica.

| Control | Original pb/sesión común | Diferencia BUY | Reciente pb/sesión común | Diferencia BUY |
|---|---:|---:|---:|---:|
| Abstención e InterceptOnly | 0 | +1,730 | 0 | +2,355 |
| AlwaysBuy | +0,276 | +1,454 | +2,007 | +0,348 |
| Igual frecuencia | −0,079 | +1,808 | +0,534 | +1,821 |
| Reduced completo | +1,216 | +0,513 | +2,400 | −0,045 |
| Ridge V1 expansivo original | +2,423 | −0,693 | — | — |
| Ridge V1 congelado | — | — | +0,329 | +2,026 |
| Ridge V2 anual | — | — | +0,647 | +1,708 |

## Años calendario

| Muestra | Año | Conocidas/abiertas | Compras | G/P | PF | Saldo pb | DD pb | Diferencia AlwaysBuy pb |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| Original | 2016 dic. | 21/21 | 1 | 0/1 | 0 | −38,59 | 38,59 | +201,91 |
| Original | 2017 | 249/251 | 3 | 2/1 | 0,824 | −23,88 | 135,78 | −866,68 |
| Original | 2018 | 245/251 | 43 | 23/20 | 1,196 | +353,49 | 471,43 | +2.525,24 |
| Original | 2019 | 251/252 | 4 | 2/2 | 4,408 | +158,29 | 39,49 | −945,41 |
| Original | 2020 | 246/253 | 13 | 11/2 | 18,281 | +1.012,59 | 54,61 | +664,99 |
| Original | 2021 hasta nov. | 230/230 | 49 | 32/17 | 1,614 | +682,82 | 431,64 | +223,04 |
| Reciente | 2021 dic. | 0/22 | 0 | — | — | — | — | — |
| Reciente | 2022 | 244/251 | 110 | 63/47 | 0,900 | −696,90 | 1.314,73 | −266,91 |
| Reciente | 2023 | 247/250 | 65 | 43/22 | 1,810 | +1.483,96 | 443,75 | −1.022,55 |
| Reciente | 2024 | 250/252 | 56 | 35/21 | 1,071 | +116,57 | 650,91 | +136,80 |
| Reciente | 2025 | 237/250 | 80 | 45/35 | 1,361 | +960,91 | 651,74 | +761,37 |
| Reciente | 2026 parcial | 66/229 | 26 | 17/9 | 3,113 | +589,46 | 145,99 | +753,99 |

En 2026 hay decisiones solo de julio a octubre. No se anualiza. La diferencia reciente completa frente a AlwaysBuy es menor que la diferencia de 2026 parcial por sí sola. En 2022–25 queda aproximadamente −391,29 pb. El mayor saldo absoluto de 2023 coexistió con un coste de oportunidad elevado. Los ciclos de ajuste empiezan en diciembre y se publican como C seguido del año inicial. Se observaron 24 meses positivos de 34 con compras en la primera muestra y 33 de 52 en la reciente.

## Concentración y estabilidad

| Saldo restante en pb | Original | Reciente |
|---|---:|---:|
| Sin mejor compra | +1.860,28 | +1.470,06 |
| Sin cinco mejores compras | +955,09 | +485,50 |
| Sin mejor mes de compras | +1.699,76 | +1.677,19 |
| Mínimo al quitar un ciclo de compras | +1.173,39 | +1.334,55 |
| Selección sin sus cinco mejores aportes | +1.176,78 | +545,40 |
| Selección sin su mejor mes | +1.802,89 | +1.287,35 |
| Selección mínima al quitar un ciclo | +1.285,89 | +852,44 |
| Diferencia AlwaysBuy sin su mejor día diferencial | +1.247,56 | −52,07 |
| Diferencia AlwaysBuy sin su mejor mes diferencial | +514,68 | −439,74 |

Los cinco mejores aportes representan el 22,28 % y el 12,40 % de todas las ganancias de compras. Cada exclusión usa el extremo de su propia serie, con pesos fijos. La selección bruta conserva signo al retirar cualquier ciclo. La diferencia reciente contra AlwaysBuy cae a −542,90 o −474,02 pb al retirar el ciclo iniciado en 2024 o 2025, respectivamente. La muestra reciente tiene tres veces más compras y bastante menos recompensa por compra. El mayor drawdown y la mayor MAE desaconsejan interpretar menor frecuencia que AlwaysBuy como garantía de riesgo controlado.

## Precisión y decisión

| Contraste en pb por sesión común | Media | Inferior 95 % bloques 5 / 10 | Detectable al 80 % bloques 5 / 10 |
|---|---:|---:|---:|
| Selección original | +1,808 | +0,560 / +0,539 | 1,920 / 1,892 |
| Selección reciente | +1,821 | −0,975 / −1,064 | 3,974 / 3,791 |
| Diferencia AlwaysBuy original | +1,454 | −2,026 / −2,004 | 5,595 / 5,486 |
| Diferencia AlwaysBuy reciente | +0,348 | −3,957 / −4,210 | 5,859 / 5,745 |

Los límites básicos unilaterales se calculan por separado con 4.999 remuestreos conjuntos por tamaño y muestra. Se conservan huecos y decisiones históricas, recalculando solo las frecuencias de referencia por ciclo. El efecto detectable es de planificación. No constituye un límite de confianza. El remuestreo no representa nueva estimación de coeficientes, elección de variables, exposición repetida, cambios de régimen ni sesgo de cobertura. No se suman las poblaciones.

A falla por incertidumbre reciente. B cumple la condición predefinida de ahorro determinante frente a AlwaysBuy reciente y selección bruta positiva en ambas muestras incluso al retirar cada ciclo. C descartaría prematuramente la asociación a igual frecuencia. La pregunta para una futura decisión de modelado es si se puede identificar de antemano cuándo **evitar una compra** mejora el resultado de comprar siempre, incluyendo la ganancia que se sacrifica. Cambiar el signo de la misma etiqueta o nombrarla de otro modo no aporta información. Exigir una fuente explicativa distinta y magnitud incremental plausible frente a los costes antes de financiar otro ajuste. No se propone un modelo dedicado con la evidencia actual.

## Integridad

[Programa](../../../tools/research/nasdaq_buy_participation.py) y [pruebas](../../../tests/tools/test_nasdaq_buy_participation.py). Las dos copias de cada registro coinciden con sus sellos. Una comprobación inicial detectó en una fecha reciente sin compra de Reduced una diferencia de −10⁻⁹ pb entre AlwaysBuy calculado como Y menos K y el cruce directo Ask a Bid. El lector conserva AlwaysBuy para el control y comprueba las dos expresiones redondeadas. Todas las compras coinciden exactamente con su cruce directo. Los campos Nano conservan residuos en milmillonésimas de pb. El residuo de las compras recientes es −6 unidades. Los controles suman filas a nueve decimales y conservan el [puente de redondeo previo](../nasdaq-selection-attribution-v1/reconciliation.tsv). Las fracciones de top5Share en componentes ponderados son racionales exactos.

En el entorno autorizado con NumPy 2.5.5 y un hilo BLAS, usar `python -B tests/tools/test_nasdaq_buy_participation.py -v` y `python -B tools/research/nasdaq_buy_participation.py` en una copia aislada con el contrato y sin salidas previas. Comparación byte a byte antes de escribir. [Manifiesto](evidence.json). Dos pasadas en 9,16 s. Mínimos medidos de 18,394 GiB de disco, 3,783 GiB de memoria disponible y 9,678 GiB de margen de compromiso. No se reabrieron archivos de cotizaciones.
