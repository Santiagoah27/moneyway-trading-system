# US100 · Evidencia del reloj histórico y benchmark condicional V1

25 de diciembre de 2026 · `EXP-NQ-HISTORICAL-CLOCK-EVIDENCE-RESOLUTION-V1`.
Población retrospectiva expuesta. Alcance experimental, `candidate` y
`human_validation_required`. Sin promoción ni validez financiera independiente.

**Se califican 583 sesiones para investigar B, C y D en modo condicional.**
Las dos interpretaciones consumen la misma evidencia estratégica efectiva en
esas fechas. En la ventana principal, TP-B pierde 6,927066 R frente a TP-A
en las 53 entradas comunes resueltas. Siete operaciones explican una reducción
de 12,302312 R y cinco extensiones añaden 5,375246 R. Se conserva la incertidumbre
del reloj y la selección estacional.

[Protocolo](protocol.md) · [Sello](freeze.json) · [Prueba contemporánea](probe.md)
· [Consulta técnica preparada](oanda.md) · [Hashes](SHA256SUMS)

## Procedencia y alcance de la prueba

Se verificó el [checkpoint anterior](../nasdaq-historical-provider-clock-v1/README.md)
`5f667a50b97898683a7a2281b8ee38f87e4938cb` y su sello
`79f1294b21509d9c34d5b0d9165d91f600f3ede7c1d2743283ffcf9268e13ad7`.
Se cotejaron las dos solicitudes, 16 manifiestos, el registro de accesos de
los 15 primeros tramos y las referencias a las 64 matrices en las cinco
cohortes. Se conservan la identidad de las barras y los cortes nativos.
No se leyeron las matrices ni los paquetes de precios del histórico expuesto.

Se revisaron el historial alcanzable de Git, los 11 worktrees y las carpetas de
ambas campañas. No se encontró el exportador exacto de 2022–2025. Los scripts
de referencia de julio y octubre de 2026 consultan `copy_rates_range` con
argumentos UTC y conservan la respuesta de NumPy. Sus SHA-256 son
`3240c3ac2e1830ec2da325c1a311a19de3fdb7b2d5715b49ad0a6e8a4da29b07`
y `220db6fd0fe9f500bb266c38236ea63c60a7b0ffb1ff052b64404ce0f791a442`.
No acreditan la llamada exacta de las campañas anteriores. El preparador
y la construcción de CandleSeries conservan la resta única ya documentada.

