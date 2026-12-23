# Nasdaq · Break Even estructural y gestión de objetivos sucesivos V1

`EXP-NQ-STRUCTURAL-BREAK-EVEN-MULTI-OBJECTIVE-V1` · 23 de diciembre de 2026
· investigación MoneyWay · `candidate` · Development.

**Recomendación para Integrated V5**. Conservar TP-A y TP-B estáticos
emparejados, sin traslado automático del SL. La protección al acreditar TP-A
mantuvo las seis ganadoras de TP-B y dejó intactas las dos pérdidas.
El único cambio fue resolver el 25 de agosto a precio de entrada y acortar
la exposición en 312 minutos. En ocho pares resueltos el cambio fue 0 R.
El único ahorro de 1 R por liquidez de sesión pertenece a otro TP final
y a una sola fecha. No justifica extender sistemáticamente el objetivo.

## Autoridad y contrato

La [especificación auditada](../strategies/nasdaq/strategy-specification.md)
se revisó completa antes de fijar el [protocolo](nasdaq-structural-break-even-multi-objective-trade-management-v1-protocol.md).
La coincidencia con una simulación acredita comportamiento del software.
La atribución al mentor se limita al alcance revisado por personas.

| Concepto | Autoridad | Aplicación en este estudio |
|---|---|---|
| Extremos de mecha de Asia y Londres, primer contacto favorable, SL a entrada | `confirmed`, §§7–8 y 16, vídeo 3 aprox. 13:20–13:35 | BUY hacia los máximos, SELL hacia los mínimos. Contacto exacto inclusivo sin buffer. El cierre M1 limita la disponibilidad de la evidencia. La regla humana no exige esperar un cierre. |
| Extremos al mismo precio | `context_specific`, §§16–17 | Un único TP final. Sin tramo intermedio. |
| Continuar al segundo precio en el caso distinto | `unresolved` como mandato universal | B0 y B son una realización `candidate` del escenario. La fuente permite proteger al tocar el primero, pero deja abierta la gestión posterior. |
| Swing posterior, asegurar 1:1, relevancia final y costes | `unresolved` en lo que excede §§14–17 y ADR 0026 | Asegurar 1:1 es un evento separado. No elegir el primer swing, añadir ticks ni optimizar un umbral de R. |
| TP-A M5 como protección hacia TP-B | `candidate`, hipótesis experimental derivada de investigación | C2 al cierre observable. C1 delimita lo que podría identificarse con contacto ordenado. No hay confirmación humana de esta sustitución. |
| Continuación posterior | Solo diagnóstico | D observa el gemelo estático sin afectar gestión. |

Los límites de adquisición de §§6 y 11 se conservan separados del horizonte
de la posición. Se mantienen la trazabilidad, restricciones de riesgo y
ausencia de reentrada de §§18–25 y los contratos de ADR 0003–0005, 0025–0032.
El estudio no define fills de broker, universalidad del objetivo, política
de costes ni autorización de estrategia.

## Diseño y reproducción de los controles

Base `8636485d3690c716160abc4702e48795073266e2`. Cinco paquetes Development
US100 OANDA Demo, 75 fechas, 152 candidatos. Reloj nativo UTC+3 nominal.
La evidencia es condicional y no acredita recepción real de cotizaciones.
Horas de tablas en Bogotá, timestamps de artefactos en UTC. Se preservan
[08:30,11:00) auditada y [08:30,11:30) experimental. La discrepancia
permanece abierta. El horizonte de cada operación es el de V4.

Primero se reprodujeron el inventario y las métricas de
[calidad de objetivos](nasdaq-structural-target-quality-entry-economics-v1.md)
con los dos hashes fijados. A1, A2 y A3 coinciden con TP-A, TP-B y TP-C
de esa ejecución, incluida la posición abierta al corte. La rama de
gestión reconstruye la apertura sin desenlace. Cada control se compara
también con `NasdaqResearchTradeSimulation.ResolveOutcome`. El SL y la
distancia original a la entrada permanecen inmutables al computar R.

