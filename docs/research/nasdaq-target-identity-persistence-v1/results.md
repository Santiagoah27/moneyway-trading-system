# Informe técnico I/J · Nasdaq US100

**NO GO para Integrated V6.** La divergencia de objetivos y la debilidad
de las entradas recuperadas son reproducibles en la población expuesta.
Hay recuperaciones de R frente a TP-B. Ninguna de las quince alternativas
sobre el ciclo con veto SC-B1 alcanza un saldo bruto conocido positivo en
ninguno de los dos cortes. Tampoco lo consigue al retirar la mejor
operación. El V4 original depende de una ganadora que las dos políticas
de invalidación excluyen con evidencia disponible antes de abrir.

Se cierra esta familia de contrastes. No se propone otra combinación
sobre las mismas fechas. Ningún resultado autoriza V6, despliegue o
actividad de broker. `IndependentHoldoutPreserved = true`.
`DemoPromotionAuthorized = false`.

## Poblaciones, separación y reproducción

El [protocolo](protocol.md) fijó las 16 series antes de la nueva
comparación. [Development](development.md) aportó 75 sesiones en 2026
para verificar definiciones. Allí TP-B tuvo nueve aperturas y +6,698221 R
con una posición incompleta por ventana. En la P1 previamente expuesta
el resultado es negativo. El tamaño, la selección de fechas y el reloj
impiden extrapolar la diferencia entre las poblaciones. P1 contiene
154 fechas de 2022, 115 de 2023, 164 de 2024 y 150 de 2025.
La proyección histórica nominal +3 y los límites de Bogotá siguen
condicionados al estudio de reloj. Los cortes son exclusivos.

La [evidencia de reproducción](p1-reproduction.json) verifica dos
pasadas de 583 fechas, cinco cohortes y 16 paquetes. Las 1.166 salidas
de sesión se compararon por pares de archivos, byte a byte, y se
verificaron las cadenas y los controles previos. La secuencia de
583 hashes da SHA-256 `d2502ee20590f9dbdbc7d7207373ab9c678e5dcc5cfd8176b4b92ad1cc971dfb`.
V4, V5 y los resultados de gestión originales se reproducen. El control
E/F/G conserva `72c862689cd94e6948059722d01215219b665af5509203cabae375fa4c2f85e3`.
Véanse [custodia](custody.md), [manifiesto](manifest.json),
[antecedentes](prior.md) y [sumas de verificación](SHA256SUMS).

## Resultado por política

Posiciones seguidas de ganadoras, perdedoras y BE entre paréntesis.
Todas las filas conservan dos posiciones sin resolver por ventana.
Corresponden al 13 de julio de 2022 y al 19 de junio de 2025,
sin salida antes del final del inventario. Sin mejor descuenta la
mayor ganadora de cada serie por separado. Los importes son R brutos
modelados sobre el riesgo inicial, con costes y R neto N/D.

| Política | N (G/P/BE) 11:00 | R 11:00 | Sin mejor | N (G/P/BE) 11:30 | R 11:30 | Sin mejor |
|---|---:|---:|---:|---:|---:|---:|
| V4 | 40 (22/16/0) | 1,3472 | -3,8874 | 41 (23/16/0) | 1,9836 | -3,2511 |
| Off-A | 36 (21/13/0) | -0,8874 | -2,7900 | 37 (22/13/0) | -0,2511 | -2,1536 |
| Off-B | 42 (20/20/0) | -7,3967 | -9,3908 | 43 (21/20/0) | -6,7603 | -8,7545 |
| P0T0-A | 52 (27/23/0) | -7,8243 | -9,7268 | 54 (28/24/0) | -8,1879 | -10,0904 |
| P0T0-B | 62 (28/32/0) | -10,6243 | -13,2741 | 64 (29/33/0) | -10,9879 | -13,6377 |
| P1T0-A | 54 (29/23/0) | -4,7985 | -6,7010 | 56 (30/24/0) | -5,1621 | -7,0647 |
| P1T0-B | 62 (28/32/0) | -7,4329 | -11,1259 | 65 (29/34/0) | -8,7966 | -12,4895 |
| P1T1-A | 55 (29/24/0) | -5,6634 | -7,5659 | 57 (30/25/0) | -6,0270 | -7,9296 |
| P1T1-B | 63 (28/33/0) | -8,2978 | -11,9908 | 66 (29/35/0) | -9,6615 | -13,3544 |
| B1 | 63 (27/26/8) | -4,9908 | -7,6406 | 66 (28/28/8) | -6,3544 | -9,0042 |
| B2 | 63 (28/30/3) | -5,2978 | -8,9908 | 66 (29/32/3) | -6,6615 | -10,3544 |
| D50 | 63 (30/31/0) | -4,8343 | -7,2650 | 66 (31/33/0) | -6,1979 | -8,6287 |
| D+B1 | 63 (35/26/0) | -3,1808 | -5,1749 | 66 (36/28/0) | -4,5444 | -6,5385 |
| D+B2 | 63 (31/30/0) | -3,3343 | -5,7650 | 66 (32/32/0) | -4,6979 | -7,1287 |
| Off-D+B1 | 42 (25/15/0) | -1,0470 | -3,0411 | 43 (26/15/0) | -0,4106 | -2,4047 |
| Off-D+B2 | 42 (22/18/0) | -2,5470 | -4,5411 | 43 (23/18/0) | -1,9106 | -3,9047 |

