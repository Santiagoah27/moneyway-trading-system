# Economic Decision-Focused Learning V1

**Archivar la logística ponderada de esta especificación.** Frente a Reduced BUY Only, ganó 0,420 pb por sesión original y perdió 1,971 pb por sesión reciente. Sin su mejor día diferencial se invierte la ventaja original. En la muestra reciente, 151 compras omitidas explican 2.020,64 de los 2.058,05 pb de deterioro. Mantener Reduced como referencia experimental. Development expuesto, `CoverageBlocked`, sin promoción.

[Contrato y derivación](contract.md) · [Meses, semestres, años y ciclos](periods.tsv) · [Contrastes emparejados](paired.tsv) · [Descomposición común](bridge.tsv) · [Decisiones modificadas](changes.tsv) · [Referencias](references.tsv) · [Diagnóstico predictivo](diagnostics.tsv) · [Ajustes](models.tsv) · [Robustez](sensitivity.tsv) · [Incertidumbre](uncertainty.tsv) · [Integridad](evidence.json)

## Criterio independiente

El [mandato económico](../../decisions/0034-adopt-economic-decision-system-mandate.md) justifica evaluar decisiones según sus consecuencias. Ridge ya apunta a una media condicional útil para decidir con exposición fija. Podía mejorar la proyección sobre las tres variables al cambiar el peso de los errores y la forma de la pérdida. También podía perder estabilidad al concentrar influencia en retornos extremos. La comparación distingue ambas posibilidades sin atribuir el resultado a información nueva.

En pb, R es el retorno al comprar al Ask de apertura de 10:01 ET y salir al Bid de cierre efectivo, dividido por el medio inicial y escalado por 10.000. Para entrenar con U = R − 2, la logística usa signo positivo y pesos proporcionales a |U|. La salida ideal sin restricciones es E[U positivo en magnitud | X] / E[|U| | X]. Supera 1/2 exactamente cuando E[U | X] > 0, si hay masa. Esto define el mismo criterio poblacional que la regresión de U, aunque en la muestra finita cambian la proyección lineal y la penalización. La puntuación logística no tiene unidades de pb ni mide la probabilidad ordinaria de acertar. En todos los brazos el resultado es R al comprar. El margen solo afecta la política.

Se conservaron gap, retorno y volatilidad realizada de apertura, reloj, calendario, soporte de cinco aperturas y entrenamiento anual expansivo. Reduced usa objetivo bruto y coste previsto a las 10:00. UtilityRidge y Decision solo usan X al inferir, con el coste bilateral dentro del objetivo de entrenamiento. La diferencia entre estos dos últimos incluye el efecto de la penalización de cada pérdida. UtilityRidge se usa únicamente para atribución. No se ejecutaron variantes.

## Economía modelada

Original de diciembre de 2016 a noviembre de 2021. Reciente parcial de diciembre de 2021 a noviembre de 2026. Saldos aditivos sin capitalización. Los importes no incluyen garantías de ejecución, comisiones desconocidas ni controles de riesgo operativos. Promedios por sesión sobre resultados conocidos, con abstenciones a cero. No anualizar.

| Muestra y brazo | Compras | Abstenciones | G/P | Media G/P en pb | Acierto | PF | DD en pb |
|---|---:|---:|---:|---:|---:|---:|---:|
| Original Reduced | 113 | 1.129 | 70/43 | 76,28 / −74,30 | 61,95 % | 1,671 | 471,43 |
| Original UtilityRidge | 73 | 1.169 | 48/25 | 77,41 / −76,33 | 65,75 % | 1,947 | 474,90 |
| Original Decision | 51 | 1.191 | 34/17 | 109,25 / −61,69 | 66,67 % | 3,542 | 541,79 |
| Reciente Reduced | 337 | 707 | 203/134 | 78,21 / −100,18 | 60,24 % | 1,183 | 1.314,73 |
| Reciente UtilityRidge | 279 | 765 | 167/112 | 80,06 / −106,65 | 59,86 % | 1,119 | 1.314,73 |
| Reciente Decision | 189 | 855 | 115/74 | 86,86 / −129,63 | 60,85 % | 1,041 | 1.078,50 |

