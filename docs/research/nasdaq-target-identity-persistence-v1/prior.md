# Reconstrucción sobre resultados publicados

El [inventario inicial](baseline.tsv) conserva 44 casos en la ventana
que termina a las 11:00 y 46 en la de las 11:30. Excluye de esa tabla
solo las 23 y 24 entradas compartidas de geometría idéntica, que siguen
en el inventario y en las métricas. El cambio en R en estos últimos
pares resueltos es 0. Se compararon la [atribución anterior](../nasdaq-entry-risk-invalidation-v1/attribution.tsv),
las [salidas E/F/G](../nasdaq-entry-risk-invalidation-v1/p1-exits.tsv) y
los [pares B/C/D](../nasdaq-contextual-tp-protection-v1/p1-pairs.tsv).
Las cifras de esta sección proceden de P1 ya expuesta. Son antecedentes
de las hipótesis y no una nueva validación.

## Cambio exclusivo de objetivo

Las 13 entradas y los SL iniciales coinciden en V4, A y B. A reproduce
el precio de V4 y B sitúa las 13 salidas más lejos de la entrada.
El resultado agregado de esas 13 cae de −2,608390 a −10,307875 R.

| Diferencia observada | Fechas | B menos A |
|---|---|---:|
| Ganancia A, pérdida B | 2024-05-17, 2024-10-22, 2025-03-17, 2025-03-25, 2025-10-17 | −7,989302 R |
| Ganancia mayor con B | 2023-09-13, 2024-08-16 | +0,289818 R |
| Pérdida con ambos | 2022-08-09, 2022-10-21, 2023-05-25, 2024-08-19, 2025-04-08, 2025-04-10 | 0 R |

Sumar los deltas publicados a nueve decimales da −7,699484900 R.
La cifra previa de −7,699484901 R difiere en la última cifra por el
redondeo individual. D+B1 conserva siete ganadoras y da −3,958132 R
en este grupo. D+B2 conserva cuatro y da −5,458132 R. Hay coste en
las extensiones y protección desigual en las conversiones. Las distancias
no establecen el motivo estructural de elegir cada referencia. Para eso
se necesita el inventario fechado en cada señal.

## Altas y bajas del ciclo a las 11:00

| Motivo | Casos | G/P con B | R de B |
|---|---:|---:|---:|
| Recuperación con A y B ejecutables | 19 | 6/13 | −4,003519425 |
| Contacto previo de A sin recuperación | 6 | 4/2 | +1,190234579 |
| Recuperación y contacto previo de A | 2 | 2/0 | +3,102375180 |

Las otras ocho altas aportan +4,292609759 R y el total de las 27 es
+0,289090334 R a la precisión de las filas. Dos de esas ocho también
requieren persistencia. Una clasificación binaria de las 27 en
persistentes y no persistentes ocultaría esa interacción. A las 11:30
hay otra pérdida en el primer grupo y otra en el tercero. El total de
las 29 altas es −1,710909666 R.

En las 19 altas, 11 operaciones pierden con ambos objetivos, tres ganan
lo mismo, dos convierten una ganancia en pérdida y tres ganan más con
B. El saldo de A es −4,775938 R. B mejora el resultado conocido en
+0,772419 R dentro del grupo y sigue siendo negativo. Sin su mejor
ganadora B queda en −7,696454 R. D+B1 registra −5,236196 R y D+B2
−3,889729 R. Estos datos no identifican una regla previa para distinguir
las operaciones ni autorizan eliminar el grupo.

Las cuatro bajas por SC corresponden a tres pérdidas de −1 R del
11 de abril y 25 de junio de 2024 y 28 de octubre de 2025, además de
la ganancia de +5,234694 R del 25 de abril de 2025. El efecto de
retirarlas es −2,234694 R. La inversión de signo al excluir esa
ganadora impide usar el saldo como prueba de un veto erróneo.
Se conserva SC-B1 y se exige el contraste causal B2 por fecha.
