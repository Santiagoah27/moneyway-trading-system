# Compatibilidad experimental de cobertura H1 condicional

`EXP-NQ-CONDITIONAL-H1-COVERAGE-COMPATIBILITY-V1` adapta un prefijo de recibos de US100 a los componentes de [cruce observable](nasdaq-observable-liquidity-crossing-v1.md), [vínculo M5](nasdaq-causal-crossing-m5-binding-v1.md) y [arbitraje SC/IFVG](nasdaq-simultaneous-sc-ifvg-arbitration-v1.md). La hipótesis de cierre procede del manifiesto condicional de cada sesión. El alcance es investigación Development, con admisión canónica, disponibilidad autenticada y progresión estratégica deshabilitadas.

## Entradas y fronteras

`NasdaqConditionalH1CoverageCompatibility.Evaluate` recibe la solicitud de sesión con ancla, frontera y preparación, el manifiesto autorizado fijado por SHA-256, la disponibilidad declarada de su evidencia, el lote verificado y el diario. El llamador debe obtener el pin de una fuente revisada. El hash vincula los bytes y no acredita por sí mismo el calendario de cotización. Las regresiones usan el hash del manifiesto incluido en cada publicación original, la primera preparación como límite declarado de disponibilidad y el prefijo del diario verificado contra esa publicación. Son tiempos candidatos del host.

El lector diagnóstico exige origen demo OANDA Global Markets Limited, OANDA_Global-Demo-1 y US100. Se verifica el rango de recibos desde el ancla, las secuencias, los hashes de registros y sondas, los tiempos de descubrimiento, el primer recibo de preparación y el ámbito Development. El corte excluye datos posteriores. Una declaración tardía, fecha distinta, política incompatible, evidencia ausente o contradictoria, o un desplazamiento diferente de UTC+2 bloquean el adaptador. Las pruebas conservan los hashes completos de las publicaciones y comprueban la identidad del manifiesto del prefijo reconstruido.

## Inventario y dependencias

El camino público estricto de `NasdaqCausalCrossingM5Binding.Evaluate` exige 15 H1 observadas y disponibles al cierre de las respectivas sesiones. La vía interna condicional usa el inventario congelado por la proyección existente en el primer recibo efectivo de preparación. La proyección se comparte con la simulación mediante `Project`. El adaptador consume las velas y su evidencia antes de la llamada a `Simulate`.

El contrato `EXP-NQ-CONDITIONAL-PROVIDER-CLOSURE-RESEARCH-ADMISSION-V1` conserva 15 intervalos de una hora. Para las fechas estudiadas, el intervalo nativo [00:00, 01:00) corresponde al día anterior [22:00, 23:00) UTC, [17:00, 18:00) Bogotá. El rastro conserva los límites nativos, el desplazamiento y las fronteras UTC de cada intervalo. Solo se admite esa primera posición cerrada por hipótesis, seguida de ocho H1 de Asia y seis de Londres.

| Estado de intervalo | Interpretación |
|---|---|
| Eligible | Vela observada elegible con procedencia de recibo. |
| OmittedClosure | Cierre hipotético documentado, sin OHLC. |
| MissingQuotedCandle | Falta una vela exigida. |
| IncompleteAcquisition | Observación histórica sin muestra utilizable. |
| UnknownInterval | Evidencia excluida que no permite clasificar el intervalo como cerrado. |
| ConflictingEvidence | Evidencia incompatible. Una cotización o vela dentro del cierre también puede bloquear antes de construir el inventario. |

Las referencias H1 se calculan con los extremos de las 14 velas reales y quedan sujetas a verificación de replay. Estos algoritmos admiten el inventario preparado. Las exigencias M1 y M5 siguen vigentes desde Londres, incluidas interrupciones, agregación en la ventana y disponibilidad de las fuentes estructurales al abrir el ancla. La referencia de liquidez puede estar disponible en la preparación efectiva sin que la estructura M5 posterior esté disponible al corte que exige el detector.

## Regresiones de diciembre de 2026

Horas de Bogotá. Cada fila usa su propio corte. El adaptador conserva el estado terminal original como evidencia externa y no reinicia los candidatos desplegados.

| Fecha y recibo | Observación del prefijo |
|---|---|
| 14 · 14290 | Inventario H1 compatible. La ausencia de M1 para el cierre 08:21 conserva RequiredM1CoverageUnavailable antes de la ventana. |
| 15 · 15687 | Asia High 26.191,7. Dos intervalos demostrados, primero en 15686. El ancla se recibe en 15687. La M5 previa llega en 15682 a las 08:30:06.882, después de abrir el ancla. InsufficientCoverage contextual. |
| 16 · 17075 | Asia High 26.081,7. El orden sigue irresuelto. El contraste conserva UnresolvedOrder. |
| 17 · 18455 | Asia High 26.606,6. Toda la M5 supera el nivel. NoDemonstratedCrossing en B. El análisis de las afirmaciones E2 originales conserva MissingCrossingBinding. |
| 17 · 18512 | La M1 de las 09:31 demuestra cruce de London High 26.785,6. El ancla sigue abierta y el resultado es ConfirmationUnavailable. |
| 17 · 18515 | Ancla 09:30–09:35 recibida a las 09:35:07.591. El recibo 18510 de la M5 anterior llegó a las 09:30:09.263. El vínculo devuelve InsufficientCoverage por la instantánea estructural de las 09:30. |

En el último caso no se emiten afirmaciones contextuales SC ni IFVG. La rama común de contexto exige el prefijo cerrado disponible al abrir el ancla. El resultado expresa una restricción del algoritmo actual y no determina la existencia de un disparador en el mercado. Los ticks retrospectivos del 15 siguen siendo una referencia diagnóstica externa al prefijo. V2 y V3 conservan UnresolvedTakeTriggerOrder en los cortes originales del 15, 16 y 17.

## Reproducción y validación independiente

La variable `MONEYWAY_BINDING_DEVELOPMENT_ROOT` identifica el directorio local con los paquetes fijados, las carpetas de sesión y publicaciones originales. Los manifiestos deben resolver a los diarios, archivos de evidencia y registros conservados. Las pruebas locales se omiten explícitamente si falta esa variable.

```powershell
dotnet test tests/integration/MoneyWay.IntegrationTests --filter "FullyQualifiedName~NasdaqConditionalH1CoverageTests|FullyQualifiedName~NasdaqCrossingBindingDevelopmentTests"
dotnet test tests/unit/MoneyWay.Application.UnitTests --filter FullyQualifiedName~NasdaqCausalCrossingM5BindingTests
```

Se verifica la vía estricta al primer cierre M5 en las 64 sesiones Development UTC+3 de julio, agosto y octubre y su rechazo al retirar la H1 inicial. Las cinco regresiones detalladas conservan el alcance del vínculo y arbitraje anteriores. La comparación no calcula rendimientos.

La validez del calendario de cotización, la correspondencia nativa a UTC, la finalización de las velas y el orden efectivo siguen requiriendo evidencia temporal independiente y revisión humana. Cualquier ampliación del corte estructural requiere especificación propia. La promoción está sujeta a ADR 0027.
