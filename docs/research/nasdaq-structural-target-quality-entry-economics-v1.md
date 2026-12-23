# Nasdaq · Calidad del objetivo estructural y economía de entrada V1

`EXP-NQ-STRUCTURAL-TARGET-QUALITY-ENTRY-ECONOMICS-V1` · US100 OANDA Demo ·
Development · `candidate` · `human_validation_required`.

## Decisión

**Mantener TP-A como control y llevar TP-B a una rama experimental
diferenciada de V5.** El pivote M5 inmediato limitó la captura en cuatro
operaciones resueltas del contexto principal. Otra ganadora de TP-A quedó
abierta al corte de TP-B. No hay dominancia demostrada. La prioridad del
objetivo de sesión en el material humano merece conservarse en el contexto.
Su uso sistemático como salida única en estos datos produjo dos pérdidas
adicionales y cuatro resultados incompletos.

P1-T1, objetivo de sesión B y SC B1 es la comparación principal. Se conservan
75 sesiones, 152 claves, 17 geometrías, 13 reservas, cuatro conflictos y nueve
aperturas (cinco originales y cuatro recuperadas). Cada alternativa conserva
precio, SL, momento, dirección e identidad de las nueve aperturas. Ninguna
elimina una pérdida, añade entradas o permite reentrada. La frecuencia es
12 % para todas. Ocho de las nueve operaciones de TP-B se resuelven
y suman +6,698221 R frente a +2,537163 R de TP-A **en esas mismas ocho**.
El delta comparable es +4,161058 R. El resultado de las nueve de TP-A es
+3,003433 R. La resta de ambos totales publicados, +3,694788 R, mezcla
denominadores.

## Autoridad y diseño

