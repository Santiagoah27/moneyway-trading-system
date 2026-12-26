# E/F/G · evaluación económica sobre P1

**Decisión del estudio, 26 de diciembre de 2026**. Conservar el control
para futuras comparaciones. Ninguna variante nueva justifica cambiar la
entrada, el stop inicial ni la gestión. P1 contiene 583 sesiones ya
expuestas, con cobertura condicional nominal +3. Las dos ventanas
comparten datos. Los resultados son brutos, con una unidad de riesgo
inicial por posición y sin ejecución acreditada. No se ajustó el protocolo
con los resultados de estas pasadas.

[Reglas y cortes](protocol.md) · [lectura de campos y referencias](interpretation.md)
· [atribución previa](phase-1.md) · [prueba de comportamiento](development.md)
· [custodia](custody.md) · [reproducción sellada](p1-reproduction.json)

## 1. Diferencia entre V4 y V5

A las 11:00 hay 40 aperturas V4 y 63 V5 TP-B. Las 36 compartidas
conservan hora, dirección, precio y SL. Se añaden 27 y se retiran cuatro.
El incremento neto es 23. Los brazos F y G parten de reservas ya abiertas.
No vuelven a adjudicar el slot a otra señal.

| Mecanismo | Sesiones | Resultado V4 en R | Resultado B en R | Contribución al cambio |
|---|---:|---:|---:|---:|
| Misma geometría | 23 | +1,720943 | +1,720943 | 0 en 21 pares resueltos |
| Solo cambia TP | 13 | −2,608390 | −10,307875 | −7,699485 |
| Persistencia, con entrada en ambos TP | 19 | N/D | −4,003519 | −4,003519 |
| Persistencia y TP cercano consumido | 2 | N/D | +3,102375 | +3,102375 |
| Solo TP cercano consumido | 6 | N/D | +1,190235 | +1,190235 |
| Cancelación del origen SC | 4 | +2,234694 | N/D | −2,234694 |
| **Suma conocida** | **67** | **+1,347247** | **−8,297841** | **−9,645088** |

En las trece entradas que cambiaron de objetivo, seis siguen perdiendo,
dos extienden una ganancia y cinco pasan de TP a SL. Las otras dos de las
siete conversiones A→B proceden de altas por persistencia. El cambio de TP
en las trece comunes explica el 79,83 % de la caída total. Las 27 altas
aportan +0,289090 R en conjunto con doce ganadoras y quince perdedoras.
El veto de origen elimina tres pérdidas y una ganadora de +5,234694 R
del 25 de abril de 2025. En las comunes, B conserva 16 de las 21 ganadoras
de V4. No se equipara una ausencia de entrada a un resultado plano.

A las 11:30 las 37 comunes, 29 altas y cuatro bajas producen un incremento
neto de 25. Las 29 altas aportan −1,710910 R. Las diferencias de TP entre
comunes y las bajas conservan su contribución. Ver [fechas](attribution.tsv)
y [resumen por mecanismo](mechanisms.tsv).

### Qué cambia la selección

Se contrastaron los relojes con el mismo objetivo de sesión, adquisición
y regla de reserva. Las cifras siguientes explican el recorrido a las
11:00. Ver [registro de las 1.166 combinaciones de día y ventana](p1-ablation.tsv)
y [diferencias entre pasos](p1-steps.tsv).

| Transición | Aperturas | Altas / bajas | Comunes con cambio de entrada o SL | Δ R comunes resueltas | Contribución de altas menos bajas |
|---|---:|---:|---:|---:|---:|
| V4 → persistencia P0T0 y SC-B1, TP-A | 40 → 52 | 16 / 4 | 0 | 0 | −9,171505 |
| Admisión de inicio temprano P1T0 | 52 → 54 | 2 / 0 | 4 | +1,124315 | +1,901471 |
| Disponibilidad conjunta P1T1 | 54 → 55 | 1 / 0 | 1 | +0,135087 | −1,000000 |
| TP-A → TP-B | 55 → 63 | 8 / 0 | 0 | −6,927066 | +4,292610 |
| Sin veto → con veto SC-B1, P1T1 y TP-A fijos | 65 → 55 | 0 / 10 | 0 | 0 | −3,142632 |

