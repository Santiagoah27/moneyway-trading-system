# Nasdaq Economic Opportunity Horizon & Capture V1

**Rechazar la salida de bloque como fuente de ventaja incremental para estas entradas.** Acortar la exposición tardía reduce las pérdidas observadas frente a conservarla hasta el cierre. En ambas muestras sigue siendo preferible, en expectativa bilateral observada, mantener las abstenciones de Reduced BUY Only. Los intervalos del incremento incluyen cero. El resultado no demuestra que todo modelo específico del bloque carezca de señal.

[Contrato previo](contract.md) · [ADR 0034](../../decisions/0034-adopt-economic-decision-system-mandate.md) · [Evaluador](../../../tools/research/nasdaq_horizon_capture.py) · [Pruebas](../../../tests/tools/test_nasdaq_horizon_capture.py) · [Evidencia](evidence.json)

## Qué cambió

Solo para las primeras aceptaciones tardías de [Sequential V1](../nasdaq-sequential-opportunity-v1/README.md) y su control, comprometer desde la decisión la salida en la siguiente frontera. Por ejemplo, a las 10:30 ET se fija Ask Open de 10:31 y Bid Close de la barra 10:59, finalizada a las 11:00. Son 29 minutos. Se preservaron las 450 compras tempranas y sus cierres originales. Las marcas intermedias nunca cambian la entrada o salida. No hubo ajustes, nuevos pronósticos, selección de horas ni gestión dinámica.

Development de USATECH.IDX/USD económicamente expuesto. Original incluye diciembre de 2016 a noviembre de 2021. Reciente incluye diciembre de 2021 a noviembre de 2026 parcial. La inferencia está condicionada a las decisiones congeladas. Todos los saldos son pb aditivos por unidad de exposición sobre el medio de entrada. El coste modela el cruce de ambos lados. Las cifras no acreditan llenado, comisiones completas, latencia, deslizamiento, rendimiento neto ejecutable ni transferencia a otro proveedor.

## Las compras tardías explican el resultado

[Resultados tardíos](late.tsv) · [Trayectorias y pares](capture.tsv) · [Exposición equivalente](equivalent.tsv)

| Muestra y salida | Resueltas | G/P | Ganancia / pérdida media | Bruto | Cruce | Bilateral | pb/compra | PF | DD | MFE / MAE |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Original al cierre | 98 | 50/48 | 93,21 / −130,87 | −1.485,42 | 135,85 | −1.621,27 | −16,544 | 0,742 | 2.055,51 | 80,69 / 102,42 |
| Original bloque | 99 | 50/49 | 33,44 / −35,67 | +64,89 | 140,66 | −75,77 | −0,765 | 0,957 | 405,10 | 28,43 / 29,27 |
| Reciente al cierre | 89 | 39/50 | 86,18 / −98,79 | −1.503,37 | 74,89 | −1.578,26 | −17,733 | 0,681 | 1.914,16 | 72,38 / 90,29 |
| Reciente bloque | 89 | 47/42 | 35,65 / −50,83 | −384,75 | 74,42 | −459,18 | −5,159 | 0,785 | 1.012,25 | 29,22 / 33,58 |

- **Duración.** En las 98 entradas originales con ambos extremos, el bloque devuelve −0,931 frente a −16,544 pb por compra. Mejora total +1.530,00 pb, por +1.532,88 brutos y +2,88 de coste adicional. La entrada restante aporta +15,509 pb al bloque y conserva el cierre N/D. En las 89 recientes, la mejora de +1.119,08 reúne +1.118,61 brutos y 0,47 de ahorro de coste. Las duraciones emparejadas bajan de 28.882 a 2.842 y de 25.561 a 2.581 minutos, respectivamente (−90,16 % y −89,90 %). La menor exposición reduce también el tiempo disponible para acumular riesgo.
- **Captura.** Hubo alguna marca Bid de cierre M1 superior al Ask inicial estrictamente antes del fin del bloque en 89/99 y 78/89 compras. De esas, 39 y 31 acabaron el bloque sin ganancia. De las entradas con ambos desenlaces, 16 y 19 pasaron de bloque positivo a cierre no positivo. Otras 17 y 11 hicieron el recorrido inverso. Ambas salidas fueron positivas en 33 y 28, y ninguna en 32 y 31. Una marca favorable no identifica una salida causal rentable. MFE y MAE usan cierres medios completos, incluido cero. La comparación al cierre reciente solo dispone de 84 caminos íntegros frente a los 89 del bloque.
- **Selección.** La referencia descriptiva a frecuencia y hora iguales arroja −218,01 y −111,19 pb totales. El candidato añade +142,25 y −347,98, respectivamente (+1,437 y −3,910 por compra). La aportación bruta de selección fue +143,23 y −348,01. El efecto de los costes relativos fue −0,98 y +0,03. Se reponderan por ciclo, tipo de día y reloj solo los prefijos admisibles que aún podían comprar, con etiqueta del bloque disponible. Son promedios retrospectivos, sin política ejecutable equivalente acreditada.
- **Mecanismo.** La duración amplificó la pérdida observada. La selección siguió siendo insuficiente a 29 minutos. En la muestra original el pequeño bruto favorable fue absorbido por el cruce. En la reciente ya se perdía antes de costes pese a ganar 47 de 89 veces. Acortar redujo el daño sin establecer una prima reproducible. No hay identificación causal de la razón de mercado ni fundamento para invertir la señal.

