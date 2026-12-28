# Nasdaq Market Opportunity Discovery V1

28 de diciembre de 2026 · Development exploratorio · USATECH.IDX/USD · `EXP-NQ-INITIAL-M5-PERSISTENCE-V1`

**Decisión. Rechazar la hipótesis específica de persistencia de la primera M5 hasta las 11:00 como base para una estrategia.** Hubo 391 continuidades y 374 reversiones. Se esperaba un 50,17 % de coincidencias por los signos marginales y se observó un 51,11 %. El exceso de 0,94 puntos porcentuales (pp) es incierto y cambia de signo en C4. Recomendación única de cerrar esta hipótesis sin desarrollar una regla de entrada ni buscar otros horarios.

[Contrato congelado](protocol.md) · [Periodos](periods.tsv) · [Direcciones](directions.tsv) · [Distribuciones](distribution.tsv) · [Incertidumbre](uncertainty.tsv) · [Extremos](extremes.tsv)

## Observación y cobertura

El propietario definió el corte y autorizó una hipótesis de mercado, independiente de las reglas del mentor. El protocolo fijó antes del cálculo el lado Bid, la actividad bilateral, el contraste de independencia y la decisión. Se conservaron las 782 fechas. De 771 primeras M5 observables, 402 fueron alcistas (52,14 %), 369 bajistas (47,86 %) y ninguna neutral. Once fueron desconocidas. Seis direcciones conocidas, cuatro alcistas y dos bajistas, quedaron sin desenlace observable. Las 765 parejas completas representan el 97,83 % del calendario. El mercado incondicional también estuvo disponible en esas mismas 765 fechas.

La M5 de 08:30 a 08:35 Bogotá queda fijada al cierre de las 08:34. La variación posterior se mide desde ese cierre hasta el de las 10:59. Los extremos corresponden solo a 145 minutos posteriores. Se exige volumen positivo Bid y Ask en cada minuto requerido. La inactividad deja incógnitas, sin atribuir su causa ni rellenar con otro precio. Este inventario más corto no altera el [NO GO anterior](../nasdaq-interruption-aware-eligibility-v1/README.md) de 738/782 con su propio prefijo y umbral del 95 %.

## Qué añade el signo inicial

En cada ciclo diciembre–noviembre, el retorno orientado conserva el signo del mercado tras una M5 alcista y lo invierte tras una bajista. Un punto básico (pb) equivale a 0,01 %. Δ mide exceso de continuidad sobre independencia. G mide cuánto supera la media orientada a la media esperada al mantener la mezcla BUY/SELL con el movimiento incondicional. Es una asociación histórica. No representa una ejecución.

| Periodo | Pares / fechas | Continúan | Frecuencia | Referencia | Δ pp | Media orientada pb | G pb |
|---|---:|---:|---:|---:|---:|---:|---:|
| C2 2018–19 | 255/260 | 132 | 51,76 % | 50,20 % | +1,57 | −0,72 | −0,76 |
| C3 2019–20 | 253/261 | 133 | 52,57 % | 50,21 % | +2,36 | +6,54 | +6,50 |
| C4 2020–21 | 257/261 | 126 | 49,03 % | 50,06 % | −1,03 | +1,07 | +1,01 |
| Total | 765/782 | 391 | 51,11 % | 50,17 % | +0,94 | +2,29 | +2,19 |

La frecuencia de subidas incondicional fue 414/765 (54,12 %) y la de bajadas 351/765 (45,88 %). Tras la M5 alcista, 219/398 subieron (55,03 %, +0,91 pp frente a la referencia alcista). Tras la bajista, 172/367 bajaron (46,87 %, +0,98 pp frente a la bajista). La diferencia de frecuencia entre lados refleja en gran parte el sesgo alcista. Los nombres BUY y SELL son etiquetas de orientación.

| Variable en pb | Media | P5 | P25 | Mediana | P75 | P95 |
|---|---:|---:|---:|---:|---:|---:|
| Mercado sin orientar | +2,34 | −111,73 | −33,23 | +4,02 | +37,66 | +109,84 |
| Orientado | +2,29 | −104,58 | −31,90 | +1,42 | +38,94 | +116,75 |
| Orientado BUY | +4,45 | −109,24 | −26,94 | +4,50 | +40,09 | +117,78 |
| Orientado SELL | −0,06 | −100,99 | −35,91 | −4,00 | +37,02 | +113,47 |
| Máxima favorable | 52,88 | 3,76 | 16,82 | 37,94 | 73,07 | 151,42 |
| Máxima adversa | 50,55 | 2,31 | 15,67 | 37,11 | 68,80 | 142,08 |

