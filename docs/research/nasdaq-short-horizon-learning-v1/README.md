# Nasdaq Short-Horizon Economic Opportunity Learning V1

**Archivar esta especificación. Valor incremental observado de 0 pb por sesión en ambas muestras. Calidad económica de las compras adicionales no resoluble por falta de aceptaciones. CoverageBlocked.** Ninguna de las 19.853 revisiones superó el coste previsto. Las 450 compras y todo el saldo proceden de Reduced BUY Only. No incorporar este módulo a Demo 1.1.

[Contrato sellado](contract.md) · [ADR 0034](../../decisions/0034-adopt-economic-decision-system-mandate.md) · [Código](../../../tools/research/nasdaq_short_horizon_learning.py) · [Pruebas](../../../tests/tools/test_nasdaq_short_horizon_learning.py) · [Sellos](evidence.json)

## Qué se aprendió

El estudio anterior modificó la duración con el selector de cierre intacto. Era razonable probar si el retorno y la volatilidad locales contenían información sobre el siguiente bloque que se diluía al cierre. Se fijó un único objetivo bruto firmado de 29 minutos entre Ask Open en t+1 y la frontera t+30, medido de medio a medio para entrenamiento. El coste previsto se resta una vez al decidir. El resultado bilateral usa Bid Close del último M1 del bloque menos Ask Open sobre el medio inicial. Sin nuevas variables ni búsqueda de umbrales. Aprender directamente el bilateral habría mezclado otro cambio de modelado. La proporción de marcas intermedias favorables no interviene.

[Modelos por año](models.tsv) · [Calibración](calibration.tsv) · [Magnitud](magnitude.tsv) · [Aceptaciones por hora](timing.tsv)

| Medida en revisiones tras abstención inicial | Original | Reciente |
|---|---:|---:|
| Jornadas con al menos una revisión disponible | 1.125 | 705 |
| Revisiones observables | 12.228 | 7.625 |
| Etiquetas desconocidas | 5 | 5 |
| Máximo de la predicción bruta, pb | +2,091329 | +0,680448 |
| Máximo bilateral previsto antes del margen, pb | −0,000841 | −0,311119 |
| Máximo bilateral del control corto, pb | −1,045236 | −0,697128 |
| Bruto previsto / observado, pb | +0,041 / −0,290 | −0,158 / −0,133 |
| Coste previsto / observado, pb | 2,036 / 1,427 | 1,351 / 0,799 |
| Bilateral previsto / observado, pb | −1,994 / −1,717 | −1,509 / −0,932 |
| Sesgo / RMSE, pb | −0,278 / 24,178 | −0,577 / 25,868 |
| Pearson / Spearman ponderados | −0,0011 / +0,0223 | −0,0069 / +0,0168 |
| Spearman del control corto | +0,0208 | +0,0169 |
| Bilateral observado por tercil bajo / medio / alto, pb | −1,807 / −1,757 / −1,586 | −1,112 / −0,606 / −1,077 |
| Primeras aceptaciones tardías | 0 | 0 |

Los máximos se calcularon en el registro privado sobre todos los relojes admisibles, usando el coste de cada uno. Los promedios de diagnóstico dan masa uno por día distribuida entre etiquetas conocidas. La sobreestimación media del coste contribuyó al pesimismo bilateral. El margen de 2 pb no llegó a ser decisivo. La capacidad para ordenar resultados fue débil y el tercil superior reciente rindió menos que el medio. El coste efectivo modelado se observa después de decidir y no puede sustituir al pronóstico de coste.

El control corto y el candidato se ajustaron cada diciembre sobre todos los prefijos causales con desenlace de bloque completo de ciclos anteriores, incluso tras una compra histórica. Regularización λ = 1 sobre pérdida media ponderada y masa diaria uno. El control emplea gap, retorno y volatilidad iniciales y minutos restantes. El candidato añade el retorno y volatilidad del último bloque. Sus pendientes estandarizadas de actualización cambian de signo entre ajustes. El soporte pasó de 713 días con 7.278 etiquetas a 2.905 días con 31.053 etiquetas. La cantidad de etiquetas no multiplica el número de días independientes.

Todos los relojes potenciales tras abstención permanecieron elegibles hasta el final observable. No hay primeras aceptaciones con las que medir sesgo condicionado, amplificación de ruido por cruces sucesivos, ganancia o pérdida media tardía, PF, MFE, MAE ni calidad de selección tardía. Esas magnitudes quedan N/D. A frecuencia adicional cero la referencia equivalente tiene exposición cero y el diferencial contable es cero. Su rendimiento por compra es N/D. No hay evidencia de que la calibración de la selección se haya corregido, de que la abstención fuera óptima o de que otro modelo pueda o no aprender este horizonte.