La última fila es una comparación paralela. Diez reservas que se abrirían
sin veto incluyen cuatro aperturas de V4 y seis que tampoco abría V4.
Sumarla a la secuencia duplicaría efectos. En la primera fila las 16 altas
aportan −6,936811 R. Los dos pasos de sincronización explican el resto de
las 19 altas de A y las modificaciones de su economía. El paso a B añade
ocho fechas con seis ganancias y dos pérdidas. Su diferencia de −6,927066 R
en 53 pares incluye los cambios de gestión de las altas por persistencia,
además de las trece comunes de V4.

El 18 de marzo de 2022, 11 de octubre de 2022, 17 de junio de 2024 y 19
de mayo de 2025 el inicio temprano adelanta la entrada 9, 6, 10 y 8 minutos.
El 27 de junio y el 9 de octubre de 2025 añade una entrada. El 19 de mayo
de 2023 la igualdad de cierre añade una pérdida. El 20 de marzo de 2025
adelanta dos minutos la apertura ya posible. A las 11:30 aparecen 17 altas
P0T0, dos por inicio temprano, una por igualdad y nueve por TP. El veto
paralelo excluye doce entradas por +4,069640 R conocidos. No se identifica
un cambio en H4, toma, arbitraje, continuación FVG opcional o definición
de PullbackRangeReclaim entre V4 y V5.

## 2. E · precio, oportunidad y causalidad

**E1, DiagnosticOnly.** Se registran 1.342 candidatos y 356 rutas con
corte de análisis M1 hasta las 11:00. A las 11:30 son 1.387 y 385. En
ambas ventanas hay una sola marca correctiva temprana, el mismo SELL del
22 de marzo de 2022. Horas de Bogotá.

| Hora | Evidencia |
|---|---|
| 10:35 | SC procedente de London High, ancla M5 de las 10:25 |
| 10:36 | Comienza el intento correctivo |
| 10:40–10:42 | Mínimo estricto 14.651,4 confirmado a las 10:42 |
| 10:43 | Cierre 14.644,9 bajo el pivote y por encima del borde 14.636,1. Ambos TP locales en 14.586,6 y sin LH protector activo |
| 10:45 | Primera recuperación del rango completo, todavía sin SL |
| 10:50 | Se confirma el LH M5 de 14.660,6 |
| 10:53–10:58 | Nuevo intento y primera señal con la geometría requerida |
| 10:59 | Apertura de control en 14.627,9, riesgo 32,7 puntos. Resultado +1,262997 R |

La marca anticipa dos minutos el primer reclaim y quince la señal
protegida, que pertenece a otro intento. El precio de cierre de las 10:43
no era ejecutable como entrada E1. No existe una pareja elegible para
medir mejora de precio, latencia de apertura, riesgo o recompensa a esa hora.
Sobre las 63 reservas de control la mediana del recorrido favorable previo
desde el cierre del disparador es 22,2 puntos. Los desplazamientos firmados
medianos desde toma y disparador hasta apertura son 16,7 y 11,7 puntos.
Estas distancias no son beneficios recuperables. No se demuestra que la
exigencia de recuperar todo el rango sea la limitación económica material.
Ver [trazas por candidato](p1-candidates.tsv).

**E2, DiagnosticOnly.** El borde del intento confirmado es observable.
La prioridad de órdenes y la condición de ejecución tras un retorno
siguen sin definirse. De las 63 posiciones, 36 tienen contacto interior
y 17 abren en el borde o lo sobrepasan antes del fin de la ventana. Esas
53 incluyen las 33 pérdidas, 18 ganancias y dos censuras. Siete ganadoras
alcanzan TP-B sin retorno y suman +4,421477 R. Otras dos ganadoras
(+1,624108 R) tienen contacto tardío. El 29 de mayo de 2024 el primer
contacto comparte la vela terminal de una ganadora y su orden queda sin
resolver. Con corte 11:30 hay 39 contactos interiores, 18 al abrir, siete
TP directos y dos órdenes intravela inciertos. No hay entrada adicional
ni precio de retest acreditado. Frecuencia, R por sesión y expectativa
de una regla hipotética de ejecución pasiva quedan N/D.

