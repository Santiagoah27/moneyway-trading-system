# Nasdaq · Sequential Participation Learning V1 · Value of Waiting

**REJECT económico y de estabilidad. Inferencia inconclusa. CoverageBlocked.** Archivar esta especificación y conservar Reduced BUY Only como referencia experimental. En las dos muestras, reconsiderar abstenciones con el retorno y la volatilidad de la segunda media hora redujo la expectativa frente a los dos controles y aumentó el drawdown. El saldo positivo de la política completa procede de las compras iniciales conservadas. La fase 2 queda pendiente de decisión independiente.

[Contrato previo](contract.md) · [ADR 0034](../../decisions/0034-adopt-economic-decision-system-mandate.md) · [Evidencia](evidence.json) · [Evaluador](../../../tools/research/nasdaq_value_of_waiting.py) · [Pruebas](../../../tests/tools/test_nasdaq_value_of_waiting.py)

## Economía observada

Development expuesto de USATECH.IDX/USD. Original comprende diciembre de 2016 a noviembre de 2021 tras tres ciclos de entrenamiento. Reciente comprende diciembre de 2021 a noviembre de 2026 con disponibilidad parcial. Los pb son aditivos por unidad de exposición, desde Ask de entrada a Bid de salida sobre el medio de entrada. El cruce modelado no acredita fills, comisiones, latencia, ejecución neta ni transferencia a OANDA. El margen de 2 pb solo decide. Las sensibilidades suman una fricción hipotética por exposición sin recalcular acciones.

| Muestra y política | Conocidas | Resueltas | G/P | pb/compra | pb/sesión | +1 pb | +2 pb | PF | Saldo pb | DD pb |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Original Reduced BUY | 1.242 | 113 | 70/43 | 18,980 | 1,727 | 1,636 | 1,545 | 1,671 | 2.144,74 | 471,43 |
| Original control tardío | 1.238 | 137 | 82/55 | 17,199 | 1,903 | 1,793 | 1,682 | 1,557 | 2.356,31 | 514,46 |
| Original actualizado | 1.237 | 223 | 127/96 | 8,638 | 1,557 | 1,377 | 1,197 | 1,248 | 1.926,21 | 1.883,91 |
| Original AlwaysBuy | 1.240 | 1.240 | 671/569 | 0,276 | 0,276 | −0,724 | −1,724 | 1,009 | 341,63 | 3.235,01 |
| Reciente Reduced BUY | 1.044 | 337 | 203/134 | 7,282 | 2,351 | 2,028 | 1,705 | 1,183 | 2.453,99 | 1.314,73 |
| Reciente control tardío | 1.042 | 338 | 204/134 | 7,284 | 2,363 | 2,039 | 1,714 | 1,183 | 2.462,15 | 1.314,73 |
| Reciente actualizado | 1.042 | 362 | 213/149 | 4,325 | 1,503 | 1,155 | 0,808 | 1,103 | 1.565,70 | 1.872,65 |
| Reciente AlwaysBuy | 1.042 | 1.042 | 572/470 | 2,007 | 2,007 | 1,007 | 0,007 | 1,054 | 2.091,29 | 2.086,77 |

En sesiones comunes con el actualizado, las medias de Reduced BUY y del control tardío son 1,734 y 1,905 en la original y 2,355 y 2,363 en la reciente. Contra AlwaysBuy en intersecciones propias, +1,501 sobre 1.236 y −0,505 sobre 1.040. Abstenerse siempre aporta 0. Las diferencias de denominadores impiden restar directamente las medias completas.

## Aporte exclusivo de las 10:30 ET

| Muestra y decisión tardía | Resueltas | G/P | Bruto pb | Cruces pb | Saldo pb | Media pb | PF | MAE media pb |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Original control | 24 | 12/12 | 247,46 | 35,88 | 211,58 | 8,82 | 1,204 | 97,87 |
| Original actualizado | 110 | 57/53 | −72,86 | 145,67 | −218,53 | −1,99 | 0,952 | 76,98 |
| Reciente control | 1 | 1/0 | 8,96 | 0,80 | 8,16 | 8,16 | N/D | 14,08 |
| Reciente actualizado | 25 | 10/15 | −863,34 | 24,95 | −888,29 | −35,53 | 0,487 | 100,10 |

Sobre 1.237 pares originales, 98 compras exclusivas del actualizado sumaron −227,61 pb y 12 exclusivas del control aportaron +202,50 pb al control. Sobre 1.042 pares recientes, la compra del control también ocurrió en el actualizado. Las otras 24 explican −896,44 pb, de los cuales −872,29 proceden del movimiento bruto. El control tardío reciente aporta un único desenlace, insuficiente para promoverlo.

| Diferencia por sesión | Base | +1 pb | +2 pb | Primera mitad | Segunda mitad |
|---|---:|---:|---:|---:|---:|
| Original frente al tardío | −0,348 | −0,417 | −0,487 | −2,332 | +1,614 |
| Original frente a Reduced | −0,177 | −0,266 | −0,355 | −2,505 | +2,126 |
| Reciente frente al tardío | −0,860 | −0,883 | −0,906 | −1,509 | 0 |
| Reciente frente a Reduced | −0,852 | −0,876 | −0,900 | −1,495 | 0 |