Las excursiones medianas favorables/adversas fueron 37,59/37,44 pb en BUY y 38,08/36,33 pb en SELL. No se conoce por estos extremos la secuencia intraminuto ni qué parte era capturable. La mediana del spread de cierre inicial fue 1,472 puntos de índice (1,42 pb), de magnitud similar a la mediana orientada. Al horizonte fue 1,292 puntos (1,30 pb sobre la misma base). En 30 fechas el desplazamiento final absoluto no superó el spread inicial. En 377 de 765 el movimiento final orientado lo superó en sentido favorable. El spread de cierre es una referencia de escala, sin garantía de cotización simultánea ejecutable, profundidad, comisiones o deslizamiento. No se estima rentabilidad neta.

## Estabilidad, sensibilidad y decisión

Δ fue positivo en 18 de 36 meses, cero en cuatro y negativo en 14. G fue positivo en 20. Ambos fueron positivos simultáneamente en 15 meses y dos de seis semestres, los segundos de C2 y C3. Los semestres abarcan diciembre–mayo y junio–noviembre. Marzo de 2020 conserva sus 22 días, 18 pares completos y 12 continuidades, con media orientada de +45,33 pb. Sus cuatro incógnitas impiden caracterizar íntegramente el estrés de ese mes.

| Sensibilidad agregada | Pares | Δ pp | G pb |
|---|---:|---:|---:|
| Original | 765 | +0,944 | +2,191 |
| Sin máximo del 13/03/2020 | 764 | +0,872 | +1,768 |
| Sin mínimo del 19/03/2020 | 764 | +1,008 | +2,620 |
| Sin ambos | 763 | +0,935 | +2,196 |

Los extremos individuales no explican el signo agregado. Sin embargo, no se cumplen las condiciones anuales ni los límites inferiores positivos del contrato.

| Bloques | Intervalo 95 % continuidad | Intervalo 95 % Δ pp | Intervalo 95 % G pb |
|---|---|---|---|
| 5 sesiones | 47,20–54,64 % | [−2,93, +4,41] | [−3,01, +6,94] |
| 10 sesiones | 47,38–54,49 % | [−2,82, +4,24] | [−2,94, +6,82] |

Son percentiles de 49.999 réplicas por tamaño de bloque, recalculando las tasas marginales y conservando el calendario con incógnitas. No corrigen ausencia informativa de cotizaciones, dependencia más larga ni reutilización de Development. El resultado no demuestra que el efecto poblacional sea exactamente cero. No se propone una segunda hipótesis.

## Reproducción y trazabilidad

Base `a1ffd75e9105e06adc718f06e5c0d78e29eb91bc`. [Código](../../../tools/research/nasdaq_market_opportunity.py) y [pruebas](../../../tests/tools/test_nasdaq_market_opportunity.py). [Archivo privado](../nasdaq-raw-archive-v1/execution.md) con 61 bloques Bid/Ask, 428 archivos verificados y 3.154.680 barras M1. Se verificaron índice, recibos, hashes, secuencia, OHLCV y pares mediante el verificador existente. La matriz por fecha se conserva fuera de Git en `C:\MoneyWay\session\nq-market-opportunity-v1-a1ffd75e\sessions.tsv`. [Índice de resultados](evidence.json), SHA-256 LF `b644b53ff590b0d4143f1dede647e5228f0cda24b121b6143e61f3f143f97b13`.

Desde la raíz, con el entorno local NumPy 2.5.5 y sin descargas:

```powershell
$env:OPENBLAS_NUM_THREADS="1"
python -B -m unittest discover -s tests/tools -p test_nasdaq_market_opportunity.py
python -B tools/research/nasdaq_market_opportunity.py
```

Dos pasadas reprodujeron las seis tablas byte a byte normalizadas a LF. Una comprobación independiente con aritmética decimal sobre los CSV verificó dirección, disponibilidad, desplazamientos, excursiones y spreads de las 782 fechas, además de los contrastes de los 46 periodos. Sin simulación de órdenes, exploración de parámetros, acceso a poblaciones independientes ni cambios operativos.