## 3. F · SL inicial y equivalencia de riesgo

**F1, DiagnosticOnly.** A las 11:00 el inventario incluye 542 referencias de
protección. El extremo elegido antecede al ancla en 13 de 63 posiciones,
con ocho ganadoras, cuatro pérdidas y una censura. Diez protecciones ya
están confirmadas al conocerse la toma, 29 al disparador y 34 después
del disparador. Las 13 anteriores al ancla suman +0,955397 R conocidos.
La antigüedad por sí sola no demuestra pérdida de vigencia.

El [inventario](p1-stops.tsv) conserva 455 referencias con cierre adverso
ya observable y 78 que pasan los requisitos adicionales de F. Hay 46
aperturas con una referencia admisible, 13 con varias y cuatro sin
referencias bajo el criterio más estricto de F. El control elige en siete
ocasiones un extremo simultáneamente alto y bajo bajo el perfil 1/1.
En esas siete el control conserva su selección original. F excluye la
dualidad al buscar una alternativa. Las cuatro fechas sin referencia F
son un subconjunto de esas siete. No se anula la reserva ni se simula una
posición sin SL. Ninguno de los SL de control muestra un cierre adverso
anterior a la apertura.

**F2, InsufficientEvidence.** Hay una sustitución entre las 63 aperturas,
la misma en ambas ventanas y TP. SELL IFVG del 26 de mayo de 2025,
entrada 21.188,0 a las 09:37 y objetivo 21.175,2. El LH alternativo de
las 08:45 se confirmó a las 08:55, antes del disparador de las 09:30.
El de control se confirmó a las 09:35.

| Referencia | SL | Riesgo en puntos | Volumen relativo | Puntos ganados | R |
|---|---:|---:|---:|---:|---:|
| Control | 21.219,8 | 31,8 | 1 | +12,8 | +0,402516 |
| F2 | 21.247,7 | 59,7 | 0,532663 | +12,8 | +0,214405 |

El cambio conserva todas las ganadoras y no evita ningún SL. Pierde
0,188110 R con el mismo recorrido en puntos. Un coste constante de un punto
equivaldría a 1/31,8 R o 1/59,7 R por separado. Es una identidad de
escala, sin asumir ese coste real. Un caso no fundamenta una precedencia
nueva entre las dos protecciones.

## 4. G · invalidación durante una posición

**G1.** La pérdida por cierre del extremo SC o la anulación de la inversión
IFVG cuestiona la persistencia de la evidencia de entrada. Se sometió a
contraste como regla de salida independiente de la cancelación previa.
Sobre TP-B se observan 41 disparadores SC y 22 IFVG. Dos SC y siete IFVG
pierden la referencia durante la exposición. Los cinco casos con una
penetración SC por mecha se mantienen como diagnóstico. No hubo huecos M5
observados durante las exposiciones estudiadas.

El cuadro siguiente cubre todos los casos con pérdida de origen del
brazo B a las 11:00. Horas de Bogotá. La pérdida queda disponible al cierre
indicado y se espera una M1 completa. La evidencia de la acción queda
disponible un minuto después de la apertura utilizada. En los ocho cierres
anticipados la latencia mediana de apertura a invalidación es 12,5 minutos.

