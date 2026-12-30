# Nasdaq Sequential Opportunity Detection V1

**Rechazar esta especificación económica.** Las dos muestras pierden al actualizar las decisiones. Las compras añadidas pierden incluso antes del spread. La política completa conserva saldo positivo por las 450 compras heredadas. Mantener Reduced BUY Only como referencia experimental. Esta evidencia deja abierta la cuestión general del valor de observar el mercado secuencialmente. No iniciar HOLD/CLOSE.

[Contrato congelado](contract.md) · [ADR 0034](../../decisions/0034-adopt-economic-decision-system-mandate.md) · [Evaluador](../../../tools/research/nasdaq_sequential_opportunity.py) · [Pruebas](../../../tests/tools/test_nasdaq_sequential_opportunity.py) · [Sellos](evidence.json)

## Decisión y atribución

Development expuesto, USATECH.IDX/USD. Original abarca diciembre de 2016 a noviembre de 2021 después de tres ciclos iniciales. Reciente abarca diciembre de 2021 a noviembre de 2026 con disponibilidad parcial. En las tablas, control identifica Reduced BUY Only, delayed el control secuencial con información inicial y tiempo restante, updated el único candidato con el bloque adicional y always la compra inicial incondicional con contexto disponible. El efectivo tiene saldo cero. El resultado bilateral se mide en pb aditivos sobre el medio de entrada. No acredita rentabilidad neta ejecutable, fills, comisiones, latencia ni transferibilidad al broker.

| Muestra | Sesiones comunes a las tres | Reduced | Secuencial inicial | Actualizado | Ampliar oportunidades | Añadir información |
|---|---:|---:|---:|---:|---:|---:|
| Original | 1.221 | 1,7565 | 0,8121 | 0,4287 | −0,9444 | −0,3834 |
| Reciente | 1.030 | 2,3825 | 2,8665 | 0,9245 | +0,4840 | −1,9420 |

Medias por jornada en [intersección triple](market.tsv). El primer paso incluye el ajuste tardío compartido y costes observables, por lo que no identifica el efecto causal puro de la hora. Todas las compras añadidas por el control secuencial ocurrieron a las 10:31 ET, apenas 13 y 14. El segundo paso mantiene los mismos datos de entrenamiento, relojes y costes previstos. Cambia la información y se reajustan los coeficientes. El resultado empeora en las dos poblaciones.

- Original, el diferencial primario de −468,13 pb acumulados reúne 86 compras adicionales (−334,92), una omitida (−78,20) y dos cambios de hora (−55,01). Con +1/+2 pb extra por exposición, el diferencial por sesión pasa a −0,453 y −0,523.
- Reciente, −2.000,29 pb reúnen 71 compras adicionales (−1.952,92), ninguna omitida y dos cambios de hora (−47,38). Con +1/+2 pb pasa a −2,011 y −2,080 por sesión.
- En [comparaciones por pares](paired.tsv), actualizado menos Reduced arroja −1,328 y −1,526 pb por sesión sobre 1.221 y 1.034 fechas. Secuencial inicial menos Reduced da −0,944 y +0,484 sobre 1.222 y 1.030. Frente a AlwaysBuy, el actualizado gana 0,461 y pierde 1,913 sobre 1.221 y 1.033 respectivamente. Las diferencias de cobertura impiden restar medias de soportes distintos.

## Economía completa

| Muestra y política | Conocidas | Señales / resueltas | G/P | Frecuencia | Coste/compra | pb/compra | pb/sesión | +1 / +2 pb | PF | Saldo | DD |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Original Reduced | 1.242 | 113/113 | 70/43 | 9,10 % | 1,211 | 18,980 | 1,727 | 1,636 / 1,545 | 1,671 | 2.144,74 | 471,43 |
| Original inicial secuencial | 1.222 | 126/126 | 75/51 | 10,31 % | 1,229 | 7,870 | 0,811 | 0,708 / 0,605 | 1,186 | 991,59 | 1.070,46 |
| Original actualizado | 1.221 | 212/211 | 120/91 | 17,35 % | 1,292 | 2,481 | 0,429 | 0,256 / 0,083 | 1,055 | 523,46 | 1.714,93 |
| Original AlwaysBuy | 1.240 | 1.242/1.240 | 671/569 | 100 % | 1,401 | 0,276 | 0,276 | −0,724 / −1,724 | 1,009 | 341,63 | 3.235,01 |
| Reciente Reduced | 1.044 | 337/337 | 203/134 | 32,28 % | 0,812 | 7,282 | 2,351 | 2,028 / 1,705 | 1,183 | 2.453,99 | 1.314,73 |
| Reciente inicial secuencial | 1.030 | 351/351 | 211/140 | 34,08 % | 0,815 | 8,412 | 2,866 | 2,526 / 2,185 | 1,213 | 2.952,51 | 1.025,35 |
| Reciente actualizado | 1.034 | 426/426 | 242/184 | 41,20 % | 0,819 | 2,056 | 0,847 | 0,435 / 0,023 | 1,048 | 875,73 | 1.482,51 |
| Reciente AlwaysBuy | 1.042 | 1.044/1.042 | 572/470 | 100 % | 0,797 | 2,007 | 2,007 | 1,007 / 0,007 | 1,055 | 2.091,29 | 2.086,77 |