## Economía y comparación

[Políticas completas y periodos](periods.tsv) · [Solo esperas iniciales](late.tsv) · [Intersecciones por pares](paired.tsv) · [Frecuencia equivalente](equivalent.tsv)

Development expuesto de USATECH.IDX/USD. Original comprende diciembre de 2016 a noviembre de 2021 tras tres ciclos iniciales. Reciente comprende diciembre de 2021 a noviembre de 2026 parcial. Todos los importes son pb aditivos por unidad de exposición. No hay garantía de ejecución ni rentabilidad neta acreditada.

| Política completa del candidato | Original | Reciente |
|---|---:|---:|
| Sesiones conocidas / abiertas | 1.222/1.258 | 1.030/1.254 |
| Compras resueltas / abstenciones / N/D | 113 / 1.109 / 36 | 337 / 693 / 224 |
| Ganadoras / perdedoras | 70 / 43 | 203 / 134 |
| Ganancia / pérdida media | +76,28 / −74,30 | +78,21 / −100,18 |
| Bruto / coste / bilateral acumulado | 2.281,54 / 136,81 / 2.144,74 | 2.727,82 / 273,83 / 2.453,99 |
| Bruto / bilateral por compra | 20,191 / 18,980 | 8,094 / 7,282 |
| Bruto / bilateral por sesión conocida | 1,867 / 1,755 | 2,648 / 2,383 |
| Bilateral por sesión con +1 / +2 pb | 1,663 / 1,570 | 2,055 / 1,728 |
| PF / drawdown | 1,671 / 471,43 | 1,183 / 1.314,73 |
| MFE / MAE medias | 77,89 / 65,25 | 76,05 / 82,10 |
| Caminos completos para excursiones | 113 | 330 |

Solo se observan compras a las 10:01 ET con las salidas originales. Se conservan las siete compras recientes sin trayectoria completa para resultados por extremos. Las excursiones usan cierres medios M1 y no se contabilizan como ganancias capturadas. Los 20 y 14 días que quedaron indeterminados durante la revisión se suman a las 16 y 210 decisiones iniciales no disponibles. Reduced conserva 1.242 y 1.044 resultados conocidos y medias de 1,727 y 2,351 pb. Las medias completas más altas del candidato provienen exclusivamente de denominadores menores.

| Referencia | Pares originales | Δ candidato por sesión | Pares recientes | Δ candidato por sesión |
|---|---:|---:|---:|---:|
| Reduced BUY Only | 1.222 | 0 | 1.030 | 0 |
| Control corto sin última actualización | 1.222 | 0 | 1.030 | 0 |
| Selector de cierre con salida de bloque | 1.222 | +0,062 | 1.030 | +0,545 |
| Sequential V1 con cierre original | 1.221 | +1,328 | 1.030 | +1,458 |
| AlwaysBuy contextual | 1.221 | +1,789 | 1.029 | −0,175 |
| Abstención | 1.222 | +1,755 | 1.030 | +2,383 |

El candidato evitó todas las compras adicionales anteriores, incluidas las ganadoras. Esa es la fuente de la mejora respecto al selector previo a igual salida. En las 1.030 fechas recientes compartidas se evitaron 561,81 pb de pérdida, cifra distinta de los 459,18 pb de pérdida sobre el soporte propio del estudio anterior. La alineación cambia conjuntamente la etiqueta, la disponibilidad de desenlaces y el spread final previsto. Frente a Reduced tanto la exposición como los costes adicionales y el incremento con estrés fueron cero.

## Estabilidad, detectabilidad y decisión

[Concentración](concentration.tsv) · [Soporte](support.tsv) · [Remuestreo](uncertainty.tsv)

| Año civil | Compras heredadas | Saldo bilateral | DD |
|---|---:|---:|---:|
| Dic 2016 | 1 | −38,59 | 38,59 |
| 2017 | 3 | −23,88 | 135,78 |
| 2018 | 43 | +353,49 | 471,43 |
| 2019 | 4 | +158,29 | 39,49 |
| 2020 | 13 | +1.012,59 | 54,61 |
| Ene–nov 2021 | 49 | +682,82 | 431,64 |
| Dic 2021 | 0 | N/D | N/D |
| 2022 | 110 | −696,90 | 1.314,73 |
| 2023 | 65 | +1.483,96 | 443,75 |
| 2024 | 56 | +116,57 | 461,74 |
| 2025 | 80 | +960,91 | 651,74 |
| Ene–nov 2026 parcial | 26 | +589,46 | 145,99 |