| Fecha | Origen | Pérdida | Acción G1 | Precio | R de B | R de G1-B | Δ comparable |
|---|---|---|---|---:|---:|---:|---:|
| 18 mar 2022 | IFVG | 10:00 | 10:01 | 14.215,0 | −1 | −0,900344 | +0,099656 |
| 8 jul 2022 | SC | 08:50 | 08:51 | 11.967,5 | −1 | −0,985885 | +0,014115 |
| 13 jul 2022 | SC | 10:45 | 10:46 | 11.683,8 | N/D | −0,492885 | N/D |
| 29 sep 2023 | IFVG | 11:00 | 11:01 | 14.798,4 | +0,246769 | −0,159812 | −0,406580 |
| 19 ago 2024 | IFVG | 08:55 | 08:56 | 19.501,2 | −1 | −0,509018 | +0,490982 |
| 22 oct 2024 | IFVG | 09:55 | 09:56 | 20.365,2 | −1 | −0,639640 | +0,360360 |
| 17 mar 2025 | IFVG | 12:25 | SL previo a la acción | 19.742,5 | −1 | −1 | 0 |
| 19 jun 2025 | IFVG | 11:00 | 11:01 | 21.486,6 | N/D | −0,717241 | N/D |
| 17 oct 2025 | IFVG | 11:05 | 11:06 | 24.762,4 | −1 | −0,787526 | +0,212474 |

El fin de la ventana limita la entrada. La gestión continúa mientras
exista posición y cobertura. En marzo de 2025 el SL ocurre durante la M1
de espera. No se imputa salida anterior a la pérdida. Todas las acciones
terminan la reserva sin reentrada.

- **24 SL comunes**. Se reducen tres pérdidas en +0,604753 R o +31,6
  puntos. Las otras 21 conservan −1 R y ninguna se convierte en plana o
  ganadora. Una sola fecha aporta +0,490982 R del ahorro.
- **Siete conversiones de A ganadora a B perdedora**. Mejora dos en
  +0,572835 R o +51 puntos. El 22 de octubre de 2024 la acción se
  anticipa al TP-A posterior. El 17 de octubre de 2025 ocurre tras el
  contacto con A. Se mantienen íntegras las cinco extensiones favorables.
- **Ganadoras**. Conserva 27 de 28. En septiembre de 2023 convierte una
  ganancia en pérdida y sacrifica 0,406580 R y 34,6 puntos. En TP-A
  pierde dos de 29 ganadoras. Una es la de octubre de 2024, donde TP-A
  alcanzaba +0,468468 R y G1-A sale en −0,639640 R.
- **Tiempo respecto a A**. Siete acciones antes de A o sin contacto
  observado, con +0,558533 R en los cinco pares resueltos de ese grupo.
  Una acción posterior a A aporta +0,212474 R. Las dos salidas con control
  censurado suman −1,210126 R conocidos solo en G1. El delta emparejado
  de esas dos fechas permanece N/D.
- **Sensibilidad al corte**. Hasta las 11:30 se suma el 8 de octubre
  de 2024. La entrada de las 11:17 pierde la referencia a las 11:30 y
  se cierra a las 11:31 en 20.076,3. Cambia +0,636364 por −0,358289 R.
  Esa fecha resta 0,994652 R y cambia el signo del delta emparejado
  de G1-B. Una ampliación de ventana no aporta otra muestra independiente.

**G2, DiagnosticOnly.** Hay pérdida por cierre de una protección nueva
en 17 exposiciones a las 11:00. Incluye once pérdidas, cuatro ganadoras
y dos censuras. En el 9 de agosto de 2022 coincide con la vela terminal.
Se observa en cuatro de los 24 SL comunes, incluido ese choque. A las
11:30 son 18 exposiciones. No se ha definido un cambio estructural
contrario que invalide por sí mismo el escenario. Se conserva como
diagnóstico sin anticipar una salida.
[Inventario de posiciones](p1-positions.tsv) · [cierres](p1-exits.tsv).

## 5. Frecuencia, interacciones y economía

Las siguientes filas comparan el mismo setup, dirección, entrada,
ventana y objetivo. Cada brazo conserva todas las aperturas de su
control, con cero altas, cero bajas y cero perdedoras eliminadas. Los
pares donde el control no se resolvió no aportan delta. Los puntos son
por unidad de instrumento y R emplea riesgo monetario inicial equivalente.

