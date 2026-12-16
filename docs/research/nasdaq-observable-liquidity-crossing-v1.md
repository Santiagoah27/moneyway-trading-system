# EXP-NQ-OBSERVABLE-LIQUIDITY-CROSSING-V1

Hipótesis de MoneyWay para investigación. Se aplica al inventario de referencias que entrega el llamador. La especificación auditada conserva la relevancia del nivel, la alineación H4 y la confirmación M5 como requisitos separados. V2/V3, el resto de la secuencia y la admisión temporal quedan fuera del experimento. [Especificación auditada, §6.2](../strategies/nasdaq/strategy-specification.md)

## Contrastes

| Brazo | Resultado por referencia |
|---|---|
| A | Primera M5 con penetración del diagnóstico E2 existente. Se preserva ese resultado aunque la evidencia M1 sea insuficiente. No pretende reproducir la selección global de V2/V3. |
| B | Primer cruce **demostrado** en el prefijo M1 de la ventana, con el mismo inventario y sin excluir excesos previos. |
| C | Igual que B, pero excluye una referencia únicamente si el prefijo disponible demuestra un exceso anterior a la ventana. La ausencia de un exceso registrado en ese prefijo no certifica que nunca haya ocurrido. |

El hecho de precio se deriva del comparador V1. Para un máximo, la apertura estrictamente inferior seguida de un máximo estrictamente superior prueba un cruce. Una apertura superior, un mínimo inferior y un cierre superior prueban retorno y recuce. Para mínimos se invierten los lados. Una igualdad sin observaciones estrictas a ambos lados no aporta un cruce. Un salto entre el cierre y la siguiente apertura puede cambiar el lado observado, pero no demuestra un cruce dentro de la ventana. Una vela enteramente más allá del nivel solo acredita continuación en esa vela. Un rango que deja incierto el orden conserva su diagnóstico de ambigüedad. Si otra vela demuestra posteriormente un cruce, se informa el primero **demostrado** y se conserva la ambigüedad anterior.

Los contrastes usan velas cerradas, disponibilidad verificada al corte, cobertura M1/M5 del tramo consumido y reconciliación de las M5 cerradas. El cruce se acota por la vela y su disponibilidad. La evidencia que cierra exactamente al final exclusivo queda fuera del contraste de cruces. Se conserva el contador de intervalos con cruce probado, que no es un conteo de ticks ni de setups. Distintas referencias se informan por separado, sin prioridad, selección de setup ni efecto de recuperación.

## Evidencia y validación

En el recibo 15687 del 15 de diciembre, M1 acredita dos intervalos con recuce de Asia High, 08:33 y 08:34 Bogotá. La evidencia M1 de London High queda irresuelta. Los recuces de Londres observados después en ticks son un diagnóstico retrospectivo con SHA-256 `6c6f28b9448a07534712e9a0a3620e2a75f98d8a496d6fd713b164fe2e84c791` y no entran al prefijo original. En el recibo 17075 del 16 de diciembre, la continuación inicial de Asia High precede a un retorno por debajo. La M1 que retorna a ese lado no basta para saber si hubo otro cruce al alza antes de su cierre. Los eventos posteriores de Londres quedan fuera del prefijo de la regresión. Ambos originales conservan `UnresolvedTakeTriggerOrder`.

La evaluación independiente debe congelar referencias, ventana, proveedor y reglas posteriores. Comparar A con B y luego B con C con los mismos prefijos de Development expuesto. Medir cobertura, primeros cruces demostrados, ambigüedad anterior y exclusiones por exceso documentado. Reproducir ambos casos, casos simétricos y prefijos con observaciones tardías o faltantes. En una fase posterior, usar nueva evidencia prospectiva y mantener protegido el holdout. Relevancia del nivel, reutilización estratégica, orden dentro de la M5 y efecto de una abstención inicial siguen sujetos al contrato vigente y a validación humana.

## Motivación externa

ICT y el patrón Turtle Soup de Raschke y Connors motivan estudiar interacciones repetidas y rupturas fallidas. Osler estudia cascadas asociadas a stops en divisas. CME y Lo y Hall describen liquidez y resiliencia del libro. Estas referencias orientan la pregunta de investigación. El criterio estricto de observación y los contrastes de este documento son hipótesis propias de MoneyWay.

[ICT, 2022 Mentorship, episodio 3](https://www.youtube.com/watch?v=nQfHZ2DEJ8c) · [Raschke y Connors, Street Smarts, referencia bibliográfica](https://www.ifta.org/assets/docs/IFTA_Update_Vol32-iss1_WEB.pdf#page=15) · [Osler, Staff Report 150](https://www.newyorkfed.org/research/staff_reports/sr150.html) · [CME, Assessing Liquidity](https://www.cmegroup.com/education/articles-and-reports/assessing-liquidity) · [Lo y Hall, Resiliency of the limit order book](https://www.sciencedirect.com/science/article/pii/S0165188915001797)
