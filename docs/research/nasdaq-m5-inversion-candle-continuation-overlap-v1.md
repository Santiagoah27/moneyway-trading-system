# Nasdaq · Vela de inversión y formación M5 de continuación V1

27/12/2026 · US100 OANDA Demo · investigación condicional.
[Protocolo previo](nasdaq-m5-inversion-candle-continuation-overlap-v1-protocol.md) · [Registro C](nasdaq-m5-inversion-candle-continuation-overlap-v1.ndjson) · [A/B publicados](nasdaq-m5-formation-retest-entry-quality-v1.ndjson).

## Qué muestra la mentoría

Revisión visual asistida, pendiente de adjudicación humana. Se leyeron localmente
fotogramas de `C:/MoneyWay/mentor-evidence/2026-06-30/Full-V1/Mentoria_20260630_06.mp4`
(SHA-256 `ede0f57d1e9a5a2c44e1e2b719f7fb033cfb8ec4bc71359263712c307fe2e996`,
verificado en el manifiesto) y la transcripción automática
`Mentoria_20260630_Full.txt` (`2bb0fd70715623820a1f6a0e64262731eea7a23a72ee683708fed65236dd719a`).
Tiempo de clase = tiempo del fragmento + 50 min. El eje de mercado muestra
lunes 29/06/2026 en UTC−5. Lecturas del cursor de TradingView, sin transferencia
de precios a los paquetes históricos MT5.

| Clase | Apertura M5 | Evidencia visible |
|---|---|---|
| 54:48–55:00 | 08:55 | Círculos sobre el máximo y el mínimo local previo. Se destaca la gran vela bajista que atraviesa ese mínimo. |
| 55:11,5 | 08:50 · C1 | El cursor indica mínimo 29.509,0. |
| 55:13 y 55:17 | 09:00 · C3 | El cursor indica máximo 29.418,8. |
| 55:20 | 08:55 · C2 | El cursor identifica la vela bajista señalada, cierre 29.406,2, por debajo del mínimo de C1. |
| 55:47–55:53 | 09:04 · M1 | Vela marcada antes de la habilitación posterior a C3. |

En 54:54–54:58 la transcripción denomina cambio estructural a la vela grande.
La lectura más consistente es SC bajista disponible a las 09:00. El círculo
inferior marca el mínimo local interno previo al último impulso. No permite
asignar con certeza un pivote del algoritmo, una mecha o su precio exacto.
La línea 29.546,0 identifica el máximo superado. No se usa como mínimo roto.
No se demuestra una inversión IFVG independiente en este ejemplo.

El hueco bajista se acota visualmente entre el máximo de C3 y el mínimo de C1,
aproximadamente 29.418,8–29.509,0. El cursor del dibujo se aproxima a 29.419,0.
Se distingue la caja dibujada de las lecturas de las velas. La hipótesis encaja
con MiddleCloseConfirmation. La formación se conoce a las **09:05**, cinco
minutos después del cierre de C2. El texto 55:44–56:16 explica el cierre
09:00–09:05 y 56:22–56:31 descarta la entrada. La M1 abierta 09:04 queda
fuera incluso si se conoce al mismo cierre. El recorrido posterior no autoriza
una entrada. El ejemplo se conserva como NO TRADE, sin resultado económico.

## Contratos y alcance

