# Casos de P1 · señales, objetivos y vigencia

Fechas de 2022 a 2025. Horas nominales de Bogotá. Las 44 filas
materiales del corte de las 11:00 se reconstruyen aquí. La ventana
ampliada incluye las mismas y añade otras dos altas. Cada fecha se
enlaza por día y ventana a [la atribución](p1-attribution.tsv), y
por el identificador de setup a [las señales](p1-signals.tsv) y
[las referencias](p1-references.tsv). Los campos completos de precios,
SL, objetivo inicial, padres, contacto, disponibilidad y distancias
figuran allí. El [inventario inicial](baseline.tsv) permite comprobar
cada operación contra los resultados previos. R bruto modelado.

## Las trece diferencias exclusivas de TP

En los trece casos la referencia elegida por V4 y TP-A tiene el mismo
precio y el mismo conjunto de IDs. Ambos TP locales proceden de M5.
La columna de toma identifica el extremo de Asia o Londres. En los
objetivos, LH significa máximo menor, HL mínimo mayor, HH máximo mayor
y LL mínimo menor. El asterisco indica pivote dual High/Low. Entre
paréntesis figura la disponibilidad de cada pivote. La columna de
intermedios cuenta IDs M5 vigentes entre la señal y B, incluido A.
La elección de B prioriza una extensión estricta no dual. A permanece
intacto en la selección y supera la espera de apertura en estos trece
casos. No cambian el contexto de sesión, el intento, el SL ni la entrada.

| Fecha | Toma | Hora | Entrada | SL | V4 = A | B | Intermedios | R V4 = A | R B |
|---|---|---|---:|---:|---|---|---:|---:|---:|
| 2022-08-09 | LL | 09:31 | 12998,2 | 12960,1 | LH 13067,5 (08:55) | HH 13107,1 (06:20) | 5 | -1,0000 | -1,0000 |
| 2022-10-21 | AH | 08:43 | 10982,4 | 11039,4 | LL\* 10950,1 (08:40) | LL 10892,0 (07:40) | 2 | -1,0000 | -1,0000 |
| 2023-05-25 | LH | 10:42 | 13887,1 | 13935,3 | HL 13873,4 (10:00) | LL 13812,4 (09:35) | 1 | -1,0000 | -1,0000 |
| 2023-09-13 | LH | 09:05 | 15313,7 | 15374,2 | HL\* 15309,7 (08:40) | LL 15293,1 (08:20) | 1 | 0,0661 | 0,3405 |
| 2024-05-17 | AL | 09:17 | 18555,8 | 18536,8 | LH 18571,7 (09:10) | HH 18604,4 (08:05) | 2 | 0,8368 | -1,0000 |
| 2024-08-16 | AL | 10:47 | 19481,8 | 19423,5 | LH 19501,4 (09:40) | HH 19502,3 (09:30) | 1 | 0,3362 | 0,3516 |
| 2024-08-19 | AL | 08:48 | 19526,6 | 19476,7 | LH 19551,6 (08:25) | HH 19552,2 (08:15) | 1 | -1,0000 | -1,0000 |
| 2024-10-22 | LH | 09:49 | 20329,7 | 20385,2 | HL 20303,7 (09:00) | LL 20233,9 (07:55) | 3 | 0,4685 | -1,0000 |
| 2025-03-17 | AH | 10:05 | 19652,6 | 19742,5 | HL 19636,2 (05:50) | LL 19601,8 (05:10) | 1 | 0,1824 | -1,0000 |
| 2025-03-25 | LH | 10:42 | 20281,9 | 20310,9 | HL 20240,7 (09:30) | LL 20187,9 (08:55) | 2 | 1,4207 | -1,0000 |
| 2025-04-08 | LH | 10:31 | 17891,1 | 17974,7 | LL\* 17803,5 (07:55) | LL 17571,4 (05:10) | 3 | -1,0000 | -1,0000 |
| 2025-04-10 | LL | 09:33 | 18600,8 | 18475,5 | LH 18733,5 (09:00) | HH 18784,5 (08:30) | 1 | -1,0000 | -1,0000 |
| 2025-10-17 | AH | 09:41 | 24647,5 | 24793,4 | HL 24635,7 (09:10) | LL 24530,4 (08:50) | 1 | 0,0809 | -1,0000 |

Cinco objetivos A son LH, seis HL y dos LL duales. Así, excluir los
pivotes duales explica por qué incluso dos mínimos LL cercanos ceden
precedencia a otro LL. Los trece B ya estaban disponibles antes de A.
El 21 de octubre de 2022 y el 17 de mayo de 2024, A se formó desde la
apertura del ancla y B antes. En los otros once casos ambos preceden al
ancla. Esta partición temporal aporta procedencia, sin probar que el
nivel más reciente sea importante. En cada selección se conservan por
separado los identificadores del objetivo de sesión.

