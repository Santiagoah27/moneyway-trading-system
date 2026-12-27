# Development · contraste previo al acceso firmado de I/J

**Resultado técnico.** En 75 fechas de julio a octubre de 2026, las
dos pasadas producen registros de 5.523.291 bytes con el mismo SHA-256
`141da8c53c065e752b4e051e7b0915946d68cef7b619547e622e7705570250aa`.
El control E/F/G conserva
`2fe346c8fa0ca5a8ff24b23819a5aba687ffeb00f73871400f172dcaf6b2a15e`.
No se modifica el protocolo para P1. Esta muestra permite verificar
las definiciones y aporta muy pocas posiciones para inferencia.

## Economía por ventana

Los resultados económicos coinciden en las dos ventanas. El [calendario](development-calendar.tsv)
y las [oportunidades](development-opportunities.tsv) conservan ambos
cortes por separado. Hay 152 candidatos por ventana. Cambian algunos
bloqueos, anclas, límites de observación e IDs asociados a la ventana.
No se cuentan las fechas dos veces.

| Variante | Posiciones | G/P/BE | Incompletas | R conocido | R sin mejor |
|---|---:|---:|---:|---:|---:|
| V4 y Off-A | 5 | 4/1/0 | 0 | +0,979031 | +0,211425 |
| Off-B | 5 | 4/1/0 | 0 | +3,346104 | +0,685058 |
| P0T0-A | 9 | 7/2/0 | 0 | +1,949555 | +1,017003 |
| P0T0-B | 9 | 6/2/0 | 1 | +4,424780 | +1,763734 |
| P1T0-A | 9 | 7/2/0 | 0 | +1,483273 | +0,715668 |
| P1T0-B | 9 | 6/2/0 | 1 | +4,424780 | +1,763734 |
| P1T1-A, I1 | 9 | 7/2/0 | 0 | +3,003433 | +0,862983 |
| P1T1-B | 9 | 6/2/0 | 1 | +6,698221 | +3,001592 |
| B1 y B2 | 9 | 6/2/1 | 0 | +6,698221 | +3,001592 |
| D50 | 9 | 6/2/0 | 1 | +4,617692 | +1,699153 |
| D+B1 y D+B2 | 9 | 7/2/0 | 0 | +4,850827 | +1,932288 |
| Off-D+B1 y Off-D+B2 | 5 | 4/1/0 | 0 | +2,162567 | +0,630527 |

Las [métricas](development-metrics.tsv) distinguen la suma conocida por
fecha elegible de la media en sesiones completas. En P1T1-B son
+0,089310 y +0,090517 R, respectivamente. El 25 de agosto, B sigue
incompleta al cierre del inventario. A gana +0,466270 R. Por esa
razón, el delta B menos A en ocho pares resueltos es +4,161058 R y
la diferencia de acumulados conocidos es +3,694788 R. Las nueve entradas
son idénticas, seis objetivos cambian y cuatro extensiones favorables
se conservan completas con B1/B2. D+B1 y D+B2 las reducen. Su diferencia
emparejada frente a B es −2,080529 R. No se interpreta la censura como BE.

## Identidad, pertenencia y espera

I1 coincide con el selector local de V4 en los prefijos comprobados.
Los dos cambios exclusivos de TP del 12 de agosto y 2 de octubre favorecen
a B en esta población pequeña. El primero usa dos referencias formadas
desde el ancla y el segundo usa dos anteriores. La pertenencia temporal
no discrimina por sí sola. No se registran bajas V4 por veto de SC en
estas fechas.

El principal mantiene las cinco aperturas de Off-B, incorpora cuatro y
eleva la frecuencia del 6,67 % al 12 %. Cambian cinco reservas, incluidas
las que no culminan en entrada. Las tres variantes con persistencia
tienen igual frecuencia. P0T0-B comparte seis aperturas con P1T1-B y
P1T0-B comparte ocho. La diferencia de +2,273441 R entre P1T1-B y
P1T0-B corresponde al cambio de intento del 7 de octubre. En los pares
resueltos que conservan la entrada el delta es 0 R.

| Fecha | Primera señal Bogotá | Llegada del SL | Nueva señal P1T1 | Identidad del objetivo local | R de B |
|---|---|---|---|---|---:|
| 22 jul | 09:16 | 09:30 | 09:42 | Conservada | −1 |
| 11 ago | 09:04 | 09:30 | 09:47 | Otra referencia, original intacta | +0,655488 |
| 25 ago | 09:48 | 09:50 | 09:52 | Conservada | N/D |
| 7 oct | 08:57 | 09:15 | 09:15 | Otra referencia, original intacta | +3,696629 |

El 7 de octubre la confirmación conjunta adelanta la señal dos minutos.
El 22 de julio y el 25 de agosto el inicio temprano del intento explica
el cambio respecto de P0T0. Las trazas de [espera](development-waiting.tsv),
[señales](development-signals.tsv) y [referencias](development-references.tsv)
permiten seguir los pivotes, contactos, precios y precedencia. El cambio
del objetivo local no demuestra por sí mismo que haya cambiado el escenario.

Véanse [reservas](development-slots.tsv), [pares individuales](development-pairs.tsv),
[comparaciones completas](development-paired.tsv), [atribución](development-attribution.tsv),
[efectos](development-effects.tsv) y [grupos](development-groups.tsv).
