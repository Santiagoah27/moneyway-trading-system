# US100 · Auditoría de atribución económica negativa de Integrated V5 V1

24 de diciembre de 2026 · `40cd6783f2847153a53819f172d47853c657eab5` · OANDA_Global-Demo-1.

**El mayor deterioro comparable proviene de la extensión del TP.** En las 886 fechas
con retorno de sesión comparable entre los tres brazos, cambiar las aperturas
costó 3,576124 R y cambiar la salida de las mismas entradas costó otros
6,450980 R. El efecto agregado observado fue −10,027103 R. Las cifras
redondeadas pueden diferir en una millonésima. El efecto de las altas por
sí solas fue menor que el de las operaciones retiradas.

[Anexo reproducible por fecha, transición, grupo y año](nasdaq-integrated-v5-negative-economic-attribution-v1-tables.md)
· [Benchmark R2](nasdaq-integrated-v5-exposed-benchmark-v1.md)
· [Contrato](nasdaq-integrated-v5-exposed-benchmark-v1-protocol.md)
· [Enmienda de custodia y pares](nasdaq-integrated-v5-exposed-benchmark-v1-revision-2.json)
· [Manifiesto de V5](nasdaq-integrated-v5-causal-lifecycle-v1-manifest.md).

## Qué se está comparando

Investigación descriptiva autorizada por el propietario sobre población ya expuesta.
Se mantiene `candidate / human_validation_required`. La [especificación Nasdaq](../strategies/nasdaq/strategy-specification.md)
conserva sus requisitos direccionales. H4 contextual, SC-B1, P1T1 y las
salidas de este experimento carecen de autorización operativa. El control
es V4 de sesión B con su salida original. A y B son V5 de sesión B con
TP-A cercano y TP-B de extensión con su alternativa congelada. No se eligió
el objetivo por resultado.

Se usa exclusivamente la ventana principal [08:30, 11:00) Bogotá. El contraste
hasta 11:30 permanece separado en R2. De 1.043 fechas, 900 tienen cobertura.
Las cinco fechas de prefijo, dos fuera de alcance H4 y 22, 15 y 99 por H1,
M5 y M1 respectivamente carecen de rendimiento. Las ausencias de apertura
observables aportan cero al saldo de sesión. Una posición censurada no tiene R.
Toda expectativa por operación divide el R realizado entre cierres resueltos.
El drawdown es la caída máxima desde el máximo acumulado, con origen cero,
sobre los cierres cronológicos del grupo. No se suman drawdowns. En el anexo
G/P/C son ganadoras, perdedoras y censuradas. R+ y R− son sumas por signo.

| Brazo | Aperturas | Frecuencia | G/P/C | R bruto | R/cierre | DD | Minutos |
|---|---:|---:|---|---:|---:|---:|---:|
| V4 | 56 | 6,22 % | 32/22/2 | −1,092887 | −0,020239 | 10,852409 | 2.266 |
| A | 79 | 8,78 % | 45/32/2 | −4,263606 | −0,055372 | 14,642724 | 2.565 |
| B, incluidos casos individuales | 90 | 10,00 % | 41/46/3 | −6,448338 | −0,074119 | 13,273831 | 4.061 |

En las tres series cada SL realizó −1 R. Las ganancias medias fueron 0,6533,
0,6164 y 0,9647 R. A necesitaba aproximadamente 61,87 % de acierto con esa
ganancia media y obtuvo 58,44 %. B necesitaba 50,90 % y obtuvo 47,13 %.
Es una identidad contable bruta dada la muestra, sin umbral estratégico.
NetR sigue N/D. Los intervalos descriptivos por bloques de 5 y 10 fechas
publicados en R2 incluyen cero para los tres contrastes por sesión.

## Frecuencia, composición y salida

En **898 fechas A frente a V4**, las 51 aperturas comunes tienen idéntica
reserva, resultado y geometría. Hay 49 cierres por −3,842781 R y dos censuras.
Ninguna sustitución de entrada. Las 28 altas de A (15 G, 13 P) aportaron
−0,420824 R. Las cinco exclusivas de V4 (2 G, 3 P) aportaban +2,749894 R.
Al omitirlas la contribución cambia de signo. Total A−V4 **−3,170718 R**.
De ese deterioro, alrededor de 87 % corresponde a las omisiones. El número
neto de entradas adicionales, 23, por sí solo no explica la diferencia.