La [especificación §17](../strategies/nasdaq/strategy-specification.md#17-take-profit)
establece por revisión humana la dirección de los extremos de Asia y Londres,
el primer nivel relevante en el camino y el precio exacto del nivel elegido.
Conserva la identidad de niveles coincidentes. La relevancia universal,
el desempate estructural, la mitigación, la gestión y las coordenadas de
ciertas clases permanecen sin resolver. El concepto de SL HL/LH es humano.
Los detectores y selectores medidos son experimentales. Los ADR 0003/0004
mantienen la precedencia de evidencias y el límite de resolución. Los ADR
0025 y 0027–0032 separan investigación, evidencia humana, reloj y admisión.
Se conserva la proyección condicional UTC+3 y la discrepancia entre ventanas.
La disponibilidad nominal al cierre no demuestra recepción en vivo.

Se distinguen cuatro funciones. El objetivo de sesión condiciona el setup.
Una referencia estructural intermedia permite describir el recorrido. El
TP final es la cotización que cierra el modelo al alcanzarse. Un posible nivel
de gestión solo sustenta mediciones posteriores, sin decisión implementada.

| Política | Hipótesis congelada y resultado de identificación |
|---|---|
| TP-A | Pivote M5 favorable intacto más próximo, B de [salida estructural](nasdaq-structural-tp-v1.md). Control inalterado. |
| TP-B | C anterior. Entre pivotes M5 estrictos 1/1 ya confirmados, HH en BUY o LL en SELL respecto a la referencia anterior, excluyendo extremos simultáneos. Elige la extensión intacta más cercana. Si no existe, mantiene el respaldo M5. |
| TP-BOnly | Extensión pura. Mismos resultados que B en todas las celdas. Siempre hubo extensión en las geometrías evaluadas. El efecto económico del respaldo no se identifica. |
| TP-C | E anterior. TP en el precio exacto de la selección vigente de [sesión](nasdaq-session-target-v1.md), con sus identidades, lado, vigencia y cobertura. Sin desplazamiento ni sustitución. |
| TP-D | Jerarquía de §17 condicionada a la selección del setup. En todas las geometrías sigue disponible la sesión, por lo que D coincide con C. No hay muestra económica independiente para el respaldo. |
| TP-E | Contacto intermedio, avance, retroceso y exposición adicional sobre B/C. Sin operaciones propias ni R atribuido a gestión. |
| TP-F | Simetría del riesgo al cierre de señal. Diagnóstico anterior. El desplazamiento altera el ratio efectivo. |

Se revisaron el [selector de referencias](nasdaq-structural-take-profit-candidate-v1.md)
y la [vigencia](nasdaq-active-structural-target-v2.md). El estudio estructural
anterior ya mostraba censura de extensiones en otra población. Se mantiene
la relación HH/LL publicada. Sin evidencia para jerarquizar máximos por
lejanía, ordinal o R, el contraste estructural adicional aísla el respaldo.
Nivel intacto exige ausencia de contacto desde la formación según cobertura
M5/M1, sin usar velas posteriores. Un toque exacto cuenta. El signo del
precio respecto al cierre debe ser favorable y la geometría al abrir positiva.

D conserva la indisponibilidad si falta sesión, está consumida, aparece un
conflicto, hay cobertura incompleta o se desconoce la coordenada. El inventario
H1/H4 de pivotes cerrados es diagnóstico. H1 conserva las 15 horas de V4 hasta
preparación, H4 se limita al prefijo disponible y la secuencia M1 comienza
a las 02:00. En referencias más antiguas suele faltar historia de contactos.
Un extremo corporal 1/1 no acredita por sí solo ruptura de validación humana,
relevancia ni mitigación. No se elige PDH/PDL, no se añade un filtro H4.
El fallo contextual anterior a la geometría conserva su motivo de V4.

### Dos comparaciones y trazabilidad

1. **Solo salida.** Para cada posición de TP-A se conserva la reserva y se
   verifica otra vez la vela de espera y el mismo fill con el nuevo TP.
   Se recorre M1 con el bracket fijo. Se distingue alternativa no comparable
   de alternativa comparable aún sin salida.
2. **Lifecycle.** La parte previa al TP se comparte con [V4](nasdaq-integrated-v4-causal-lifecycle-v1.md),
   [persistencia](nasdaq-causal-setup-persistence-first-executable-realignment-v1.md)
   y [sincronización](nasdaq-causal-m1-m5-protection-timing-same-close-v1.md).
   Las fechas sin realineación conservan su inventario sellado. Para las
   demás se reproduce V4 desde StrategyReplayContext y se enlaza cada
   intento persistente a su prefijo cerrado. El consumo del TP local original
   durante la espera permanece como veto separado de persistencia. Cambia
   únicamente la selección final. Se recalculan geometrías antes de reservar
   y se reaplican convergencia, oposición, consumo, vigencia, SC, apertura y
   gestión. El control exige igualdad del slot serializado completo.
   Se mantienen las 48 indisponibilidades estructurales y 35 igualdades
   sin orden de V4 por objetivo en la ventana auditada. Se preservan los
   arbitrajes irresueltos.

Las dos comparaciones coinciden en las posiciones de esta población.
En ninguna celda se perdió o sustituyó una apertura, se generó otra ni
se cambió una reserva. No se impuso igualdad de frecuencia como condición
de selección. Se verificó después. Los conflictos del 29 jul, 13 y 24 ago
y 29 oct siguen sin apertura en la comparación principal. Se mantiene la
inversión del 26 ago y la invalidación SC B1/B2 del 4 sep. SC original sí
abre ese día, aporta +0,650442 R con A y B, y −1 R con C.

## Comparación económica completa

Cada fila se verifica separadamente para [08:30,11:00) y [08:30,11:30)
Bogotá. Los agregados coinciden y se presentan una vez. B1/B2 coinciden
económicamente aunque sus vetos pueden diferir. P0T0 representa también
P0T1 por la duración positiva del pullback. V4 identifica el momento de
entrada original sin persistencia. Solo V4 con TP-A constituye el control V4
publicado. TP-BOnly coincide con B y TP-D con C. TP-E carece de P&L.
Ninguna ambigüedad intraminuto entre las aperturas. G/P/I = ganadas,
perdidas e incompletas. E = media por resuelta, DD = drawdown de cierres.
PF queda sin definir sin pérdidas. El R bruto y las exclusiones suman solo
cierres demostrados. Sin mejor y sin 7 oct excluyen la sesión completa.

| Obj. | SC | Tiempo | TP | Ops. | Frec. | G/P/I | R bruto | E | PF | DD | Sin mejor | Sin 7 oct |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A | orig. | V4 | A | 4 | 5,33 % | 4/0/0 | 1,979031 | 0,494758 | - | 0,000000 | 1,211425 | 1,979031 |
| A | orig. | V4 | B | 4 | 5,33 % | 4/0/0 | 4,346104 | 1,086526 | - | 0,000000 | 1,685058 | 4,346104 |
| A | orig. | V4 | C | 4 | 5,33 % | 1/1/2 | -0,527397 | -0,263699 | 0,472603 | 1,000000 | -1,000000 | -0,527397 |
| A | orig. | V4 | F | 4 | 5,33 % | 2/1/1 | 1,103176 | 0,367725 | 2,103176 | 1,000000 | -0,112676 | 1,103176 |
| A | todos | P0T0 | A | 5 | 6,67 % | 5/0/0 | 2,599321 | 0,519864 | - | 0,000000 | 1,831715 | 1,979031 |
| A | todos | P0T0 | B | 5 | 6,67 % | 5/0/0 | 5,769292 | 1,153858 | - | 0,000000 | 3,108247 | 4,346104 |
| A | todos | P0T0 | C | 5 | 6,67 % | 1/1/3 | -0,527397 | -0,263699 | 0,472603 | 1,000000 | -1,000000 | -0,527397 |
| A | todos | P0T0 | F | 5 | 6,67 % | 3/1/1 | 2,230712 | 0,557678 | 3,230712 | 1,000000 | 1,014860 | 1,103176 |
| A | todos | P1T0 | A | 5 | 6,67 % | 5/0/0 | 2,599321 | 0,519864 | - | 0,000000 | 1,831715 | 1,979031 |
| A | todos | P1T0 | B | 5 | 6,67 % | 5/0/0 | 5,769292 | 1,153858 | - | 0,000000 | 3,108247 | 4,346104 |
| A | todos | P1T0 | C | 5 | 6,67 % | 1/1/3 | -0,527397 | -0,263699 | 0,472603 | 1,000000 | -1,000000 | -0,527397 |
| A | todos | P1T0 | F | 5 | 6,67 % | 3/1/1 | 2,230712 | 0,557678 | 3,230712 | 1,000000 | 1,014860 | 1,103176 |
| A | todos | P1T1 | A | 5 | 6,67 % | 5/0/0 | 4,119480 | 0,823896 | - | 0,000000 | 1,979031 | 1,979031 |
| A | todos | P1T1 | B | 5 | 6,67 % | 5/0/0 | 8,042733 | 1,608547 | - | 0,000000 | 4,346104 | 4,346104 |
| A | todos | P1T1 | C | 5 | 6,67 % | 1/1/3 | -0,527397 | -0,263699 | 0,472603 | 1,000000 | -1,000000 | -0,527397 |
| A | todos | P1T1 | F | 5 | 6,67 % | 3/1/1 | 3,170591 | 0,792648 | 4,170591 | 1,000000 | 1,103176 | 1,103176 |
| B | orig. | V4 | A | 5 | 6,67 % | 4/1/0 | 0,979031 | 0,195806 | 1,979031 | 1,000000 | 0,211425 | 0,979031 |
| B | orig. | V4 | B | 5 | 6,67 % | 4/1/0 | 3,346104 | 0,669221 | 4,346104 | 1,000000 | 0,685058 | 3,346104 |
| B | orig. | V4 | C | 5 | 6,67 % | 1/2/2 | -1,527397 | -0,509132 | 0,236301 | 2,000000 | -2,000000 | -1,527397 |
| B | orig. | V4 | F | 5 | 6,67 % | 2/2/1 | 0,103176 | 0,025794 | 1,051588 | 1,000000 | -1,112676 | 0,103176 |
| B | orig. | P0T0 | A | 10 | 13,33 % | 8/2/0 | 2,599997 | 0,260000 | 2,299999 | 1,000000 | 1,667446 | 1,979707 |
| B | orig. | P0T0 | B | 10 | 13,33 % | 7/2/1 | 5,075222 | 0,563914 | 3,537611 | 1,000000 | 2,414177 | 3,652034 |
| B | orig. | P0T0 | C | 10 | 13,33 % | 1/5/4 | -4,527397 | -0,754566 | 0,094521 | 5,000000 | -5,000000 | -4,527397 |
| B | orig. | P0T0 | F | 10 | 13,33 % | 6/3/1 | 2,598455 | 0,288717 | 1,866152 | 1,000000 | 1,382603 | 1,470919 |
| B | orig. | P1T0 | A | 10 | 13,33 % | 8/2/0 | 2,133716 | 0,213372 | 2,066858 | 1,000000 | 1,366110 | 1,513426 |
| B | orig. | P1T0 | B | 10 | 13,33 % | 7/2/1 | 5,075222 | 0,563914 | 3,537611 | 1,000000 | 2,414177 | 3,652034 |
| B | orig. | P1T0 | C | 10 | 13,33 % | 1/5/4 | -4,527397 | -0,754566 | 0,094521 | 5,000000 | -5,000000 | -4,527397 |
| B | orig. | P1T0 | F | 10 | 13,33 % | 6/3/1 | 2,805083 | 0,311676 | 1,935028 | 1,000000 | 1,589232 | 1,677547 |
| B | orig. | P1T1 | A | 10 | 13,33 % | 8/2/0 | 3,653875 | 0,365388 | 2,826938 | 1,000000 | 1,513426 | 1,513426 |
| B | orig. | P1T1 | B | 10 | 13,33 % | 7/2/1 | 7,348663 | 0,816518 | 4,674332 | 1,000000 | 3,652034 | 3,652034 |
| B | orig. | P1T1 | C | 10 | 13,33 % | 1/5/4 | -4,527397 | -0,754566 | 0,094521 | 5,000000 | -5,000000 | -4,527397 |
| B | orig. | P1T1 | F | 10 | 13,33 % | 6/3/1 | 3,744963 | 0,416107 | 2,248321 | 1,000000 | 1,677547 | 1,677547 |
| B | B1/B2 | P0T0 | A | 9 | 12,00 % | 7/2/0 | 1,949555 | 0,216617 | 1,974777 | 1,000000 | 1,017003 | 1,329265 |
| B | B1/B2 | P0T0 | B | 9 | 12,00 % | 6/2/1 | 4,424780 | 0,553097 | 3,212390 | 1,000000 | 1,763734 | 3,001592 |
| B | B1/B2 | P0T0 | C | 9 | 12,00 % | 1/4/4 | -3,527397 | -0,705479 | 0,118151 | 4,000000 | -4,000000 | -3,527397 |
| B | B1/B2 | P0T0 | F | 9 | 12,00 % | 5/3/1 | 1,386065 | 0,173258 | 1,462022 | 1,000000 | 0,170214 | 0,258529 |
| B | B1/B2 | P1T0 | A | 9 | 12,00 % | 7/2/0 | 1,483273 | 0,164808 | 1,741637 | 1,000000 | 0,715668 | 0,862983 |
| B | B1/B2 | P1T0 | B | 9 | 12,00 % | 6/2/1 | 4,424780 | 0,553097 | 3,212390 | 1,000000 | 1,763734 | 3,001592 |
| B | B1/B2 | P1T0 | C | 9 | 12,00 % | 1/4/4 | -3,527397 | -0,705479 | 0,118151 | 4,000000 | -4,000000 | -3,527397 |
| B | B1/B2 | P1T0 | F | 9 | 12,00 % | 5/3/1 | 1,592694 | 0,199087 | 1,530898 | 1,000000 | 0,376842 | 0,465158 |
| B | B1/B2 | P1T1 | A | 9 | 12,00 % | 7/2/0 | 3,003433 | 0,333715 | 2,501716 | 1,000000 | 0,862983 | 0,862983 |
| B | B1/B2 | P1T1 | B | 9 | 12,00 % | 6/2/1 | 6,698221 | 0,837278 | 4,349110 | 1,000000 | 3,001592 | 3,001592 |
| B | B1/B2 | P1T1 | C | 9 | 12,00 % | 1/4/4 | -3,527397 | -0,705479 | 0,118151 | 4,000000 | -4,000000 | -3,527397 |
| B | B1/B2 | P1T1 | F | 9 | 12,00 % | 5/3/1 | 2,532573 | 0,316572 | 1,844191 | 1,000000 | 0,465158 | 0,465158 |

El [JSON](nasdaq-structural-target-quality-entry-economics-v1-metrics.json)
conserva los 240 grupos sin combinar, cada uno con denominador de 75.
Son 18.000 filas fecha/configuración y 1.656 aperturas contando repeticiones.
Las observaciones no son estadísticamente independientes. Los meses tienen
21, 21, 11 y 22 sesiones. No hay ampliación a diciembre ni a datos reservados.

## Entrada y atribución · sesión B, P1-T1, SC B1/B2

Horas de Bogotá, precios y distancias en puntos. La fila indica la señal
ejecutable. La realineación inicial se distingue para la espera. La columna
SL confirmado representa el pivote usado, incluso cuando precede al trigger.

| Fecha | Sentido | Toma | Trigger | Inicio / observado | Primera | SL confirmado | Señal | Apertura |
|---|---|---|---|---|---|---|---|---|
| 22 jul | SELL | 08:43 | SC 09:10 | 09:35 / 09:36 | 09:16 | 09:40 | 09:42 | 09:43 |
| 11 ago | BUY | 08:47 | IFVG 09:00 | 09:42 / 09:43 | 09:04 | 09:30 | 09:47 | 09:48 |
| 12 ago | SELL | 08:38 | SC 10:05 | 10:09 / 10:10 | 10:11 | 09:45 | 10:11 | 10:12 |
| 25 ago | BUY | 09:24 | SC 09:40 | 09:48 / 09:49 | 09:48 | 09:50 | 09:52 | 09:53 |
| 31 ago | BUY | 09:07 | SC 09:45 | 09:52 / 09:53 | 09:55 | 09:55 | 09:55 | 09:56 |
| 18 sep | BUY | 09:00 | SC 09:55 | 09:57 / 09:58 | 10:00 | 09:50 | 10:00 | 10:01 |
| 2 oct | SELL | 08:44 | SC 09:45 | 09:48 / 09:49 | 09:51 | 09:50 | 09:51 | 09:52 |
| 7 oct | BUY | 08:38 | SC 08:55 | 09:12 / 09:13 | 08:57 | 09:15 | 09:15 | 09:16 |
| 21 oct | BUY | 08:44 | SC 08:50 | 08:53 / 08:54 | 08:57 | 06:05 | 08:57 | 08:58 |

| Fecha | Cierre | Apertura | Desplazamiento adverso | SL | Riesgo | Recompensa A | A señal R | A apertura R | B apertura R | C apertura R |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 22 jul | 29031,1 | 29041,7 | −10,6 | 29102,6 | 60,9 | 45,9 | 0,494 | 0,754 | 3,913 | 3,913 |
| 11 ago | 29668,2 | 29675,8 | +7,6 | 29643,0 | 32,8 | 13,7 | 0,845 | 0,418 | 0,655 | 3,534 |
| 12 ago | 29764,2 | 29776,3 | −12,1 | 29841,4 | 65,1 | 24,0 | 0,154 | 0,369 | 0,478 | 2,083 |
| 25 ago | 29182,9 | 29187,3 | +4,4 | 29136,9 | 50,4 | 23,5 | 0,607 | 0,466 | 3,369 | 3,413 |
| 31 ago | 29362,7 | 29364,3 | +1,6 | 29335,9 | 28,4 | 21,8 | 0,873 | 0,768 | 0,768 | 4,303 |
| 18 sep | 29502,7 | 29500,4 | −2,3 | 29447,3 | 53,1 | 88,4 | 1,554 | 1,665 | 1,665 | 3,957 |
| 2 oct | 30983,6 | 30990,0 | −6,4 | 31049,3 | 59,3 | 23,9 | 0,266 | 0,403 | 2,661 | 5,858 |
| 7 oct | 31003,9 | 30994,4 | −9,5 | 30976,6 | 17,8 | 38,1 | 1,048 | 2,140 | 3,697 | 15,292 |
| 21 oct | 29729,7 | 29727,5 | −2,2 | 29654,5 | 73,0 | 32,1 | 0,398 | 0,440 | 0,440 | 0,473 |

- Las mismas siete operaciones de A ya tenían menos de 1 R en la señal y
  al abrir. Seis ganaron. La apertura empeora tres de nueve y mejora seis.
  Media firmada −3,278 puntos. La mediana de ratios pasa de 0,606522 a
  0,466270 R. La diferencia entre medianas no representa un fill típico.
- El riesgo mediano es 53,1 puntos en todos los brazos. La recompensa mediana
  sube de 24,0 a 65,8 con B y a 172 con C. B cambia seis precios, amplía
  cinco de los siete ratios inferiores a 1 y lleva tres de ellos por encima
  de 1. Solo uno de esos tres termina en TP, otro acaba en SL y el tercero
  queda incompleto. C deja ocho distancias por encima de 2 R y mediana
  3,912972 R. Ninguna de esas ocho se cobra íntegra.
- El SL más distante, 73 puntos el 21 oct, coincide con dos objetivos cercanos.
  Los SL de 65,1 y 59,3 puntos del 12 ago y 2 oct muestran respuestas muy
  diferentes al cambiar el TP. El riesgo explica parte del denominador.
  Como se preserva el SL, no es identificable un porcentaje causal de mejora
  por cambiarlo. Tampoco hay una atribución aditiva única entre timing y
  desplazamiento. No se optimizó ningún umbral de entrada.
- Las nueve tienen referencias y cobertura de entrada verificadas.
  Los incompletos de gestión son censura al horizonte común de 16:00 en
  estas fechas. En la población total 73 fechas terminan a las 16:00 y
  dos a las 11:59 (3 jul y 7 sep). No se prolongó ninguna búsqueda.

## Qué referencias se alcanzaron

Origen y confirmación son de la extensión M5. Intermedios cuenta identidades
M5 favorables intactas más cercanas que B al cierre de señal. C utiliza
London Low o London High en estas nueve operaciones. La clase permitida
también incluye Asia en el selector general. Los IDs exactos, disponibilidad
y velas fuente quedan en la cronología individual.

| Fecha | TP-A | TP-B | Extensión, origen / confirmación | Intermedios | TP-C | Cierre A / B / C |
|---|---:|---:|---|---:|---:|---|
| 22 jul | 28995,8 | 28803,4 | LL 07:55 / 08:05 | 1 | 28803,4 | SL 10:01 en los tres |
| 11 ago | 29689,5 | 29697,3 | HH 09:05 / 09:15 | 2 | 29791,7 | TP 09:52 / TP 09:52 / SL 10:08 |
| 12 ago | 29752,3 | 29745,2 | LL 09:30 / 09:40 | 1 | 29640,7 | TP 10:33 / TP 10:34 / incompleta |
| 25 ago | 29210,8 | 29357,1 | HH 08:45 / 08:55 | 2 | 29359,3 | TP 10:29 / incompleta / incompleta |
| 31 ago | 29386,1 | 29386,1 | HH 09:40 / 09:50 | 0 | 29486,5 | TP 09:58 / TP 09:58 / SL 11:02 |
| 18 sep | 29588,8 | 29588,8 | HH 08:40 / 08:50 | 0 | 29710,5 | SL 11:00 en los tres |
| 2 oct | 30966,1 | 30832,2 | LL 08:30 / 08:40 | 2 | 30642,6 | TP 09:53 / TP 10:13 / incompleta |
| 7 oct | 31032,5 | 31060,2 | HH 08:30 / 08:40 | 1 | 31266,6 | TP 09:21 / TP 09:26 / incompleta |
| 21 oct | 29759,6 | 29759,6 | HH 08:45 / 08:55 | 0 | 29762,0 | TP 09:03 en los tres |

### Recorridos contrafactuales y TP-E

El TP-A finaliza su posición al contacto. Toda información posterior
pertenece a la alternativa. Avance y retroceso son extremos favorables y
adversos respecto de A a partir del minuto siguiente al contacto. No se
infiere el orden de los extremos en la vela terminal ni se atribuye un
beneficio a break-even, parciales o trailing.

- **25 ago.** A obtiene +0,466270 R. Tras A se observan 47,8 puntos
  adicionales de avance y 62,7 de retroceso frente al nivel. MFE total
  71,3 y MAE 46,5 puntos, ambos antes del corte. Ni la extensión a
  169,8 puntos del fill ni la sesión a 172,0 se alcanzan. Exposición
  367 minutos frente a 36. P0 abre 10:12 a 29171,0 con el mismo SL,
  recalcula el local en 29202,8 y obtiene +0,932551 R. B y C permanecen
  incompletas también en P0.
- **31 ago.** El pivote inmediato ya es HH. A y B capturan +0,767606 R
  en dos minutos. C añade 10,1 puntos favorables desde el local y retrocede
  50,2 hasta SL. Pierde 1 R tras 66 minutos con entrada y SL idénticos.
- **2 oct.** SELL, H4 indeterminado en preparación y ventana, contradicción
  en episodio. Sigue presente la incertidumbre SC original. B obtiene
  +2,661046 R en 21 minutos frente a +0,403035 R en uno. C llega a MFE
  226,4 puntos frente a 347,4 necesarios, durante 368 minutos. Sin cierre.
- **7 oct.** La persistencia habilita otra señal tras las 08:57. P1-T1
  acepta conjuntamente HL y realineación 09:15. El fill favorable de
  09:16 reduce riesgo desde 27,3 a 17,8. Manteniendo SL 30976,6, cambiar
  A por B añade +1,556180 R y cinco minutos. P0 y P1-T0 abren 09:18 a
  31011,1, con A +0,620290 y B +1,423188 R. C permanece sin salida
  incluso con MFE de 211,5 puntos (11,882 R) en P1-T1. Necesitaba 272,2.
- **22 jul y 18 sep.** MFE 25,0 y 13,5 puntos. El mismo SL se alcanza
  en A, B, C y F. Sin eliminación retrospectiva de pérdidas.
- **11 y 12 ago.** B añade +0,237805 y +0,109063 R. El 11 ambas
  referencias M5 se alcanzan en el mismo minuto. C avanza otros 20 puntos
  sobre el local y llega al SL. El 12 C queda sin salida con MAE de
  64,7 puntos sobre riesgo de 65,1. **21 oct.** C cobra +0,472603 R,
  único TP de sesión alcanzado. F transforma la ganadora en pérdida.

## Robustez, trayectoria y costes

| TP | Acierto resueltas | Ganancia media / mediana | R/sesión | MFE / MAE medias R | Minutos medios | Captura media acotada | Parejas resueltas | Delta R pareado |
|---|---:|---:|---:|---:|---:|---|---:|---:|
| A | 77,78 % | 0,715 / 0,440 | 0,040046 | 0,630 / 0,470 | 16,78 | 74,4–100 % | 9 | 0 |
| B | 75,00 % | 1,450 / 0,712 | 0,089310 | 1,198 / 0,473 | 56,44 | 82,2–100 % | 8 | +4,161058 |
| C | 20,00 % | 0,473 / 0,473 | −0,047032 | 2,357 / 0,738 | 183,89 | 71,0–100 % | 5 | −3,152412 |
| F | 62,50 % | 1,107 / 0,887 | 0,033768 | 0,853 / 0,621 | 55,78 | 80,3–100 % | 8 | −0,102196 |

Pérdida media −1 R. MFE/MAE cubren hasta el cierre acreditado o la última
vela continua observable, incluyendo la exposición censurada. Se miden
puntos desde la apertura, se dividen por el riesgo efectivo, y en la vela
terminal se conserva únicamente el recorrido garantizado por apertura y
precio de salida. La envolvente completa de esa vela acota las excursiones.
El cociente de ganancia y MFE se informa solo para ganadoras. La cota
superior 100 % es mecánica al cerrar en el primer toque. No acredita
eficiencia frente a un recorrido futuro. El plazo hasta el cierre se mide
hasta la evidencia M1, sin precisión de ticks.

| Segmento | A | B | C |
|---|---:|---:|---:|
| Julio | −1 | −1 | −1 |
| Agosto | +2,020222 | +1,900820 | −2 |
| Septiembre | −1 | −1 | −1 |
| Octubre | +2,983211 | +6,797401 | +0,472603 |
| BUY (6) | +3,231734 | +4,559449 | −2,527397 |
| SELL (3) | −0,228301 | +2,138772 | −1 |
| SC (8) | +2,585750 | +6,042733 | −2,527397 |
| IFVG (1) | +0,417683 | +0,655488 | −1 |
| Originales (5) | +0,979031 | +3,346104 | −1,527397 |
| Recuperadas (4) | +2,024402 | +3,352117 | −2 |

Estos son cortes alternativos del mismo bruto realizado. B mantiene pendiente
el 25 ago, C deja pendientes 12 y 25 ago y 2 y 7 oct. No se asigna R a
ninguna posición censurada. DD y PF excluyen esas exposiciones y no miden
el riesgo económico de liquidarlas.

- Excluir una fecha deja entre +0,862983 y +4,003433 R con A, entre +3,001592
  y +7,698221 con B, entre −4 y −2,527397 con C y entre +0,465158 y
  +3,532573 con F. El JSON agrupa omisiones idénticas con todas sus fechas.
- El 7 oct explica 71,27 % de A y 55,19 % de B. El 2 y el 7 oct juntos
  explican 94,92 % del bruto cerrado de B y 91,66 % de la mejora pareada.
  Al retirar ambos, B conserva solo +0,340546 R realizados con una posición
  pendiente. Sin octubre, el saldo cerrado de B es −0,099180 R. El tamaño
  efectivo y la selección sobre Development impiden declarar robustez.
- Bajo el supuesto descriptivo de ganancias y pérdidas medias fijas, la
  tasa de equilibrio bruta sería 58,32 % en A y 40,82 % en B. Estos
  porcentajes dependen del tamaño de las ganadoras y de la censura.
  No son estimaciones de probabilidad futura.

### Sensibilidad documental

Se aplicó NasdaqDemoExecutionCosts sin inventar especificaciones ni fills.
Los paquetes OHLC no acreditan Bid/Ask, spread, slippage, comisión,
financiación, conversión, volumen y ejecución histórica correlacionada.
`NetR = null`. Como en el [protocolo independiente](nasdaq-integrated-v4-independent-economics-v1-protocol.md),
se descuenta una sola vez un coste hipotético por resuelta, sin alterar
precios ni sumar conceptos ya reflejados en ellos.

| TP | R que agotaría la media positiva por resuelta | Total a 0,05 R | Total a 0,10 R |
|---|---:|---:|---:|
| A | 0,333715 | +2,553433 | +2,103433 |
| B | 0,837278 | +6,298221 | +5,898221 |
| C | Ya negativa | −3,777397 | −4,027397 |
| F | 0,316572 | +2,132573 | +1,732573 |

## Implicación para V5

TP-A conserva mejor cobertura de resolución y menor tiempo expuesto. TP-B
aumenta recompensa y expectativa observadas sin reducir frecuencia, con
censura y concentración. TP-C/D deterioran las métricas realizadas y
prolongan la exposición en el contexto principal. F carece de autoridad
estratégica. No se definen parciales, break-even, trailing, desplazamiento
de SL o cambio dinámico de objetivo. No se adopta filtro por ratio.

**Propuesta única** — construir en un trabajo separado Integrated V5
experimental con ramas emparejadas TP-A y TP-B, contexto H4, memoria M5,
IFVG independiente, FVG opcional, persistencia, SC B1 diferenciado,
sincronización P1-T1 con sus controles, SL estructural obligatorio y una
reserva. Conservar el objetivo de sesión como contexto y TP-E como
diagnóstico. La rentabilidad sostenible y la relevancia del TP final
requieren evidencia independiente y revisión humana. Sin promoción ni V5
en este cambio.

## Artefactos y reproducción

| Archivo | SHA-256 UTF-8 LF |
|---|---|
| [Protocolo](nasdaq-structural-target-quality-entry-economics-v1-protocol.md) | `1bde4b8f4274f208e3d2241d2c03f1e585c7666ca0ab0f2a964fc0e3ef8401ef` |
| [Evidencia](nasdaq-structural-target-quality-entry-economics-v1.ndjson) | `e52c8a5fbeb9b658f23cff673eafb3c3ddb95275662f6d260f6e7f2b02a83a0c` |
| [Métricas](nasdaq-structural-target-quality-entry-economics-v1-metrics.json) | `560fa1408314ad26146508a699853b80080146a265d83664ca6a7c0b0e37832b` |

En cada fecha, `windows.comparison` separa objetivos. `routes` conserva
claves y bloqueadores. `contexts.bindings` enlaza las señales con
`inventory`, deduplicado por clave y corte. `source` conserva cruce,
trigger, intento, SL y objetivo. Para cada referencia `levels` registra
origen, precio, confirmación, contacto y fuentes. `relations` y `choices`
vinculan estructura y niveles intermedios. La distancia firmada al fill
se reconstruye como signo de dirección por (precio de referencia − fill).
`arms.pair` representa el nivel I, `arms.slot` el II. `observation`
conserva geometría en ambos cortes y TP-E. Claves completas e identificador
de paquete permiten volver al M1 original. Sellos y contexto previos en el
protocolo.

[Selección y excursiones](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqTargetQuality.cs),
[composición](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqTargetLifecycle.cs),
[pruebas](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqTargetQualityTests.cs),
[comparación](../../tests/integration/MoneyWay.IntegrationTests/NasdaqTargetQualityDevelopmentTests.cs)
y [agregación](../../tests/integration/MoneyWay.IntegrationTests/NasdaqTargetEconomicsTests.cs).

Con .NET 10, dependencias ya restauradas, `DOTNET_PROCESSOR_COUNT=1`,
`DOTNET_CLI_USE_MSBUILD_SERVER=0`, raíz de los cinco paquetes en
`MONEYWAY_BINDING_DEVELOPMENT_ROOT` y ruta del
[inventario](nasdaq-integrated-development-v1.json) en `MONEYWAY_STUDY_PROTOCOL`.
Para verificar, dejar `MONEYWAY_QUALITY_EXPORT` sin definir. El valor 1 solo
crea archivos inexistentes. Cada proceso vuelve a calcular y cotejar ambos
artefactos. Ejecutar secuencialmente.

```powershell
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false --tl:off
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --filter "FullyQualifiedName~NasdaqTargetQualityTests"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter "FullyQualifiedName~ProtectionTimingDevelopmentComparison"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter "FullyQualifiedName~TargetQualityDevelopmentComparison"
dotnet test MoneyWay.sln --no-build -m:1 --tl:off
```

## Validación

Build sin errores ni advertencias y 184 pruebas focalizadas aprobadas.
Control temporal reproducido con sus dos hashes originales. Dos procesos
de comparación produjeron hashes idénticos. Un recálculo separado verificó
los cinco paquetes y las 18.000 evaluaciones, contrastando decisiones con
los inventarios y comprobando aperturas, SL, salidas y excursiones contra M1.
La regresión completa pasó 5.105 pruebas (228 dominio, 3.589 aplicación,
1.243 integración y 45 backtesting), con cero fallos y 17 omisiones
condicionadas por insumos locales, PostgreSQL de prueba o exportación optativa.
Mínimos muestreados durante la validación de 23,896 GiB de disco libre,
3.707 MiB de RAM disponible y 9,771 GiB de margen de compromiso.
