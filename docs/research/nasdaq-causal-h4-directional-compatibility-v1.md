# Nasdaq · compatibilidad direccional H4 causal V1

`EXP-NQ-CAUSAL-H4-DIRECTIONAL-COMPATIBILITY-V1` · hipótesis MoneyWay aislada bajo
[ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md). La ejecución
determinista de la comparación acredita el comportamiento del software. La dirección permitida
por el mentor permanece sujeta a evidencia independiente y validación humana.

## Qué está confirmado

La [especificación auditada, secciones 6 y 9](../strategies/nasdaq/strategy-specification.md)
establece la preparación a las 08:00 y la ventana [08:30, 11:00) de Bogotá. El comparador no
modifica la configuración de investigación que termina a las 11:30. Todos los cortes de entrada
estudiados preceden a ambos límites.

| Concepto | Evidencia humana y alcance determinista |
| --- | --- |
| HH y LL | El cierre formal estricto más allá del nivel estructural previo confirma la ruptura. Una mecha no basta. El HL o LH relevante se confirma al producirse la ruptura posterior. La elección inicial y ciertas reconstrucciones siguen pendientes. |
| Dirección | El paso 1 determina qué lado está permitido. El evaluador humano requiere evidencia revisada. Los perfiles experimentales comparan dos máximos y dos mínimos confirmados. HH/HL orienta al alza y LH/LL a la baja. El color de la vela no establece tendencia. |
| Breakout | Cierre más allá de soporte o resistencia relevante. Selección de la zona y geometría incompletas. La investigación usa las referencias confirmadas del algoritmo existente. |
| Wickfill | Extensión tras ruptura, retroceso y nuevo recorrido hacia el extremo. Las variantes de renovación son experimentales. El escenario SELL específico conserva su alcance según [ADR 0026](../decisions/0026-define-nasdaq-wickfill-scenario-2-applicability.md). |
| Fakeout | Ruptura fallida y cierre posterior de vuelta dentro de la zona. La duración y efecto sobre el sesgo carecen de regla general. Un rechazo inmediato se registra por separado. |
| Toma y M5 | Tomar un alto puede orientar a SELL y un bajo a BUY. La confirmación debe concordar con el lado considerado. La validación H4 sigue siendo independiente. |

Los tres escenarios son alternativas. La precedencia visual, la persistencia y la selección del
primer anclaje siguen abiertas. Véanse [preguntas abiertas](../strategies/nasdaq/open-questions.md)
y [ADR 0019](../decisions/0019-clarify-nasdaq-post-completion-h4-lifecycle.md). Los reductores
H4 y `MoneyWayNasdaqHumanH4ContextEvaluator` no confieren aprobación con estas muestras.

## Contrato reproducible

`NasdaqH4DirectionalCompatibility.Evaluate` recibe el techo UTC explícito del llamador
(`StrategyReplayContext.AsOfUtc` en replay). El informe conserva ese instante, el reloj condicional,
el cierre esperado, procedencia, horas de disponibilidad, OHLC, posiciones temporales nativas,
pivotes confirmados y provisionales, eventos y diagnósticos. El corte interno de geometría corresponde
al último cierre nominal completo. El resultado solo existe una vez recibido el prefijo exigido.
Los eventos anteriores son reconstrucciones visibles en ese corte, sin atribuir recepción en su cierre.