| Muestra y brazo | Bruto | Coste bilateral | Saldo | Por compra | Por sesión | Sesión +1 / +2 pb de coste | MAE media / máxima |
|---|---:|---:|---:|---:|---:|---:|---:|
| Original Reduced | 2.281,54 | 136,81 | 2.144,74 | 18,980 | 1,727 | 1,636 / 1,545 | 65,25 / 519,20 |
| Original UtilityRidge | 1.889,08 | 81,92 | 1.807,16 | 24,756 | 1,455 | 1,396 / 1,337 | 67,31 / 519,20 |
| Original Decision | 2.727,17 | 61,38 | 2.665,79 | 52,270 | 2,146 | 2,105 / 2,064 | 68,17 / 519,20 |
| Reciente Reduced | 2.727,82 | 273,83 | 2.453,99 | 7,282 | 2,351 | 2,028 / 1,705 | 82,10 / 708,89 |
| Reciente UtilityRidge | 1.658,41 | 233,09 | 1.425,32 | 5,109 | 1,365 | 1,098 / 0,831 | 86,54 / 708,89 |
| Reciente Decision | 561,52 | 165,57 | 395,94 | 2,095 | 0,379 | 0,198 / 0,017 | 98,49 / 708,89 |

El DD usa cierres conocidos. La excursión adversa mide caídas desde el medio de entrada a los cierres medios M1, solo en trayectorias completas. Para Decision se observaron 50/51 y 185/189. La participación reciente bajó del 32,28 % al 18,10 % y el DD bajó 236,23 pb. La pérdida media por compra perdedora aumentó en magnitud. Con 2 pb extra por exposición quedan solo 17,94 pb de saldo reciente. El DD original aumentó pese a la menor frecuencia.

## Qué decisiones lo explican

| Compras y saldo en pb | Original | Reciente |
|---|---:|---:|
| Conservadas | 48 / +1.758,58 | 186 / +433,35 |
| Añadidas | 3 / +907,21 | 3 / −37,41 |
| Omitidas, saldo obtenido por Reduced | 65 / +386,16 | 151 / +2.020,64 |
| Pérdidas evitadas dentro de omitidas | 27 / 2.169,96 | 62 / 3.974,60 |
| Ganancias desaprovechadas dentro de omitidas | 38 / 2.556,12 | 89 / 5.995,24 |
| Incremento acumulado | +521,06 | −2.058,05 |
| Incremento por sesión | +0,420 | −1,971 |
| Con 1 / 2 pb extra por compra | +0,469 / +0,519 | −1,830 / −1,688 |

El cambio a UtilityRidge eliminó 40/58 compras y no añadió ninguna. En las mismas 1.242/1.044 sesiones conocidas, ese cambio conjunto de objetivo y tratamiento de costes aportó −0,272/−0,985 pb por sesión. Pasar de UtilityRidge a Decision aportó +0,691/−0,986 pb adicionales. Los límites del componente de aprendizaje incluyen cero en ambas muestras. El deterioro reciente total no puede atribuirse exclusivamente a la logística.

Sobre las 1.240/1.042 etiquetas comunes, Decision obtuvo 2,150/0,380 pb por sesión, AlwaysBuy 0,276/2,007 y su referencia ponderada por frecuencia candidata de cada ciclo −0,008/0,197. La abstención permanente vale cero. La selección frente a frecuencia equivalente pasó de 1,808 a 2,158 pb en la original y de 1,821 a 0,183 en la reciente. El cambio de frecuencia aporta +0,071/−0,337 pb. La ponderación es descriptiva y retrospectiva. Dos abstenciones compartidas sin etiqueta de mercado por muestra se incluyen solo cuando se conoce el resultado de las políticas comparadas.

## Estabilidad y concentración

| Año civil | Compras Decision | G/P | Saldo en pb | Incremento en pb |
|---|---:|---:|---:|---:|
| 2016 parcial | 0 | 0/0 | 0 | +38,59 |
| 2017 | 0 | 0/0 | 0 | +23,88 |
| 2018 | 16 | 8/8 | +174,26 | −179,23 |
| 2019 | 0 | 0/0 | 0 | −158,29 |
| 2020 | 8 | 6/2 | +1.600,58 | +587,99 |
| 2021 hasta noviembre | 27 | 20/7 | +890,95 | +208,12 |
| 2021 diciembre | N/D | N/D | N/D | N/D |
| 2022 | 93 | 54/39 | −269,33 | +427,57 |
| 2023 | 21 | 12/9 | −93,40 | −1.577,36 |
| 2024 | 26 | 19/7 | −134,02 | −250,59 |
| 2025 | 40 | 23/17 | +434,35 | −526,57 |
| 2026 parcial, 66 sesiones conocidas | 9 | 7/2 | +458,36 | −131,10 |