Se cruzaron dos ventanas, dos objetivos de sesión y diez combinaciones
de timing y SC por objetivo. Cada una mantiene siete brazos. Hay 280
resúmenes y 21.000 combinaciones fecha y brazo. Las 1.932 trayectorias
con apertura incluyen controles y repeticiones de fechas. La comparación
aislada usa la reserva congelada. La comparación de lifecycle reconstruye
la selección mediante `CompareQuality` y `NasdaqTargetLifecycle`, reproduce
V4 con sus prefijos donde existe realineación y conserva los bloqueos
previos sellados donde no se alcanzó esa decisión. Compara íntegramente
el resultado previo y exige igualdad serializada de ambas gestiones en
los 3.000 contextos diarios. No vuelve a competir por la reserva al salir.

### Reglas de salida

- B0 y B requieren los dos extremos disponibles, intactos, distintos y
  favorables, con identidad del primero igual a TP-C y vigencia al abrir.
  Ambos mantienen como final el segundo. B permite BE. Sin par, ambos
  conservan el estático A3. Comparar B con A3 mezclaría dos intervenciones.
- C1 y C2 mantienen TP-B. TP-A debe estar intacto y estrictamente entre
  entrada y final. Se preservan referencia, precio y corte, además del
  veto de consumo durante la espera. Igualdad o inaplicabilidad conserva A2.
- En B y C2 se comprueba primero el bracket vigente. Un gap adverso sale
  al precio de apertura, una apertura favorable ejecutable al TP. Si ambos
  límites intraminuto son alcanzables sin orden conocido queda irresuelto.
  Solo si la posición sobrevive se decide al primer cierre M1 que acredita
  el contacto. Efecto desde la apertura siguiente en la misma frontera
  nominal, sin esperar otra vela cerrada. Nunca se aplica al pasado.
  Una apertura adversa tras proteger puede producir pérdida.
- C1 acota la hipótesis de contacto inmediato sin fabricar ticks. Si el
  primer minuto admite una vuelta material a entrada se conserva el
  conflicto de orden o la ausencia de ejecución intrabar demostrable.
  En ausencia de conflicto utiliza el primer efecto comprobable de C2.
  Es un diagnóstico de identificabilidad y no una serie de fills intrabar.
- El corte AsOfUtc exige cobertura continua M1 cerrada y disponible.
  Duplicado, hueco o retraso detiene la trayectoria. Una incompleta (I)
  o irresuelta (U) carece de R. En el JSON `economics.incomplete` incluye
  ambas y `incomplete` y `ambiguous` las separan. Un stop protegido
  con fill igual a entrada conserva la causa StopLoss y clasifica como
  BE bruto. Faltan bid/ask contemporáneos, latencia, costes y garantía de
  ejecución. NetR permanece N/D.

## Principal · P1-T1, objetivo B, SC B1 y B2 separados

En cada combinación principal se conservaron 13 reservas, 9 operaciones
de 75 fechas (12 %), 66 fechas sin entrada y las 152 claves. Cero pérdidas
o altas de entradas, cero reentradas. Las dos políticas SC y ambas ventanas
coinciden en fechas de apertura y economía. No se suman entre sí.
G/P/BE son ganadoras, pérdidas y ceros brutos. E es la media por resuelta.
DD es el máximo descenso acumulado de R cerrado, sin marcar posiciones
abiertas a mercado. Minutos hasta la evidencia de salida o censura.

| Brazo | G/P/BE | I/U | R realizado | E | R/75 | PF | DD | Min | Δ R en pares comunes |
|---|---|---|---:|---:|---:|---:|---:|---:|---|
| A1 TP-A | 7/2/0 | 0/0 | 3,003433 | 0,333715 | 0,040046 | 2,502 | 1 | 16,78 | Control |
| A2 TP-B | 6/2/0 | 1/0 | 6,698221 | 0,837278 | 0,089310 | 4,349 | 1 | 56,44 | +4,161058 vs A1 (8) por extensión |
| A3 TP-C | 1/4/0 | 4/0 | −3,527397 | −0,705479 | −0,047032 | 0,118 | 4 | 183,89 | Control |
| B0 segundo estático | 0/5/0 | 4/0 | −5 | −1 | −0,066667 | 0 | 5 | 184,78 | Control de B |
| B sesión | 0/4/1 | 4/0 | −4 | −0,8 | −0,053333 | 0 | 4 | 184,11 | +1 vs B0 (5) |
| C1 contacto | 4/2/1 | 0/2 | 3,381687 | 0,483098 | 0,045089 | 2,691 | 1 | 19,56 | 0 vs A2 (6) |
| C2 cierre M1 | 6/2/1 | 0/0 | 6,698221 | 0,744247 | 0,089310 | 4,349 | 1 | 21,78 | 0 vs A2 (8) |

