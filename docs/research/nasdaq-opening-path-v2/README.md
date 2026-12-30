# Nasdaq · Participation Learning V2 · Opening Path Information

**Archivar la especificación por deterioro económico y falta de estabilidad.** El orden de los retornos aporta una dimensión observable que Reduced no codifica. El candidato perdió frente a Reduced BUY Only en los cinco ciclos recientes. El incremento original se invierte al retirar su mejor día o al cargar 2 pb adicionales. El contraste estadístico queda inconcluso. La evidencia no justifica incorporar la columna, invertir su signo ni iniciar una variante. Sigue vigente CoverageBlocked.

[Contrato y alcance](contract.md) · [Métricas mensuales, anuales y por ciclo](periods.tsv) · [Comparación emparejada](paired.tsv) · [Ajustes](models.tsv) · [Referencias](references.tsv) · [Concentración](sensitivity.tsv) · [Incertidumbre](uncertainty.tsv) · [Sellos](evidence.json)

## Pregunta y alcance

Mantener constantes la población, la disponibilidad de las seis entradas originales, Ridge anual expansivo, las tres columnas de Reduced, la etiqueta bruta, λ = 1, spread previsto, margen de 2 pb y horario. Único cambio, añadir a la matriz de diseño un contraste lineal temporal de los 30 retornos logarítmicos M1 de apertura. Dos caminos con idénticos incrementos en distinto orden conservan retorno y RV y pueden diferir en este contraste. No cambia la exigencia de datos. Los pesos centrados evitan escoger un corte tras ver los resultados. La posición en el rango también podría distinguir trayectorias, pero no identifica el orden completo y dependería de extremos. No se probó. No encontré fundamento para privilegiar otra representación antes de este contraste.

El coeficiente estandarizado de la columna fue negativo en los diez ajustes, entre −4,324 y −1,725 pb por desviación del entrenamiento. A igualdad de las otras variables, desplazar el impulso alcista hacia el final de la apertura redujo la previsión del modelo. Esto describe una asociación del ajuste. No demuestra una reversión de mercado, y los diez entrenamientos expansivos comparten observaciones.

Solo Development expuesto de USATECH.IDX/USD, separado en los cinco ciclos originales y cinco recientes. Santiago amplió el alcance al mismo Development de la transferencia V2, con idénticas exclusiones. Se reutilizó la custodia local. No se atribuye a estos resultados validación independiente, ejecución real ni rentabilidad neta. El primer entrenamiento original permanece en 715/756. El perímetro reciente es parcial y no se anualiza.

## Economía en pb

| Métrica | Original control | Original trayectoria | Reciente control | Reciente trayectoria |
|---|---:|---:|---:|---:|
| Conocidas / abiertas | 1.242/1.258 | 1.242/1.258 | 1.044/1.254 | 1.043/1.254 |
| Decisiones de compra / resueltas | 113/113 | 274/274 | 337/337 | 366/365 |
| Participación sobre decisiones conocidas | 9,10 % | 22,06 % | 32,28 % | 35,06 % |
| Ganadoras / perdedoras | 70/43 | 159/115 | 203/134 | 210/155 |
| Expectativa por compra resuelta | 18,980 | 8,691 | 7,282 | 5,146 |
| Expectativa por sesión conocida | 1,727 | 1,917 | 2,351 | 1,801 |
| Por sesión con 1 pb extra | 1,636 | 1,697 | 2,028 | 1,451 |
| Por sesión con 2 pb extra | 1,545 | 1,476 | 1,705 | 1,101 |
| Saldo bilateral acumulado | 2.144,74 | 2.381,31 | 2.453,99 | 1.878,38 |
| Profit Factor | 1,671 | 1,300 | 1,183 | 1,128 |
| Drawdown máximo aditivo | 471,43 | 982,69 | 1.314,73 | 1.771,56 |
| Trayectorias completas | 113 | 271 | 330 | 357 |
| MAE media | 65,25 | 64,80 | 82,10 | 79,53 |
| MAE máxima | 519,20 | 519,20 | 708,89 | 708,89 |

Frecuencia = señales / decisiones disponibles. Sin decisión no se imputa cero. La única señal reciente sin resultado del candidato, en el ciclo iniciado en 2024, queda sin resolver. El control se abstuvo en esa fecha. MAE sobre cierres medios M1 completos, con cero incluido. Drawdown aditivo sobre saldos observados. La barrera original de 2 pb solo decide y los escenarios de estrés cargan una vez el importe adicional por compra.

### Qué cambió frente a Reduced BUY Only

| Diferencial | Original | Reciente |
|---|---:|---:|
| Sesiones emparejadas | 1.242 | 1.043 |
| Compras añadidas / omitidas | 196 / 35 | 108 / 80 |
| Aporte de las añadidas | +1.548,21 | +932,34 |
| Saldo que se dejó pasar | +1.311,63 | +1.507,95 |
| Incremento total | +236,57 | −575,61 |
| Por sesión emparejada | +0,190 | −0,552 |
| Incremento con 1 / 2 pb extra | +0,061 / −0,069 | −0,579 / −0,606 |
| Primera / segunda mitad de 30 meses | +0,593 / −0,209 | −0,221 / −0,991 |