La [corrección humana del 13/10](../strategies/nasdaq/strategy-specification.md#13-5m-continuation-fvg)
permanece vigente. El ejemplo justifica contrastar C2 y deja abierta su
generalización. La formación obligatoria sigue siendo experimental y ninguna
ruta exige que el precio vuelva a la zona.

El [estudio contextual](nasdaq-m5-contextual-sequence-v1.md) y
`EvaluateM5ContextualSequenceUseCase.AssessContinuation` distinguen
`FormationAfterConfirmation` (cierra después, admite también C1 compartida)
y `FormationSequenceAfterConfirmation` (C1 debe abrir a partir de la confirmación).
La [tabla secundaria de triggers](nasdaq-m5-trigger-evidence-research-v1.md)
atribuye al primero la restricción del segundo. Para reproducir el software se
verificaron la condición de código y los protocolos. Ninguno de esos dos
perfiles aísla el cambio solicitado dentro del ciclo V5.

- A opcional y B estricta proceden del registro sellado. Se reutilizan las
  rutas, marcas y resultados de [la evaluación anterior](nasdaq-m5-formation-retest-entry-quality-v1.md).
- C añade a B una única excepción al inicio de la secuencia. Exige identidad
  de proveedor, instrumento, vela M5, tiempos y OHLCV de C2 con el disparador
  verificado, y C1/C3 contiguas. Reutiliza la detección, estado del origen y
  validación de la zona en cada corte. No acepta la zona original IFVG.
  C1 y C3 compartidas quedan en diagnósticos. No se sustituye una zona
  seleccionada después de una inversión o conflicto.
- Se comparte la evaluación de formación del comparador de investigación.
  B mantiene la condición estricta por defecto. Los motores congelados no
  cambian. C parte de la adquisición de V4 usada por V5, sin resultados del
  control como entrada. Se conservan H4 contextual, precedencia de la toma,
  SC B1, P1T1, SL-A obligatorio, reserva única y sin reentrada. Retroceso
  posterior a C3, realineación causal y minuto de espera. Se cotejan las
  identidades de trigger y origen contra B y, sin C2 seleccionada, las rutas
  estrictas. Si ninguna ruta cambia se exigen también señales y salidas idénticas.
- 75 fechas Development de 2026 con UTC+3 nominal, disponibilidad al cierre
  y horarios Bogotá. Las ventanas solapadas se informan por separado. El
  horizonte de salida se mantiene hasta primer hueco, fin o medianoche.
  Las aperturas y R son modelados. Sin costes acreditados, R neto N/D.

## Resultado emparejado

**C recupera una apertura de A frente a B, el 11/08.** La misma operación
explica toda la mejora. El ajuste adelanta formaciones reales bajo el detector,
pero no mejora la geometría de ninguna entrada conservada de B. La ventaja
económica de exigir formación con C2 frente al control opcional no se acredita.

| Fin exclusivo | Ruta | Operaciones / 75 | Frecuencia | R TP-A | R TP-B |
|---|---|---:|---:|---:|---:|
| 11:00 | A | 9 | 12,00 % | +3,0034 | +6,6982 |
| 11:00 | B | 3 | 4,00 % | +1,2775 | −0,3197 |
| 11:00 | C | 4 | 5,33 % | +1,6951 | +0,3358 |
| 11:30 | A | 9 | 12,00 % | +3,0034 | +6,6982 |
| 11:30 | B | 3 | 4,00 % | +1,2775 | −0,3197 |
| 11:30 | C | 4 | 5,33 % | +1,6951 | +0,3358 |

Ambas ventanas reproducen por separado los siguientes estadísticos de apertura.
G/P/I son ganadoras, pérdidas e incompletas. E y PF usan resueltas, DD es
la caída máxima de R cerrado acumulado cronológicamente y sin mejor descuenta
la mayor ganadora. PF sin pérdidas queda N/D. MFE/MAE son medianas en R
de la excursión garantizada hasta salida o último dato. Distancias medianas
efectivas en puntos y mediana del ratio individual. Ningún incompleto vale cero.

| Ruta | TP | G/P/I | E | PF | DD | Sin mejor | MFE | MAE | Entry–SL | Entry–TP | Beneficio/riesgo |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A | A | 7/2/0 | +0,3337 | 2,5017 | 1 | +0,8630 | 0,4177 | 0,4301 | 53,1 | 24,0 | 0,4663 |
| A | B | 6/2/1 | +0,8373 | 4,3491 | 1 | +3,0016 | 0,6555 | 0,4301 | 53,1 | 65,8 | 1,6648 |
| B | A | 3/0/0 | +0,4258 | N/D | 0 | +0,4514 | 0,2902 | 0,0410 | 103,6 | 37,5 | 0,2902 |
| B | B | 1/1/1 | −0,1598 | 0,6803 | 1 | −1,0000 | 0,6803 | 0,7716 | 103,6 | 87,9 | 0,6803 |
| C | A | 4/0/0 | +0,4238 | N/D | 0 | +0,8691 | 0,3540 | 0,0952 | 84,85 | 27,1 | 0,3540 |
| C | B | 2/1/1 | +0,1119 | 1,3358 | 1 | −0,3445 | 0,6679 | 0,4605 | 84,85 | 57,7 | 0,6679 |

- **C frente a B.** Tres aperturas idénticas, cero desplazadas, una añadida.
  Cero pérdidas y cero ganadoras eliminadas. Se recupera una de las seis
  aperturas netas de diferencia en frecuencia (+1,33 puntos porcentuales).
  El cambio de medianas se explica por composición. La ratio mediana TP-B
  incluso disminuye. Sin el 11/08, C vuelve exactamente a B.
- **C frente a A.** Una idéntica (11/08), dos desplazadas (02 y 07/10),
  una nueva (29/10, +0,1612 / −1 R) y seis desaparecidas sin reemplazo.
  Desaparecen dos pérdidas (−2 R, 22/07 y 18/09) junto a cuatro ganadoras
  (+2,0423 R) en TP-A. En TP-B salen las dos pérdidas, tres ganadoras
  (+1,6851 R) y la incompleta del 25/08. B y C tienen una incompleta
  distinta el 07/10. Las sumas TP-B entre A y C no son diferencias sobre
  idénticos desenlaces. Quedan cinco aperturas netas menos que A (−55,6 %).
- **SC**, resultados TP-A / TP-B por ventana. A tiene 8 aperturas
  (+2,5857 / +6,0427 R), B y C tienen las mismas 2 (+1,1163 / +0,6803 R).
  En cada ruta hay una SC incompleta en TP-B.
- **IFVG**. A tiene 1 apertura (+0,4177 / +0,6555 R), B tiene 1
  (+0,1612 / −1 R), C tiene 2 (+0,5789 / −0,3445 R). La única
  recuperación es IFVG, mientras la lectura del vídeo sugiere SC.

## Formación, cancelaciones y protección

| Fin | Claves SC / IFVG | Formaciones B / C | C2 por clave SC / IFVG | C2 por evento SC / IFVG | Realineaciones B / C |
|---|---|---|---|---|---|
| 11:00 | 18 / 20 | 18 / 21 | 6 / 5 | 4 / 4 | 12 / 17 |
| 11:30 | 18 / 21 | 18 / 22 | 6 / 6 | 4 / 5 | 12 / 17 |

Son claves reconstruibles con objetivo. Las claves que comparten evento se
cuentan una vez por trigger para atribución. En ambas ventanas la mediana
desde inversión hasta formación por clave formada pasa de 25 a 5 min.
El mínimo teórico se reduce de 15 a 5 min. Cinco eventos distintos con
formación en B y C adelantan 10, 10, 25, 30 y 50 min (mediana 25). Los
demás eventos C2 carecían de formación antes de terminar B. Se identifican
por ventana tres claves con inversión en C1 y seis en C3, solo diagnósticas.

La mediana desde inversión hasta apertura para las operaciones efectivamente
abiertas es 11 min en A, 29 en B y 33,5 en C. A no exige formación, por lo
que no tiene latencia de confirmación FVG comparable. C confirma antes y
añade una operación con 48 min de espera total. No acelera el fill de las
operaciones de B.

| Evento C2 | Trigger | C3 | Progresión y causa final en Bogotá |
|---|---|---|---|
| 15/07 IFVG | 09:05 | 09:10 | Continuación invertida 09:15. |
| 28/07 IFVG | 09:25 | 09:30 | AL y LL sin stop 09:36, objetivo local consumido 09:45. |
| 30/07 IFVG | 09:10 | 09:15 | Origen invalidado 09:25. |
| 11/08 IFVG | 09:00 | 09:05 | Recuperación por persistencia, apertura 09:48. |
| 19/08 SC | 09:30 | 09:35 | LL y AL sin stop 09:54, toma opuesta y colisión 09:57. |
| 26/08 SC | 09:15 | 09:20 | LH y AH sin stop 09:25, protección perdida 10:10. |
| 14/09 IFVG | 11:05 | 11:10 | Solo 11:30, origen invalidado 11:20. |
| 18/09 SC | 09:55 | 10:00 | Señal 10:06, objetivo tocado antes de abrir en ambos TP. Sin reentrada. |
| 01/10 SC | 09:35 | 09:40 | Sin stop 09:46, continuación invertida 09:55. |

El 11/08 la toma AL ocurre a las 08:47. La zona de origen bajista tiene
C1 08:40. Su inversión cierra a las 09:00. La continuación alcista tiene
C1 08:50, C2 08:55 y C3 09:00, rango 29600,5–29624,3, disponible 09:05.
La ruta estricta forma 09:55 y se invierte a las 10:10. En C, a las 09:29
falta SL. El pivote se confirma 09:30. Un nuevo retroceso desde 09:42 permite
realineación 09:47 y apertura a 29675,8 con SL 29643,0 y TP 29689,5 /
29697,3. Coincide con la apertura original de A. Se distinguen una zona
anterior y otra nueva aun compartiendo velas.


## Casos prioritarios · Bogotá

Comprobación independiente de barras cerradas en el paquete Development
de octubre `6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b`.
La convención fija resta tres horas al tiempo nativo para obtener UTC.

- **02/10 SELL, SC 09:45.** C1 09:35 mínimo 31001,1. La C2 09:40 cierra
  31016,4 y C3 09:45 tiene máximo 31028,2. Ni cierre central inferior ni
  hueco bajista al corte 09:50. Primera secuencia admisible 09:45/50/55,
  disponible 10:00. Retroceso 10:01, señal 10:03 y apertura 10:04.
- **07/10 BUY, SC 08:55.** C1 08:45 máximo 30991,6. C2 08:50 cierra
  30998,6. C3 08:55 tiene mínimo 30989,2. El desplazamiento central cumple,
  pero hay 2,4 puntos de solapamiento de rangos a las 09:00. Primera
  secuencia admisible 09:10/15/20, disponible 09:25. Retroceso 09:30,
  señal 09:32 y apertura 09:33.

| Fecha | Ruta | Apertura | Precio | SL | Riesgo | Distancia TP-A / TP-B | Ratio A / B | R realizado A / B |
|---|---|---|---:|---:|---:|---|---|---|
| 02/10 | A | 09:52 | 30990,0 | 31049,3 | 59,3 | 23,9 / 157,8 | 0,4030 / 2,6610 | +0,4030 / +2,6610 |
| 02/10 | B y C | 10:04 | 30920,1 | 31049,3 | 129,2 | 37,5 / 87,9 | 0,2902 / 0,6803 | +0,2902 / +0,6803 |
| 07/10 | A | 09:16 | 30994,4 | 30976,6 | 17,8 | 38,1 / 65,8 | 2,1404 / 3,6966 | +2,1404 / +3,6966 |
| 07/10 | B y C | 09:33 | 31042,7 | 30976,6 | 66,1 | 54,6 / 189,4 | 0,8260 / 2,8654 | +0,8260 / N/D |

Las aperturas B y C de estas fechas comparten stop con A. Los 12 y 17 minutos
adicionales proceden de esperar una formación y un nuevo ciclo M1. Ninguna
de estas dos aperturas adelantó su formación al permitir C2. La exigencia
geométrica explica por qué se mantiene la espera. En TP-B del 07/10 el
objetivo también cambia y queda incompleto.

## P1 · diagnóstico de tiempos únicamente

Se reutilizaron las [129 filas publicadas](nasdaq-m5-formation-retest-entry-quality-v1-p1.tsv).
En 11:00 los retrocesos se reparten en 24 antes de +5 min, 20 desde +5
hasta antes de +15 y 19 a partir de +15. En 11:30 son 25, 20 y 21.
La banda intermedia incluye en cada ventana 13 SC y 7 IFVG, con 9 ganadoras,
10 pérdidas y una incompleta de TP-B original. Incluye 8 de las 24 pérdidas
comunes principales y 6 de las 22 ganadoras comunes. Estos conteos se solapan.
La banda solo describe el reloj de los intentos originales. No acredita C2,
protección, entradas recuperadas ni ganancias. No se ejecutó P1 ni se
accedió a Validation o HeldOut.

## Reproducibilidad y decisión

[Comparador C](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqM5InversionCandle.cs) · [pruebas focalizadas](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqM5InversionCandleTests.cs) · [prueba histórica](../../tests/integration/MoneyWay.IntegrationTests/NasdaqM5InversionCandleDevelopmentTests.cs).

La primera ejecución histórica se detuvo al detectar la pérdida del vínculo C2
en una recuperación tras esperar protección. La reconstrucción original de
P1T1 vuelve a generar zonas estrictas al valorar el intento posterior. El
adaptador experimental ahora conserva el prefijo de C2 y vuelve a vincular
solo ese intento ya seleccionado. Exige coincidencia de señal, retroceso,
pivote, geometría, referencias, instante y claves de reserva. La comprobación
sigue activa. No se modificó el selector congelado ni se usó la salida económica
para elegir un intento.

El test `M5InversionCandleDevelopment` usa las variables del estudio anterior
`MONEYWAY_BINDING_DEVELOPMENT_ROOT` y `MONEYWAY_STUDY_PROTOCOL`.
El modo ordinario coteja el registro publicado. La exportación inicial
requiere `MONEYWAY_M5_OVERLAP_EXPORT=1` y un destino inexistente.
La integración comprueba las 75 fechas, dos ventanas, disparadores y
órdenes temporales y fija los ejemplos de 11/08, 18/09, 02/10 y 07/10.

| Registro UTF-8 LF | SHA-256 |
|---|---|
| Protocolo | `f5f00af8135cebab49cf9d6c597c1064446d2cf43f4cf649da924efdccc37b69` |
| A/B reutilizados | `1db06fbc4436893f35e1d247d2302d3e4d3e5f9bf28aa0d723186d01f3e0f229` |
| C, 150 filas | `3ebafc56685c766baccf87cb819cdcb2d2cc5398c7b487fcb11a940a212eef92` |

Se verificó por separado la geometría de las tres barras M5 en los cinco
paquetes Development fijados por huella. En las 37/38 rutas que alcanzaron
el corte +5 min, la dirección, el cierre central, el hueco y los límites
calculados desde OHLC coincidieron con las 11/12 selecciones y 26 descartes
por ventana. Una ruta por ventana había terminado antes de ese corte.

Compilación final sin advertencias ni errores. Pruebas focalizadas 21/21.
Dos ejecuciones históricas satisfactorias tras corregir el enlace de C2,
con el mismo NDJSON. Verificados los 31 archivos del inventario de código
y dependencias de V5. Regresión de la solución con 5.182 aprobadas, cero
fallos y 60 omitidas, incluida la prueba histórica ejecutada por separado.
Mínimos muestreados en GiB de disco, RAM y margen de compromiso, respectivamente,
19,012, 4,097 y 10,691.

| Decisión | Resultado |
|---|---|
| InversionCandleIdentityResolved | Parcial. C2 visual defendible, pivote exacto y adjudicación humana pendientes. |
| ContinuationOverlapSupported | Sí, como hipótesis C2 y posibilidad observada. Universalidad sin resolver. |
| ArtificialLatencyDemonstrated | Sí en formación para cinco eventos comparables. No atribuible a C2 en los dos casos de octubre. |
| FrequencyRecovered | Parcial, 3 a 4 frente a 9. |
| EconomicImprovementObserved | Sí frente a B en bruto, concentrada en una apertura. Sin mejora frente a A. |
| IntegratedV6CandidateSupported | FALSE |
| IndependentHoldoutPreserved | TRUE |
| DemoPromotionAuthorized | FALSE |

Sin admisión canónica, ejecución de broker ni cambios en Demo, ACTIVE,
collector o MT5. La evidencia no sustenta una mejora económica material
replicable. **Se recomienda cerrar** la investigación de
solapamientos M5 con C como referencia experimental archivada.