| Brazo | Mediana R | Media G | Media P | RR inicial medio al fill | Elegibles / contactos / activaciones / TP tras activar | Minutos medios entrada → activación / activación → salida |
|---|---:|---:|---:|---:|---|---|
| A1 | 0,417683 | 0,714776 | −1 | 0,824657 | — | — |
| A2 | 0,566607 | 1,449703 | −1 | 1,960558 | — | — |
| A3 | −1 | 0,472603 | −1 | 4,758305 | — | — |
| B0 | −1 | N/D | −1 | 5,513172 | 5 / — | — |
| B | −1 | N/D | −1 | 5,513172 | 5 / 1 / 1 / 0 | 5 / 2 |
| C1 | 0,439726 | 1,345422 | −1 | 1,960558 | 6 / 5 / 3 / 2 | 20,67 / 8,33 |
| C2 | 0,477727 | 1,449703 | −1 | 1,960558 | 6 / 5 / 4 / 3 | 15,75 / 11,25 |

Los RR medianos previstos de A1 y A2 fueron 0,606522 y 1,554152.
Tras la apertura diferida las medianas son 0,466270 y 1,664783.

- **C2**. Tres coincidencias sin etapa intermedia. De las seis elegibles,
  cuatro ganaron, una perdió y otra salió a entrada. Se conservan +8,698221 R
  favorables en las seis ganadoras originales, sacrificio 0 R, 0/6 cierres
  prematuros y 0/2 pérdidas evitadas. Ningún TP o SL original posterior
  demostrado tras el BE. El contrafactual sigue censurado. Una resolución
  adicional sin cambio del R emparejado reduce E por cambiar el denominador.
  La reducción media de 34,67 minutos depende por completo de un caso.
- **C1**. Gana una resolución y pierde dos. Se conservan +5,381687 R
  favorables demostrables. Los +3,316533 R restantes del control están en
  casos irresueltos. No es posible afirmar que se pierden o se conservan.
  Cero sacrificios o pérdidas evitadas demostrados. La exposición baja
  36,89 minutos en promedio incluyendo el corte al llegar a un conflicto.
- **B**. Cuatro fechas sin par. Restringiendo a las cinco elegibles
  (5/75 fechas), B0 pierde dos y deja tres incompletas, −2 R, E −1,
  DD 2 y 239,8 min. B pierde una, resuelve otra a entrada y deja tres
  incompletas, −1 R, E −0,5, DD 1 y 238,6 min. PF 0 en ambos. Ahorro de
  1 R en dos pares resueltos, ninguna ganadora del control disponible
  para medir tasa de sacrificio. El gemelo estático llega al SL una vez
  tras la protección y nunca al TP. La diferencia media sobre nueve fechas
  es −0,67 minutos. El ahorro no ocurre en ninguna pérdida original de A2.

## Nueve cronologías de 2026

Señal y reserva un minuto antes de la apertura. La evidencia del minuto
de apertura está disponible un minuto después. Los tiempos de salida
indican la disponibilidad del M1 que acredita el evento. La rama de
entrada es SC salvo el 11 de agosto (IFVG).