## Atribución contable en pb acumulados

| Muestra y brazo | Esperas comunes | Exposición | Horario | Selección bruta | Efecto de costes en selección | Total añadido |
|---|---:|---:|---:|---:|---:|---:|
| Original control | 1.123 | −94,94 | −18,28 | +325,93 | −1,14 | +211,58 |
| Original actualizado | 1.123 | −355,50 | −44,32 | +174,82 | +6,47 | −218,53 |
| Reciente control | 703 | +0,71 | −0,46 | +7,95 | −0,04 | +8,16 |
| Reciente actualizado | 703 | +75,20 | −77,33 | −885,96 | −0,20 | −888,29 |

En la original, la selección del actualizado compensó +181,30 de −399,83 pb esperados por distribución uniforme a su frecuencia por ciclo. En la reciente, la referencia equivalente aportó −2,13 pb y la selección −886,16 pb. La diferencia de selección frente al control fue −143,50 y −894,06 pb respectivamente. El resto de la diferencia primaria se explica por las frecuencias y el horario. Residuo fuera de las intersecciones igual a cero en las dos muestras. Estas diferencias describen asociaciones en el histórico privado bajo proxies de ejecución.

## Cobertura y estabilidad

| Ciclo desde diciembre | Conocidas/abiertas | Compras tardías resueltas | Aporte tardío pb | Diferencial primario pb/sesión |
|---|---:|---:|---:|---:|
| 2016 | 249/252 | 11 | −324,13 | −1,412 |
| 2017 | 244/252 | 31 | −1.556,51 | −5,830 |
| 2018 | 249/250 | 18 | +257,25 | +1,440 |
| 2019 | 244/252 | 33 | +1.220,60 | +3,283 |
| 2020 | 251/252 | 17 | +184,26 | +0,734 |
| 2021 | 223/252 | 15 | −759,65 | −3,407 |
| 2022 | 247/251 | 8 | −158,65 | −0,642 |
| 2023 | 249/251 | 2 | +30,02 | +0,088 |
| 2024 | 235/249 | 0 | 0 | 0 |
| 2025 parcial | 88/251 | 0 | 0 | 0 |

- Original, 1.237/1.258 conocidas (98,33 %). 16 sin decisión inicial. De 1.129 abstenciones, cuatro prefijos incompletos y una compra censurada por falta de cierre el 03/07/2017. Quedaron 1.014 abstenciones y 223/224 compras resueltas. Reciente, 1.042/1.254 (83,09 %). 210 sin decisión inicial y dos revisiones indisponibles entre 707 abstenciones. Quedaron 680 abstenciones y 362/362 resueltas. El primer entrenamiento inicial permanece en 715/756 y el tardío en 710/756 (93,92 %). Incumplen el 95 % y fallan además tres ciclos recientes. El ajuste reciente de diciembre de 2025 usa 2.898/3.017 etiquetas tardías.
- Frecuencia de participación del actualizado sobre decisiones válidas del 18,09 % y 34,74 %. En la original hubo 27 meses positivos de 51 con exposición, en la reciente 31 de 52. Los 25 resultados tardíos recientes se concentran en la primera mitad. En la segunda hubo 302 reevaluaciones válidas y ninguna compra adicional. El coeficiente estandarizado del retorno nuevo fue negativo en los diez ajustes, desde −2,216 a −0,021 pb. El de volatilidad cambió de signo. Los entrenamientos expansivos se solapan.
- MAE media del actualizado 71,04 y 83,37 pb sobre 223 y 355 trayectorias completas. Las siete incompletas recientes conservan sus extremos. Promedio del peor 5 % de sesiones conocidas, −116,55 y −210,62 pb frente a −50,71 y −199,91 de Reduced.
- Al retirar el mejor día diferencial frente al tardío quedan −933,60 y −1.336,27 pb. Sin el mejor mes diferencial quedan −954,86 y −1.336,27. La diferencia original cambia a +992,29 al retirar el ciclo de diciembre de 2017. La reciente sigue negativa al retirar cualquier ciclo. Sin el ciclo de diciembre de 2019 el saldo absoluto original es −265,74. Sin las cinco mejores compras recientes queda −629,31.

## Incertidumbre y conclusión

| Muestra | Bloque | Diferencia primaria | Inferior 95 % | Superior 95 % | MDE 80 % |
|---|---:|---:|---:|---:|---:|
| Original | 5 | −0,348 | −2,222 | +1,038 | 2,466 |
| Original | 10 | −0,348 | −2,321 | +1,184 | 2,582 |
| Reciente | 5 | −0,860 | −2,559 | +0,632 | 2,442 |
| Reciente | 10 | −0,860 | −2,500 | +0,549 | 2,338 |