Para comparar B en las **mismas 886 fechas**, se retiran del contraste
las once divergencias y el 19 de febrero de 2024, cuando solo A resolvió
entre las dos salidas. Quedan 805 fechas sin apertura y las siguientes 81.
Cada columna de diferencias usa el mismo calendario.

| Fechas | N | A−V4 por selección | B−A por salida | B−V4 |
|---|---:|---:|---:|---:|
| Entradas comunes a los tres | 49 | 0 | −4,242884 | −4,242884 |
| Exclusivas de V4 | 5 | −2,749894 | 0 | −2,749894 |
| Altas de A y B | 27 | −0,826230 | −2,208096 | −3,034325 |
| Total | 81 | −3,576124 | −6,450980 | −10,027103 |

Esta descomposición fija primero la salida de referencia y después cambia
el TP. Equivale al 35,7 % por selección y al 64,3 % por salida en esa
intersección. Si se comparan directamente B y V4, las exclusivas explican
−5,784219 R y las comunes −4,242884 R. El primer cálculo separa además
el cambio de salida sobre las altas. Ambos concilian. Las 39 altas de B
incluyendo divergencias suman **+1,637328 R** individualmente (18 G, 20 P,
una incompleta). Esa suma tiene otra base de elegibilidad.

### Qué puede inferirse de la ruta

- **Persistencia y disponibilidad estructural.** Las 28 altas de A y dos
  divergencias adicionales de B (22-03-2022 y 25-09-2024) parten de
  `NoGeometryEligibleSetupInWindow` sin reserva V4. Se observa así la
  recuperación conjunta de una oportunidad. En [Reserve](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqOptionalContinuation.cs)
  cualquier geometría elegible habría reservado. [Compare](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqProtectionTiming.cs)
  solo prolonga rutas `ActiveStructuralStopUnavailable`. [Bind y Project](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqTargetLifecycle.cs)
  conservan la geometría original para A. Por ello las 28 altas de A exigieron
  persistencia tras la primera señal sin SL activo. Las dos divergencias tienen
  también reserva en A tras esa recuperación. B abrió 30 recuperadas en total
  (12 G, 17 P, una censura, +0,068050 R). Es una deducción del flujo congelado.
  Faltan las trazas de primer intento y los controles P0T0/P1T0 de estas fechas
  para separar los efectos marginales de persistencia, pullback temprano y cierre conjunto.
- **Veto SC-B1.** En las cinco aperturas exclusivas de V4 se verificaron clave,
  reserva y `Invalidated` en ambas salidas. [PairedSlot](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqScOrigin.cs)
  aplica el veto de origen SC por cierre adverso M5 respecto del extremo.
  Las colisiones tendrían otro estado. El 10-02-2022 aportaba +0,515200 R
  y el 25-04-2025 +5,234694 R. Se evitaron tres SL, el 11-04-2024,
  25-06-2024 y 28-10-2025. El saldo depende de una sola ganadora grande.
  Falta la vela exacta del veto en la exportación. No se reevalúa el patrón.
- **FVG opcional.** Las 56/79/90 aperturas pertenecen a configuraciones con
  continuación opcional. Las estadísticas de esa política son las de cada
  brazo completo. Presencia frente a ausencia de soporte y contribución de
  hacerlo opcional quedan N/D. [Observe](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqV5Economics.cs)
  omite la identidad de continuación y la marca de persistencia.
  `convergence=null` también aparece con un único candidato con soporte
  en [Identify](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqConvergentSetupReservation.cs).
  IFVG identifica el disparador, no la existencia de un FVG posterior.
- **H4.** El [Worker](../../src/backend/MoneyWay.Worker/NasdaqExposedBenchmark.cs)
  guarda expresamente `H4 = []`. La bandera SC heredada de la base V4
  tampoco reconstruye el estado de V5. H4 por entrada, oposición de perfiles
  y su aportación económica quedan N/D.

## Calidad al abrir y recorrido posterior

Se convirtió el entero M1 de la clave original una vez, restando tres horas
y añadiendo el minuto hasta su cierre nominal según el [adaptador](../../src/backend/MoneyWay.Worker/NasdaqIntegratedLifecycleEvidence.cs).
«Cruce» mide minutos desde ese cierre hasta la entrada. Puede haber reemplazo
del ancla. No mide la demora desde el último disparador. Las 225 aperturas
contadas entre los tres brazos se produjeron un minuto después de la disponibilidad de su señal.
El riesgo y la recompensa usan la apertura modelada y los niveles SL/TP
congelados. Son observables al abrir, no necesariamente al reservar.
El RR es recompensa restante dividida por riesgo inicial en puntos.