## Políticas completas

[Resultados por mes, semestre, año, ciclo y mitad](periods.tsv) · [Contrastes emparejados](paired.tsv)

| Muestra y brazo | Conocidas | Compras resueltas | G/P | Abstenciones | pb/compra | pb/sesión | +1 / +2 pb por compra, efecto por sesión | PF | DD |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Original reduced | 1.242 | 113 | 70/43 | 1.129 | 18,980 | 1,727 | 1,636 / 1,545 | 1,671 | 471,43 |
| Original Sequential al cierre | 1.221 | 211 | 120/91 | 1.010 | 2,481 | 0,429 | 0,256 / 0,083 | 1,055 | 1.714,93 |
| Original block | 1.222 | 212 | 120/92 | 1.010 | 9,759 | 1,693 | 1,520 / 1,346 | 1,419 | 617,69 |
| Original initial | 1.222 | 126 | 73/53 | 1.096 | 14,387 | 1,483 | 1,380 / 1,277 | 1,496 | 492,20 |
| Original always | 1.240 | 1.240 | 671/569 | 0 | 0,276 | 0,276 | −0,724 / −1,724 | 1,009 | 3.235,01 |
| Reciente reduced | 1.044 | 337 | 203/134 | 707 | 7,282 | 2,351 | 2,028 / 1,705 | 1,183 | 1.314,73 |
| Reciente Sequential al cierre | 1.034 | 426 | 242/184 | 608 | 2,056 | 0,847 | 0,435 / 0,023 | 1,048 | 1.482,51 |
| Reciente block | 1.034 | 426 | 250/176 | 608 | 4,683 | 1,929 | 1,517 / 1,105 | 1,128 | 1.195,36 |
| Reciente initial | 1.030 | 351 | 212/139 | 679 | 7,771 | 2,648 | 2,307 / 1,967 | 1,200 | 1.144,77 |
| Reciente always | 1.042 | 1.042 | 572/470 | 0 | 2,007 | 2,007 | 1,007 / 0,007 | 1,055 | 2.086,77 |

En los archivos, reduced es Reduced BUY Only, original es Sequential V1 al cierre, block es el candidato, initial es el control secuencial con información inicial y la misma salida de bloque, always es AlwaysBuy contextual y cash es abstenerse siempre con saldo cero. El candidato completo suma +2.068,97 y +1.994,81 pb, frente a +2.144,74 y +2.453,99 de las compras heredadas. Los costes totales del candidato son 277,47 y 348,25 pb. Cada sensibilidad añade la fricción una vez por exposición resuelta sin cambiar decisiones. El margen ya intervino en la selección.

| Comparador | Original, pares | Δ pb/sesión | Reciente, pares | Δ pb/sesión |
|---|---:|---:|---:|---:|
| Reduced BUY Only, primario | 1.222 | −0,062 | 1.034 | −0,444 |
| Sequential V1 al cierre | 1.221 | +1,253 | 1.034 | +1,082 |
| Control secuencial, bloque | 1.222 | +0,210 | 1.030 | −0,811 |
| AlwaysBuy | 1.221 | +1,714 | 1.033 | −0,829 |
| Efectivo | 1.222 | +1,693 | 1.034 | +1,929 |

Diferencias calculadas dentro de cada intersección, incluyendo abstenciones válidas. Los denominadores varían. Con +1 y +2 pb adicionales el diferencial frente a Reduced pasa a −0,143 y −0,224 en original, −0,530 y −0,616 en reciente. El control initial solo añade 13 y 14 compras, con saldo −331,98 y +273,76. Su comportamiento dispar tampoco justifica seleccionarlo.

## Fiabilidad, estabilidad y decisión

[Asociación](association.tsv) · [Concentración](concentration.tsv) · [Incertidumbre](uncertainty.tsv) · [Soporte](support.tsv)

Sobre relojes con ambos desenlaces disponibles y peso agregado unitario por sesión, la correlación entre pronóstico bilateral de cierre y resultado de bloque fue −0,013 y +0,010 para todos los prefijos potenciales, −0,022 y +0,040 en los aún elegibles, −0,160 y −0,026 en primeras aceptaciones. Son asociaciones descriptivas. El objetivo aprendido sigue siendo el cierre. Sobre 98 y 89 primeras aceptaciones emparejadas las predicciones de cierre de +3,068 y +2,923 excedieron lo realizado al cierre en 19,611 y 20,656 pb por compra. Los resultados de bloque no son etiquetas de calibración para ese pronóstico.