| Brazo | Control | Pares resueltos 11:00 | Mejor / peor | Ganadoras preservadas | Δ puntos | Δ R 11:00 | Δ R 11:30 |
|---|---|---:|---:|---:|---:|---:|---:|
| F2-A | TP-A | 53 | 0 / 1 | 29 de 29 | 0 | −0,188110 | −0,188110 |
| F2-B | TP-B | 61 | 0 / 1 | 28 de 28 | 0 | −0,188110 | −0,188110 |
| G1-A | TP-A | 53 | 3 / 2 | 27 de 29 | −64,5 | −0,909935 | −1,904588 |
| G1-B | TP-B | 61 | 5 / 1 | 27 de 28 | +48,0 | +0,771008 | −0,223645 |
| G1+B1 | B1 | 61 | 3 / 2 | 26 de 27 | −38,5 | −0,441467 | −1,436119 |
| G1+B2 | B2 | 61 | 5 / 1 | 27 de 28 | +48,0 | +0,771008 | −0,223645 |

El BE directo ya cerró plano a las 10:02 del 17 de octubre de 2025.
G1 no puede cerrar otra vez esa posición. El 22 de octubre de 2024 G1
se anticipa al contacto con A que habría permitido B1 y materializa
−0,639640 R en lugar del BE. B2 no llega a activarse en esas dos fechas.
Su interacción con G1 reproduce el cambio marginal de G1 sobre B. No
hay evidencia de una sinergia adicional. Ver [pares individuales](p1-pairs.tsv)
y [desglose por categoría](p1-paired.tsv).

### Ciclo completo

Los conteos y métricas salvo la última columna corresponden a las 11:00.
El R conocido suma únicamente cierres observados. La expectativa divide
por posiciones resueltas. DD acumula la secuencia conocida desde cero.
Las cuatro columnas de conteos distinguen ganancia, pérdida, plano e
incompleta.

| Brazo | N | G/P/BE/I | R conocido | Media R | PF | DD R | Sin mejor R | R conocido 11:30 |
|---|---:|---|---:|---:|---:|---:|---:|---:|
| V4 | 40 | 22/16/0/2 | +1,3472 | +0,0355 | 1,084 | 8,21 | −3,8874 | +1,9836 |
| V5 TP-A | 55 | 29/24/0/2 | −5,6634 | −0,1069 | 0,764 | 11,60 | −7,5659 | −6,0270 |
| V5 TP-B | 63 | 28/33/0/2 | −8,2978 | −0,1360 | 0,749 | 14,04 | −11,9908 | −9,6615 |
| B1 | 63 | 27/26/8/2 | −4,9908 | −0,0818 | 0,808 | 12,10 | −7,6406 | −6,3544 |
| B2 | 63 | 28/30/3/2 | −5,2978 | −0,0868 | 0,823 | 11,04 | −8,9908 | −6,6615 |
| C | 63 | 28/33/0/2 | −8,2978 | −0,1360 | 0,749 | 14,04 | −11,9908 | −9,6615 |
| D50 | 63 | 30/31/0/2 | −4,8343 | −0,0793 | 0,824 | 10,69 | −7,2650 | −6,1979 |
| D+B1 | 63 | 35/26/0/2 | −3,1808 | −0,0521 | 0,878 | 10,16 | −5,1749 | −4,5444 |
| D+B2 | 63 | 31/30/0/2 | −3,3343 | −0,0547 | 0,878 | 9,19 | −5,7650 | −4,6979 |
| F2-A | 55 | 29/24/0/2 | −5,8515 | −0,1104 | 0,756 | 11,60 | −7,7540 | −6,2151 |
| F2-B | 63 | 28/33/0/2 | −8,4860 | −0,1391 | 0,743 | 14,23 | −12,1789 | −9,8496 |
| G1-A | 55 | 27/28/0/0 | −7,7834 | −0,1415 | 0,694 | 13,22 | −9,6850 | −9,1417 |
| G1-B | 63 | 27/36/0/0 | −8,7370 | −0,1387 | 0,737 | 14,80 | −12,4299 | −11,0952 |
| G1+B1 | 63 | 26/30/7/0 | −6,6424 | −0,1054 | 0,758 | 13,85 | −9,2922 | −9,0007 |
| G1+B2 | 63 | 27/33/3/0 | −5,7370 | −0,0911 | 0,810 | 11,80 | −9,4299 | −8,0952 |