| Medianas de las altas sin divergencia | G A | P A | G B | P B |
|---|---:|---:|---:|---:|
| Minutos desde 08:30 | 74 | 77 | 72 | 77 |
| Minutos desde cruce | 59 | 58 | 46,5 | 61 |
| Distancia al SL | 32,5 | 24,4 | 35,9 | 26,0 |
| Distancia al TP | 24,7 | 21,0 | 29,85 | 108,5 |
| RR al abrir | 0,581 | 0,890 | 0,901 | 4,474 |
| MFE realizado por trayectoria en R | 0,581 | 0,136 | 0,901 | 0,183 |
| MAE en R | 0,310 | 1 | 0,385 | 1 |

Las altas de A llegan más tarde que sus entradas comunes (medianas de 64,5
y 64 minutos desde 08:30 en ganadoras y perdedoras comunes). Dentro de las
altas de A, los tiempos de G y P son próximos. Las pérdidas adicionales
muestran stops más cortos en la mediana. En B son frecuentes objetivos
distantes que dejan un RR teórico alto y poca excursión favorable relativa.
En las perdedoras la mediana de MFE/RR fue 10,74 % en A y 9,75 % en B.
Al tocar el SL, el MAE de 1 R es mecánico.
La distancia al TP no identifica cuánto se había consumido antes de la señal.
En A, 11 de 15 altas ganadoras tenían RR inferior a uno. Las ganancias
sumaron 12,579176 R frente a 13 R de pérdidas. Estos resultados posteriores
sirven para describir la trayectoria, nunca para decidir en esa apertura.

La edad del pivote es señal menos confirmación M5 estricta 1/1, calculada
desde la apertura del extremo más diez minutos según [StrictConfirmedPivots](../../src/backend/MoneyWay.Application/Research/Nasdaq/StrictConfirmedPivots.cs).
Ninguna edad negativa. Cuatro de las 28 altas confirmaron el pivote al mismo
cierre de la señal (25 y 26 de enero de 2022, 19 de mayo de 2023 y 20 de marzo
de 2025). En A dieron +0,934865 R y en B −0,198637 R. Las 24 restantes
dieron −1,355690 y −2,835688 R respectivamente, con una censura en B.
La llegada de la primera protección puede diferir de la confirmación de ese
pivote. Esta clasificación observable no identifica todos los casos T1.

En las mismas 28 altas, 22 SC aportaron +0,348247 R en A y −4,915425 R en B
(una censura). Seis IFVG aportaron −0,769071 y +1,881100 R. Por liquidez
original, en orden Asia High, Asia Low, London High y London Low, hubo
6/6/7/9 aperturas. En A aportaron +0,523/−2,284/+2,302/−0,962 R y en B
−4,127/−1,112/+0,085/+1,692 R. Las composiciones se solapan y las muestras
son pequeñas. El signo varía con la salida. No se ha estimado un filtro.

## El efecto de extender la salida

Se exigieron fecha, paquete, horizonte, clave, reserva, realineación,
dirección, instante y precio de apertura, pivote, stop y riesgo coincidentes.
De las 79 aperturas comunes A/B hay 76 con dos resultados. B conservó
33 de 44 ganadoras de A. De los 43 objetivos más lejanos en pares resueltos,
12 pagaron más, 11 acabaron en SL y 20 mantuvieron el SL. En los otros
33 pares resueltos el precio objetivo coincidió.

| Transición A → B | N | R A | R B | Δ R | Minutos adicionales |
|---|---:|---:|---:|---:|---:|
| Ganancia idéntica | 21 | 11,020269 | 11,020269 | 0 | 0 |
| Ganancia ampliada | 12 | 9,369752 | 20,859740 | +11,489988 | 249 |
| Ganancia a pérdida | 11 | 6,940968 | −11 | −17,940968 | 716 |
| Pérdida preservada | 32 | −32 | −32 | 0 | 0 |
| Total | 76 | −4,669011 | −11,119991 | −6,450980 | 965 |