La [tabla económica](p1-metrics.tsv) contiene las 160 filas por brazo,
año y ventana, con frecuencia por fecha y candidato, expectativa por
cierre, resultado por sesión, PF, drawdown desde cero, censura y
sensibilidad. La tabla siguiente destaca los controles al primer corte.
R/fecha es el R conocido dividido entre las 583 fechas cubiertas.
La media por cierre usa únicamente posiciones resueltas.

| Política | Frecuencia | R/cierre | R/fecha | PF | DD máximo en R |
|---|---:|---:|---:|---:|---:|
| V4 | 6,86 % | +0,03545 | +0,00231 | 1,084 | 8,212 |
| P1T1-A | 9,43 % | −0,10686 | −0,00971 | 0,764 | 11,604 |
| P1T1-B | 10,81 % | −0,13603 | −0,01423 | 0,749 | 14,044 |
| D+B1 | 10,81 % | −0,05214 | −0,00546 | 0,878 | 10,163 |
| D+B2 | 10,81 % | −0,05466 | −0,00572 | 0,878 | 9,186 |
| Off-A | 6,17 % | −0,02610 | −0,00152 | 0,932 | 6,212 |
| Off-D+B1 | 7,20 % | −0,02617 | −0,00180 | 0,930 | 6,993 |

En 2024 los 16 brazos pierden en ambas ventanas. D+B1 a las 11:00
registra por año −1,0112, −0,1472, −3,3663 y +1,3440 R. D+B2
registra +0,8352, −0,1472, −3,8663 y −0,1560 R. Ni la mejora de
gestión ni el signo anual son uniformes. La frecuencia anual se
calcula sobre las fechas observadas de cada año.

## 1. Origen del deterioro de −7,6995 R

La [reconstrucción individual](cases.md) permite seguir cada uno de
los 13 cambios exclusivos de TP. A conserva la primera referencia M5
favorable vigente de V4. B prioriza HH en BUY o LL en SELL, estrictos
y sin dualidad, con respaldo en A. En los trece, el selector B
prefiere un pivote disponible antes, más distante, y deja uno o más
IDs M5 intactos en el camino. Se mantienen las referencias de sesión,
la reserva, el lado, el intento, el instante, el precio y el SL.
El cambio procede de la precedencia dentro de la misma familia M5.
No aparece consumo previo ni pérdida del identificador elegido por A.

Cinco ganadoras convertidas en pérdidas cuestan −7,989302 R, dos
extensiones devuelven +0,289818 R y seis pérdidas se mantienen.
El total calculado antes de redondear las componentes es −7,699485 R.
Las 23 geometrías iguales aportan 0 R en los 21 pares resueltos.
Las 27 altas aportan +0,289090 R y las cuatro bajas −2,234694 R.
El saldo conocido de B menos V4 difiere en **−9,645088 R**.
A las 11:30 hay 24 geometrías iguales, 29 altas por −1,710910 R
y el mismo efecto de objetivos y bajas. La diferencia es −11,645088 R.
La [atribución](p1-attribution.tsv) y las [matrices de efectos](p1-effects.tsv)
conservan esas identidades sin imputar R a los ausentes.