| Fecha | Lado / apertura | Entrada / SL | TP-A / R | TP-B / R | TP-C / R | Activación C2 → fin / R |
|---|---|---|---|---|---|---|
| 22 jul | SELL 09:43 | 29041,7 / 29102,6 | 28995,8 / −1 | 28803,4 / −1 | 28803,4 / −1 | Sin contacto → 10:01 / −1 |
| 11 ago | BUY 09:48 | 29675,8 / 29643,0 | 29689,5 / 0,417683 | 29697,3 / 0,655488 | 29791,7 / −1 | TP en minuto de contacto → 09:52 / 0,655488 |
| 12 ago | SELL 10:12 | 29776,3 / 29841,4 | 29752,3 / 0,368664 | 29745,2 / 0,477727 | 29640,7 / I | 10:33 → 10:34 / 0,477727 |
| 25 ago | BUY 09:53 | 29187,3 / 29136,9 | 29210,8 / 0,466270 | 29357,1 / I | 29359,3 / I | 10:29 → 10:48 / 0 |
| 31 ago | BUY 09:56 | 29364,3 / 29335,9 | 29386,1 / 0,767606 | 29386,1 / 0,767606 | 29486,5 / −1 | Coinciden → 09:58 / 0,767606 |
| 18 sep | BUY 10:01 | 29500,4 / 29447,3 | 29588,8 / −1 | 29588,8 / −1 | 29710,5 / −1 | Coinciden → 11:00 / −1 |
| 02 oct | SELL 09:52 | 30990,0 / 31049,3 | 30966,1 / 0,403035 | 30832,2 / 2,661046 | 30642,6 / I | 09:53 → 10:13 / 2,661046 |
| 07 oct | BUY 09:16 | 30994,4 / 30976,6 | 31032,5 / 2,140449 | 31060,2 / 3,696629 | 31266,6 / I | 09:21 → 09:26 / 3,696629 |
| 21 oct | BUY 08:58 | 29727,5 / 29654,5 | 29759,6 / 0,439726 | 29759,6 / 0,439726 | 29762,0 / 0,472603 | Coinciden → 09:03 / 0,439726 |

- **22 jul y 18 sep**. La mínima del primero fue 29016,7 hasta el M1
  del SL y la máxima del segundo 29513,9. No alcanzaron TP-A ni un par
  de sesión aplicable. El segundo tampoco tenía dos TP M5 distintos.
- **11 ago**. El M1 de 09:51 abre en 29674,0, mínimo 29670,4 y máximo
  29697,3, justo TP-B. C2 acredita el TP vigente sin activar. C1 no puede
  ordenar un posible retorno entre ambos objetivos. A3 pierde a las 10:08.
- **12 ago**. Primer contacto en [10:32,10:33). En el siguiente M1 la
  máxima 29759,3 queda por debajo de entrada y el mínimo alcanza el TP.
  En B faltó contacto con London Low para continuar a Asia Low 29538,8.
- **25 ago**. Contacto en [10:28,10:29), máximo 29218,8. La protección
  rige desde 10:29. El M1 de 10:47 abre a 29192,7 y baja a 29180,5,
  acreditando el cruce de 29187,3 sin gap adverso. C1 y C2 realizan
  cero bruto. El control sigue abierto a las 16:00, con 367 minutos
  expuestos frente a 55. No se imputa ninguna pérdida evitada.
- **31 ago**. El mismo precio M5 cierra ambas ramas. El par de sesión
  London High → Asia High 29492,6 no alcanza el primero antes del SL
  de las 11:02.
- **02 oct**. El M1 de entrada marca 30991,6 y 30958,9. No se sabe si
  el retroceso ocurrió después del contacto con 30966,1. C1 irresuelto.
  C2 protege desde 09:53. La máxima de los minutos siguientes hasta el
  TP fue 30977,9, por debajo de 30990,0. Se conserva la ganancia. El par
  London Low → Asia Low 30546,9 no activa.
- **07 oct**. Contacto en [09:20,09:21), mínimo 31022,4. Desde el
  efecto del ajuste la mínima hasta el TP es 31036,7, superior a
  30994,4. Las dos hipótesis conservan el TP. El par London High →
  Asia High 31305,1 queda sin contacto.
- **21 oct**. Los dos TP M5 coinciden. En B el contacto de London High
  en [09:02,09:03) activa la protección a las 09:03 hacia Asia High
  29852,3. El M1 que cierra a las 09:05 abre en 29767,4 y baja a
  29721,2. B sale a 29727,5. B0 pierde a las 09:11. El A3 estático
  ya había realizado +0,472603 R a las 09:03. Es el único ejemplo de
  ventaja frente a B0 y concentra todo el delta de B.

### D · Diagnóstico posterior al contacto