En los once cambios de signo se perdió la ganancia cercana más una unidad
de riesgo por operación. En promedio la MFE pasó de 0,643913 a 1,159604 R
y la MAE de 0,421901 a 1 R. En el total de 76, la MFE media pasó de 0,519909
a 0,745732 R y la MAE de 0,632130 a 0,719357 R. La exposición creció de
2.058 a 3.023 minutos. Mismos inicios y unidad de riesgo, distinta duración.
Hasta la salida de A se comparte el mercado. Para comparar un prefijo
truncado en esa salida solo se acredita la excursión garantizada por A.
[Excursion](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqTargetQuality.cs)
usa barras previas completas y la apertura y el fill conocidos de la última.
No se atribuye orden dentro de la vela ni se toma el extremo posterior como alcanzable.

**Censuras.** El 13-07-2022 y el 19-06-2025 las tres variantes se quedaron
sin desenlace tras 368 y 111 minutos. El 19-02-2024 A cerró +0,405405 R en
28 minutos y B permaneció incompleta tras 160. Δ R N/D. Las tres censuras
aportan 132 minutos de diferencia y las once divergencias otros 399,
que con los 965 anteriores explican los 1.496 minutos adicionales de B.

**Divergencias de elegibilidad.** En 11/900 fechas (1,22 %), A consumió su
objetivo durante la espera y B abrió. Se conservan por separado 8 G y 3 P,
+4,671653 R, expectativa +0,424696 y DD 2 R. Nueve tenían el mismo veto
de espera en V4 y dos requirieron persistencia. Las once fechas se identifican
como «Divergente» en el anexo. Ambas comparaciones con B quedan N/D en ellas.
La conciliación individual de B es −11,119991 + 4,671653 = −6,448338 R.
A retiene su ganancia unilateral de febrero. No se atribuye ninguna de esas
diferencias de observabilidad al TP puro.

## Por qué cambió el signo en 2025

| Año | Cubiertas | V4 R | A R | B R | Ganancia media V4/A/B | Acierto % V4/A/B |
|---|---:|---:|---:|---:|---|---|
| 2022 | 239 | −0,577390 | −0,944229 | −3,643410 | 0,678 / 0,732 / 1,136 | 57,1 / 55,0 / 40,0 |
| 2023 | 176 | −0,763793 | −2,763793 | −0,157508 | 0,247 / 0,247 / 0,549 | 71,4 / 55,6 / 63,6 |
| 2024 | 253 | −3,689931 | −4,675778 | −4,306506 | 0,479 / 0,410 / 0,550 | 52,9 / 56,5 / 53,8 |
| 2025 | 232 | +3,938226 | +4,120195 | +1,659086 | 0,994 / 0,820 / 1,666 | 62,5 / 64,0 / 40,0 |

- En 2022 B tuvo la misma tasa de acierto que en 2025. Diez ganancias de
  1,136 R en promedio no compensaron 15 pérdidas. En 2025 diez ganancias
  de 1,666 R sí las compensaron. En 2023 V4 ganó cinco de siete y aun así
  perdió por el pequeño tamaño de sus ganancias. Ese año concentra 79 de
  las 99 exclusiones M1. En 2024 hubo la mayor cobertura y el saldo de las
  entradas comunes fue negativo en los tres brazos.
- En 2025 los 15 casos comunes a V4 y A rindieron −0,296468 R. V4 sumó
  +4,234694 R en dos fechas vetadas por V5. A añadió +4,416663 R en 11
  recuperadas. B tuvo −1,076335 R en las comunes y +2,735421 R en las
  recuperadas, sin divergencias. Las altas de A de años anteriores sumaron
  +0,148360, −2 y −2,985847 R en 2022, 2023 y 2024 respectivamente.
- En 2025 A y B tuvieron 13 BUY y 13 SELL, 19 SC y 7 IFVG, con 1.064
  y 1.656 minutos de exposición. V4 tuvo 9 BUY y 8 SELL, 10 SC y 7 IFVG,
  con 884 minutos. El RR mediano de B fue 1,308. En 2022 B tuvo un RR
  **medio** mayor (2,902 frente a 2,108), sin mejor resultado. El anexo
  compara las mismas variables en las doce series anuales.
- Sin la mejor ganadora de cada serie, V4 queda en −1,296468 R (25 de abril),
  A en +0,606920 R (15 de enero) y B en −3,717725 R (19 de noviembre).
  Sin las dos mayores quedan −2,717158, −1,125320 y −7,301796 R. Es una
  medida de concentración. Ninguna de esas omisiones se usa para decidir.