## 2. Reutilización del objetivo de V4

I1 es técnicamente compatible y **coincide con TP-A de V5**.
Se verificaron en los prefijos la primitiva de V4, los IDs incluidos
los empates, los precios y la geometría. Frente a V4 hay 36 aperturas
compartidas, ninguna divergencia de TP en ellas, 19 altas y cuatro
bajas. Frente a TP-B hay 55 compartidas, 27 cambios de TP y ninguna
reserva distinta. De los 53 pares resueltos, pasar de B a A añade
+6,927066 R. Se pierden ocho aperturas porque A ya tuvo contacto
en la M1 de espera. Seis son ganadoras y dos perdedoras con B.
El saldo conocido mejora solo +2,634457 R y la frecuencia cae del
10,81 % al 9,43 %. A las 11:30 se pierden nueve aperturas, seis
ganadoras y tres perdedoras. La mejora es +3,634457 R. Trasplantar
la entrada de B con un A consumido sería causalmente incorrecto.

I2 distingue procedencia temporal sin convertirla en regla de
importancia. En los 53 pares resueltos a las 11:00 se observó lo
siguiente. La segunda columna incluye coincidencias de objetivo.

| Origen A / B respecto del ancla | Pares | TP distintos | R B menos A | Conversiones | Extensiones favorables |
|---|---:|---:|---:|---:|---:|
| Desde el ancla / desde el ancla | 18 | 2 | +1,172308 | 0 | 1 |
| Desde el ancla / anterior | 9 | 9 | −4,761188 | 3 | 1 |
| Anterior / anterior | 26 | 16 | −3,338186 | 4 | 3 |

En los trece cambios V4 frente a B, once tienen A y B anteriores
al ancla. El criterio de pertenencia temporal no los distingue.
La validez de un nivel y su importancia estratégica son preguntas
separadas. La especificación confirma High o Low importante y deja
sin resolver la precedencia general entre pivotes. Se conserva como
`unresolved` con `human_validation_required`.

## 3. Calidad de las altas recuperadas

En las 19 con ambos objetivos disponibles hay 14 SC y cinco IFVG.
La primera señal carecía de stop estructural activo. Todas mantienen
la toma y el disparador vinculados, conservan el objetivo de sesión
vigente y producen un intento correctivo posterior con protección.
Los 19 pivotes finales se formaron desde el ancla, diez durante la
espera y nueve antes de la primera realineación. Solo una señal cambió
el pivote activo durante la espera. No hay evidencia de un SL de otro
episodio ni de una invalidación ignorada en estas entradas.

El tiempo mediano a la primera protección fue nueve minutos y la
mediana hasta la señal admitida fue 18, con rango de 2 a 45.
La mediana entre llegada y nueva señal fue cuatro minutos. El recorrido
favorable mediano hasta la señal fue 18,2 puntos y en la M1 posterior
5,2 puntos. Ganadoras y perdedoras registran esperas totales medianas
de 18,5 y 18 minutos. Hay diferencias descriptivas tras la protección
de 2,5 y 8 minutos, respectivamente. Estos valores no establecen un
límite admisible ni permiten seleccionar de antemano.

Diez recuperaciones mantuvieron A y dieron −2,174680 R con B.
Nueve cambiaron A con el anterior intacto y dieron −1,828839 R.
En ambos grupos hubo tres ganadoras. Once de las 19 pierden con A
y con B, tres ganan igual, dos pasan a pérdida y tres se extienden.
B mejora el saldo de A en +0,772419 R dentro de esas 19, hasta
−4,003519 R. Al quitar la mejor ganadora queda −7,696454 R.

Las otras ocho comparten un hecho observado antes de abrir. La M1
de espera alcanzó A y dejó B vigente. Seis aperturas ya tenían
protección y aportan +1,190235 R. Dos también dependen de persistencia
y aportan +3,102375 R. El conjunto aporta +4,292610 R. Esta diferencia
de composición explica por qué atribuir las 27 a la persistencia o
eliminar solo las 19 a posteriori daría conclusiones equivocadas.
No se acredita una relación causal entre duración y pérdida.