La [guía oficial de OANDA Global Markets](https://help.oanda.com/bvi/en/faqs/mt5-user-guide-bvi.htm)
identifica el servidor Demo OANDA_Global-Demo-1 y describe el cambio +2/+3.
[MetaQuotes para Python](https://www.mql5.com/en/docs/python_metatrader5/mt5copyratesrange_py)
documenta UTC. La prueba mínima del 25 de diciembre permite contrastar
directamente enteros y doce precios OHLC de tres aperturas M1 ya cerradas
en el terminal activo. Se realizaron dos consultas de tres barras cada una,
sin reiniciar el terminal, cambiar el símbolo, abrir gráficos ni emitir órdenes.

| Recibo de la primera observación de la barra en esta secuencia | M1 nativa del 24 dic | Entero Python que coincide | GMT del host al capturar | Apertura Bogotá bajo +2 |
|---|---|---:|---|---|
| 25628 | 20:10 | 1798143000 | 18:10:02 | 13:10 |
| 25629 | 20:11 | 1798143060 | 18:11:02 | 13:11 |
| 25630 | 20:12 | 1798143120 | 18:12:02 | 13:12 |

Se verificaron los enlaces SHA-256 y sondeos de 25628–25631. En 25631
son las posiciones ya históricas 3, 2 y 1. Consultar la coordenada dos horas
antes devolvió otras barras. El [registro de la comprobación](probe.md)
conserva los hashes de ambas respuestas. La hora nativa se comprobó
mediante la serie MQL5 del terminal, sin inspección visual del gráfico.

Como corroboración adicional posterior al sello se consultó el canal
`Microsoft-Windows-Time-Service/Operational`. Los registros 53–56
identifican time.windows.com y sincronizaciones correctas el 24 de diciembre
a las 14:01:52.775Z y 23:08:00.788Z. El desfase comunicado en cada una
fue −0,0352105 s y −0,0142131 s. Estas muestras rodean la captura y aportan
una referencia independiente del broker. No acotan continuamente el reloj
entre ambas ni certifican el instante del primer tick. El
[horario festivo del 24](https://www.oanda.com/bvi-en/cfds/holiday-trading-hours/)
también es compatible con la última M1 de las 20:13 nativas.

**Conclusión limitada.** La muestra del build 6411 con adaptador 5.0.6231
corrobora fuertemente que se entregó la etiqueta nativa de servidor como
entero. Falta probarlo para la extracción del build 6246 y las distintas
vigencias históricas. No hay doble resta demostrada en MoneyWay. El uso
de +3 fijo en invierno adelantaría en una hora la proyección si el servidor
estuviera efectivamente en +2.

## La hora de medianoche y las 315 exclusiones

[Inventario de medianoche](midnight.tsv) · 363 laborables de invierno.
[Registro por fecha y ventana](membership.tsv) · 2.086 filas.

En invierno estadounidense, las 17:00 de Bogotá de la víspera son las
22:00 UTC, las 16:00 de Chicago y las 00:00 del día nativo bajo +2.
El intervalo de 16:00 a 17:00 de Chicago queda dentro de la pausa.
En verano estadounidense, a las 17:00 Bogotá son las 17:00 de Chicago y
la 01:00 nativa bajo +3. La estrategia conserva las mismas fronteras.
La [ficha regional actual](https://www.oanda.com/bvi-en/cfds/hours-of-operation/)
sitúa US Nas 100 en Chicago con apertura 17:01 y cierre 15:59.
El [aviso de OANDA del 28 de junio de 2021](https://www.oanda.com/bvi-ft/lab-education/info/20210628-1/)
indica entonces 17:00–15:59. El texto histórico indexado y la ficha actual
sustentan la pausa común, sin fijar la vigencia exacta del minuto de inicio.

| Comprobación en las 315 | Resultado |
|---|---:|
| Hora nativa 00:00–01:00 solicitada y dentro de los límites | 315 |
| Sin M1, M5 ni H1 a medianoche | 315 |
| H4 nativa de 00:00 presente | 315 |
| Primera H1 a la 01:00 | 315 |
| Primera M5 a la 01:00 / 01:40 | 314 / 1 |
| Primera M1 a la 01:00 / 01:01 / posterior | 307 / 6 / 2 |
| Lunes tras fin de semana / otros laborables | 63 / 252 |

Las aperturas M1 más tardías son el 17 de enero de 2022 a la 01:03
y el 3 de febrero de 2025 a la 01:40. Se conserva esa demora sin
atribuir automáticamente los minutos posteriores a la pausa. La H4
de medianoche agrupa un intervalo de cuatro horas y puede existir con
cotizaciones posteriores a la una. Su presencia no acredita la primera hora.

La explicación más probable es la pausa del proveedor combinada con el
requisito fijo de nueve H1 de Asia. Las 315 horas son
`ExpectedProviderClosure` **bajo la hipótesis**, con 313 bordes de reapertura
compatibles con 01:00–01:01. En cero casos se demostró truncamiento de la
hora de medianoche. No se ha demostrado una pérdida de feed en esa hora.
El número de cierres históricos genuinos permanece N/D, con cero autenticados.
Los manifiestos tampoco excluyen por sí solos un filtro previo del exportador.

| Evaluación separada del resto de inventarios | 11:00 | 11:30 |
|---|---:|---:|
| P3 candidatas de P0 | 315 | 314 |
| Alcance de 40 h fuera de cohorte | 1 | 1 |
| Otras ausencias M1/M5 obligatorias | 11 | 11 |
| Ocho H1 de Asia, seis de Londres, alcance H4 y M5/M1 exigidos en la estrategia | 303 | 302 |
| De ellas, además con las 480 M1 y 96 M5 del resto de Asia | 212 | 212 |
| Admisiones P3 | **0** | **0** |

El 2 de enero de 2025, `H4Scope` es el primer motivo y la medianoche
está dentro del lote. En once fechas existe `MissingRequiredMarketData`
fuera de la pausa. Las ausencias restantes dentro de Asia se cuantifican
como densidad, sin imponer un nuevo filtro. El control exige 15 H1 y
ninguna de las 315 aporta la novena H1 de Asia. No se puede deducir de
la malla que el máximo y mínimo del intervalo activo sean completos,
ni presentar una vela sintética en un replay. La clasificación alternativa
se mantiene separada de los evaluadores.

**Las excepciones** del 25 de noviembre y 2 de diciembre de 2024 son lunes.
Hay una sola M1 de las 00:02, una M5 y una H1 en la hora de pausa. Ambas
tienen 480 M1 y 96 M5 en el resto de Asia y 360 M1 y 72 M5 en Londres.
La calidad de la cotización aislada es `TemporalMappingUnresolved`. El
horizonte varía de 480 a 540 minutos después de preparar, el último cierre
H4 pasa de las 08:00 a las 05:00 Bogotá y los intervalos son distintos.
P2 conserva las dos fechas con resultado pendiente. La falta de posición
en el control original no demuestra abstención bajo el otro reloj.

## Poblaciones y prueba de equivalencia

[Política predeclarada](protocol.md). SHA-256 del [sello](freeze.json)
`492b001deec5bc5597dfa7251fc2c776f77bcfb77cb7ccd5130d0ac6a797b466`.
El corte de las 11:00 es el principal y el de las 11:30 es el contraste.
Ambos son exclusivos. Se conservan los cinco prefijos de septiembre de 2025.

| Población | 11:00 | 11:30 | Interpretación |
|---|---:|---:|---|
| P0 | 900 | 899 | UTC+3 fijo, control expuesto |
| P1 | 583 | 583 | Equivalencia de evidencia efectiva demostrada bajo ambos modelos |
| P2 | 585 | 585 | C-US corroborado, dos fechas con semántica pendiente |
| P3 candidatas | 315 | 314 | Diagnóstico de la hora omitida, sin resultados corregidos |
| P3 admitidas | 0 | 0 | Sin excepción operativa |
| P4 | 0 | 0 | Autenticación de 2022–2025 pendiente |

P1 es idéntica en las dos ventanas y está contenida en P2, que a su vez
está contenida en P0. P0 ∩ P2 tiene 585 fechas. P2 menos P1 son las dos
excepciones. P0 menos P2 corresponde a las candidatas P3. El 7 de marzo
de 2023 ya sale del control al ampliar la ventana por falta de M1. P0
excluye 143 y 144 fechas respectivamente. P1 deja fuera 460 fechas por
ventana, entre ellas todos los inviernos bajo C-US.

La [herramienta de clasificación](../../../tools/research/resolve_nasdaq_clock_population.py)
proyecta los enteros de apertura H4 por separado, conserva su duración y orden
y rechaza ambigüedad o solapamiento. Desde Asia hasta el horizonte de
gestión se exige identidad del desplazamiento en los extremos y ausencia
de una transición en medio. Con la misma malla y los mismos identificadores
nativos, todos los prefijos intradía y el primer hueco M1 son los mismos.
Se conserva la disponibilidad nominal al cierre.

Se verificó el comportamiento de [V4](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqIntegratedV4.cs),
[V5](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqIntegratedV5.cs),
[la ventana H4](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqH4DirectionalCompatibility.cs)
y [el episodio persistente](../../../src/backend/MoneyWay.Worker/NasdaqH4PersistentPrefix.cs).
En las 583 fechas el último cierre H4 es el de preparación a las 08:00 y
el siguiente queda fuera de ambas ventanas. Las últimas diez ranuras
conservan los mismos pares de apertura nativa y cierre proyectado. Si las
diez existen, se compara además la prolongación hasta la primera discontinuidad.
La igualdad de ese conjunto y de su posición en la secuencia permite
reutilizar las decisiones deterministas de la sesión aislada.

En 561 fechas existen diferencias anteriores del historial de cohorte,
fuera del episodio consumido. Las otras 22 coinciden incluso en ese
historial previo. El 14-03-2022, 13-03-2023 y 11-03-2024 el calentamiento
de 40 horas cruza una transición. En los tres casos hay las mismas cuatro
H4 efectivas con el mismo hueco de fin de semana. Se preserva la falta de
contexto que corresponda. La conclusión se limita al ciclo congelado.
Un modelo futuro que mantenga estado entre episodios requerirá nueva prueba.

## Comparación económica descriptiva

Se verificaron las referencias V5, protocolo independiente, firma y ámbito
del [benchmark R2](../nasdaq-integrated-v5-exposed-benchmark-v1.md), el operador,
los tres ensamblados y los seis destinos originales. El resumen histórico
coincide con `19232458ddf68bb69c6f7ffb8bc27ab66d7964d244628a8186f73f0c488e278e`.
Se reagrupan filas previamente emitidas y autorizadas de forma documental.
Esta fase no utiliza ninguna firma anterior para una nueva ejecución.
No se necesitan un ejecutable ni destinos de precios nuevos para calcular P1.

El modo estricto de [Integrated](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqIntegratedCausalLifecycle.cs)
exige el reloj nominal +3. El modo +2 de diciembre exige recibos.
Una firma por sí sola no habilita la reproducción distinta de las dos
fechas parciales ni una recuperación de P3. No se produjo un paquete de
firma para una proyección incompatible con los motores congelados.
No se accedió a Validation, HeldOut ni a la propuesta 2017–2020.

[Indicadores por año y brazo](metrics.tsv) · [pares por sesión y posición](paired.tsv)
· [descomposición de TP](transitions.tsv) · [trazas](traces.tsv).

### Control completo frente a las fechas equivalentes

| Corte | Brazo | P0 entradas | P0 frecuencia | P0 R bruto | P1 entradas | P1 frecuencia | P1 R bruto |
|---|---|---:|---:|---:|---:|---:|---:|
| 11:00 | V4 | 56 | 6,22 % | −1,092887 | 40 | 6,86 % | +1,347247 |
| 11:00 | TP-A | 79 | 8,78 % | −4,263606 | 55 | 9,43 % | −5,663385 |
| 11:00 | TP-B | 90 | 10,00 % | −6,448338 | 63 | 10,81 % | −8,297841 |
| 11:30 | V4 | 58 | 6,45 % | −1,456524 | 41 | 7,03 % | +1,983611 |
| 11:30 | TP-A | 83 | 9,23 % | −3,026069 | 57 | 9,78 % | −6,027021 |
| 11:30 | TP-B | 95 | 10,57 % | −9,811974 | 66 | 11,32 % | −9,661478 |

La diferencia entre columnas refleja selección de fechas. En la propia P1
el cambio de reloj tiene efecto nulo por identidad de los datos efectivos.
Una valoración corregida del conjunto ampliado sigue N/D. No se hicieron
dos replays independientes. Las dos ventanas se solapan y no se suman.

### Indicadores P1

| Corte | Brazo | G / P / inc. | R/cierre | R/sesión | PF | DD en R | Racha | Sin la mejor | Sin las dos mejores |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 11:00 | V4 | 22 / 16 / 2 | +0,035454 | +0,002319 | 1,0842 | 8,2119 | 2 | −3,8874 | −5,7900 |
| 11:00 | TP-A | 29 / 24 / 2 | −0,106856 | −0,009748 | 0,7640 | 11,6040 | 3 | −7,5659 | −9,2982 |
| 11:00 | TP-B | 28 / 33 / 2 | −0,136030 | −0,014282 | 0,7486 | 14,0439 | 4 | −11,9908 | −14,6406 |
| 11:30 | V4 | 23 / 16 / 2 | +0,050862 | +0,003414 | 1,1240 | 7,5755 | 2 | −3,2511 | −5,1536 |
| 11:30 | TP-A | 30 / 25 / 2 | −0,109582 | −0,010374 | 0,7589 | 11,9677 | 2 | −7,9296 | −9,6618 |
| 11:30 | TP-B | 29 / 35 / 2 | −0,150961 | −0,016629 | 0,7240 | 15,2565 | 3 | −13,3544 | −16,0042 |

Hay 1.342 y 1.387 candidatos por brazo, respectivamente. Frecuencia sobre
583 fechas. R por operación sobre las resueltas, R por sesión sobre las 581
observables de cada brazo. Una abstención observable aporta cero por sesión.
Se excluyen retornos incompletos de las sumas. Las rachas no aumentan
por abstención. Una ausencia de resultado o fecha excluida corta la racha.
Los dos casos censurados comunes son el 13 de julio de 2022 y el 19 de
junio de 2025. La retirada de la mejor operación deja a V4 en negativo en
ambas ventanas. Sin datos ejecutables de costes y deslizamiento, NetR es N/D.

### Desglose anual de P1, en R bruto

| Año | Sesiones | V4 11:00 | A 11:00 | B 11:00 | V4 11:30 | A 11:30 | B 11:30 |
|---|---:|---:|---:|---:|---:|---:|---:|
| 2022 | 154 | +1,410179 | −0,421343 | +2,097454 | +1,410179 | −0,421343 | +1,097454 |
| 2023 | 115 | −1,319680 | −2,319680 | −0,009967 | −1,319680 | −3,319680 | −1,009967 |
| 2024 | 164 | −3,423765 | −4,984346 | −6,011282 | −2,787401 | −4,347983 | −5,374919 |
| 2025 | 150 | +4,680512 | +2,061984 | −4,374046 | +4,680512 | +2,061984 | −4,374046 |

### Pares y casos para la investigación posterior

| Corte | Comparación | Sesiones válidas | Δ R por suma de sesiones | Entradas idénticas resueltas | Δ R en entradas idénticas |
|---|---|---:|---:|---:|---:|
| 11:00 | TP-A menos V4 | 581 | −7,010632 | 34 | 0,000000 |
| 11:00 | TP-B menos V4 | 573 | −13,937698 | 34 | −7,699485 |
| 11:00 | TP-B menos TP-A | 573 | −6,927066 | 53 | −6,927066 |
| 11:30 | TP-A menos V4 | 581 | −8,010632 | 35 | 0,000000 |
| 11:30 | TP-B menos V4 | 572 | −14,937698 | 35 | −7,699485 |
| 11:30 | TP-B menos TP-A | 572 | −6,927066 | 55 | −6,927066 |

Se preservan 8 y 9 divergencias entre objetivos. A tocó su objetivo antes
de la entrada y solo B abrió, con las mismas claves y reserva. Esas entradas
aportan +4,292610 R y +3,292610 R a B individualmente. Los pares están
marcados N/D. No se detectó sustitución de identidad entre posiciones
comunes. No se compensan las pérdidas por extensión con beneficios de
operaciones unilaterales para atribuir el efecto de la salida.

En la ventana principal, de las 29 ganadoras de TP-A, 17 alcanzaron el
mismo objetivo, cinco se extendieron favorablemente y siete terminaron
en SL bajo TP-B. Otras 24 cerraron en SL en ambos brazos. En la ampliada
hay 18 objetivos iguales, cinco extensiones, siete conversiones y 25 SL
comunes. Los siguientes doce casos son los mismos en ambas ventanas.

| Fecha | Resultado de B después de alcanzar A | Minutos entre cierres de evidencia | Δ R |
|---|---|---:|---:|
| 2022-10-11 | Extensión | 67 | +2,524457 |
| 2023-09-13 | Extensión | 2 | +0,274380 |
| 2024-05-17 | SL | 141 | −1,836842 |
| 2024-08-16 | Extensión en el mismo cierre | 0 | +0,015437 |
| 2024-10-22 | SL | 50 | −1,468468 |
| 2025-03-17 | SL | 111 | −1,182425 |
| 2025-03-25 | SL | 139 | −2,420690 |
| 2025-03-31 | Extensión | 25 | +1,388664 |
| 2025-06-27 | SL | 48 | −2,732240 |
| 2025-10-08 | SL | 35 | −1,580769 |
| 2025-10-09 | Extensión | 9 | +1,172308 |
| 2025-10-17 | SL | 73 | −1,080877 |

Las [trazas](traces.tsv) contienen las 196 filas con posición de al menos
un brazo de P0. Filtrar `common = 1` para P1. Se conserva la clave, huella de
posición, realineación, pivote, referencia de objetivo, entrada, cierre de
evidencia, horizonte, excursiones, estado y motivo. Las fechas restantes
son solo control. El tiempo transcurrido y la excursión completa son datos
de auditoría posteriores al hecho. No pueden usarse para seleccionar una
salida al entrar. Un mismo cierre no permite ordenar los toques dentro
de la vela. Un intervalo largo tampoco prueba que mover el stop hubiera
sido viable o mejor. No se simuló ninguna de las tres alternativas.

## Decisión y límites

| Indicador | Estado |
|---|---|
| HistoricalClockAuthenticationComplete | NO |
| ExpectedClosureClassificationValidated | PARTIAL · clasificación condicional comprobada, vigencia individual pendiente |
| ConditionalResearchPopulationQualified | YES · solo P1 |
| ConditionalEconomicComparisonAvailable | YES · P0 y subconjunto equivalente P1 |
| CorrectedEconomicComparisonAvailable | NO · valoración con desplazamiento efectivo de barras y ampliaciones N/D |
| TpOptimizationResearchReady | YES · investigación experimental condicional, sin autorización de ejecución de una nueva estrategia |
| IndependentHoldoutPreserved | YES |
| DemoPromotionAuthorized | false |

La investigación posterior puede predeclarar B, C y D usando P1 como
universo condicional. Las 583 sesiones son estacionales y expuestas.
La evidencia común es limitada y las dos ventanas comparten casos.
Faltan una población independiente bajo custodia, comprobación histórica
del reloj, vigencia de pausas y excepciones, disponibilidad de recepción,
precios ejecutables y costes. No hay base para una conclusión de
rentabilidad independiente. Se ha preparado una [consulta a OANDA](oanda.md)
sin enviarla. Su respuesta podría calificar nuevas fechas con autorización
posterior, sin cambiar retrospectivamente P1 ni su protocolo.

## Reproducción

Desde la raíz del proyecto en el entorno de custodia local, Python 3.11 o
posterior. Las dos primeras órdenes comparan los artefactos con su contenido
recalculado en memoria. La primera requiere los metadatos sellados y la
segunda el resumen original R2. La suite de Python usa archivos versionados
y casos sintéticos sin abrir MT5 ni acceder a precios.

```powershell
python -B tools/research/resolve_nasdaq_clock_population.py
python -B tools/research/compare_nasdaq_clock_population.py
python -B -m unittest discover -s tests/tools -p 'test_nasdaq_clock_population.py'
```

[Comparador de filas publicadas](../../../tools/research/compare_nasdaq_clock_population.py)
· [Pruebas](../../../tests/tools/test_nasdaq_clock_population.py).
[SHA256SUMS](SHA256SUMS) se calcula con rutas relativas a la raíz y texto LF,
sin incluir el propio listado. Los artefactos de custodia mantienen sus hashes binarios.

### Validación realizada el 25 de diciembre

- Build secuencial de MoneyWay.sln sin restore, con activos existentes,
  `-m:1 -p:UseSharedCompilation=false -p:BuildInParallel=false`. Cero errores
  y cero advertencias. Pasaron 108 pruebas de integración focalizadas.
- Regresión completa con `dotnet test MoneyWay.sln --no-build -m:1 --tl:off`.
  Pasaron 228 de dominio, 3.613 de aplicación, 1.268 de integración y 45 de
  backtesting. Total de 5.154 aprobadas, 17 omitidas por condiciones de
  entorno en integración y cero fallos.
- Pasaron las 15 nuevas pruebas de Python y las 81 de la suite completa
  que las incluye. Se ejecutaron dos veces en procesos separados los cuatro
  lectores de control y resolución. Los diez TSV, incluidos los cuatro
  controles previos, coincidieron con sus hashes en ambas pasadas.
- Se verificaron los hashes de la publicación final y el recibo límite de
  cada una de las siete observaciones. Se preservaron MT5, collector,
  Worker, API y frontend. El último recibo comprobado fue el 25636,
  con muestra completa y estable. Su antigüedad durante Navidad no
  certifica ni desmiente conectividad continua en mercado abierto.
  Windows Update y CBS indicaban reinicio pendiente. No se efectuó.

| Medición | Disco libre GiB | RAM disponible MiB | Margen de compromiso GiB |
|---|---:|---:|---:|
| Antes de compilar | 23,194 | 4.054 | 9,678 |
| Después de compilar | 23,192 | 4.139 | 9,830 |
| Después de las focalizadas .NET | 22,845 | 4.708 | 9,682 |
| Antes de la regresión .NET | 22,844 | 4.839 | 9,790 |
| Mínimos por columna durante esa regresión | 22,808 | 3.124 | 8,303 |
| Después de la regresión .NET | 22,840 | 4.256 | 9,920 |
| Después de la regresión Python | 22,839 | 4.175 | 9,869 |

Se muestreó cada cuatro segundos durante la regresión .NET. Los mínimos
pueden corresponder a momentos distintos. Guardas de 10 GiB, 3.072 MiB y
6 GiB respetadas en las comprobaciones.
