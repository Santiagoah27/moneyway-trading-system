# US100 2022–2025 · Autenticación del reloj y alineación de sesiones V1

24 de diciembre de 2026 · `EXP-NQ-HISTORICAL-PROVIDER-CLOCK-AUTHENTICATION-V1`
Investigación retrospectiva expuesta, de carácter diagnóstico. Estado temporal
`unresolved`, requiere validación humana. Sin uso operativo.

**Resultado principal.** De las 900 sesiones del control hasta las 11:00,
317 cambian de coordenada bajo el escenario estacional estadounidense.
315 perderían cobertura y las otras dos cambiarían de barras. La evidencia
de horarios favorece ese escenario, pero no vincula los enteros descargados
con UTC real. Hay **0/1.043 fechas autenticadas** y **0/900 entre las elegibles**.
La sensibilidad de cobertura es medible. El cambio de frecuencia de operaciones,
R y persistencia de resultados bajo un reloj corregido sigue N/D.

## Alcance, integridad y orden de trabajo

- Base de la [auditoría previa](../nasdaq-integrated-v5-negative-economic-attribution-v1-tables.md)
  `e7c1da3bf6fda87e50bf6c451dd819ec54f6822f`, hija del benchmark
  `40cd6783f2847153a53819f172d47853c657eab5`.
- Se verificaron [V5 y sus dependencias](../nasdaq-integrated-v5-causal-lifecycle-v1-freeze.json),
  SHA-256 `6cc2744dad2a32a007ed7b37d15d2ba893b939dd9c47e6eab0da71dac6faad77`,
  y el [protocolo independiente](../nasdaq-integrated-v5-independent-economics-v1-protocol.md),
  `50ae82962e65d557ffdd35abb8ea7a2cf85d8fed626d06a6973fa5e08856c85d`.
- Los resultados originales eran conocidos. Antes de cruzar los nuevos inventarios
  con las operaciones se fijaron [protocolo](protocol.md), lector, insumos y
  tablas temporales en [freeze.json](freeze.json),
  `79f1294b21509d9c34d5b0d9165d91f600f3ede7c1d2743283ffcf9268e13ad7`.
  Ninguna hipótesis se eligió por retorno o tamaño de muestra.
- Se verificó la firma separada sobre la autorización R2
  `db3bbaef615c611c4342b5c0d3b2c07d0833b793d847c11ed1d31ad9ebbca3bd`
  con la clave pública registrada, el operador, tres ensamblados y seis destinos.
  El registro de finalización acredita dos salidas R2 de igual hash.
  El resumen original coincide con
  `19232458ddf68bb69c6f7ffb8bc27ab66d7964d244628a8186f73f0c488e278e`.
  Se comprobó el contenido del resumen y la autorización original por separado.
- El [contrato de custodia](../nasdaq-controlled-retrospective-adapter-v1.md)
  y el [protocolo expuesto](../nasdaq-integrated-v5-exposed-benchmark-v1-protocol.md)
  limitan R2 a su ejecución y proyección +3. La nueva lectura usa metadatos
  y salidas ya emitidas. Sin acceso a matrices de precios ni paquetes OHLC
  del benchmark, Validation, HeldOut o la propuesta 2017–2020. Sin nueva
  adquisición, firma, permiso transferido ni ejecución económica alternativa.

## Procedencia y semántica

### Adquisición que se puede demostrar

Las 16 adquisiciones identifican OANDA Global Markets Limited,
`OANDA_Global-Demo-1`, US100, cuenta Demo, terminal 6246 y adaptador Python
5.0.6231. Se cotejaron las dos solicitudes, los manifiestos originales
y sus copias selladas, así como las **referencias** SHA-256 de las 64 matrices
contra [las cohortes](../nasdaq-controlled-retrospective-cohorts-v1.json).
La comprobación de esos enlaces no recalcula los hashes leyendo los precios.

| Origen local dentro de `C:/MoneyWay/session` | Alcance | SHA-256 de la solicitud congelada |
|---|---|---|
| `extended-history-retention-v1-295c079b93` | 15 tramos, 2022-Q1 a 2025-Q3 | `a43593ecf182d5c8d1ceeba734bde0f2676947c52f1df431096ed0005704a6f3` |
| `historical-dataset-expansion-v1-a000a58df0/oct-dec-2025` | Último tramo y prefijo de septiembre | `5d9618cedcb6a1822c3f99644e0a633cad22c0b525a1bbbf0d1b5d2af0e7891c` |