## Las 27 altas de TP-B

P identifica las 19 recuperaciones con ambos objetivos ejecutables.
T identifica seis primeras señales protegidas donde A se consumió durante
la M1 de espera. PT identifica dos recuperaciones con ese mismo contacto.
N/D en A significa que faltó una entrada ejecutable. B permaneció intacto
en las ocho esperas. El resultado de una apertura de B nunca rellena A.

La primera hora marca la realineación original. SL indica la primera
protección activa observada durante la espera y señal el primer intento
admitido por P1T1. El SL de T ya estaba disponible. Espera mide el movimiento
favorable máximo en puntos desde el primer cierre hasta la señal, y M1
el de la vela de espera hasta la apertura. No se suman. El código de
identidad indica si el objetivo local A mantiene sus referencias
originales o pasa a otra referencia con la anterior intacta. El riesgo
es la distancia absoluta de la entrada al stop inicial en puntos.

| Fecha | Grupo | Trigger | Primera | SL | Señal | Entrada | Espera | M1 | Identidad | Riesgo | R A | R B |
|---|---|---|---|---|---|---|---:|---:|---|---:|---:|---:|
| 2022-03-18 | P | IFVG | 09:37 | 09:40 | 09:41 | 09:42 | 38,4 | 0,0 | Misma | 58,2 | -1,0000 | -1,0000 |
| 2022-09-02 | P | IFVG | 09:53 | 10:15 | 10:27 | 10:28 | 37,1 | 5,4 | Otra | 14,0 | -1,0000 | -1,0000 |
| 2022-09-22 | P | SC | 09:27 | 09:30 | 09:33 | 09:34 | 32,5 | 9,9 | Misma | 36,5 | -1,0000 | -1,0000 |
| 2022-10-11 | P | IFVG | 09:17 | 09:30 | 09:34 | 09:35 | 26,9 | 12,9 | Misma | 36,8 | 1,1685 | 3,6929 |
| 2023-05-19 | P | SC | 09:26 | 09:35 | 09:35 | 09:36 | 0,0 | 1,0 | Otra | 4,9 | -1,0000 | -1,0000 |
| 2024-05-01 | P | SC | 09:40 | 09:50 | 09:58 | 09:59 | 14,2 | 1,1 | Misma | 18,1 | -1,0000 | -1,0000 |
| 2024-05-06 | P | SC | 09:28 | 09:35 | 09:46 | 09:47 | 5,8 | 2,0 | Otra | 14,7 | -1,0000 | -1,0000 |
| 2024-05-23 | P | IFVG | 09:28 | 09:30 | 09:33 | 09:34 | 28,6 | 5,2 | Misma | 44,3 | 0,2596 | 0,2596 |
| 2024-06-17 | P | SC | 09:17 | 09:35 | 09:37 | 09:38 | 1,4 | 5,5 | Otra | 45,6 | 0,1798 | 0,1798 |
| 2024-08-26 | P | SC | 10:03 | 10:15 | 10:24 | 10:25 | 28,2 | 3,7 | Misma | 37,7 | -1,0000 | -1,0000 |
| 2024-10-10 | P | IFVG | 09:06 | 09:30 | 09:38 | 09:39 | 18,0 | 0,5 | Otra | 7,8 | -1,0000 | -1,0000 |
| 2025-03-20 | P | SC | 10:18 | 10:20 | 10:20 | 10:21 | 8,1 | 6,7 | Misma | 28,3 | 0,8728 | 0,8728 |
| 2025-03-31 | P | SC | 09:02 | 09:35 | 09:42 | 09:43 | 37,6 | 2,9 | Otra | 49,4 | 1,2611 | 2,6498 |
| 2025-05-19 | P | SC | 09:49 | 09:55 | 09:58 | 09:59 | 18,2 | 6,4 | Misma | 45,9 | -1,0000 | -1,0000 |
| 2025-06-09 | P | SC | 09:58 | 10:20 | 10:28 | 10:29 | 22,6 | 2,1 | Misma | 51,1 | -1,0000 | -1,0000 |
| 2025-06-27 | P | SC | 09:28 | 09:30 | 09:47 | 09:48 | 10,9 | 2,2 | Otra | 18,3 | 1,7322 | -1,0000 |
| 2025-06-30 | P | SC | 09:08 | 09:15 | 09:29 | 09:30 | 20,0 | 12,3 | Otra | 24,4 | -1,0000 | -1,0000 |
| 2025-10-08 | P | SC | 09:36 | 09:40 | 09:43 | 09:44 | 0,0 | 8,0 | Misma | 26,0 | 0,5808 | -1,0000 |
| 2025-10-09 | P | SC | 10:01 | 10:45 | 10:46 | 10:47 | 8,4 | 7,5 | Otra | 32,5 | 0,1692 | 1,3415 |
| 2022-04-07 | T | SC | 09:20 | - | 09:20 | 09:21 | - | 26,7 | Misma | 67,0 | N/D | 0,7313 |
| 2022-08-15 | T | IFVG | 09:21 | - | 09:21 | 09:22 | - | 17,0 | Misma | 60,9 | N/D | -1,0000 |
| 2022-09-05 | T | IFVG | 10:01 | - | 10:01 | 10:02 | - | 5,6 | Misma | 13,7 | N/D | -1,0000 |
| 2023-03-20 | T | SC | 09:48 | - | 09:48 | 09:49 | - | 15,5 | Misma | 34,0 | N/D | 1,9941 |
| 2023-06-01 | T | IFVG | 08:57 | - | 08:57 | 08:58 | - | 9,5 | Misma | 46,1 | N/D | 0,0412 |
| 2024-03-26 | T | IFVG | 09:28 | - | 09:28 | 09:29 | - | 7,7 | Misma | 39,9 | N/D | 0,4236 |
| 2022-03-22 | PT | SC | 10:45 | 10:50 | 10:58 | 10:59 | 8,6 | 7,0 | Otra | 32,7 | N/D | 1,2630 |
| 2024-09-25 | PT | IFVG | 09:44 | 09:45 | 09:49 | 09:50 | 12,4 | 12,4 | Misma | 38,6 | N/D | 1,8394 |