La distancia entre las sumas conocidas de G1-B y TP-B es −0,439119 R.
El efecto comparable de +0,771008 R y los −1,210126 R ahora observados
explican esa diferencia. No existe un delta de ciclo completo identificado
frente a esas dos posiciones sin resolución. Suponer un resultado de 0 R
cambiaría artificialmente la comparación.

**Cota favorable de sensibilidad.** Las posiciones del 13 de julio de
2022 y del 19 de junio de 2025 finalizan por límite de datos sin parcial,
con objetivo A y B coincidente. Si ambas alcanzaran su TP, el máximo
adicional bajo el modelo que limita el fill al objetivo sería
144,1/231,9 + 56/58 = 1,586906 R. Aun así D+B1 quedaría como máximo en
−1,593870 R y D+B2 en −1,747402 R a las 11:00. Ninguna variante derivada
de V5 llega a cero bruto en ninguna ventana bajo esa cota. No se imputan
estos valores a las posiciones. Un salto a través del SL puede empeorar
la pérdida, por lo que −1 R no es una cota inferior general.

### Calendario y costes

| Año | Días | Candidatos | N B | Frecuencia B | R V4 | R TP-A | R TP-B | R G1-B | R D+B1 | R D+B2 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 2022 | 154 | 344 | 17 | 11,04 % | +1,4102 | −0,4213 | +2,0975 | +1,7183 | −1,0112 | +0,8352 |
| 2023 | 115 | 279 | 9 | 7,83 % | −1,3197 | −2,3197 | −0,0100 | −0,4165 | −0,1472 | −0,1472 |
| 2024 | 164 | 392 | 19 | 11,59 % | −3,4238 | −4,9843 | −6,0113 | −5,1599 | −3,3663 | −3,8663 |
| 2025 | 150 | 327 | 18 | 12,00 % | +4,6805 | +2,0620 | −4,3740 | −4,8788 | +1,3440 | −0,1560 |

En la ventana principal V4 abre 6,86 % de las sesiones y 2,98 % de los
candidatos. TP-A abre 9,43 % y 4,10 %. TP-B abre 10,81 % y 4,69 %.
A las 11:30 B abre 66 de 583 fechas y 66 de 1.387 candidatos.
Hay 520 fechas sin apertura de B a las 11:00. En 499 falta geometría,
12 tienen conflicto de setup, cuatro se invalidan, tres tocan el objetivo
antes de abrir, una toca el SL y una registra toma opuesta.

La suma conocida por fecha elegible es +0,002311 R en V4, −0,014233 R en
B, −0,014986 R en G1-B, −0,005456 R en D+B1 y −0,005719 R en D+B2.
La mayor racha de pérdidas observadas pasa de cinco en B a siete en G1-B.
La tabla de [métricas](p1-metrics.tsv) contiene las 150 combinaciones de
ventana, variante y periodo, incluidas MFE y MAE, recompensa/riesgo,
promedios por signo y frecuencia por candidato. Los perfiles de
[Development](development.md) no se suman a P1.

En V4 quedan matemáticamente +0,035454 R por cierre para un coste uniforme
en R o 1,103644 puntos si el coste es constante en puntos y el riesgo
monetario inicial equivalente. A las 11:30 son +0,050862 R o 1,590114
puntos. El margen desaparece al retirar la mejor ganadora. En V5 no hay
margen positivo agregado. El coste real y R neto permanecen N/D.