Recorrido de A2 desde el M1 siguiente hasta su propia terminación.
Se cuentan extensiones favorables M1 y cuerpos opuestos como descriptores
del impulso y del retroceso. En el minuto terminal se limita la excursión
al tramo probado por apertura y fill. No se identifica cada cuerpo opuesto
con un pullback estratégico. La protección observada M5 nunca cambia la
simulación. No se extrapolan pivotes después del inventario.

| Fecha | Nuevos extremos / cuerpos opuestos | Retorno a entrada | Confirmaciones M5 posteriores |
|---|---|---|---|
| 11 ago | 0 / 0 | Sin tramo posterior | TP en el mismo minuto |
| 12 ago | 1 / 0 | Sin retorno | Sin otro cierre M5 utilizable |
| 25 ago | 5 / 162 | 10:48 | HH a las 10:40 con protección 29136,9. Cambio a 29209,2 a las 11:20 solo en la ventana extendida |
| 02 oct | 14 / 5 | Sin retorno posterior | Sin nuevo LL confirmado hasta 10:10 |
| 07 oct | 5 / 2 | Sin retorno | Sin nuevo HH confirmado hasta 09:25 |

El 25 de agosto el gemelo estático sigue hasta las 16:00. M5 se observa
hasta 10:55 o 11:25 respectivamente. El cambio de las 11:20 es posterior
a la salida protegida. Ni ese pivote ni los extremos posteriores son
entradas de la decisión.

## Robustez y atribución

| Brazo | Julio (21) | Agosto (21) | Septiembre (11) | Octubre (22) | BUY / SELL | SC / IFVG |
|---|---:|---:|---:|---:|---|---|
| A1 | −1 | 2,020222 | −1 | 2,983211 | 3,231734 / −0,228301 | 2,585750 / 0,417683 |
| A2 y C2 | −1 | 1,900820 | −1 | 6,797401 | 4,559449 / 2,138772 | 6,042733 / 0,655488 |
| B | −1 | −2 | −1 | 0 | −3 / −1 | −3 / −1 |
| C1 | −1 | 1,245332 | −1 | 4,136355 | 3,903961 / −0,522273 | 3,381687 / N/D |

Suma realizada por grupo. Una entrada en julio, cuatro en agosto, una en
septiembre y tres en octubre. Seis BUY y tres SELL, ocho SC y un IFVG.
El único IFVG queda irresuelto en C1. Las siguientes cifras son R totales.
LOO retira una fecha completa cada vez. Las dos últimas columnas descuentan
un coste hipotético fijo por resuelta, incluido el BE bruto.

| Brazo | LOO mínimo a máximo | Sin 2 y 7 oct | 0,05 R | 0,10 R |
|---|---|---:|---:|---:|
| A1 | 0,862983 a 4,003433 | 0,459948 | 2,553433 | 2,103433 |
| A2 | 3,001592 a 7,698221 | 0,340546 | 6,298221 | 5,898221 |
| A3 | −4 a −2,527397 | −3,527397 | −3,777397 | −4,027397 |
| B0 | −5 a −4 | −5 | −5,25 | −5,50 |
| B | −4 a −3 | −4 | −4,25 | −4,50 |
| C1 | −0,314942 a 4,381687 | −0,314942 | 3,031687 | 2,681687 |
| C2 | 3,001592 a 7,698221 | 0,340546 | 6,248221 | 5,798221 |

El 2 y 7 de octubre aportan +6,357675 R, el 94,92 % del saldo realizado
de A2 y C2. Sin ambos, 0,10 R por resuelta llevaría C2 a −0,359454 R.
En los ocho pares comunes de C2 y A2, con el mismo coste por resuelta,
el delta permanece en cero. La diferencia de costes totales corresponde
a la resolución adicional. La censura del control impide comparar el
coste económico completo de esa posición.

### Controles de atribución

Las dos ventanas coinciden en economía en cada contexto, aunque se
mantienen independientes. En la tabla cada fila muestra entradas y R
bruto de cuatro ramas. La columna B usa el segundo objetivo de sesión.

