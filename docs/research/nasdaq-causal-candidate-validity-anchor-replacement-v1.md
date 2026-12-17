# Nasdaq · vigencia del candidato y sustitución causal del ancla V1

`EXP-NQ-CAUSAL-CANDIDATE-VALIDITY-V1` · investigación MoneyWay bajo
[ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md).
No concede admisión canónica, reentrada ni progresión estratégica.

## Evidencia y autoridad

La [especificación Nasdaq](../strategies/nasdaq/strategy-specification.md) y el
[catálogo](../strategies/nasdaq/rule-catalog.md) documentan en el paso 3 la revisión humana
del video 3, aproximadamente 06:20–06:40, 07:50–09:15 y 08:50–10:55.
Antes del paso 4, una extensión válida del mismo lado conserva un único candidato pendiente,
actualiza el extremo y la referencia estructural pertinente y preserva el historial. No hay
un máximo numérico de extensiones. Una mecha por sí sola no confirma ni cancela el candidato.
La elección determinista de la referencia relevante y la precedencia intrabar siguen abiertas.

La revisión humana del 3 de octubre de 2026, video 3 alrededor de 04:15–04:30,
07:55–08:25 y 10:35–10:55, documenta la invalidación terminal ante una toma relevante
decisiva desalineada con H4. El contacto exacto con un objetivo activo antes de completar
la entrada cancela ese candidato. Ningún patrón posterior lo reactiva. Se conservan los
prerrequisitos de [ADR 0003](../decisions/0003-define-canonical-replay-prerequisite-gating.md)
y el alcance de [ADR 0026](../decisions/0026-define-nasdaq-wickfill-scenario-2-applicability.md).

