# Nasdaq M5 · Resolución contextual del Stop Loss estructural V1

**El perfil 1/1 omite un LH confirmado en otras dos escalas. El TP se toca antes de la apertura. Ningún brazo añade operaciones.** La pregunta que sigue abierta es cuánto dura el setup mientras se forma protección. En seis eventos distintos de B aparece después un HL/LH sin cancelación observada en las comprobaciones realizadas.

Estado experimental `candidate`, US100 OANDA, Development nominal UTC+3. Los resultados de 75 fechas describen esta muestra. El [concepto confirmado](../strategies/nasdaq/strategy-specification.md#15-stop-loss) de protección HL/LH por mecha se mantiene. Selección, equivalencia con la intención del mentor, offset y ejecución permanecen sin resolver. Sin promoción de B1, Integrated V5, admisión canónica, señal ni orden.

## Evidencia y reproducción

| Archivo UTF-8 LF | SHA-256 |
|---|---|
| [Protocolo previo](nasdaq-m5-contextual-structural-stop-loss-resolution-v1-protocol.md) | `5ae69535a8894677c13fbd184547add15f870b1adfd72384ef88cbd8bd1430b8` |
| [Atribución por fecha, candidato y condición SC](nasdaq-m5-contextual-structural-stop-loss-resolution-v1.ndjson) | `59b9d263a276752898c1d46a948f62654ca3e84ac0c9fd1ed8ca8bb6f4202bb8` |
| [Métricas](nasdaq-m5-contextual-structural-stop-loss-resolution-v1-metrics.json) | `c05bee794bf21eb16328cdff3e0c5f5ff7ad0d948ea05223570448e5b93217d7` |

Con los cinco paquetes originales autorizados, definir `MONEYWAY_BINDING_DEVELOPMENT_ROOT` en la raíz local y `MONEYWAY_STUDY_PROTOCOL` en la ruta absoluta de [la población](nasdaq-integrated-development-v1.json). Compilar secuencialmente y ejecutar con la exportación desactivada.

```powershell
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~ContextualStopDevelopmentComparison
```

El [comparador](../../tests/integration/MoneyWay.IntegrationTests/NasdaqContextualStopDevelopmentTests.cs) reproduce V4, coteja cada ventana completa y vuelve a calcular las 72 configuraciones. La exportación inicial usa creación exclusiva. Cada fila diaria enlaza paquete, horizonte, ventana y objetivo. Dentro de cada corrida, buscar la misma clave en `inventory`, `resolved`, `origins` para SC, `waits` para bloqueos y `variants[].row.cases`. El evento se identifica por MarketEventId, la asociación por candidato y objetivo. Comparar `originalSlot` con `row.slot` y sus claves para asignar una apertura. Un resultado de sesión no se atribuye a claves fuera de su reserva.

Los inventarios de pivotes incluyen los descartados, lado, relación, predecesor, formación, confirmación, disponibilidad nominal y primer cierre adverso. Las coordenadas de cuerpo, mecha protectora, origen del disparador y veto SC son independientes. El [selector](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqContextualStop.cs) se limita a la evidencia cerrada en la primera realineación. El [adaptador](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqContextualStopComparison.cs) mantiene TP-B, geometría, reserva y simulador V4. Los diagnósticos posteriores nunca se convierten en nueva señal. [Pruebas de límites](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqContextualStopTests.cs).

## Atribución de bloqueos

En ambas ventanas hay 152 cruces originales. Con objetivo A llegan 21 asociaciones a señal, de las cuales 11 carecen de SL en 8 eventos de 8 fechas, 4 SC y 4 IFVG. Con objetivo B llegan 31 y se bloquean 20 en 15 eventos de 14 fechas, 8 SC y 7 IFVG. El segundo conjunto incluye al primero.

**Causa en el control.** Todas tienen pivotes previos y relaciones válidas históricas. Todas las referencias HL/LH 1/1 anteriores perdieron vigencia por cierre estricto. El giro final es LL en 5/13 asociaciones y HH en 6/7, respectivamente. No se encontró bloqueo por cobertura, demora, falta de predecesor, último superviviente del lado incorrecto ni ambigüedad de orden 1/1. El mecanismo de supervivencia ya descarta referencias rotas. No hay evidencia de un defecto del detector.

**Sensibilidad a las reglas.** Una asociación de cada inventario depende del perfil. Quedan 10/19 asociaciones, 7/14 eventos sin protección demostrable entre las hipótesis ensayadas. No se puede establecer una ausencia universal de estructura visual. C rechaza por pertenencia ambigua 4/10, predecesor roto 4/6, falta de relación corporal 2/3 y giro roto 1/1. D carece de escala previa en 8/16, registra conflicto en 2/2 y memoria rota en 1/2. Son diagnósticos de algoritmos distintos sobre los mismos casos.

### Bloqueos individuales y espera

Hora de Bogotá. AB indica presencia bajo ambos objetivos. AL/LL son compras tras mínimos de Asia/Londres y AH/LH ventas tras máximos. Dos claves en una celda corresponden a un solo evento. La columna posterior usa la primera confirmación 1/1 protectora frente al precio de la señal original. TP es el primer contacto del TP-B local en M1 tras la señal, separado del objetivo de sesión. Se observan cancelaciones hasta la confirmación o el fin del horizonte. Las horas son cierres observables.

| Fecha | Objetivo y liquidez | Evento | M1 | Protección posterior, precio y minutos | Incidencias relevantes |
|---|---|---|---|---|---|
| 15 jul | B LL | IFVG | 09:07 | 10:15 · 29414,0 · 68 | IFVG invalidado 09:20 |
| 22 jul | B LH | SC | 09:16 | 09:30 · 29115,6 · 14 | Sin veto observado |
| 24 jul | AB AL | SC | 09:47 | — | B2 09:20, B1 09:35, TP 10:00 |
| 28 jul | AB AL y LL | IFVG | 09:36 | — | TP 09:45, objetivo y toma opuesta 10:47 |
| 11 ago | B AL | IFVG | 09:04 | 09:30 · 29643,0 · 26 | Sin veto observado |
| 13 ago | AB LH y AH | IFVG | 09:51 | 10:10 · 30146,1 · 19 | Sin veto observado |
| 17 ago | B LL y AL | IFVG | 08:52 | 11:00 · 30141,8 · 128 | Solo extendida, IFVG invalidado 09:05, TP 10:05 |
| 19 ago | B LL y AL | SC | 09:36 | — | TP 09:38, toma opuesta 09:57 |
| 25 ago | B LL | SC | 09:48 | 09:50 · 29136,9 · 2 | Misma semilla, sin veto observado |
| 26 ago | AB LH y AH | SC | 09:22 | 10:00 · 29213,3 · 38 | Sin veto observado |
| 4 sep | AB AH | IFVG | 09:20 | — | TP 09:21, objetivo y toma opuesta 09:57 |
| 4 sep | B LL | SC | 10:29 | 10:55 · 29451,9 · 26 | B2 10:20, B1 10:35 |
| 21 sep | AB LH | IFVG | 09:54 | — | IFVG invalidado 09:55 |
| 1 oct | AB LL | SC | 09:37 | 10:50 · 30322,4 · 73 | TP 09:40, B1 y B2 10:10 |
| 7 oct | AB LL | SC | 08:57 | 09:15 · 30976,6 · 18 | Sin veto observado |

`ProtectionUnavailableAtFirstRealignment` se mantiene en todo el inventario. `ProtectionBecomesAvailableLater` ocurre en A para 6 asociaciones / 4 eventos en ambas ventanas y en B para 11/9 hasta las 11:00 exclusivas y 13/10 hasta las 11:30. No se perdió soporte FVG seleccionado antes del primer corte posterior en estos casos. Al descontar TP consumido, objetivo, toma opuesta, invalidación IFVG, soporte y vetos B1/B2 quedan 5 asociaciones / 3 eventos en A y 8/6 en B en ambas ventanas. La continuidad de M1, elegibilidad de una nueva señal y derecho de reserva durante una hipotética espera siguen sin demostrar.

Solo **una** semilla pendiente 1/1 se convierte en esa protección. El 25 de agosto faltaba el vecino derecho del mínimo de 09:40. El 24 de julio el mínimo 28128,8 fue superado por 28119,8. El 4 de septiembre el mínimo 29446,9 era inferior al precedente 29459,7. El HL de las 10:55 corresponde a otra vela, abierta a las 10:45. Ninguno de los tres se trasladó hacia atrás.

## Comparación al primer corte

Idéntica en ambas ventanas. Cada cifra de protección expresa asociaciones / eventos. Los conteos de ambigüedad, invalidación y espera son concurrentes. Una invalidación indica al menos una referencia pertinente perdida en el inventario del brazo, incluso cuando sobrevive otra. Pendiente significa vecindario derecho incompleto del perfil, sin exigir que termine en HL/LH. D requiere confirmación previa al cruce. Una geometría puede acabar en conflicto de reserva.

| Objetivo | Brazo | SL y geometría | Eventos SC + IFVG | Recuperadas | Ambiguas | Invalidadas | Pendientes | Reservas |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| A | Control y B1x1 | 10/7 | 5 + 2 | 0 | 0 | 21/15 | 5/3 | 7 |
| A | B2x2 | 4/3 | 1 + 2 | 1/1 | 0 | 21/15 | 7/5 | 3 |
| A | B3x3 | 2/2 | 1 + 1 | 1/1 | 0 | 20/14 | 9/7 | 2 |
| A | C | 4/3 | 2 + 1 | 0 | 7/5 | 5/4 | 5/3 | 3 |
| A | D | 0 | 0 + 0 | 0 | 4/2 | 9/7 | 0 | 0 |
| B | Control y B1x1 | 11/8 | 6 + 2 | 0 | 0 | 31/23 | 7/5 | 8 |
| B | B2x2 | 5/4 | 2 + 2 | 1/1 | 0 | 31/23 | 8/6 | 4 |
| B | B3x3 | 3/3 | 2 + 1 | 1/1 | 0 | 29/21 | 16/13 | 3 |
| B | C | 4/3 | 2 + 1 | 0 | 13/10 | 7/5 | 7/5 | 3 |
| B | D | 0 | 0 + 0 | 0 | 4/2 | 11/9 | 0 | 0 |

### Interacciones y diferencias de reserva

- **4 de septiembre, AH SELL.** En el IFVG de 09:10 el máximo de 08:55, formado a las 09:00 en 29653,1, supera 29606,2 en 1/1. Los perfiles 2/2 y 3/3 lo comparan con 29655,0 de 07:25. Lo confirman como LH a las 09:10 y 09:15. La mecha coincide con el ancla por esta clasificación independiente. A las 09:20 sigue vigente. Señal 29563,2, riesgo 89,9 y TP 29556,2 a 7,0 puntos. La reserva termina en `TargetTouchedBeforeModeledEntry` a las 09:21. Ningún reintento.
- **4 de septiembre, LL BUY.** SC de 10:15 bajo objetivo B. B2 veta por mecha a las 10:20, B1 conserva a las 10:29 y veta por cierre a las 10:35. Ningún perfil aporta SL a las 10:29. La divergencia sigue siendo documental. El otro SC vetado en la señal, 24 de julio, ya carecía de SL. Las tres condiciones SC tienen idéntica economía en cada brazo. V4 retiene `ScInvalidationUndefined`.
- **12 de agosto, LH SELL.** Único conflicto entre perfiles activos. A las 10:11 el control usa 29841,4 de 09:35 confirmado a las 09:45. Ambas escalas mayores usan 29843,9 de 09:45 confirmado a las 10:00 y 10:05. Con apertura 29776,3 y TP 29752,3, el riesgo sube de 65,1 a 67,6 y el cierre pasa de +0,368664 a +0,355030 R. Se conserva la identidad de apertura y cambia la protección.
- Las otras aperturas del control son SC. El 31 de agosto y 2 de octubre solo C y 1/1 las conservan. La del 21 de octubre solo sobrevive en 1/1. El 18 de septiembre, exclusivo de B, los tres perfiles estrictos conservan el mismo SL y pérdida. D descarta todas.
- Los conflictos de doble clave de 29 de julio, 24 de agosto y 29 de octubre quedan sin operación. B2x2 conserva el del 24 de agosto y C el del 29 de octubre. Las demás diferencias de referencia en esas fechas solo cambian documentación y reservas.

## Economía bruta modelada

Cada fila cubre 75 sesiones. Aperturas preservadas por fecha, claves e instante. Cero aperturas nuevas y cero resultados incompletos. Los guiones indican valor indefinido. Distancias medias en puntos de apertura, cociente medio por operación, expectativa por cierre y drawdown máximo en R. No hay evidencia suficiente para R neto.

| Objetivo | Brazo | Conservadas / eliminadas | Frecuencia | G/P | SL / TP | Recompensa/riesgo | R bruto | E[R] | R/sesión | PF | DD |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A | Control y B1x1 | 4/0 | 5,33 % | 4/0 | 56,45/25,45 | 0,49476 | +1,979031 | 0,49476 | 0,02639 | — | 0 |
| A | B2x2 y B3x3 | 1/3 | 1,33 % | 1/0 | 67,60/24,00 | 0,35503 | +0,355030 | 0,35503 | 0,00473 | — | 0 |
| A | C | 2/2 | 2,67 % | 2/0 | 43,85/22,85 | 0,58532 | +1,170641 | 0,58532 | 0,01561 | — | 0 |
| A | D | 0/4 | 0 % | 0/0 | — | — | — | — | — | — | — |
| B | Control y B1x1 | 5/0 | 6,67 % | 4/1 | 55,78/38,04 | 0,72876 | +0,979031 | 0,19581 | 0,01305 | 1,97903 | 1 |
| B | B2x2 y B3x3 | 2/3 | 2,67 % | 1/1 | 60,35/56,20 | 1,00991 | −0,644970 | −0,32249 | −0,00860 | 0,35503 | 1 |
| B | C | 2/3 | 2,67 % | 2/0 | 43,85/22,85 | 0,58532 | +1,170641 | 0,58532 | 0,01561 | — | 0 |
| B | D | 0/5 | 0 % | 0/0 | — | — | — | — | — | — | — |

C elimina también la pérdida de B. Su R agregado en B aumenta con menos operaciones y ninguna referencia recuperada. La muestra no demuestra superioridad, rentabilidad ni equivalencia estratégica.

**Única implementación recomendada.** Investigar persistencia del setup y primera realineación ejecutable tras la confirmación de protección. Congelar antes de medir cómo exigir señal M1 nueva, vigencia del mismo escenario, TP intacto, ausencia de cancelaciones y reserva aún disponible. Mantener V4 como control y toda espera fuera de la operativa.