Frecuencia sobre decisiones conocidas, incluida una compra censurada original del candidato. Expectativas por sesión sobre abstenciones acreditadas y desenlaces resueltos. Sensibilidad por sesión con decisiones fijas. Margen de 2 pb solo al decidir. DD aditivo de saldos observados, excluye riesgo desconocido. MAE media de cierres medios M1 del actualizado de 82,52 y 83,76 pb sobre 211 y 414 caminos íntegros. Máximas de 614,76 y 708,89. Media del peor 5 % de jornadas conocidas de −144,84 y −226,27, frente a −50,71 y −199,91 en Reduced.

## Dónde se deteriora la expectativa

[Compras y abstenciones tras las 10:00](reviews.tsv) · [Primera entrada por hora y ciclo](first.tsv) · [Calibración](calibration.tsv) · [Atribución](attribution.tsv)

| Hora ET de entrada | 10:01 | 10:31 | 11:01 | 11:31 | 12:01 | 12:31 | 13:01 | 13:31 | 14:01 | 14:31 | 15:01 | 15:31 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Señales originales actualizadas | 113 | 56 | 18 | 10 | 6 | 1 | 3 | 2 | 0 | 2 | 1 | 0 |
| Señales recientes actualizadas | 337 | 54 | 14 | 6 | 2 | 2 | 2 | 1 | 1 | 2 | 5 | 0 |

Una señal original de las 10:31 quedó censurada. Sobre 98 y 89 compras tardías resueltas, hubo 50/48 y 39/50 ganadoras/perdedoras, PF 0,742 y 0,681. El bruto medio ya era −15,157 y −16,892 pb. El cruce bilateral añade 1,386 y 0,841 pb de fricción media. El resultado es −16,544 y −17,733 pb por compra adicional, con drawdowns de 2.055,51 y 1.914,16 pb en ese subconjunto.

| Muestra | Exposición | Cambio horario | Referencia equivalente | Selección bruta | Efecto de costes de selección | Selección bilateral | Total añadido |
|---|---:|---:|---:|---:|---:|---:|---:|
| Original | −447,03 | +20,22 | −426,81 | −1.196,92 | +2,45 | −1.194,46 | −1.621,27 |
| Reciente | −14,15 | −160,52 | −174,67 | −1.402,91 | −0,68 | −1.403,59 | −1.578,26 |

Identidades contables en pb acumulados dentro de cada muestra. Todas las compras tardías resueltas tienen soporte para el puente. La referencia replica la frecuencia realizada por ciclo, tipo de sesión y hora sobre esperas elegibles. Es retrospectiva. La selección frente a esa referencia explica la mayor parte del deterioro en ambas muestras. No identifica una causa de mercado.

La calibración bilateral de todas las revisiones potenciales dio predicción/realización de −1,195/−1,524 pb en 12.212 relojes de 1.123 sesiones y −1,106/−1,852 en 7.616 relojes de 703 sesiones, con igual peso por día. Correlaciones −0,040 y −0,009. Incluye relojes posteriores a una aceptación solo como diagnóstico contrafactual. En la primera aceptación tardía resuelta, el pronóstico medio fue +3,068 y +2,923 pb. El exceso sobre lo realizado sube a 19,611 y 20,656 pb. La calibración agregada oculta el error justo donde se asume exposición. Esta asociación tampoco demuestra que invertir el signo funcione.

## Estabilidad, cobertura e incertidumbre

[Resultados mensuales, anuales, por ciclo y mitad de todas las políticas](periods.tsv) · [Concentración y exclusiones individuales](sensitivity.tsv) · [Bloques](blocks.tsv) · [Límites y detectabilidad](uncertainty.tsv) · [Modelos y denominadores de entrenamiento](models.tsv)

| Año civil y tramo | Conocidas / abiertas | Resueltas | Saldo pb actualizado |
|---|---:|---:|---:|
| Dic 2016 | 21/21 | 2 | −33,04 |
| 2017 | 244/251 | 11 | 354,34 |
| 2018 | 235/251 | 93 | −752,51 |
| 2019 | 250/252 | 5 | 128,90 |
| 2020 | 242/253 | 38 | 861,39 |
| Ene–nov 2021 | 229/230 | 62 | −35,61 |
| Dic 2021 | 0/22 | 0 | N/D |
| 2022 | 243/251 | 141 | −1.187,96 |
| 2023 | 243/250 | 81 | 1.191,09 |
| 2024 | 248/252 | 77 | 8,94 |
| 2025 | 234/250 | 94 | 627,99 |
| Ene–nov 2026 parcial | 66/229 | 33 | 235,68 |