Los [resultados mensuales y semestrales](periods.tsv) y [diferenciales](paired.tsv) conservan periodos parciales y N/D. Decision compró en 19 de 60 meses originales y 45 de 52 meses recientes observables, con ocho meses recientes sin decisión conocida. Hubo 15/19/26 meses originales con diferencial positivo/negativo/cero y 16/32/4 recientes. Incrementos por sesión en las mitades de 30 meses de −0,488 y +1,319 pb originales y −1,774 y −2,232 recientes. Solo tres de diez ciclos diciembre–noviembre mejoraron.

La ventaja original desaparece sin el mejor día diferencial (−84,38 pb), sin marzo de 2020 (−386,16) o sin el ciclo iniciado en diciembre de 2019 (−162,79). En la reciente ninguna exclusión individual de ciclo cambia el deterioro. El saldo absoluto reciente sin la mejor compra sería −587,99 pb. Son diagnósticos de dependencia con decisiones fijas.

## Predicción e incertidumbre

En la muestra reciente, Pearson sobre U subió de 0,036 a 0,055 y Spearman de 0,084 a 0,102. Sin embargo, la fracción del peso |U| en decisiones de signo incorrecto subió del 47,74 % al 49,98 %. En la original bajó del 46,05 % al 45,20 %. Ordenar algo mejor el conjunto no garantiza acertar en las fechas que cambian de acción.

| Incremento en pb por sesión | Bloque | Estimación | Inferior 95 % | Superior 95 % | EE | Detectable 80 % |
|---|---:|---:|---:|---:|---:|---:|
| Original | 5 | +0,420 | −1,099 | +2,189 | 0,994 | 2,472 |
| Original | 10 | +0,420 | −1,163 | +2,154 | 1,005 | 2,499 |
| Reciente | 5 | −1,971 | −5,985 | −0,996 | 1,508 | 3,749 |
| Reciente | 10 | −1,971 | −5,998 | −0,999 | 1,528 | 3,800 |

Límites básicos unilaterales separados con reajuste cronológico de los tres brazos en 4.999 réplicas por muestra y longitud. Ninguna indefinida. Incertidumbre original y evidencia contraria a mejora reciente según el contrato. Detectabilidad marginal peor que los 1,61/2,09 pb de planificación. Solo 68/154 decisiones cambiaron. La concentración de pesos equivale a 359 de 715 etiquetas al inicio y 1.345 de 2.909 al final según Kish, sin ajuste de dependencia. Los límites dependen del esquema de remuestreo y de una política con saltos. No corrigen explotación previa de Development, ausencia de periodos ni regímenes futuros. Resultado insuficiente para promover o afirmar ausencia universal de señal.

## Gobierno y reproducción

715/756 etiquetas iniciales (94,58 %). Decisiones conocidas 1.242/1.258 y 1.044/1.254 con 16/210 N/D. Todas las compras se resolvieron. El candidato solo reúne 51 de las 60 operaciones mínimas originales. Se observaron 35/108 bloques informativos disjuntos. La cobertura reciente sigue por debajo del mínimo global y en los ciclos iniciados en 2021, 2024 y 2025. Mantener el bloqueo de cobertura y el veto de estabilidad. Ningún uso en Demo 1.1.

[Evaluador](../../../tools/research/nasdaq_decision_focused.py) y [pruebas](../../../tests/tools/test_nasdaq_decision_focused.py). NumPy 2.5.5, un hilo. Ejecución privada mediante `python -B -u tools/research/nasdaq_decision_focused.py` con los archivos autorizados y destino nuevo. El directorio local `%LOCALAPPDATA%\MoneyWay-Decision-f416976e` rechaza sobrescritura. Contrato SHA-256 LF `29526277cca8a47cad4156faa3049996c511aa688bb127272b4b64a22804207c`.

54 pruebas superadas en seis suites del laboratorio. Un batch y una reproducción idéntica de las 3.391 filas nominales y nueve tablas, 246,05 s. Revisión adicional desde el registro privado de las normalizaciones, gradientes en la solución, costes, puntuaciones y decisiones de los 30 ajustes, saldos, drawdowns y comparaciones por periodo. Coinciden las 450 compras de Reduced. Mínimos observados disco/RAM/margen de compromiso 27,273/4,567/6,502 GiB. USD 0. Sin adquisiciones, ejecución operativa ni acceso a reservas protegidas. RidgeDec31 verificado sin iniciarlo.