[V2](nasdaq-conditional-h1-lifecycle-v2.md) conserva la abstención ante sustitución sin resolver.
[V3](nasdaq-conditional-h1-lifecycle-v3.md) ensaya una mecha estrictamente más lejana y vuelve a
calcular el contexto. Esta operacionalización es experimental. La documentación de
[TradingView sobre simulación intrabar](https://www.tradingview.com/pine-script-docs/concepts/strategies/)
explica por qué inferir trayectorias desde OHLC requiere supuestos. Aquí las colisiones se dejan
sin ordenar. Esa fuente no establece reglas de MoneyWay.

## Comparación

`NasdaqCausalCandidateValidity.Compare` recibe en orden los prefijos del
[seguimiento](nasdaq-causal-crossing-confirmation-follow-up-v1.md). Cada corte conserva nivel,
lado, M1 original, ancla inicial, evidencia disponible, OHLC y hashes. Se comprueban sesión,
continuidad, identidad, orden de recepción y que la evidencia anterior siga idéntica. El límite
del llamador es `StrategyReplayContext.AsOfUtc` en replay, o el reloj condicional del recibo
en la investigación retenida. Cada rama conserva su primer estado terminal.

- **A** conserva el ancla y la instantánea estructural del cruce original. Se aplica
  [disponibilidad B](nasdaq-causal-m5-structural-reference-availability-v1.md), estrictamente
  anterior al inicio de la M1 demostrada, y el control original de penetración opuesta.
- **B** empieza con la misma prueba causal. Mientras espera, compara el extremo de cada M5 cerrada
  con el último aceptado mediante `NasdaqConditionalH1LifecycleProjectorV3.Extends`. Exige máximo
  mayor para SELL o mínimo menor para BUY y penetración verificada de la referencia original.
  La extensión no constituye un nuevo cruce. Se recalculan SC e IFVG contra el ancla propuesta.
  Una confirmación simultánea contra el contexto previo o propuesto, o una toma opuesta concurrente,
  bloquea la revisión. La igualdad conserva el ancla.
- **C** conserva la geometría de A y evalúa la evidencia de cancelación por separado.
  Un objetivo ya seleccionado debe estar vinculado a referencias opuestas del inventario y a sus
  velas fuente. Solo cuenta el contacto M1 desde la selección observable. Una penetración opuesta
  sin dirección validada queda registrada, con vigencia sin resolver. Un disparador activo previo
  no existe en esta fase, por lo que no se presupone una invalidación de zona posterior al paso 4.
  La falta de cancelación demostrable nunca confirma vigencia. El cierre exclusivo termina la búsqueda.

Para cada revisión de B se congela la geometría de velas cerradas hasta la apertura de la M5
de reemplazo. Todas deben estar disponibles al recibirse esa M5 cerrada. Este corte adicional
solo sirve para confirmaciones posteriores y nunca adelanta el conocimiento a la apertura ni
redefine la disponibilidad previa al cruce. El arbitraje conserva la M1 dentro del ancla inicial
y contrasta las nuevas referencias SC con el ancla revisada. Se conserva la identidad de cada
zona IFVG. No se usa movimiento posterior para escoger entre ramas.

## Horario de Bogotá

- La revisión del video 3 alrededor de 04:15–04:30, `NQ-TIME-002` y el cambio
  `0d1ffe7` del 9 de septiembre de 2026 sustentan [08:30, 11:00) en la especificación,
  la definición publicada y el reloj canónico. A las 11:00 termina el progreso incompleto.
- El encargo original del propietario del 20 de noviembre, adjunto
  `38179fc2-310b-4893-ad33-8ddbf68f52b6`, consultado directamente, confirma preparación
  a las 08:00 y [08:30, 11:30) para nuevos setups y entradas. El cambio `3018564`
  registró [la configuración versionada](nasdaq-trading-window-1130-alignment-v1.md).
  El encargo actual reafirma ese horario del proyecto. Se usa en esta comparación.
- [ADR 0028](../decisions/0028-define-candidate-nasdaq-session-windows.md) regula Asia y Londres.
  No cambia el fin de la entrada. La discrepancia entre la intención actual y la definición
  publicada requiere corrección separada, versionada y auditada. No se alteró ninguno de los
  dos límites, la observación programada, el despliegue ni el tratamiento de posiciones abiertas.

## London High del 17 de diciembre de 2026

El nivel 26785.6 fue cruzado en la M1 09:31–09:32, recibida en 18512 a las 09:32:07.108952.
La M5 previa se había recibido en 18510 a las 09:30:09.263867. La M5 original 09:30–09:35
mantiene máximo 26828.1 y referencias 26675.8 y 26626.0 en A y C. Las horas son de Bogotá.
Los precios se muestran con decimal de punto y una décima.

| Cierre | Recibo | Disponible | Máximo | Supera | Máximo activo B | Referencia M5 previa B | Resultado |
| --- | ---: | --- | ---: | --- | ---: | ---: | --- |
| 09:35 | 18515 | 09:35:07.591692 | 26828.1 | Inicial | 26828.1 | 26675.8 | IFVG alcista excluida |
| 09:40 | 18520 | 09:40:08.209880 | 26881.6 | Ambos | 26881.6 | 26710.1 | En espera |
| 09:45 | 18525 | 09:45:08.029877 | 26908.7 | Ambos | 26908.7 | 26799.2 | En espera |
| 09:50 | 18530 | 09:50:06.271183 | 26998.9 | Ambos | 26998.9 | 26849.2 | En espera |
| 09:55 | 18535 | 09:55:09.100777 | 27003.1 | Ambos | 27003.1 | 26888.7 | En espera |
| 10:00 | 18540 | 10:00:08.610655 | 27033.0 | Ambos | 27033.0 | 26956.0 | En espera |
| 10:05 | 18545 | 10:05:08.684262 | 27049.6 | Ambos | 27049.6 | 26983.9 | En espera |
| 10:10 | 18550 | 10:10:07.052477 | 27092.7 | Ambos | 27092.7 | 26967.2 | En espera |
| 10:15 | 18555 | 10:15:07.208751 | 27117.9 | Ambos | 27117.9 | 27025.2 | En espera |
| 10:20 | 18560 | 10:20:07.789690 | 27114.5 | Solo original | 27117.9 | 27025.2 | En espera |
| 10:25 | 18565 | 10:25:06.435110 | 27095.5 | Solo original | 27117.9 | 27025.2 | En espera |
| 10:30 | 18570 | 10:30:08.042632 | 27093.7 | Solo original | 27117.9 | 27025.2 | En espera |
| 10:35 | 18575 | 10:35:07.756274 | 27072.0 | Solo original | 27117.9 | 27025.2 | En espera |
| 10:40 | 18580 | 10:40:07.881610 | 27065.4 | Solo original | 27117.9 | 27025.2 | IFVG bajista |

Cada fila «Ambos» acepta el ancla de la M5 que termina en ese cierre. Entre 10:20 y
10:40 se conserva la de 10:10–10:15. Además de la referencia de M5 previa, B conserva
26626.0 en las otras cinco selecciones de cada revisión, con sus fuentes separadas.
Las ocho sustituciones corresponden a la misma identidad de cruce. Su vigencia estratégica
queda `unresolved` en cada fila.

Hasta 10:35 las tres ramas devuelven `ConfirmationUnavailable` sin SC ni IFVG compatibles.
La inversión alcista de 09:35 falla por dirección. A las 10:40, cierre 27040.7, las tres
registran cero SC y una IFVG bajista de la misma zona 27049.6–27069.7 formada a las
10:15. Se verifica el mismo identificador de evento y zona, `CrossingBeforeConfirmation`
y arbitraje `SingleBranch`. La formación de la zona coincide con el último cierre de
reemplazo, pero su inversión es posterior. No apareció una confirmación más temprana.

No se observó toma contraria ni se aportó un objetivo activo seleccionado para este cruce
independiente. No se probó invalidación. El [diagnóstico H4](nasdaq-causal-h4-directional-compatibility-v1.md)
continúa indeterminado en los seis cortes. V2/V3 conservan la abstención terminal original.
El caso demuestra asociación documental, sin establecer un paso 3 estratégicamente admitido.

## Verificación y dependencias

`NasdaqConditionalH1CoverageTests.LondonHighFollowUp` fija las publicaciones originales y
sus hashes. Se conservan el hueco M1 del 14, referencias distintas del 15, orden pendiente
del 16, ausencia de cruce inicial de Asia High el 17, cobertura H1 estricta y condicional,
las tres variantes de disponibilidad y los cuatro empates rechazados por disponibilidad B.
Las pruebas sintéticas verifican simetría, extensión estricta, igualdad, colisiones, objetivo
establecido, oposición, continuidad, temporización, exclusión de las 11:30 e invariancia del prefijo.

La integración experimental sigue necesitando ligar una decisión H4 y una toma relevante a
la misma secuencia, establecer el objetivo vigente, transportar las cancelaciones y conservar
la incertidumbre ante eventos simultáneos o disparadores distintos. También hay que separar
la vigencia de la dirección de la de cada referencia revisada y mantener la trazabilidad de
los cortes de entrada. El reloj condicional, la procedencia y la semántica del mentor necesitan
validación independiente antes de una promoción. No se accedió al holdout ni se calcularon resultados económicos.
