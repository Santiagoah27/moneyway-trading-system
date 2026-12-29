# Nasdaq Closing Pressure & Intraday Directional Reassessment V1

**29/12/2026 · CoverageBlocked. Archivar el candidato.** La dirección acumulada mejora la referencia de igual mezcla en +1,562 pb por sesión conocida, pero deja −0,511 pb tras cruzar Bid/Ask. La señal no supera el coste bilateral medio y falla la estabilidad. En 2013–14 solo se observa el 81,27 % de las sesiones abiertas. La inferencia sobre el saldo absoluto es inconclusa. Ningún desglose justifica seleccionar otra regla.

[Contrato previo](contract.md) · [Períodos y riesgo](periods.tsv) · [Comparadores](comparisons.tsv) · [Sensibilidad](sensitivity.tsv) · [Incertidumbre](uncertainty.tsv) · [Evidencia](evidence.json)

## Una hipótesis en dos archivos expuestos

Desarrollo exploratorio, USATECH.IDX/USD JForex. Signo desde cierre regular previo al inicio de los últimos 30 minutos, sin filtro de dirección matinal. Un minuto de espera, exposición modelada de 29 minutos. En ET ordinario se usa el cierre Bid de la M1 etiquetada 15:29, conocido a las 15:30. Entrada al Open de 15:31, documentable al terminar esa M1. Salida al Close de 15:59, conocido a las 16:00. En las 18 sesiones breves se adelantan tres horas. UTC por fecha, Bid y Ask emparejados por apertura de minuto. La entrada y salida son proxies. Se ignoran la simultaneidad real de ticks, latencia, deslizamiento y cargos. No se acredita neto ejecutable, exposición gamma ni transferencia al US100 de OANDA.

| Ciclo dic–nov | Conocidas/abiertas | Cobertura | Resueltas | Bruto pb | Spread pb | Bilateral pb |
|---|---:|---:|---:|---:|---:|---:|
| 2013–14 | 204/251 | 81,27 % | 204 | −0,377 | 4,406 | −4,783 |
| 2014–15 | 245/252 | 97,22 % | 245 | +0,488 | 2,707 | −2,219 |
| 2015–16 | 250/253 | 98,81 % | 250 | +1,853 | 2,311 | −0,459 |
| 2016–17 | 250/252 | 99,21 % | 249 | −0,656 | 1,877 | −2,533 |
| 2017–18 | 250/252 | 99,21 % | 250 | +3,247 | 1,512 | +1,734 |
| 2018–19 | 249/250 | 99,60 % | 249 | +0,374 | 1,358 | −0,984 |
| 2019–20 | 252/252 | 100 % | 252 | +6,662 | 1,350 | +5,312 |
| 2020–21 | 252/252 | 100 % | 252 | −0,119 | 0,913 | −1,032 |
| Total | 1.952/2.014 | 96,92 % | 1.951 | +1,485 | 1,996 | −0,511 |

Medias en pb por recorrido resuelto, calculadas antes de redondear. De 2.087 fechas, 73 fueron cierres programados. Hay 1.953 decisiones conocidas (96,97 %), una abstención por empate el 04/04/2017 y 1.952 señales con entrada. Una censura el 02/02/2018 deja resolución 1.951/1.952 (99,95 %). Hay 407 bloques informativos disjuntos. Una abstención observada vale cero en la media por sesión. Las 62 incógnitas se conservan fuera de esa media.

De las 61 señales indeterminadas, en 49 falta solo actividad bilateral acreditada en el minuto de decisión, en ocho solo el cierre previo (incluidas dos fronteras de archivo) y en cuatro ambos. En abril de 2014 las 21 sesiones abiertas carecen de la M1 válida de decisión. La causa subyacente queda indeterminada. Faltan 35 sesiones para las 239 exigidas en el primer ciclo. La réplica anterior midió otros instantes. No se extrapolan sus máscaras ni se elimina el ciclo. Nueve recorridos con extremos válidos carecen de trayectoria completa.