| Año civil | Compras tardías resueltas | Aporte tardío pb | Saldo completo pb |
|---|---:|---:|---:|
| Dic 2016 | 1 | +17,21 | −21,38 |
| 2017 | 8 | +162,39 | +138,52 |
| 2018 | 51 | +12,60 | +366,10 |
| 2019 | 1 | −29,67 | +128,61 |
| 2020 | 25 | −184,99 | +827,60 |
| Ene–nov 2021 | 13 | −53,31 | +629,52 |
| Dic 2021 | 0 | N/D | N/D |
| 2022 | 31 | −62,67 | −759,57 |
| 2023 | 16 | −159,54 | +1.324,42 |
| 2024 | 21 | +29,18 | +145,75 |
| 2025 | 14 | −57,68 | +903,23 |
| Ene–nov 2026 parcial | 7 | −208,47 | +380,99 |

- El incremento tardío por sesión fue +0,318 y −0,434 en las dos mitades originales, −0,469 y −0,412 en las recientes. En meses originales hubo 17 positivos, 17 negativos y 26 con saldo conocido cero. En recientes hubo 20, 24 y 8, más 8 N/D. Por semestres civiles, incluidos extremos parciales, 5/5/1 originales y 3/6/0 recientes más dos N/D. El archivo late desglosa el tramo incremental. Los periodos con datos parciales conservan su denominador observado.
- Al retirar el mejor mes, el incremento acumulado queda en −271,70 y −657,70 pb. Sin la mejor jornada queda en −215,77 y −580,15. Sin las cinco mejores queda en −576,01 y −943,96. Al omitir cada ciclo individualmente, solo se torna positivo en original retirando el ciclo iniciado en diciembre de 2019. En reciente es negativo en todas las omisiones. En concentration, path mide el saldo completo e increment el aporte tardío.
- La cobertura del candidato fue 1.222/1.258 y 1.034/1.254 (97,14 % y 82,46 %), con 36 y 220 decisiones N/D. Todas las compras de bloque se resolvieron. Persisten ciclos por debajo del 95 %, entre ellos 237/252 en C2017 y 88/251 en C2025, además de las insuficiencias de entrenamiento previas. Los 71 y 75 bloques disjuntos informativos y las 99 y 89 resoluciones tardías superan sus mínimos. **CoverageBlocked permanece vigente.**
- Remuestreo temporal pareado de sesiones completas, 4.999 réplicas por longitud y población, cero indefiniciones. Límites básicos unilaterales del 95 % inferior y superior para el incremento, con bloques de 5 y 10 fechas respectivamente, de [−0,580, +0,481] y [−0,540, +0,456] pb en original y [−1,199, +0,534] y [−1,189, +0,587] en reciente. Los límites del ahorro por duración y de la selección a frecuencia equivalente también abarcan cero en todos los casos. MDE del incremento de 0,75–0,80 y 1,31–1,34 pb por sesión. Por compra tardía, 9,45–10,08 y 15,23–15,52 pb. No hay precisión para resolver ventajas pequeñas. Estos límites no incluyen incertidumbre de reentrenamiento, cambio de régimen ni selección entre investigaciones anteriores.

**Decisión económica desfavorable, inferencia del signo inconclusa.** La insuficiencia de selección recibe mayor respaldo para la decisión de participar. La duración explica buena parte del tamaño de la pérdida observada. El drawdown de la política de bloque mejora frente al cierre, pero frente a Reduced aumenta en original y disminuye en reciente. Mantener Reduced como referencia experimental. Recomiendo cerrar la reutilización de estas señales tardías para decidir compras. Antes de plantear otro modelo, la deliberación debe exigir una razón independiente para esperar información sobre el retorno del bloque, más allá de que una exposición menor reduzca pérdidas. Sin nueva variante, aprendizaje de salidas ni inversión de señales.

## Reproducción e integridad

Contrato SHA-256 LF `e64783d258e93fe64b4266612f1c34cb5cc724fac1a94f1734117b5032ea8328`. Un batch y una reproducción idéntica, con cotejo de las dos copias de la fuente, cadenas de custodia, calendarios, primera aceptación, cotizaciones bilaterales, horarios y límites de sesión. Los agregados conservan la precisión del registro original de nueve decimales para las cifras heredadas. En periods y late, gross y cost son acumulados. plannedMin cubre señales y resolvedMin solo exposiciones con desenlace. N/D se escribe ND.

Sello de evidencia `75e11e8b26dd31b0f9c997126cc6bd5413eae0e7d793277e96d51ac9573d3a09`. Registro privado en `%LOCALAPPDATA%\MoneyWay-Horizon-c7bc0472`, 4.051.349 bytes por pasada, dos tablas separadas por línea vacía. SHA-256 `c82275530ec9dc66481bd9179585ad560ddd97477880a5cd790a8157a2297a76`. Se conciliaron por separado ambos registros, las 188 primeras aceptaciones tardías, el control y las agregaciones temporales. Sin precios ni registros individuales en Git.

56 pruebas de alcance relacionado. 27,19 s hasta el segundo sello, un hilo BLAS. Mínimos muestreados de 27,997 GiB de disco, 5,047 GiB de RAM y 8,422 GiB de margen de compromiso. USD 0. RidgeDec31 verificado sin cambios. Sin modificaciones operativas.