1. Los recibos usan el primer histórico utilizable con OHLC exacto, secuencia, hashes de registro
   y sonda, y etiqueta local del diario. Se verifican manifiestos, alcance, integridad y regresiones.
   Se excluye la posición cero, identificada como vela en curso por la
   [referencia oficial de MT5](https://www.mql5.com/en/docs/python_metatrader5/mt5copyratesfrompos_py).
   Hora del host, finalización del proveedor y conversión UTC siguen sin autenticación independiente.
2. Las aperturas nativas son múltiplos de 14.400 segundos. En diciembre, UTC+2 condicional
   sitúa los cierres en Bogotá a la 01, 05, 09, 13, 17 y 21. UTC+3 de Development los sitúa
   a las 00, 04, 08, 12, 16 y 20. Se valida cada coordenada original. No se sintetizan H4.
3. La preparación exacta de las 08:00 no tiene cierre coincidente en diciembre.
   [Latest Closed](nasdaq-h4-latest-closed-preparation-v1.md) admite solo los nueve intervalos
   íntegros de las 40 horas anteriores bajo esa cuadrícula. El diagnóstico nativo exige diez H4
   completas hasta el último cierre. El [episodio continuo](nasdaq-h4-persistent-episode-v1.md)
   extiende la historia únicamente cuando se cumple ese mínimo, sin atravesar huecos.
   Repetir el diagnóstico en cada cierre disponible es una hipótesis adicional. No actualiza
   automáticamente la dirección congelada en preparación.
4. Los perfiles estrictos 1/1, 2/2 y 3/3 conservan sus barras de confirmación derecha. Se reutilizan
   estructura, [contexto causal V2](nasdaq-h4-causal-context-research-v2.md), par persistente,
   retorno diferido, renovación de mecha y escenarios retenidos con sus horizontes existentes.
   Se comparan las direcciones expresas de cada hipótesis. La coincidencia con el lado consultado
   produce `DirectionSupported`, la oposición `DirectionContradicted`, ambos lados
   `ConflictingEvidence` y ninguna dirección `DirectionIndeterminate`. No hay voto mayoritario.
   Un escenario histórico aislado no se convierte en sesgo vigente. Sin inventario se devuelve
   `InsufficientCoverage`. Sin lado comparable, una dirección disponible queda sin especificación.
5. `FromConfirmation` exige orden demostrado, afirmaciones verificadas compatibles y su corte
   de soporte. La consulta de un lado en un cruce anterior es hipotética. La elegibilidad estratégica
   siempre queda en `InsufficientSpecification`. No se genera `StrategyVerdict` ni progresión.

La comparación de secuencias ascendentes y descendentes tiene un antecedente descriptivo en
[StockCharts, Dow Theory](https://chartschool.stockcharts.com/table-of-contents/market-analysis/dow-theory).
Esa fuente no valida las reglas MoneyWay. Los tamaños de pivote, horizontes, cantidad de historia
y geometría proceden exclusivamente de los candidatos del repositorio. La hipótesis nueva es
comparar sus salidas disponibles sin elegir retrospectivamente una dirección ganadora.

## 17 de diciembre de 2026 · Bogotá

Los cortes de reloj usan exclusivamente el diario truncado hasta la última recepción anterior.
Los cortes de publicación usan la hora del recibo indicado. Los cierres y precios se muestran
a una décima. Los identificadores y hashes de publicaciones están en `NasdaqConditionalH1CoverageTests`.

| Corte | Último recibo visible | H4 cerrada y cierre de precio | Barras nativas / episodio | Resultado |
| --- | ---: | --- | ---: | --- |
| 08:00 | 18419 | 05:00 · 26.740,8 | 10 / 16 | Indeterminado. También 9/9 en Latest Closed. |
| 08:30 | 18449 | 05:00 · 26.740,8 | 10 / 16 | Indeterminado |
| 08:35:07.022503 | 18455 | 05:00 · 26.740,8 | 10 / 16 | Asia High sin cruce demostrado |
| 09:32:07.108952 | 18512 | 09:00 · 26.699,8 | 10 / 17 | London High, lado bajista sin apoyo H4 |
| 09:35:07.591692 | 18515 | 09:00 · 26.699,8 | 10 / 17 | Sin confirmación compatible en el ancla |
| 10:40:07.881610 | 18580 | 09:00 · 26.699,8 | 10 / 17 | IFVG bajista, H4 indeterminada |

La primera H4 indicada llegó en 18240 a las 05:00:08.198933. La segunda llegó en 18480
a las 09:00:08.381626. En los seis cortes faltan pivotes para clasificar los tres perfiles
de diez barras. En el episodio continuo, 1/1 tiene dos máximos y tres mínimos confirmados,
con máximo menor y mínimo mayor (`Mixed`). Los perfiles 2/2 y 3/3 siguen sin pares suficientes.
El cambio de inventario no cambió la interpretación direccional.

En 1/1 se observan el 16 una ruptura alcista de 26.081,7 a las 09:00, un retorno bajista
a las 13:00 y otra ruptura alcista a las 17:00. En el episodio 2/2 y 3/3 se observa a las
17:00 un rechazo inmediato de 26.294,5. Ninguno establece dirección vigente el 17.
No hubo renovación Wickfill seleccionada. La H4 de 09:00 a 13:00 seguía en formación.

El [seguimiento M5](nasdaq-causal-crossing-confirmation-follow-up-v1.md) conserva el cruce
09:31–09:32 sobre London High 26.785,6, el máximo del ancla 26.828,1 y el máximo 27.117,9
a las 10:15. La inversión bajista de 27.049,6–27.069,7 cerró en 27.040,7. Estos datos son
evidencia de menor temporalidad. No alimentan la clasificación H4. No se acredita apoyo ni
contradicción de H4, ni se puede clasificar la inversión como contratendencia de una tendencia
alcista confirmada. La vigencia tras extensiones y la abstención terminal quedan intactas.

## Otras sesiones y límites

| Diciembre | Preparación a las 08:00, última cerrada | Diagnóstico al recibo | Bloqueador conservado |
| --- | --- | --- | --- |
| 14 | 14266, 3/9 H4 | 14290, 3/10. Cobertura insuficiente. | `RequiredM1CoverageUnavailable` |
| 15 | 15651, 9/9. Perfil 1/1 alcista, sin escenario cualificado actual. | 15687, 9/10. Cobertura insuficiente. La preparación alcista discrepa del lado bajista de las dos SC y una IFVG, pero no completa el inventario nativo. | `DistinctStructuralReferences` |
| 16 | 17039, 9/9. Perfil 1/1 bajista. | 17075, 10/10. Estructura 1/1 bajista. El episodio de 15 barras añade estructura bajista 2/2 y Fakeout alcista retenido sobre 25.896,6 en 2/2. Conflicto sin precedencia. | `OrderingUnresolved` |

La comparación de los cinco casos expuestos se hace con los paquetes fijados por
`NasdaqCrossingBindingDevelopmentTests`, conforme a [ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md)
y [ADR 0030](../decisions/0030-authorize-retrospective-development-datasets.md). El cierre H4 de las
08:00 coincide nominalmente con preparación y sigue siendo el último en las confirmaciones estudiadas.
Se usa el lado del vínculo original sin eludir los cuatro empates de disponibilidad rechazados por B.
No hay tiempos de adquisición contemporáneos ni retrasos simulados.

| Development | Lado M5 y cierre | H4 nativa / episodio | Compatibilidad |
| --- | --- | --- | --- |
| 3 julio | SELL 10:35 | 10 / 14 | Indeterminada, 1/1 mixta |
| 8 julio | BUY 08:35 | 10 / 16 | Indeterminada, 1/1 mixta en el episodio |
| 21 julio | SELL 08:35 | 10 / 10 | Indeterminada, faltan pivotes |
| 14 agosto | SELL 08:35 | 10 / 28 | Contradicha por 1/1 alcista y también por 2/2 en el episodio |
| 6 octubre | SELL 08:35 | 10 / 10 | Indeterminada, estructura ambigua |

Las pruebas unitarias usan cuerpos neutros para separar estructura y color. Cubren ambos lados,
conflicto, ausencia de lado, inventario insuficiente, cuadrícula incorrecta, llegada tardía,
exclusión de la vela en curso, cambios posteriores e invariancia de prefijos. Las integraciones
preservan los estados V2/V3 y el arbitraje previo. No se accedió al holdout.

Antes de cualquier uso estratégico se requiere verificar de forma independiente el reloj, la
cobertura, el anclaje humano, la interpretación de escenarios y la dirección permitida. La
comparación no resuelve la sustitución del ancla M5 ni demuestra validez de entrada. No se
modifican estrategias, evaluadores operativos ni el ciclo desplegado.