## 4. Tratamiento causal de la persistencia

En el [inventario de oportunidades](p1-opportunities.tsv) permanecen los
1.342 candidatos de las 11:00 y los 1.387 de las 11:30. Las trayectorias
de espera registradas en P1T1 al primer corte incluyen 91 cancelaciones,
23 coincidencias materiales, seis casos sin vigencia determinada, tres
expiraciones y 32 geometrías documentales. La geometría por sí sola
no asegura la reserva, la elegibilidad o la apertura. La [traza de
espera](p1-waiting.tsv) distingue los eventos. Cada reloj vuelve a
reservar y evaluar la apertura de forma independiente.

- Con SC-B1 fijo y A, habilitar P1T1 desde Off añade 19 y 20 posiciones
  por −4,775938 y −5,775938 R según el corte. Con B añade 21 y 23
  posiciones por −0,901144 y −2,901144 R. La diferencia incluye las
  recuperadas con contacto previo de A.
- Al pasar de P0T0 a P1T0 con B se mantienen 56 de 62 identidades
  a las 11:00. Cambian seis entradas y nueve reservas. El saldo mejora
  +3,191377 R, incluido el cambio del 11 de octubre de 2022 de +1,308824
  a +3,692935 R. En la ventana amplia hay una apertura perdedora extra
  y la mejora es +2,191377 R. En A la diferencia es +3,025786 R en
  ambas ventanas.
- El paso de P1T0 a P1T1 reduce el saldo en −0,864913 R para A y B
  en ambas ventanas. La admisión conjunta incorpora el 19 de mayo de
  2023 con −1 R y adelanta la señal del 20 de marzo de 2025 dos minutos,
  de +0,737705 a +0,872792 R. El 3 de junio de 2024 cambia la reserva
  sin apertura por contacto previo del TP. La identidad de las demás
  posiciones compartidas se conserva.
- Entre las 19 altas originales, las ocho con inicio temprano aportan
  +2,087089 R, que pasan a −1,605845 R al retirar la mejor. Las otras
  once aportan −6,090609 R. Son grupos observados dentro de P1T1,
  distintos del resultado de volver a ejecutar el reloj restrictivo.
  Un reloj que espera puede sustituir una entrada. Ni la antigüedad
  ni la pertenencia temporal autorizan un nuevo filtro.

## 5. Interacción real con gestión

B1 directo se activa en 11 posiciones y B2 estructural en cinco en
cada ventana. Con B1 se preservan completas cuatro de cinco extensiones
favorables, con B2 las cinco. D50 mejora +3,463533 R frente a B.
D+B1 añade +5,117066 R frente a B y D+B2 +4,963533 R. Esos efectos
se midieron en la simulación conjunta de las piernas, con una unidad
inicial de riesgo. Las dos combinaciones reducen las cinco extensiones,
mantienen positivas las 28 ganadoras de B al primer corte y las 29
al segundo. La primera transforma siete pérdidas en ganancias y la
segunda tres.

Solo 27 posiciones a las 11:00 y 28 a las 11:30 justifican dos
piernas. En las restantes 36 y 38 se conserva una sola, incluidas las
aperturas exclusivas de B. En las trece divergencias originales D+B1
queda −1,349742 R por debajo de V4 y D+B2 queda −2,849742 R por
debajo. En las 19 altas dan −5,236196 y −3,889729 R respectivamente.
La protección aporta una mejora local reproducible y no subsana ambos
mecanismos.

Con Off, D+B1 da −1,046955 R y D+B2 −2,546955 R al primer corte.
Al reactivar P1T1 se incorporan 21 posiciones, con ocho ganancias
y trece pérdidas respecto de la gestión B sin parcial. En las series
gestionadas la diferencia conocida de reactivar la persistencia es
−2,133821 y −0,787354 R. A las 11:30 se incorporan 23 y las diferencias
son −4,133821 y −2,787354 R. El beneficio relativo de limitar frecuencia
no autoriza eliminar recuperaciones.

## 6. Frecuencia y reservas