## Economía y diagnóstico

- 889 positivos y 1.062 negativos, acierto 45,57 %, medias +19,864 y −17,568 pb. Mediana −1,518 pb, PF 0,947, suma −997,707 pb, drawdown de cierres conocidos 2.316,552 pb aditivos, sin capitalización ni tamaño de cuenta. MFE/MAE Bid medias 18,102/16,960 pb en 1.942 trayectorias completas. No son ganancias capturables.
- En 1.951 fechas, mezcla retrospectiva con 58,23 % BUY a −2,075 pb por operación (BUY −2,406, SELL −1,612). El incremento +1,563 pb no cubre el déficit absoluto. En 1.950 pares con dirección inicial, la tardía deja −0,537 pb frente a −1,385 de la matinal. El antiguo Full Session entraba un minuto antes. Aquí ambos usan idéntico reloj. En concordancia ambas dejan −0,575 (1.456). En discordancia dejan −0,425 y −3,772 respectivamente (494). Una observación sin signo inicial permanece en el primario.
- En 2013–18 y 2018–21, medias bilaterales por sesión conocida −1,527 y +1,107 pb. Mitades de cuatro años −2,386 y +1,263. Solo dos ciclos, cinco de 16 semestres y 38 de 95 meses con observaciones tienen media positiva. No se exige unanimidad anual.
- Con fricción hipotética adicional de 1 y 2 pb por recorrido, medias por operación −1,511 y −2,511. Retirando por separado mejor operación (13/03/2020) y mejor mes (marzo de 2020), −0,774 y −1,093. El bruto de 1,485 pb ya queda 0,511 pb por debajo del equilibrio bilateral sin otras fricciones.

| Métrica por sesión conocida | Media pb | Bloque 5, inferior / superior | Bloque 10, inferior / superior | Mínimo detectable 80 %, 5 / 10 |
|---|---:|---:|---:|---:|
| Bilateral | −0,511 | −1,829 / +0,689 | −1,782 / +0,658 | 1,900 / 1,847 |
| Incremento frente a mezcla | +1,562 | +0,273 / +2,753 | +0,329 / +2,705 | 1,880 / 1,802 |

Límites unilaterales separados al 95 %, 49.999 remuestreos pareados por longitud sin indefinidos. Potencia orientativa por métrica para efectos de diseño, sin garantía conjunta. El incremento favorable condicionado a casos observados no rescata el saldo ni corrige la falta de cobertura. Ambos archivos están expuestos. Una afirmación financiera futura requeriría candidato congelado, población independiente con potencia suficiente y costes y riesgo acreditados. Ninguna población se abre aquí.

## Verificación

[Evaluador](../../../tools/research/nasdaq_closing_pressure.py) · [Pruebas](../../../tests/tools/test_nasdaq_closing_pressure.py). Python con NumPy 2.5.5 local, un hilo. Contrato LF `c7abdd54c16ff3d880ae566af6ea915fb0891b7b13592392c1eb0b53daeae9d3`. 163 pares sellados. Verificación de cadenas y hashes completos, decodificación de minutos necesarios. Una medición y una reproducción, 10,196 s conjuntas. 533 controles, mínimos de disco/RAM/margen 18,606/4,614/10,327 GiB. Menos de 2 MiB de artefactos. USD 0.

El presupuesto de pasadas está agotado. Los marcadores de creación exclusiva bloquean repetir la medición en la estación. Para cotejar sin recalcular, verificar el SHA-256 LF de evidence.json y comparar sus campos tables y private con las cuatro tablas LF y ambos pass*.tsv privados en `%LOCALAPPDATA%/MoneyWay-ClosingPressure-441b5d82`. Ambos pass*.json reproducen el sello `52b47bc24cd28496f7e3f7ca5787c7658ae147d23c0ed9eb48428e9517cac2d5`. Revisión aritmética separada sobre el libro derivado de 2.087 filas, 131 resúmenes, 393 comparaciones y tres sensibilidades. Sin publicar precios ni resultados diarios en Git.