Los meses positivos/negativos/cero conocidos fueron 24/10/26 y 33/19/0, con ocho meses recientes N/D. Los semestres civiles, incluidos los extremos parciales, fueron 6/4/1 y 6/3/0 con dos recientes N/D. Sin el mejor mes, los saldos son +1.699,76 y +1.677,19 pb. Sin las cinco mejores operaciones son +955,09 y +485,50 pb. Toda esta estabilidad o concentración pertenece a Reduced. El incremento sigue en cero en ambas mitades y al excluir cualquier periodo individual. Un mejor mes incremental no es identificable por empate.

- Cobertura de 97,14 % y 82,14 %. Fallan ciclos como C2017 (237/252) y C2025 (88/251), además del primer entrenamiento (713/756). Resolución de las compras iniciales 100 %. Cero desenlaces adicionales y cero bloques informativos de cinco fechas, por debajo de 60 y 30. CoverageBlocked sigue vigente.
- Bloques móviles de 5 y 10 fechas, 4.999 réplicas por longitud y muestra, ajuste tardío reestimado, pesos por sesión y control inicial congelado. Límites básicos unilaterales del 95 % para el incremento por sesión frente a Reduced, [0,000, +0,279] y [0,000, +0,265] en original, [−0,033, +0,105] y [0,000, +0,059] en reciente. Ningún límite inferior supera cero. Frente al selector previo con salida corta los pares de límites son [−0,464, +0,654] y [−0,447, +0,592], [−0,459, +1,305] y [−0,484, +1,300].
- El remuestreo puede cambiar el ajuste hasta producir aceptaciones. La media por compra tardía quedó indefinida en 3.538 y 3.784 réplicas originales y en 4.439 y 4.534 recientes. La concentración de masa en cero impide tratar un intervalo estrecho como demostración de precisión económica o equivalencia. El MDE por exposición es N/D. La inferencia tampoco incorpora la selección previa de esta familia ni cambios de régimen.

**Recomendación para Demo 1.1.** Conservar Reduced como referencia y el ensayo prospectivo separado. No usar los beneficios heredados para promover un componente que nunca participó. Exigir evidencia de información incremental capaz de ordenar retornos bilaterales y superar costes antes de dedicar otra iteración a decisiones tardías. Ninguna reducción del margen, variante ni activación automática.

## Reproducción

- Contrato SHA-256 LF `4912b769ce20660beeecdaf09ded19404fa2386b35d3601a44aee08657231c46`. Evidencia `4e5eb4fa9bf5b2f6007d7bf209a125b6cf0ca558f4a2502f362e5e9ace2d2714`.
- Bajo `%LOCALAPPDATA%\MoneyWay-Short-00e6aa89`, cada registro privado contiene dos tablas separadas por línea vacía, decisiones y revisiones. 6.536.108 bytes, SHA-256 `8ab0cc99c498bfd8f47f878e0a430f416f5786907c260f8fd0606935fb6c34bd`. Se verificaron los máximos como máximo de short menos expected por fila de revisión y las medias de diagnóstico como promedios diarios de relojes con desenlace conocido. Sin publicar registros diarios ni precios.
- Identificadores de archivos. short es el candidato, static su control, reduced la referencia inicial, original Sequential hasta cierre, oldBlock el selector previo con salida corta, always y cash los controles simples. En paired la columna block es la media del candidato en la intersección. En concentration, path es el saldo completo e increment el aporte sobre Reduced. Los ciclos CAAAA empiezan en diciembre. Los meses y semestres sin denominador mantienen ND.
- Un batch y una reproducción idénticos, 93,88 s hasta el segundo sello. Se reconstruyó el registro de Horizon & Capture por hash en ambas pasadas. Se verificaron las predicciones con coeficientes publicados y el cruce bilateral, las primeras decisiones, periodos y drawdowns con los registros privados. Pasaron 63 pruebas relacionadas. Mínimos muestreados de disco, RAM y margen de compromiso de 27,759, 5,081 y 8,311 GiB. RidgeDec31 intacto. USD 0, sin adquisiciones ni cambios operativos.
