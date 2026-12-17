# Nasdaq · disponibilidad causal de referencias estructurales M5 V1

`EXP-NQ-CAUSAL-M5-STRUCTURAL-REFERENCE-AVAILABILITY-V1` · investigación determinista aislada.
La hipótesis B es `candidate`. La interpretación estratégica requiere `human_validation_required`.
Los tres resultados impiden progresión estratégica y admisión canónica.

## Origen y alcance

[Contextual Swing SC V1](contextual-swing-sc-v1.md#structural-families-six-rows-per-selected-event)
fija la selección retrospectiva en la apertura del evento. Admite el cierre anterior coincidente
y excluye el OHLC completo del evento de la selección. El [vínculo causal](nasdaq-causal-crossing-m5-binding-v1.md)
de `806222e` exige además que toda M5 previa esté disponible entonces. Es una protección experimental
contra la reconstrucción tardía de la selección. No se encontró una regla auditada del mentor que
exija esa apertura ni una dependencia de la geometría que impida distinguir cierre y recepción.

`NasdaqM5StructuralAvailabilityResearch.Compare` reutiliza el cruce observable, el vínculo, los detectores
contextuales y el [arbitraje](nasdaq-simultaneous-sc-ifvg-arbitration-v1.md). La vía opcional del Worker
`CompareStructuralAvailability` comparte el prefijo verificado y el inventario de
[cobertura condicional](nasdaq-conditional-h1-coverage-compatibility-v1.md) de `d60266c`.
La llamada ordinaria y el contraste E2 conservan A.

## Contratos temporales

La geometría sigue limitada a M5 cerradas hasta la apertura nominal del ancla del primer cruce demostrado.
Se comprueba conservadoramente todo el historial M5 previo desde Londres, incluso dependencias anteriores
a la última barra. La apertura y el cierre del ancla pueden conocerse por la cuadrícula antes de recibir
su OHLC. El instante de selección nominal de la geometría no acredita disponibilidad efectiva.

| Variante | Límite de disponibilidad de las dependencias |
| --- | --- |
| A | Hasta la apertura del ancla, incluida. Reproduce el contrato congelado. |
| B | Estrictamente antes de abrir la M1 que demuestra el cruce. También exige que el nivel de liquidez ya esté disponible. |
| C | Hasta la recepción de la M5 de confirmación, incluida. Sin afirmaciones se usa la última M5 cerrada evaluada. Solo mide compatibilidad diagnóstica. |

El informe distingue la dependencia con recepción más tardía, los límites M1 del cruce, la publicación
de esa M1, la recepción del ancla, el cierre de confirmación y su evidencia. El vínculo conserva además
el máximo de disponibilidad del prefijo requerido. Una recepción igual al inicio, dentro del intervalo
o posterior impide B, incluso si precede a la publicación del cruce. La igualdad con el extremo final
tampoco prueba precedencia. El OHLC deja desconocido el instante intrabar del cruce y la formación
del disparador. Un cierre posterior permite comparar fronteras sin ordenar esos dos eventos intrabar.

En replay el llamador debe pasar `StrategyReplayContext.AsOfUtc` como techo UTC. En los recibos se usa
el corte condicional del host. Se excluyen observaciones con cierre posterior a su disponibilidad o
disponibilidad posterior al corte. Se exige continuidad M1/M5 y consistencia de agregación. La vía
ordinaria exige 15 H1. Solo la proyección condicional existente admite 14 con el primer intervalo
documentado como cierre. No se aplica tolerancia de latencia. Manifiestos, hashes y secuencias vinculan
los prefijos conservados, pero la hora del host carece de autenticación independiente.

## Diciembre de 2026

Horas de Bogotá. Los identificadores y hashes de los manifiestos están fijados en
`NasdaqConditionalH1CoverageTests.RetainedDecemberPrefixesKeepTheirOriginalBoundaries`.

| Día y recibo | Evidencia y resultado |
| --- | --- |
| 14 · 14290 | `RequiredM1CoverageUnavailable` impide construir las tres variantes. |
| 15 · 15686 | Asia High 26.191,7. La M5 previa cerró a las 08:30 y llegó en 15682 a las 08:30:06.882605. Primer cruce 08:33–08:34, recibido a las 08:34:06.905296. Ancla aún abierta. |
| 15 · 15687 | Segundo cruce 08:34–08:35. Ancla 08:30–08:35 recibida a las 08:35:06.470071. A devuelve `InsufficientCoverage`. B y C devuelven `CrossingBeforeConfirmation` para el primero. El segundo comparte el cierre y queda sin precedencia demostrada. |
| 16 · 17075 | Las tres variantes mantienen `OrderingUnresolved`. |
| 17 · 18455 | Asia High 26.606,6. Sigue `NoDemonstratedCrossing` y el contraste E2 conserva `MissingCrossingBinding`. La penetración continuada no acredita otro cruce. |
| 17 · 18512 | London High 26.785,6. M5 previa cerrada a las 09:30, recibida en 18510 a las 09:30:09.263867. Cruce 09:31–09:32 publicado a las 09:32:07.108952. Falta el cierre del ancla. |
| 17 · 18515 | Ancla 09:30–09:35 recibida a las 09:35:07.591692. A devuelve `InsufficientCoverage`. B y C evalúan el contexto y devuelven `ConfirmationUnavailable`, sin SC ni IFVG compatibles hasta ese corte. |

El 15, B y C producen dos afirmaciones SC bajistas sobre 26.240,6 y 26.215,7 y una IFVG
bajista con límite inferior 26.204,0 (precios redondeados a una décima). El arbitraje conserva
`DistinctStructuralReferences`. La comparación no escoge una referencia ni incorpora ticks posteriores.
El 17 la ausencia de afirmaciones en 18515 no permite extrapolar a cierres posteriores.
Los estados originales V2/V3 se conservan, incluida la espera en 15686 y la abstención
`UnresolvedTakeTriggerOrder` en 15687, 17075, 18455, 18512 y 18515.

## Regresión y límites

`NasdaqCrossingBindingDevelopmentTests` compara la serialización de A con el vínculo ordinario al
primer cierre evaluado en las 64 sesiones Development expuestas de julio, agosto y octubre (UTC+3
condicional). Retirar la primera H1 sigue bloqueando la vía estricta. La disponibilidad histórica
es nominal al cierre, sin simular demoras de adquisición. En las cinco regresiones detalladas C
conserva el orden de A.

| Sesión | Resultado de referencia | B |
| --- | --- | --- |
| 3 julio | Cambio de ancla a 10:30, SC 10:35, sin reutilizar E2 09:15 | Igualdad al inicio del cruce |
| 8 julio | Cierre compartido 08:35 | Igualdad al inicio del cruce |
| 21 julio | Referencias distintas | Contexto evaluable al cruzar en el segundo minuto |
| 14 agosto | Cierre compartido 08:35 | Igualdad al inicio del cruce |
| 6 octubre | Cierre compartido 08:35 | Igualdad al inicio del cruce |

B elimina la restricción observada en los dos prefijos de diciembre con anterioridad demostrable
bajo el reloj condicional. En los cuatro empates históricos B bloquea el contexto. Las pruebas
sintéticas verifican ambos lados, dependencias tardías, igualdad, solapamiento, huecos, velas
sin cerrar e invariancia al añadir datos futuros. Esto acota la conclusión a los prefijos analizados.

Quedan pendientes la autenticación independiente de los tiempos y la cobertura, la validación humana
del criterio de congelación, el orden del disparador y el arbitraje. Una promoción exigiría evidencia
independiente y aprobación según ADR 0027. Se mantienen intactos los filtros posteriores y la
abstención terminal. No se evaluaron resultados económicos ni se accedió al holdout independiente.