Las [parejas por fecha](p1-pairs.tsv) y las [matrices anuales](p1-paired.tsv)
separan posiciones nuevas, eliminadas, ganadoras y perdedoras retiradas,
preservación económica, cambios de objetivo y reserva. Una sustitución
implica una baja y un alta. Las altas son posiciones que satisfacen
el contrato modelado de su brazo. Su legitimidad estratégica general
continúa pendiente.

D+B1 y D+B2 conservan exactamente las 63 y 66 aperturas de TP-B.
P0T0-B y P1T0-B abren 62 cada uno a las 11:00 pero comparten con B
principal 55 y 61 posiciones, respectivamente. Off-B baja a 42 o 43.
Eliminar la persistencia con B retira ocho ganadoras y trece perdedoras
al primer corte, ocho ganadoras y quince perdedoras al segundo.
La reducción de frecuencia queda pendiente de decisión del propietario.

En ambas ventanas todas las variantes con SC-B1 retiran cuatro posiciones
de V4, una ganadora y tres perdedoras. Las [cuatro trazas](p1-vetoes.tsv)
acreditan penetración B2 y cierre adverso B1 previos a la entrada, sin
colisión con ella. La ganadora del 25 de abril de 2025 aportaba
+5,234694 R. Su ausencia explica que V4 pase de +1,347247 a −3,887447 R
al retirar la mejor ganadora al primer corte. El efecto de los vetos es
coherente con la especificación experimental y no demuestra un defecto
de ejecución. Ninguna posición se restauró.

## 7. Alcance de las mejoras y clasificación

| Hipótesis | Clasificación | Alcance de la evidencia |
|---|---|---|
| I0, controles | DiagnosticOnly | Reproducción exacta del punto de partida. |
| I1, equivalencia V4 local y A | SupportedCandidate | Compatibilidad técnica demostrada. Como solución económica autónoma queda RejectedByEvidence. |
| I2, precedencia por pertenencia | InsufficientEvidence | La procedencia temporal es DiagnosticOnly. La mayoría de las divergencias no se separa por ese criterio. |
| I3, gestión | SupportedCandidate | Mitigación relativa y repetible de pérdidas frente a B en esta muestra. Las dos combinaciones tienen expectativa negativa. |
| J1, continuidad de identidad | SupportedCandidate | Las 19 recuperaciones pasan el contrato técnico existente. No se acredita un nuevo veto por pérdida de identidad. |
| J2, eficiencia del primer intento protegido | DiagnosticOnly | Se puede identificar el intento. Es InsufficientEvidence para anticipar deterioro económico o imponer una caducidad. |
| J3, política factorial como solución económica | RejectedByEvidence | Ninguno de los contrastes congelados sobre V5 produce saldo bruto conocido positivo. |
| SC-B1/B2 | DiagnosticOnly | Cuatro invalidaciones reproducidas y mantenidas. |

La clasificación describe hipótesis de MoneyWay bajo ADR 0027.
SupportedCandidate se limita a la proposición indicada en la tabla.
No acredita un algoritmo del mentor ni sustituye aprobación humana.

## 8. Decisión sobre V6

**No integrar.** La mejora material respecto del control negativo B
no alcanza expectativa positiva, ni conserva completas las extensiones
con gestión parcial. La opción de retirar persistencia reduce la
frecuencia y permanece negativa. V4 tampoco sostiene su saldo al quitar
la mejor operación. Los resultados de [los grupos](p1-groups.tsv) y el
[calendario completo](p1-calendar.tsv) quedan disponibles para auditoría.
No se añaden hipótesis tras observar los resultados.

## 9. Límites antes de una evaluación independiente

La población está expuesta y las hipótesis derivan de resultados previos.
Quedan pendientes la precedencia determinista de máximos y mínimos
importantes, la admisión temporal del histórico, una política de frecuencia
aprobada y evidencia de ejecución y costes. Se preservan incertidumbres
intravela y los dos resultados incompletos. Las aperturas son modeladas
con una M1 cerrada de espera, sin inferir secuencia de ticks ni acreditación
de precios Bid/Ask. No se han consultado Validation, HeldOut, H-RETRO-04,
P3 ni las poblaciones independientes propuestas. No procede consumir
una muestra independiente para elegir entre estas variantes.