| Objetivo | SC | Timing | n | A1 | A2 y C2 | C1 | B |
|---|---|---|---:|---:|---:|---:|---:|
| A | original | V4 | 4 | 1,979031 | 4,346104 | 1,685058 | −1 |
| A | original, B1, B2 | P0-T0 o P1-T0 | 5 | 2,599321 | 5,769292 | 3,108247 | −1 |
| A | original, B1, B2 | P1-T1 | 5 | 4,119480 | 8,042733 | 5,381687 | −1 |
| B | original | V4 | 5 | 0,979031 | 3,346104 | 0,685058 | −2 |
| B | original | P0-T0 | 10 | 2,599997 | 5,075222 | 1,758689 | −5 |
| B | original | P1-T0 | 10 | 2,133716 | 5,075222 | 1,758689 | −5 |
| B | original | P1-T1 | 10 | 3,653875 | 7,348663 | 4,032130 | −5 |
| B | B1, B2 | P0-T0 | 9 | 1,949555 | 4,424780 | 1,108247 | −4 |
| B | B1, B2 | P1-T0 | 9 | 1,483273 | 4,424780 | 1,108247 | −4 |
| B | B1, B2 | P1-T1 | 9 | 3,003433 | 6,698221 | 3,381687 | −4 |

En los 40 contextos C1 y C2 tienen delta emparejado 0 frente a A2.
En 18 contextos C2 añade la misma resolución del 25 de agosto.
B obtiene +1 R frente a B0 siempre por el 21 de octubre. Estas
repeticiones no aportan independencia estadística. El JSON conserva
los denominadores, pérdidas de resolución y exclusiones por separado.

## Decisión y manifiesto candidato para Nasdaq Integrated V5 Experimental Causal Lifecycle

| Hipótesis | Clasificación | Uso propuesto |
|---|---|---|
| A1 y A2 | `RecommendedExperimentalIntegration` | Control TP-A y extensión TP-B, ambas estáticas. Diferencia de completitud y concentración explícitas |
| A3 y B0 | `DiagnosticOnly` | Controles de atribución. No imponer salida sistemática en el extremo de sesión |
| B | `InsufficientEvidence` | Solo una activación y ninguna ganadora del control. Mantener el concepto auditado separado de la hipótesis del segundo TP |
| C1 | `DiagnosticOnly` | El uso de fills intrabar retrospectivos sería `RejectedByCausalSafety`. Conservar las dos incógnitas |
| C2 | `InsufficientEvidence` | Mejora la completitud de un caso. Sin pérdidas evitadas ni ventaja emparejada. No incorporar el movimiento del SL |
| Coincidencia o ausencia de nivel intermedio compatible | `NotApplicable` | Preservar la rama estática correspondiente |
| D | `DiagnosticOnly` | Sin trailing, parciales, filtros o nuevas decisiones |

**Manifiesto propuesto para autorización separada**. Mantener las interfaces
y los contratos de los artefactos sellados de esta cadena.

| Componente | Candidato | Control o condición de atribución |
|---|---|---|
| Datos y tiempo | Prefijos AsOfUtc, identidad de paquete, cobertura H4/H1/M5/M1 y corte propio de gestión | V4 congelado. Conservar ambas ventanas y separar evidencia condicional de admisión canónica |
| Contexto y liquidez | H4 contextual, perfiles y contradicciones visibles, extremos H1, cruce M1 demostrado, ancla vigente | Sin filtro H4 obligatorio. Objetivo de sesión B principal y A diferenciado. Mantener su consumo y vetos independientes del TP |
| Confirmación | Memoria M5, IFVG independiente, SC B1 por origen y vigencia, arbitraje por identidad | B2 y SC original separados. No adjudicar conflictos sin evidencia |
| Continuación y entrada | FVG opcional según el contrato previo, pullback y primera realineación M1 ejecutable, persistencia P1-T1 | P1-T0 y P0-T0, equivalencia documentada P0-T1. Sin extender el setup con futuro |
| Reserva y protección | Una reserva, sin reentrada, apertura diferida, SL-A contextual M5 HL/LH obligatorio | Mismos IDs, corte, dirección, SL, veto de espera y denominador R en las dos ramas |
| Salida y auditoría | TP-A cercano y TP-B de extensión HH/LL estáticos | Congelar objetivo antes del fill. Sin BE, parciales, trailing ni filtro de RR. TP-E solo diagnóstico. Conservar censura e incertidumbre |
| Evaluación | Desglose por componente y comparación pareada, resultados por fecha y por resuelta, concentración y costes | Congelación previa a evaluación independiente con autorización propia. No trasladar automáticamente el permiso económico de V4 |