Las decisiones discordantes resueltas fueron el 18,60 % y el 18,02 % de los pares. La mejora original requirió mucha más exposición. En la muestra reciente las compras nuevas aportaron menos de lo que sumaban las descartadas. El saldo absoluto positivo no basta para elegir el candidato.

### Referencias sobre etiquetas de mercado comunes

| Media en pb | Original (1.240) | Reciente (1.042) |
|---|---:|---:|
| AlwaysBuy | +0,276 | +2,007 |
| Trayectoria | +1,920 | +1,803 |
| Trayectoria menos AlwaysBuy | +1,645 | −0,204 |
| Referencia de igual frecuencia candidata por ciclo | −0,013 | +0,694 |
| Selección candidata | +1,934 | +1,108 |
| Selección de Reduced a su frecuencia | +1,808 | +1,821 |
| Cambio de selección | +0,125 | −0,712 |
| Cambio de exposición media entre frecuencias | +0,065 | +0,160 |

Las comparaciones de mercado excluyen fechas sin etiqueta de compra aunque haya abstención observada. El diferencial reciente en estas fechas es −0,552 pb, suma del cambio de selección y el cambio de exposición. La mayor exposición media compensó parte del deterioro de selección. Frente a AlwaysBuy reciente, los 0,511 pb de cruces evitados quedaron por debajo de los 0,716 pb brutos omitidos. La referencia de frecuencia realizada es solo una atribución retrospectiva. No se conoce en el momento de decisión.

## Estabilidad, concentración e incertidumbre

| Inicio del ciclo | Incremento por sesión emparejada | Saldo diferencial |
|---|---:|---:|
| Dic. 2016 | +1,995 | +498,65 |
| Dic. 2017 | −2,988 | −735,09 |
| Dic. 2018 | +2,744 | +683,17 |
| Dic. 2019 | −1,421 | −348,04 |
| Dic. 2020 | +0,547 | +137,90 |
| Dic. 2021 | −0,438 | −97,64 |
| Dic. 2022 | −0,137 | −33,96 |
| Dic. 2023 | −0,201 | −50,12 |
| Dic. 2024 | −1,130 | −265,64 |
| Dic. 2025 parcial | −1,458 | −128,26 |

El incremento original queda en −238,61 pb sin el mejor día diferencial y −366,73 sin el mejor mes diferencial. El reciente sigue negativo al retirar cualquier ciclo. Sus cinco mejores compras aportan el 15,69 % de las ganancias brutas positivas de las operaciones bilaterales. Sin esas cinco, el saldo absoluto reciente sería −726,54 pb. Son exclusiones descriptivas con decisiones fijas. Permanecen todos los registros en el contraste.

| Muestra y bloque | Incremento | Inferior 95 % | Superior 95 % | Detectable 80 % |
|---|---:|---:|---:|---:|
| Original 5 | +0,190 | −3,330 | +1,667 | 3,812 |
| Original 10 | +0,190 | −3,383 | +1,589 | 3,791 |
| Reciente 5 | −0,552 | −4,143 | +1,536 | 4,223 |
| Reciente 10 | −0,552 | −4,103 | +1,463 | 4,205 |

Límites básicos unilaterales separados, en pb por sesión emparejada. Se reajustaron ambos modelos y sus estadísticas de entrenamiento dentro de 4.999 réplicas por longitud y muestra. Ninguna indefinida. La discordancia observada superó el supuesto ilustrativo previo del 5 %. Los errores incorporan variación del ajuste y dependencia local, pero no corrigen exposición de Development, huecos ni cambios futuros de régimen. El veto económico y de estabilidad no equivale a haber probado un efecto nulo o negativo.

## Validación y reproducción

[Evaluador](../../../tools/research/nasdaq_opening_path.py) y [pruebas sintéticas](../../../tests/tools/test_nasdaq_opening_path.py). En el entorno privado autorizado con NumPy 2.5.5 y un hilo BLAS, el comando de ejecución fue `python -B -u tools/research/nasdaq_opening_path.py`. Se requiere un destino privado nuevo. No repetir sobre la custodia existente. Ocho pruebas nuevas, trece del laboratorio de expectativa y siete de la extensión anual. Se comprobaron orden temporal, alteraciones futuras, cierres anticipados, máscara de RV, igualdad del control y umbral estricto. El registro de 3.391 fechas, incluidos cierres y entrenamiento, es privado. Coinciden las dos pasadas del registro y los agregados. Se cotejaron decisiones con los registros sellados y se recalcularon saldos, caídas, estrés, trayectorias y diferenciales desde las filas privadas. RidgeDec30 se verificó antes y después.

Tiempo de las dos pasadas 230,03 segundos. Mínimos de disco, RAM y margen de compromiso de 18,390 / 3,672 / 9,404 GiB. Sin coste, adquisición ni cambio de servicios. Carpeta privada local `%LOCALAPPDATA%\MoneyWay-Opening-Path-26a79657`. Solo agregados y código de investigación en Git.