Las 4.999 réplicas por longitud y muestra fueron definidas. El incremento sobre Reduced también abarca cero. Los 132 y 180 bloques informativos de la política completa incluyen compras originales. Las compras tardías ocupan 90 y 22 bloques, las discordancias 90 y 21. El tramo reciente queda por debajo de 60 desenlaces y 30 bloques. La estimación está condicionada por datos expuestos, huecos y especificación elegida. Los límites permiten ambos signos. El veto económico y de estabilidad basta para cerrar la actualización de las 10:30 en estas condiciones. El diseño no identifica el efecto de retrasar una compra original.

## Interpretación de las tablas

- [Periodos](periods.tsv) ofrece ciclos diciembre–noviembre, mitades de 30 meses, años y meses calendario. Control es Reduced BUY Only, delayed conserva los predictores iniciales y updated añade el segundo intervalo. AlwaysBuy abre a las 10:01 con contexto válido. Efectivo aporta cero en fechas comparables. Cada política conserva sus denominadores. La proporción de señales usa decisiones conocidas. La media por sesión incluye las abstenciones válidas.
- [Reevaluaciones](reviews.tsv) incluye únicamente las abstenciones iniciales. unavailable cuenta revisiones sin insumos. missingEntry y censored distinguen falta de apertura y falta de cierre tras decidir entrar. La MAE usa el peor cierre medio M1 en trayectorias íntegras. El drawdown es aditivo sobre saldos conocidos. worst5Mean incluye las peores sesiones conocidas hasta completar el 5 % redondeado hacia arriba.
- [Diferencias](paired.tsv) utiliza la intersección de saldos conocidos por pareja, incluidas las compras de las 10:01 y las abstenciones comunes. En information, added y removed comparan las compras tardías del actualizado y del control tardío. En vsReduced, las adicionales son todas las compras tras esperar. [Mercado](market.tsv) compara sobre fechas con etiqueta BUY inicial.
- [Atribución](attribution.tsv) aplica a cada ciclo la frecuencia realizada en las abstenciones con ambas etiquetas de mercado y prefijo íntegro. La columna outside conserva el saldo añadido fuera de esa intersección. La diferencia primaria exige resultados conocidos en ambos brazos, cuyo residuo se conserva en infoOutside. La referencia equivalente es descriptiva. La descomposición depende de utilizar primero el reloj temprano como base y luego el tardío. No iguala riesgo ni demuestra causalidad económica.
- [Ajustes](models.tsv) registra normalización, coeficientes y spread esperado de salida por ciclo. Modelos tardíos entrenados sobre todas las etiquetas tardías válidas previas, incluidas sesiones que habrían participado a las 10:01. El control y el candidato comparten exactamente filas de entrenamiento y decisión, coste y horizonte. La segunda decisión solo se aplica a las abstenciones válidas en evaluación. El presupuesto informativo depende de las diferencias de decisión, no de contar dos veces cada apertura.
- [Bloques informativos](blocks.tsv), [concentración](sensitivity.tsv) e [incertidumbre](uncertainty.tsv) permiten revisar estabilidad y precisión. Los límites básicos unilaterales del 95 % se interpretan por separado. El bootstrap reajusta los tres modelos, incluidas las decisiones de esperar, con los mismos pesos por fecha. Respeta la cronología anual. El resultado puntual conserva las decisiones históricas exactas. Los extremos se retiran únicamente como diagnóstico contable.

## Validación y custodia

Una medición y una reproducción idéntica en 498,20 segundos totales. SHA-256 LF del contrato 987f3b9ba746a7e1d5a7c735af2ae753400b3cb03b4cfb4f45e4286278083611. SHA-256 del manifiesto de resultados 6bb2b5057dfa1e82ca66b873d6d1d3c6ca3207e0e6a7bc6532b2467bb5b6f8f3. Dos registros privados idénticos en %LOCALAPPDATA%/MoneyWay-Waiting-8ccac480. Se cotejaron separadamente las 3.391 filas, umbrales, horarios, cruces, saldos, drawdowns, pares y atribuciones a partir de las filas selladas. El saldo íntegro del control conserva los cálculos anteriores al redondeo diario, con diferencias frente al registro BUY Only de hasta 0,000000003 pb.

Entorno local Python 3.13, NumPy existente 2.5.5, OPENBLAS_NUM_THREADS y OMP_NUM_THREADS en 1. Entrada del programa mediante python -B -u tools/research/nasdaq_value_of_waiting.py en entorno aislado autorizado con destinos vacíos. Las 38 pruebas focalizadas incluyen diez nuevas, controles de mutación futura, máscaras, cierres breves, cálculo bilateral y remuestreo. La prueba sintética de MAE usa nueve decimales tras detectar una diferencia de redondeo de 2,3 × 10⁻¹³ pb. Mínimos de disco, RAM y margen de compromiso de 28,258 / 5,137 / 8,162 GiB. El sello de RidgeDec31 y sus cinco archivos se verificaron en cada pasada. USD 0, sin adquisición, órdenes ni cambios operativos.