No hay evidencia para promover la estrategia ni para afirmar rentabilidad
independiente. Se cierra esta optimización sobre Development. La propuesta
no implementa V5 ni condiciona su construcción a nuevas sesiones.

## Artefactos y verificación

| Archivo | SHA-256 UTF-8 LF |
|---|---|
| [Protocolo previo](nasdaq-structural-break-even-multi-objective-trade-management-v1-protocol.md) | `bcfe7a9f175612cf3c1dbd49ea666ee8a677a543fa716fe2ae1176f08eaa1cc1` |
| [Fechas y cronologías](nasdaq-structural-break-even-multi-objective-trade-management-v1.ndjson) | `0038794b084397ae9894bd02cc4b0f949bccc170d314adbe5993970de029a495` |
| [Métricas](nasdaq-structural-break-even-multi-objective-trade-management-v1-metrics.json) | `fba87d8ec7b003a686ff84a7560f90435e8955906db940758dbafe0745c8bf6f` |

El NDJSON enlaza fecha, paquete y horizonte. Dentro de
`windows[].management[].outputs[]`, timing y SC determinan la reserva o el
bloqueo. `study` conserva identidad, trigger, intento y comparaciones.
Cada `path` registra referencia, intervalo de contacto, OHLC, disponibilidad,
decisión, efecto, salida, SL activo, riesgo y minutos. `continuation` es D.
Las claves y el corte remiten al inventario anterior sellado. La métrica
`pairedDeltaR` exige dos R observados. `afterProtectedExit` describe solo
el control contrafactual. Los arrays de sensibilidad no alimentan señales.

[Resolución](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqStructuralBreakEven.cs),
[gestión y diagnóstico](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqBreakEvenStudy.cs),
[pruebas unitarias](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqStructuralBreakEvenTests.cs),
[comparación histórica](../../tests/integration/MoneyWay.IntegrationTests/NasdaqStructuralBreakEvenDevelopmentTests.cs) y
[agregación](../../tests/integration/MoneyWay.IntegrationTests/NasdaqBreakEvenEconomicsTests.cs).

.NET 10, `DOTNET_PROCESSOR_COUNT=1`, `DOTNET_CLI_USE_MSBUILD_SERVER=0`,
`MONEYWAY_BINDING_DEVELOPMENT_ROOT` en la raíz local de los cinco paquetes
Development y `MONEYWAY_STUDY_PROTOCOL` en el
[inventario](nasdaq-integrated-development-v1.json). Verificar sin variables
de exportación. `MONEYWAY_BE_EXPORT=1` solo crea archivos inexistentes en
la generación inicial. Ejecutar en serie.

```powershell
dotnet restore MoneyWay.sln --disable-parallel -m:1 --tl:off
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false --tl:off
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --filter "FullyQualifiedName~NasdaqStructuralBreakEvenTests"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter "FullyQualifiedName~TargetQualityDevelopmentComparison"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter "FullyQualifiedName~StructuralBreakEvenDevelopmentComparison"
dotnet test MoneyWay.sln --no-build -m:1 --tl:off
```

La compilación final pasó sin errores ni advertencias. Pasaron las 200
pruebas focalizadas. Dos procesos separados generaron idénticos hashes
de cronologías y métricas. Un recálculo adicional en lectura contrastó las
1.932 trayectorias contra M1 de los cinco paquetes, los tres controles
contra los resultados anteriores y los 280 agregados de R y deltas.
La regresión completa aprobó 5.122 pruebas (228 dominio, 3.605 aplicación,
1.244 integración y 45 backtesting), sin fallos. Hubo 17 omisiones
condicionadas de integración por requisitos de material local, PostgreSQL
de prueba o ejecución optativa del estudio previo. No se cuentan como
pruebas aprobadas. En 218 muestras periódicas de la validación, los
mínimos fueron 23,896 GiB libres, 3.489 MiB de RAM disponible y
9,459 GiB de margen de compromiso.