- Original tiene 27 meses positivos, 19 negativos y 14 con saldo cero conocido. Reciente tiene 30, 22 y 0 respectivamente, con 8 meses N/D. Un mes parcialmente cubierto puede tener saldo conocido parcial. Al retirar el mejor mes de cada muestra (marzo de 2020 y abril de 2025), el saldo pasa a −70,50 y −67,14 pb. Al retirar la mejor jornada queda +21,38 y −108,20. Al retirar las cinco mejores queda −1.309,86 y −1.274,81.
- Diferencial primario por mitades en pb por sesión de +0,294 y −1,045 en la original, −2,611 y −1,048 en la reciente. Es positivo en dos de cinco ciclos originales y negativo en los cinco recientes. Al omitir individualmente cada ciclo, el total diferencial queda entre −853,91 y +90,29 en la original y entre −1.959,06 y −1.099,62 en la reciente. El diferencial frente a Reduced es negativo en las cuatro mitades y sigue negativo al retirar cualquier ciclo.
- **CoverageBlocked**. Entrenamiento inicial de 715/756 días para Reduced y 710/756 para el modelo compartido, aunque este último tenga 7.346 etiquetas. El candidato resuelve 1.221/1.258 (97,06 %) y 1.034/1.254 (82,46 %) jornadas. Incumplen el 95 % los ciclos iniciados en diciembre de 2017 (236/252), 2021 (222/252), 2024 (233/249) y 2025 (88/251). Son 1.010 y 608 abstenciones finales, 36 y 220 decisiones desconocidas, una y cero censuradas. Resolución de señales 99,53 % y 100 %. En las esperas originales y recientes hay 71 y 75 bloques disjuntos de cinco fechas con nueva compra resuelta, 68 y 65 con discordancia resuelta. Cumplir esos mínimos de recuento no subsana la cobertura.
- Remuestreo pareado, 4.999 réplicas por longitud, sin estimaciones indefinidas. Límites básicos inferior y superior unilaterales del 95 % para información con bloques de 5 y 10 fechas, respectivamente, de [−2,075, +1,285] y [−2,033, +1,398] en la original, [−5,210, −1,918] y [−5,085, −1,900] en la reciente. Signo inconcluso en la original y contrario al favorable en la reciente según el criterio congelado. Los límites básicos reflejan los cuantiles alrededor del estimador observado y pueden ser asimétricos ante reajustes y decisiones discontinuas. Los MDE orientativos son 2,55–2,59 y 2,35–2,44 pb por sesión. Los límites inferiores del saldo son negativos en ambas muestras, incluso antes de estrés. Sin confirmación independiente ni inferencia de ausencia universal de ventaja.

## Trazabilidad

Un batch y una reproducción con idénticos registros diarios, relojes y 11 tablas. El archivo privado contiene dos tablas separadas por una línea vacía. Los índices −2 y −1 indican primera oportunidad indeterminada y abstención final, 0 identifica la compra inicial y 1 a 11 las revisiones. N/D identifica registros fuera de decisión o valores desconocidos. El índice de Reduced −1 permite esperar. Los registros posteriores a una compra nunca la sustituyen. Los ciclos CAAAA empiezan en diciembre de AAAA. Los resultados mensuales y anuales mantienen los denominadores parciales. No anualizar.

- Contrato SHA-256 LF `0d37b6e1a06350a2205b9ed181c875688cd11cc071b41558e196e3ad398ba2ab`.
- Evidencia SHA-256 `a90105240aeeaac1d120c7cf96001f7a8f13df208a1fc3f055ed17a3d19066d7`. Archivo privado por pasada de 7.788.003 bytes, SHA-256 `01e1cca3e1679f1bb94b775f6c73de53046fa84936090479740695765b017f66`, bajo `%LOCALAPPDATA%\MoneyWay-Sequential-3f27fb47`. Sin precios originales en Git.
- Contraste contra el registro previo, equivalencia de momentos ponderados con Ridge directo, alteración de datos futuros sintéticos, cobertura de jornadas abreviadas, primera decisión, censura, cruce bilateral y atribución. Verificación separada de índices y tiempos sobre las 2.286 decisiones iniciales disponibles, junto con conciliación mensual. 47 pruebas relacionadas aprobadas.
- NumPy 2.5.5, un hilo BLAS, 97,48 s incluyendo reproducción hasta el segundo sello. Mínimos muestreados de disco, RAM y margen de compromiso de 28,010, 5,194 y 8,099 GiB. Paquete RidgeDec31 intacto. Sin nuevas adquisiciones, costes adicionales ni cambios de operación.