Los atributos de entrada se limitan a información disponible al respectivo
corte modelado. Acierto, exposición, extremos y concentración se midieron
después. Esta contabilidad explica el signo. Una causa de mercado persistente
para la diferencia anual sigue sin identificar.

## Reloj y límites históricos

La [guía regional MT5 de OANDA](https://help.oanda.com/bvi/en/faqs/mt5-user-guide-bvi.htm)
documenta cierre diario vinculado a las 17 h del este y servidor +2 estándar
y +3 estacional. [Bogotá](https://www.timeanddate.com/time/change/colombia/bogota)
permaneció en UTC−5. El anexo calcula por año los cambios civiles de
[EE. UU.](https://www.nist.gov/pml/time-and-frequency-division/popular-links/daylight-saving-time-dst)
y del [Reino Unido](https://www.gov.uk/when-do-the-clocks-change). Son
calendarios de referencia. No autentican cada entero exportado por ese
servidor, sus festivos ni la apertura de US100 en una fecha concreta.

| Corte en Bogotá | Nativo si +3 | Nativo si +2 |
|---|---|---|
| Asia 17:00 víspera a 02:00 | 01:00–10:00 | 00:00–09:00 |
| Londres 02:00 a preparación 08:00 | 10:00–16:00 | 09:00–15:00 |
| Ventana 08:30–11:00 | 16:30–19:00 | 15:30–18:00 |
| Último cierre H4 nominal a las 08:00, si existe | 16:00 = 08:00 Bogotá | 12:00 = 05:00 Bogotá |

Con +2 el cierre de las 16:00 nativas sería de las 09:00 Bogotá. Interpretarlo
como +3 lo anticiparía una hora y podría adelantar la disponibilidad de H4,
cambiar los niveles H1 y desplazar cruces, señales y gestión. Los cortes
de Asia y Londres son convenciones de Bogotá. No se mueven por BST. Hay
65 fechas cubiertas con distinto estado estacional británico y estadounidense.

Si se aplicara el calendario estadounidense al servidor, **317 de 900**
fechas caen en hora estándar, con 16/24/27 aperturas V4/A/B. De ellas,
4/7/7 son desde las 10:00 modeladas y se ubicarían desde las 11:00 al
corregir únicamente la etiqueta una hora. Es sensibilidad de coordenadas.
También cambiarían los prefijos. No se sabe qué operaciones existirían
tras reconstruirlos. No se recalculó R con otro reloj.

El [cribado sellado](nasdaq-integrated-v5-exposed-benchmark-v1-scope.json)
da, sobre 1.038 fechas, cero cubiertas a UTC, dos a +2 (1.031 fallos H1
y cinco de alcance H4) y 900 a +3. La alineación H4 exacta a preparación
solo existe con +3 (1.025 fechas, 790 prefijos continuos de 40 h).
El calendario disponible a +3 es compatible con el supuesto ensayado.
Esa cobertura no acredita el reloj físico. **Limitación temporal material
para extrapolar a MT5.** No se demostró una desviación del contrato
contrafactual ni se certificó una serie correcta de offsets por fecha.

## Dictamen y requisitos para Demo 1.1

| Clasificación | Hallazgo |
|---|---|
| Defecto de implementación demostrado | Ninguno nuevo en identidad, exposición, aritmética o censura comprobadas. La interrupción original por divergencia quedó documentada en R2. Los resultados individuales siguen separados. |
| Limitación de datos | Huecos, tres fechas con censura, cotizaciones ejecutables, costes y cronologías de decisión incompletas. |
| Limitación temporal | Reloj condicional y cierre nominal. La disponibilidad efectiva por fecha queda pendiente. |
| Comportamiento estratégico legítimo | Los SL resueltos son pérdidas compatibles con el modelo. El veto B1 y los objetivos tocados durante la espera aplican decisiones congeladas. El resultado posterior no prueba un error. |
| Restricción experimental | H4 contextual, FVG opcional y persistencia conjunta, sin ablaciones adicionales. Sin admisión, señal ni autorización de broker. |
| Evidencia económica desfavorable | Tres expectativas brutas negativas, deterioro pareado y concentración anual. |
| Inconcluso | Rentabilidad independiente o neta, explicación de régimen, efecto aislado de H4, FVG, cada regla de timing y los retornos censurados. |

**Siguiente etapa propuesta, Demo 1.1 incremental en papel**, aislada de la
Demo estable y con acceso MT5 exclusivamente de lectura. Antes de utilizar
un resultado prospectivo se necesitan estos controles.

1. Guardar entero nativo, offset y evidencia fechada, UTC, Bogotá, hora real
   de recepción, secuencia, cierre, versión y hash por evento. Avanzar solo
   con el prefijo recibido y completo. Ante retraso, hueco o contradicción,
   declarar indisponibilidad. Conservar revisiones sin reescribir decisiones.
2. Registrar en cada transición perfiles H4, referencia y cruce, reemplazos,
   disparador, FVG de continuación o ausencia, primera señal sin SL, pivote,
   llegada, pullback, realineación, veto y reserva. Mantener identidades
   por versión, sesión, brazo y posición. Comparar A/B solo si son elegibles
   y coincidentes. Guardar campos divergentes y ambas trayectorias.
3. Capturar Bid/Ask observados con antigüedad, secuencia y spread a reserva,
   activación y salida. Congelar antes de observar el modelo de fill,
   latencia, lado ejecutable, saltos, deslizamiento y colisiones. Sin
   cotización válida o sin orden temporal demostrable, marcar N/D. Registrar
   comisiones, conversión y tamaño para NetR sin duplicar el spread.
4. Ledger idempotente de eventos y transiciones de posición simulada con
   SL y TP asociados desde la apertura. Separar rechazo, abierta, cerrada,
   ambigua e incompleta. Evitar dobles reservas o fills, y conservar el
   riesgo inicial, excursiones y resultados por brazo. Sin canal de órdenes.
5. Persistir cursor y estado de forma atómica. Tras interrupción verificar
   hashes y reconstruir desde el último punto conciliado. Bloquear avances
   si hay exposición incierta. Vigilar frescura, deriva de reloj, cobertura,
   retraso, disco y memoria. Retener evidencias por contenido, segmentos
   comprimidos e índices de referencia. Evitar instantáneas completas por
   minuto. Preservar los tramos necesarios para reconstruir cada decisión.

## Reproducción y alcance de la validación

Desde la raíz con Python 3.13, sin paquetes externos, el [lector](../../tools/research/audit_nasdaq_v5_attribution.py)
emite el anexo UTF-8 LF por stdout. Requiere el directorio de resultados
R2 local autorizado. Las [pruebas sintéticas](../../tests/tools/test_nasdaq_v5_attribution.py)
se ejecutan sin datos.

```powershell
python -B -m unittest discover -s tests/tools -p test_nasdaq_v5_attribution.py -v
python -B tools/research/audit_nasdaq_v5_attribution.py
```

Directorio `C:/MoneyWay/session/nasdaq-v5-exposed-benchmark-v1-r2-80d46c836dfc/results`.
Las filas del anexo se enlazan por fecha, brazo y ventana a
`summary/benchmark.json → reports[0].arms[].report.ledger` y a
`<cohorte>/pass-{1,2}/session-AAAA-MM-DD.json → payload.rows[0:3]`.
La fecha y el brazo identifican una única posición. Allí constan la clave,
el paquete, la realineación, el bracket, el pivote y el cierre de evidencia.

| Evidencia | SHA-256 |
|---|---|
| Benchmark original | `19232458ddf68bb69c6f7ffb8bc27ab66d7964d244628a8186f73f0c488e278e` |
| Revisión R2 | `f998756cfd9237c3a2da0c23500990f94871318eff3831072ac4e5c8a152456e` |
| Congelación V5 | `6cc2744dad2a32a007ed7b37d15d2ba893b939dd9c47e6eab0da71dac6faad77` |
| Concatenación cronológica de 95 archivos diarios con apertura, por pasada | `cffa0af3b34d1e9c6b8e451f2bed11865cb9ede9585145460335764fc09ff1f0` |
| Anexo generado | `364da8f051ea1e9327da6f64f3cf2119c7fa16754e0e28dd7991e192a76de069` |

Se contrastaron las 5 adiciones y 26 dependencias del freeze, los tres
calendarios pareados de 1.043 filas, los archivos diarios de las 95 fechas
con apertura entre pasadas, la identidad, los tiempos, los retornos, la
exposición y el DD de cada brazo. Pasaron ocho pruebas sintéticas y se
reprodujo el anexo byte a byte. No se reejecutó el motor. No se
consultaron históricos independientes ni poblaciones protegidas. Se
conservan los saldos originales. Sin optimización ni despliegue.