El primer grupo conserva 15 sondas de retención, 45 de confirmación y
60 lecturas cotejadas con `access-log.ndjson`. Las cuatro series del último
tramo constan en su propio manifiesto. El host sitúa la adquisición en diciembre
de 2026. Esa hora de descarga no prueba recepción en 2022–2025.

El [ADR 0029](../../decisions/0029-permit-modeled-nasdaq-retrospective-development.md)
identifica `MetaTrader5.copy_rates_range` y el entero original. La
[referencia de esa función Python](https://www.mql5.com/en/docs/python_metatrader5/mt5copyratesrange_py)
describe UTC tanto para las solicitudes como para los datos devueltos e incluye
la apertura en ambos extremos. Los planes usan fin exclusivo. No se encontró el
exportador exacto de estos dos lotes en el árbol ni en las carpetas de adquisición
revisadas. Quedan sin acreditar el tipo de argumentos, el tratamiento exacto del
extremo superior y cualquier transformación anterior al guardado. Como referencia
de procedimiento, `nasdaq-retrospective-development-202607-202608-v1/2026-07/acquire.py`
usa parámetros conscientes de UTC y guarda la respuesta con NumPy. Su hash
`3240c3ac2e1830ec2da325c1a311a19de3fdb7b2d5715b49ad0a6e8a4da29b07`
solo identifica ese otro script. La ruta del collector MQL5 tampoco demuestra
qué devolvió Python en los lotes históricos.

### De la matriz a la estrategia

1. El [preparador](../../../tools/research/prepare_nasdaq_controlled_retrospective.py#L45-L74)
   verifica identidad, hash, filas, tipo entero con signo de `time`, orden
   y límites. Conserva la apertura como `originalTime` en segundos y exige
   que quepa la duración de la barra. `UnshiftedCopyRatesRangeIntegers`
   identifica la representación. El sufijo Z o +00 de un límite antiguo
   codifica la coordenada sin desplazar.
2. [El Worker R2](../../../src/backend/MoneyWay.Worker/NasdaqExposedBenchmarkCommand.cs#L219-L249)
   verifica el paquete y pide `Project(frame, 3, ...)`.
   [Project](../../../src/backend/MoneyWay.Worker/NasdaqRetrospectiveDevelopmentCommand.cs#L723-L740)
   materializa el entero mediante `FromUnixTimeSeconds`, resta el offset una vez
   y construye la `CandleSeries` con cierre nominal igual a apertura más duración.
   La [suma posterior de tres horas](../../../src/backend/MoneyWay.Worker/NasdaqIntegratedLifecycleEvidence.cs#L20-L25)
   recupera la clave nativa del control, sin mover la vela.
3. No se detectó una doble resta entre importación y evaluación. Si el entero
   ya era UTC, la resta de R2 adelanta artificialmente **tres horas** cada barra.
   Si representaba +2, la adelanta **una hora**. Si representaba +3, coincide.
   Ninguno de estos condicionales certifica cuál ocurrió antes de la importación.

| Concepto | Qué se puede afirmar |
|---|---|
| Hora nativa MT5 | Coordenada del servidor sujeta a la convención y sus cambios históricos. |
| Gráfico | El [eje temporal de MT5](https://www.mql5.com/en/book/common/timing/timing_local_server) sigue la hora de servidor. Una visualización local o indicador puede alterarla. |
| UTC real | Instante físico que requiere una correspondencia independiente con el entero de esta extracción. |
| Windows | La zona del ordenador puede influir en un argumento Python ingenuo. El host actual no certifica las llamadas pasadas. |
| America/Bogota | UTC−5 fijo para los cuatro años. La preparación de las 08:00 siempre corresponde a las 13:00 UTC. |
| Disponibilidad nominal | Cierre de la barra original bajo la hipótesis indicada. |
| Recepción demostrada | No hay recibos históricos contemporáneos de estas descargas por barra. No se acredita finalidad, latencia ni disponibilidad operacional. |

## Evidencia externa y contraste del calendario

La [guía regional de OANDA](https://help.oanda.com/bvi/en/faqs/mt5-user-guide-bvi.htm)
describe un cierre diario a las 17 del este y offsets +2/+3. El
[material de visualización publicado en 2022](https://www.oanda.com/bvi-ft/lab-education/info/20220803-1/)
y [OANDA Local Time](https://www.oanda.com/bvi-ft/lab-education/original_indicator/oanda-local-time/)
vinculan el servidor con Nueva York y el verano estadounidense. Estas últimas
referencias se consultaron también en su texto indexado, pues el sitio regional
puede redirigir a portada. La especificación Python de MetaQuotes trata
el dominio de la API. Las descripciones de servidor y API podrían coexistir
si el terminal hiciera una conversión antes de exportar.

Se contrastaron las primeras y últimas aperturas M1 de cada fecha nativa
con la ficha [US Nas 100, Chicago](https://www.oanda.com/bvi-en/cfds/hours-of-operation/),
que actualmente indica de 17:01 a 15:59. Se computó la **hora** 17 de la
víspera y la 15 del mismo día civil de Chicago, sobre 1.031 fechas con datos.
Este criterio descriptivo no certifica el minuto exacto de apertura o cierre.
La última apertura tampoco equivale a la hora de cierre. Hay 991 primeras
etiquetas a la 01:00 y 28 a la 01:01, una diferencia material para cualquier
afirmación de puntualidad. La ficha actual no establece el horario de cada
año del histórico.

| Hipótesis sobre 2022–2025 | Primeras en hora 17 | Últimas en hora 15 | Evidencia a favor y limitación | Estado |
|---|---:|---:|---|---|
| A · +3 fijo | 671 | 654 | Reproduce R2 y concuerda en verano. Desfase invernal respecto a Chicago y convención variable del servidor. | Control reproducido, sin autenticar |
| B · +2 fijo | 355 | 337 | Compatible con la hora de invierno. En verano la apertura típica quedaría una hora tarde. | Diagnóstico, sin autenticar |
| C-US · +2/+3 | 1.025 | 990 | Coherente con Nueva York, los extremos y las semanas de discordancia. Faltan historial de la API y anclas verificadas. | Corroboración más fuerte, sin autenticar |
| C-EU · +2/+3 | 956 | 921 | Coincide buena parte del año. Difiere en marzo y al salir del verano. Sin prueba del uso de Europa por el servidor. | Sensibilidad, sin autenticar |
| C propio | N/D | N/D | El proveedor podría tener excepciones o cambios específicos. No consta su calendario completo y versionado. | Sin definir |
| D · UTC sin resta | 0 | 7 | Lectura literal de la documentación Python. Contradicción sistemática con los bordes de negociación observados. | Conflicto abierto, sin autenticar |

Al restringir el fin a las 15:58 y 15:59 de Chicago, los recuentos de A, B,
C-US, C-EU y D son 654, 333, 987, 918 y 0. Los siete casos de D en la hora
15 terminan entre las 15:00 y las 15:14. Se comprobaron ambos criterios
por separado con las reglas civiles de Windows.

Los escenarios se aplican por separado al entero original. La inversión de
una hora local con cero o dos posibles instantes falla explícitamente.
Se verificaron las fechas de referencia de [EE. UU.](https://www.nist.gov/pml/time-and-frequency-division/popular-links/daylight-saving-time-dst)
y de la [UE](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:52021XC0427%2801%29)
y se contrastaron los offsets civiles con las zonas de Windows.
[Bogotá](https://www.timeanddate.com/time/change/colombia/bogota) permanece fija.
El cambio de Chicago acontece una hora UTC después que el de Nueva York.

| Año | EE. UU. entrada / salida | UE entrada / salida |
|---|---|---|
| 2022 | 13 mar / 6 nov | 27 mar / 30 oct |
| 2023 | 12 mar / 5 nov | 26 mar / 29 oct |
| 2024 | 10 mar / 3 nov | 31 mar / 27 oct |
| 2025 | 9 mar / 2 nov | 30 mar / 26 oct |

De los 70 laborables en los que difieren C-US y C-EU, 69 tienen M1.
En los 69 la primera apertura cae en la hora 17 de la víspera por C-US
y en la 18 por C-EU. En 65 se conservaría la cobertura principal bajo
C-US y se perdería bajo C-EU. Los domingos de transición carecen de barras
nativas, así que su instante exacto en el servidor sigue indeterminado.

### Comprobaciones fechadas

Las [excepciones publicadas por OANDA para 2025](https://www.oanda.com/bvi-en/cfds/holiday-trading-hours/)
permiten contrastar los bordes con la hipótesis de una diferencia de siete
horas entre Nueva York y el servidor. Se muestran aperturas de M1, sin
adjudicar la primera o última transacción a cada límite. La interpretación
del horario publicado como hora del este es condicional cuando la fila
carece de zona explícita. Algunas referencias son a futuros, con aplicabilidad
limitada al CFD Demo.

| Fecha de 2025 | Indicación publicada | Observación nativa |
|---|---|---|
| 9 ene | Índices, cierre 09:30 | Última 16:28 |
| 20 ene y 17 feb | Índices o futuros, cierre 13:00 | Última 19:58 |
| 18 abr | Futuros de índices cerrados | Sin M1 |
| 26 may, 19 jun, 4 jul y 1 sep | Futuros, cierre 13:00 | Última 19:58 |
| 3 jul | Futuros, cierre 13:15 | Última 20:13 |
| 27 nov | Índices, cierre 13:00 y reapertura 18:00 | Última 19:58 y primera del día 28 a la 01:01 |
| 28 nov | Índices, cierre 13:15 | Última 20:13 |
| 24 dic | Índices, cierre 13:14 | Última 20:13 |

El 31 de diciembre el lote termina a las 19:30 nativas. Su última M1
a las 19:29 es un dato de alcance. No se localizó una tabla vinculante
por servidor, instrumento y versión del exportador para 2022–2025.

## Cobertura por sesión y causalidad

[Inventario nativo](native.tsv) · 1.461 fechas civiles, 1.462 filas. El
24 de septiembre de 2025 se separa a las 05:00 en dos tramos disjuntos.
Las cohortes conservan sus límites de año y el prefijo del último trimestre.
Para contar extremos diarios se usa el primero y el último de la fecha.
El calentamiento nunca cruza cohortes. Los 418 días de fin de semana
nativos carecen de barras. Faltan M1 en otros 12 días laborables.

- 2022 — 4, 5 y 15 de abril y 26 de diciembre.
- 2023 — 2 de enero y 25 de diciembre.
- 2024 — 1 de enero, 29 de marzo y 25 de diciembre.
- 2025 — 1 de enero, 18 de abril y 25 de diciembre.

| Serie | Devueltas | Completas dentro de límites | Huecos internos en barras |
|---|---:|---:|---:|
| H4 | 6.154 | 6.152 | 1 |
| H1 | 23.520 | 23.519 | 25 |
| M5 | 281.722 | 281.722 | 637 |
| M1 | 1.398.275 | 1.398.275 | 13.409 |

Los huecos internos cuentan ranuras entre los extremos de cada fragmento de
día. Los silencios entre fechas y los días vacíos se conservan aparte.
Los manifiestos declaran cero duplicados, desorden y aperturas fuera de
rango. Dos H4 y una H1 superan el límite de su tramo por su duración.
En intervalos completos hay cero discrepancias entre presencia de una
barra superior y presencia de al menos una M1 dentro del intervalo.
Esta comprobación no prueba OHLC, integridad de todos los minutos ni
que cada silencio corresponda a una pausa de mercado.

[Registro por sesión](sessions.tsv) · 1.043 filas, todas `Unverified`.
Las columnas A, B y D contienen antigüedad del último cierre nominal H4
en minutos, número de H4 presentes entre las últimas diez ranuras, H1
de cada sesión y, por corte, recuentos, primer motivo y horizonte. US y EU
seleccionan A o B solo para la malla intradía y el alcance. `WarmupChange`
indica un cambio en las 40 horas previas. `-` denota campo inaplicable
o carente de observación. Los días 24–26 y 29–30 de septiembre de 2025
se conservan solo como prefijo.

Se reprodujo el [orden de exclusión de R2](../../../src/backend/MoneyWay.Worker/NasdaqExposedBenchmark.cs#L24-L49).
Exigir 40 horas de alcance, Asia 17:00–02:00 (9 H1) y Londres 02:00–08:00
(6 H1). Desde las 02:00 hasta cierre estrictamente anterior a 11:00 o
11:30 se exigen 539/107 o 569/113 barras M1/M5. La entrada empieza a las
08:30 Bogotá en ambos casos. Cada celda expresa los cortes **11:00 / 11:30**.

| Escenario | Cubiertas | Solo prefijo | Alcance H4 | Falta H1 | Falta M5 | Falta M1 |
|---|---:|---:|---:|---:|---:|---:|
| A | 900 / 899 | 5 / 5 | 2 / 2 | 22 / 22 | 15 / 16 | 99 / 99 |
| B | 2 / 2 | 5 / 5 | 5 / 5 | 1.031 / 1.031 | 0 / 0 | 0 / 0 |
| C-US | 585 / 585 | 5 / 5 | 5 / 5 | 368 / 368 | 11 / 12 | 69 / 68 |
| C-EU | 520 / 520 | 5 / 5 | 5 / 5 | 437 / 437 | 10 / 11 | 66 / 65 |
| D | 0 / 0 | 5 / 5 | 5 / 5 | 1.033 / 1.033 | 0 / 0 | 0 / 0 |

| Año | Laborables | A | A con cambio US | C-US | C-EU |
|---|---:|---:|---:|---:|---:|
| 2022 | 260 | 239 / 239 | 85 / 85 | 154 / 154 | 139 / 139 |
| 2023 | 260 | 176 / 175 | 61 / 60 | 115 / 115 | 101 / 101 |
| 2024 | 262 | 253 / 253 | 89 / 89 | 166 / 166 | 148 / 148 |
| 2025 | 261 | 232 / 232 | 82 / 82 | 150 / 150 | 132 / 132 |

### Causa y fechas afectadas

- Para localizar las 317 fechas, filtrar `A_1100 = Covered` y `USOffset = 2`.
  Hay 363 laborables con ese offset en total. De las 317, 315 tienen 8/9 H1
  de Asia y 6/6 de Londres al pasar a +2. A las 17:00 de Bogotá corresponde
  la 01:00 nativa bajo A y las 00:00 bajo B. Suele faltar la segunda.
  El primer motivo es H1 en 314 y alcance H4 el 2 de enero de 2025.
  La antigüedad del último cierre H4 pasaría de 0 a 180 minutos en las 317.
- El 25 de noviembre y el 2 de diciembre de 2024 superan el filtro +2 porque
  hay una H1 de medianoche respaldada por **una sola M1** a las 00:02.
  Su horizonte pasa de 480 a 540 minutos. No hubo posición en el control.
  Otra fecha con una única M1 de medianoche, el 5 de mayo de 2022 a las
  00:04, tampoco habilita por sí sola una sesión.
- C-US comparte 585 fechas con A, 583 con el mismo offset intradía y dos
  desplazadas. C-EU comparte 520. Ningún escenario añade una fecha fuera
  de A. La pérdida principal de cobertura sería de 315/900 (35 %) o
  380/900 (42,22 %), respectivamente. Al ampliar hasta 11:30, el 7 de marzo
  de 2023 ya sale de A por M1 y quedan 316 desplazadas, 314 excluidas en C-US.
- En las 900 de A hay cierre H4 nominal a las 08:00. En las últimas diez
  ranuras hay diez velas en 694 fechas, nueve en 21, seis en una y cuatro en
  184. El alcance mínimo no exige diez barras consecutivas. Se conservan
  las H4 originales. Ocho lunes por referencia cruzan un cambio estacional
  en su prefijo de 40 horas. El [Worker](../../../src/backend/MoneyWay.Worker/NasdaqExposedBenchmarkCommand.cs#L197-L216)
  conserva historia H4 desde el inicio de la cohorte. Por tanto ni siquiera
  una coincidencia intradía garantiza identidad de todo el estado anterior.
- `Until` mide minutos desde las 08:00 hasta el primer hueco M1, límite
  de cohorte o medianoche. En A va de 180 a 480 y de 210 a 480, según
  el corte. Los 701 horizontes de 480 minutos por ventana terminan a las
  16:00. Se cotejó cada horizonte publicado y cada final de posición.
  El 13 de julio de 2022 y el 19 de junio de 2025 quedan incompletos los
  tres brazos. El 19 de febrero de 2024 TP-A cierra y TP-B queda incompleta.
  Nunca se usó el tramo posterior al hueco para resolver una posición.
  Las máscaras completas describen cobertura ex post. Su uso como filtro
  en tiempo real introduciría información futura.

## Auditoría del resultado económico archivado

[Indicadores completos y desglose anual](reference.tsv) · 30 filas.
[Registro de aperturas y desenlaces](openings.tsv) · 95 y 101 fechas con
alguna posición, respectivamente. El campo `transition` compara TP-A con
TP-B. `Neither` indica una posición exclusiva de V4 y `Absent` ausencia de
posición en ese brazo. La clave, disparador, dirección, hora de entrada,
duración y final de evidencia pertenecen al control original. Los importes
de posiciones ausentes o sin desenlace y los pares no atribuibles son N/D.

| Fin | Brazo | Cubiertas / excluidas | Candidatos | Entradas | Frecuencia | G / P / inc. | R bruto | R/cierre | R/sesión | PF | DD en R | Racha de pérdidas | R sin las 2 mejores |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 11:00 | V4 | 900 / 143 | 2.034 | 56 | 6,22 % | 32 / 22 / 2 | −1,092887 | −0,020239 | −0,001217 | 0,9503 | 10,8524 | 2 | −8,2301 |
| 11:00 | TP-A | 900 / 143 | 2.034 | 79 | 8,78 % | 45 / 32 / 2 | −4,263606 | −0,055372 | −0,004748 | 0,8668 | 14,6427 | 3 | −9,6794 |
| 11:00 | TP-B | 900 / 143 | 2.034 | 90 | 10,00 % | 41 / 46 / 3 | −6,448338 | −0,074119 | −0,007189 | 0,8598 | 13,2738 | 4 | −15,5181 |
| 11:30 | V4 | 899 / 144 | 2.092 | 58 | 6,45 % | 33 / 23 / 2 | −1,456524 | −0,026009 | −0,001624 | 0,9367 | 11,2160 | 2 | −8,5938 |
| 11:30 | TP-A | 899 / 144 | 2.092 | 83 | 9,23 % | 47 / 34 / 2 | −3,026069 | −0,037359 | −0,003374 | 0,9110 | 15,0064 | 2 | −9,1405 |
| 11:30 | TP-B | 899 / 144 | 2.092 | 95 | 10,57 % | 42 / 50 / 3 | −9,811974 | −0,106652 | −0,010951 | 0,8038 | 14,9738 | 4 | −18,8817 |

Frecuencia sobre cubiertas, expectativa por cierre realizado y R/sesión
sobre sesiones observables. Solo una abstención observable aporta cero
por sesión. Racha según R2, sin incrementar por abstención y cortada por
un resultado desconocido. Drawdown sobre cierres desde cero. Sin costes
ejecutables acreditados, NetR queda N/D. No se suman ventanas ni brazos.

### TP-B frente a TP-A en el control

| Evidencia original | Hasta 11:00 | Hasta 11:30 |
|---|---:|---:|
| Pares de entradas comunes resueltos | 76 | 80 |
| Ganadoras de TP-A con TP-B alcanzado | 33 de 45 | 34 de 47 |
| Mismo objetivo / extensión favorable | 21 / 12 | 22 / 12 |
| Beneficio adicional en extensiones | +11,489988 R | +11,489988 R |
| Ganadoras de TP-A convertidas en SL | 11 | 12 |
| Diferencia atribuible a esas conversiones | −17,940968 R | −21,542141 R |
| Ambas terminan en SL | 32 | 34 |
| Diferencia sobre pares resueltos | −6,450980 R | −10,052153 R |
| Pares censurados, diferencia N/D | 3 | 3 |
| Solo TP-B, diferencia N/D | 11 | 12 |
| R individual de esas entradas TP-B | +4,671653 R | +3,671653 R |

Una ganadora TP-A en cada ventana queda abierta al agotarse la evidencia
de TP-B. Las divergencias unilaterales obedecen al objetivo A tocado antes
de la entrada modelada. Las claves y la reserva concuerdan. No se encontró
sustitución por otra entrada. Se conservan los resultados individuales sin
atribuir una diferencia a esos pares. La pérdida por las once conversiones
incluye 11 R de SL y 6,940968 R que aportaba TP-A. El saldo agregado de
los brazos mezcla también divergencias y censura.

### Las once conversiones de la ventana principal

Cada hora corresponde a Bogotá bajo la interpretación de R2. TP-B termina
en −1 R en cada fila. Las dos últimas columnas indican si la **fecha**
seguiría cubierta en la hipótesis correspondiente. El resultado recalculado
es N/D en todas. Los campos completos y las claves figuran en
[openings.tsv](openings.tsv), `windowEnd = 1100`, `transition = TPtoSL`.

| Fecha | Entrada | TP-A | R en A | SL en B | Δ B−A en R | C-US | C-EU |
|---|---|---|---:|---|---:|---|---|
| 2022-01-14 | 10:05 | 10:07 | 0,917808 | 10:36 | −1,917808 | Falta H1 | Falta H1 |
| 2022-01-25 | 09:46 | 09:49 | 0,259217 | 09:59 | −1,259217 | Falta H1 | Falta H1 |
| 2022-02-21 | 09:06 | 09:10 | 0,166667 | 09:50 | −1,166667 | Falta H1 | Falta H1 |
| 2024-05-17 | 09:17 | 09:25 | 0,836842 | 11:46 | −1,836842 | Sí | Sí |
| 2024-10-22 | 09:49 | 11:43 | 0,468468 | 12:33 | −1,468468 | Sí | Sí |
| 2025-03-17 | 10:05 | 10:35 | 0,182425 | 12:26 | −1,182425 | Sí | Falta H1 |
| 2025-03-25 | 10:42 | 12:30 | 1,420690 | 14:49 | −2,420690 | Sí | Falta H1 |
| 2025-06-27 | 09:48 | 09:53 | 1,732240 | 10:41 | −2,732240 | Sí | Sí |
| 2025-10-08 | 09:44 | 09:51 | 0,580769 | 10:26 | −1,580769 | Sí | Sí |
| 2025-10-17 | 09:41 | 09:57 | 0,080877 | 11:10 | −1,080877 | Sí | Sí |
| 2025-11-27 | 09:23 | 09:25 | 0,294964 | 10:05 | −1,294964 | Falta H1 | Falta H1 |

La ventana ampliada agrega el 24 de febrero de 2022 a las 11:11,
TP-A a las 11:22 por +2,601173 R, SL a las 12:37 y Δ −3,601173 R.
También faltaría H1 en ambos escenarios. Se mantienen 7 fechas con cobertura
C-US y 5 con C-EU en ambas ventanas. La persistencia de las operaciones
requiere repetir el ciclo causal.

### Límite de la comparación

| Conjunto | Hasta 11:00 | Hasta 11:30 | Interpretación |
|---|---:|---:|---|
| Control A, archivo completo | 900 | 899 | Resultado anterior reproducido desde el resumen |
| A ∩ C-US | 585 | 585 | Solo intersección de fechas con malla suficiente |
| A ∩ C-EU | 520 | 520 | Solo intersección de fechas con malla suficiente |
| A ∩ B / A ∩ D | 2 / 0 | 2 / 0 | Solo diagnóstico |
| Autenticadas | 0 | 0 | Control común y valoración bajo reloj autenticado N/D |

Las exclusiones condicionales C-US alcanzan 28 fechas con alguna entrada
del control hasta las 11:00 (16 V4, 24 TP-A y 27 TP-B) y 31 hasta las
11:30 (17, 26 y 29). Con C-EU serían 39 (22, 31 y 37) y 42 (23, 33 y 39).
Una fecha puede aparecer en varios brazos. No se restan estas posiciones
ni sus retornos del control para estimar qué habría negociado el motor.
La frecuencia corregida, el cambio de R por brazo, el desglose por periodos
autenticados y el número de pérdidas persistentes quedan N/D.
TP-B resultó inferior en R bruto en ambos controles archivados.
Su inferioridad después de una corrección temporal sigue sin determinar.

## Evidencia mínima y decisión

Solicitar un expediente de procedencia verificable para esos dos lotes.
Debe contener el exportador exacto o trazas equivalentes de argumentos,
respuesta y persistencia, la convención que devuelve la API de ese servidor
y versión, el historial de vigencias y excepciones, y pares de entero y
UTC independiente de la misma apertura antes y después de los cambios.
Incluir semanas de discrepancia, festivos y fronteras de sesión. Los
recibos contemporáneos serían necesarios para demostrar recepción histórica.
Una captura actual por sí sola no establece una vigencia pasada.

No hay un nuevo ejecutable económico que firmar. Antes de valorar un
calendario distinto deberá existir una interpretación sustentada o un
contraste económico condicional explícito, su protocolo previo y un nuevo
registro con firma separada que fije calendario, manifiesto, binarios,
operador y destinos. Mantener separadas en esa réplica la base completa,
el control en fechas comunes y la proyección alternativa sobre esas mismas
fechas. Conservar identidad nativa y cortes de información en todo el
prefijo, incluso al cambiar el offset.

| Indicador | Estado | Alcance |
|---|---|---|
| HistoricalTimestampSemanticsResolved | PARTIAL | Representación e importación trazadas. UTC físico pendiente. |
| ProviderClockCalendarAuthenticated | NO | 0 % de fechas autenticadas. |
| TemporalAlignmentValidated | PARTIAL | Malla, cortes y sensibilidad nominal verificados. |
| ExposedBenchmarkReproduced | PARTIAL | Controles y resultados archivados exactos. Sin nueva ejecución desde precios. |
| CorrectedEconomicComparisonAvailable | NO | Diferencias económicas corregidas N/D. |
| IndependentHoldoutPreserved | YES | Sin acceso a poblaciones reservadas. |
| TpOptimizationResearchReady | NO | Casos preparados, comparación temporal pendiente. |
| DemoPromotionAuthorized | false | Ninguna autorización de promoción. |

La investigación de protección estructural, selección contextual y salidas
parciales permanece pendiente. Sin modificación de V4, V5, Demo, ejecución,
admisión canónica ni estrategias activas.

## Reproducción y validación

Desde la raíz del repositorio con Python 3.11 o posterior. Los lectores
requieren los metadatos locales fijados y el resumen original de R2.
Sin argumentos verifican los TSV ya publicados. Las pruebas de la herramienta
usan solo ejemplos sintéticos y archivos versionados.

```powershell
python -B tools/research/audit_nasdaq_provider_clock.py
python -B tools/research/check_nasdaq_clock_archive.py
python -B -m unittest discover -s tests/tools -p 'test_nasdaq_provider_clock.py'
```

El [lector temporal](../../../tools/research/audit_nasdaq_provider_clock.py)
coteja los 30 calendarios estáticos de referencia, incluidas exclusiones
y horizontes. El [lector del archivo](../../../tools/research/check_nasdaq_clock_archive.py)
comprueba el sello antes de enlazar fechas y valida la identidad, los
denominadores y la finalización registrada de cada brazo. Las
[pruebas](../../../tests/tools/test_nasdaq_provider_clock.py) ejercitan
conversiones, transiciones, pliegues y saltos, límites, prefijos, sesiones
y rechazo de permisos. Los hashes de [SHA256SUMS](SHA256SUMS) se calculan
desde la raíz con terminadores LF, sin incluir el propio listado. Los
artefactos externos conservan su hash binario original.

### Ejecución del 24 de diciembre

- Estaban presentes los activos de restauración. Build secuencial sin
  restore, con cero errores y cero advertencias. Pasaron 90 pruebas .NET
  focalizadas de cobertura, proyección y custodia, y 14 del benchmark.
- Se reprodujeron dos veces el inventario original de alcance y las
  tablas anteriores de atribución, con igualdad de bytes LF. Dos pasadas
  de los cuatro TSV de esta investigación también produjeron los mismos
  hashes. Son comprobaciones independientes de la lectura del resultado
  de las dos ejecuciones históricas de R2.
- Regresión de la solución con `dotnet test MoneyWay.sln --no-build -m:1 --tl:off`.
  Pasaron 228 pruebas de dominio, 3.613 de aplicación, 1.268 de integración
  y 45 de backtesting. Hubo 17 omisiones de integración sujetas a requisitos
  de entorno, cero fallos y código de salida 0. Las focalizadas se solapan
  con la regresión.
- Pasaron 15 pruebas de esta auditoría y las 66 de la regresión de Python
  que las incluye. Una prueba nueva detectó una confusión inicial entre
  la hora 15 completa y sus dos últimos minutos en D. Tras contrastarlo
  con Windows se corrigieron la expectativa y el informe y se comprobaron
  ambos intervalos. El protocolo y los inventarios permanecieron intactos.

| Checkpoint | Disco libre GiB | RAM libre MiB | Margen de compromiso GiB |
|---|---:|---:|---:|
| Antes de compilar | 22,493 | 4.248 | 10,125 |
| Después de compilar | 22,492 | 4.194 | 10,102 |
| Antes de la regresión .NET | 22,489 | 4.592 | 10,157 |
| Mínimos muestreados en regresión .NET | 21,527 | 3.191 | 8,743 |
| Después de la regresión .NET | 22,498 | 4.360 | 10,139 |
| Antes de la última validación Python | 22,497 | 4.283 | 10,077 |
| Al terminar Python | 22,497 | 4.257 | 10,080 |

Las tres guardas eran 10 GiB, 3.072 MiB y 6 GiB. Los mínimos por
columna proceden de muestras a intervalos de cuatro segundos y pueden
corresponder a instantes distintos. Se verificaron los procesos de MT5,
Worker, API y frontend, respuestas HTTP 200 y ejecución deshabilitada.
La publicación del día 22 conserva el recibo límite 22796, 620 recibos
y la admisión canónica deshabilitada. El último recibo local observado,
25636, tiene muestra completa y hashes de captura y predecesor válidos.
Es antiguo. La última M1 visible de las 20:13 nativas es compatible con
el [horario festivo de OANDA](https://www.oanda.com/bvi-en/cfds/holiday-trading-hours/).
No se certifica conectividad continua, frescura en mercado abierto ni
reapertura. Windows Update y CBS indicaban reinicio pendiente.