En P y PT se conserva el contrato de escenario, con una primera
realineación sin SL estructural activo y otro intento posterior.
La columna SL no garantiza todavía una señal. Los [eventos durante
la espera](p1-waiting.tsv) detallan intentos, activaciones, vetos y
soporte. La [reserva efectiva](p1-slots.tsv) incluye precios y piernas.

El 27 de junio de 2025 la primera protección se observó a las 09:30
y la final a las 09:45, en pivotes High distintos de 09:20 y 09:35.
La posición salió ganadora con A y perdedora con B. El cambio de pivote
no basta para afirmar cambio de episodio. El 19 de mayo de 2023 y
el 20 de marzo de 2025 protección y realineación coinciden. La primera
pierde y la segunda gana. Se conserva el tratamiento explícito de
simultaneidad del motor.

Al ampliar el corte se incorporan el 3 de junio de 2022, grupo PT,
y el 5 de septiembre de 2023, grupo P, con −1 R cada una en B.
El 8 de octubre de 2024 se incorpora a la vez en los controles con
geometría idéntica y +0,636364 R. Se mantiene cada ventana por separado.

## Los cuatro vetos del origen SC

Los tiempos B2 y B1 son los primeros cortes M5 que acreditan la
penetración y el cierre adverso, respectivamente. El extremo es el
High decisivo para SELL o Low para BUY. La entrada y el rendimiento
son los del contrafactual V4. La [traza de origen](p1-vetoes.tsv)
incluye la toma, el ID exacto del ancla, el disparador, la vela de
pérdida y el estado de recuperación de cada política.

| Fecha | Lado | Extremo | SC | B2 | B1 | Cierre B1 | Entrada V4 | R V4 |
|---|---|---:|---|---|---|---:|---|---:|
| 2024-04-11 | SELL | 18078,3 | 09:15 | 09:35 | 09:40 | 18079,3 | 09:53 | -1,0000 |
| 2024-06-25 | SELL | 19605,4 | 08:40 | 08:45 | 08:50 | 19613,5 | 08:57 | -1,0000 |
| 2025-04-25 | BUY | 19229,8 | 08:40 | 08:45 | 08:45 | 19197,0 | 09:00 | 5,2347 |
| 2025-10-28 | SELL | 25914,8 | 09:45 | 09:50 | 09:50 | 25922,1 | 09:52 | -1,0000 |

Los cuatro cierres adversos se observan antes de la apertura V4. En
ninguno aparece colisión con la realineación o entrada ni recuperación
en ese prefijo. Los vetos preservan la reserva. La única ganadora retirada
es mayor que la suma absoluta de las otras tres pérdidas evitadas.
El efecto de −2,234694 R está concentrado en esa fecha. La decisión
cumple la hipótesis congelada de invalidación. Queda pendiente la
autoridad estratégica general de esa hipótesis.
