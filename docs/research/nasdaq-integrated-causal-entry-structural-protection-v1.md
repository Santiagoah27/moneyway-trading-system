# Nasdaq · Entrada documental y protección estructural V1

`EXP-NQ-INTEGRATED-CAUSAL-ENTRY-STRUCTURAL-PROTECTION-V1` consume el [resultado FVG y M1](nasdaq-integrated-causal-downstream-fvg-m1-v1.md) de 060132c. Es una hipótesis experimental de MoneyWay. Los conceptos BUY → HL M5 y máximos importantes, SELL → LH M5 y mínimos importantes proceden de la [especificación Nasdaq](../strategies/nasdaq/strategy-specification.md). La elección algorítmica de pivotes y el significado de «importante» requieren validación humana.

## Contrato causal

NasdaqIntegratedEntry.Evaluate recibe el informe descendente acotado al instante UTC de evaluación. El llamador usa el mismo prefijo de replay o recibos que para NasdaqIntegratedDownstream.Run. El informe retiene la traza de origen con candidato, cruce, anclas, disparador, zona, continuación, intentos M1, objetivo de sesión, contactos e invalidaciones. Un prefijo posterior al instante pedido se rechaza. La ventana termina a las 11:30 exclusivas de Bogotá.

Se exige arbitraje resuelto, una rama, objetivo en seguimiento y realineación documental vigente. La geometría se congela al primer corte completo. Una invalidación posterior bloquea una consulta posterior. La referencia M1RealignmentCloseReference procede del cierre de la vela alineada. SignalCloseUtc identifica el cierre nominal, Signal.AvailableAtUtc la disponibilidad de esa vela y EvidenceAvailableUtc el corte de decisión que reúne las evidencias. La cotización ejecutable queda ausente. El cierre solo sirve para medir distancias teóricas.

- SL. Se reutiliza el perfil 1/1 de NasdaqConditionalH1TradeSimulation.StopProfile, EvaluateM5StructuralStopLossCandidateUseCase y NasdaqActiveStructuralStop.Select. Solo se usan velas cerradas hasta la señal y disponibles al corte de decisión. Se exige un pivote protector único, confirmado y vigente. Los huecos impiden aceptar la geometría.
- TP. Elegí la hipótesis existente NearestConfirmedM5Swing de NasdaqStructuralTakeProfitCandidate.Swings con el control Untouched de NasdaqActiveStructuralTarget.ObserveContact. Se conserva el resultado completo, incluidos identificadores empatados, precios, tiempos, procedencia y contactos M5 con cola M1. Si el nivel seleccionado ya se consumió o su contacto es incierto, la geometría queda pendiente. El objetivo de sesión mantiene su función de invalidación independiente.
- Geometría. BUY mide entrada menos SL y TP menos entrada. SELL invierte ambas restas. Solo se divide recompensa por riesgo cuando ambas distancias son positivas. Se propagan los bloqueos previos, la corrección versionada de ventana pendiente, la falta de cotización y, para SC, ScInvalidationUndefined. La progresión estratégica, admisión y autorización de entrada son falsas.

## Evidencia y reproducción

El criterio previo a medir precios exige el primer corte con una única rama resuelta, continuación compatible y recuperación M1 elegible. Los cinco casos estratégicos Development expuestos se detienen antes de esa etapa. El 3 y 8 de julio, 14 de agosto y 6 de octubre se bloquean por igualdad temporal y el 21 de julio por referencias distintas. El alcance histórico queda limitado a esos casos y las regresiones de diciembre.

Se reutilizó la secuencia sintética de NasdaqIntegratedCausalLifecycleTests, con un extremo previo y un segundo pivote M5, y su reflejo alrededor de 100. La fecha de prueba es ilustrativa. El pivote se confirma a las 08:50, el retroceso cierra a las 08:51, el giro de las 08:52 resulta insuficiente y la recuperación cierra a las 08:53. La variante tardía desplaza la disponibilidad siete segundos. Los valores son puntos de una prueba técnica.

| Caso | Objetivo de sesión | Referencia | SL | TP | Riesgo | Recompensa | Cociente |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| BUY | 150 | 117 | 104 | 130 | 13 | 13 | 1 |
| SELL | 50 | 83 | 96 | 70 | 13 | 13 | 1 |

En LondonHighFollowUp, con MONEYWAY_BINDING_DEVELOPMENT_ROOT apuntando a las sesiones autorizadas, el 17 de diciembre conserva el cruce 09:31–09:32 y ocho sustituciones. La IFVG SELL de las 10:40, límite superior 27069.7, se invalida con el cierre 27075 del recibo 18585 disponible a las 10:45:08.582718. TriggerContextInvalidated impide evaluar estructura y geometría. V2/V3 conservan UnresolvedTakeTriggerOrder. El informe mantiene la incertidumbre H4, vigencia del candidato, autenticación temporal, cierre H1 condicional e independencia de cruces repetidos.
