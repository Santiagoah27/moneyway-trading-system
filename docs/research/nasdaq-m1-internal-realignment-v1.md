# Nasdaq M1 Internal Realignment V1 · Auditoría de definición

**28/12/2026 · Bloqueo previo a implementación.** Base `714809bd4aa394a72265f1ef22c602aeadad4155`.
La solicitud del propietario autoriza una única variante experimental de MoneyWay si las definiciones existentes identifican inequívocamente un LH correctivo M1 en BUY o un HL correctivo M1 en SELL. La referencia sigue `unresolved`. Se detuvo la implementación antes de leer precios, congelar una variante o ejecutar economía.

## Qué falta

Un máximo local estricto describe la relación con velas vecinas. Para clasificarlo como máximo descendente (LH) se necesita identificar **respecto de qué máximo anterior** es inferior. La condición simétrica para un mínimo ascendente (HL) necesita un mínimo anterior. La frontera congelada del rango puede proceder de una vela sin pivote confirmado. El detector existente admite esa situación.

| Evidencia | Alcance demostrado |
|---|---|
| [Especificación §14](../strategies/nasdaq/strategy-specification.md#L884) y [NQ-M1-002](../strategies/nasdaq/rule-catalog.md#L63) | La revisión humana exige cierre direccional que rompa el último swing correctivo. El algoritmo de selección requiere validación humana. |
| [Evento M1](../../src/backend/MoneyWay.Application/Strategies/Nasdaq/ReplayInputs/NasdaqHumanM1RealignmentEvent.cs#L6) y [evaluador](../../src/backend/MoneyWay.Application/Strategies/Nasdaq/ReplayEvaluators/MoneyWayNasdaqHumanM1RealignmentEvaluator.cs#L34) | Reciben un nivel y velas seleccionados por una persona. El evaluador verifica evidencia del retroceso exacto. |
| [Perfiles M1](../../src/backend/MoneyWay.Application/Research/Nasdaq/M1RealignmentCandidate.cs#L7) y [control congelado](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqStructuralResumption.cs#L72) | Los perfiles son giro corporal y recuperación del rango. El control consume la primera tentativa, congela con el primer cuerpo alineado y cancela al volver un cuerpo contrario. |
| [Pivotes estrictos](../../src/backend/MoneyWay.Application/Research/Nasdaq/StrictConfirmedPivots.cs#L7), [SwingOnly](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqPersistenceGeometry.cs#L97) y [Reclaim](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqEntryRisk.cs#L150) | E1 localiza el último High BUY o Low SELL del tramo con una vecina a cada lado. Excluye la vela de ruptura del cálculo del pivote, rechaza un último extremo dual y exige cierre alineado estricto. No compara extremos sucesivos del mismo tipo. |
| [Alcance de E1](nasdaq-entry-risk-invalidation-v1/protocol.md#L35) y [antecedente](nasdaq-causal-setup-persistence-first-executable-realignment-v1-protocol.md#L78) | Diagnóstico temprano mientras sigue pendiente la recuperación completa. Un cierre que también excede el rango no produce marca E1. |
| [Clasificador estructural M5](../../src/backend/MoneyWay.Application/Research/Nasdaq/M5StructuralStopLossCandidate.cs#L140) | Compara pivotes del mismo tipo por orden de confirmación. Sin anterior devuelve InsufficientEvidence. Su uso para protección M5 no determina el inventario de predecesores del tramo M1. |

## Contraejemplo sintético existente

La [prueba simétrica de E1](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqEntryRiskTests.cs#L71) contiene cuatro minutos correctivos y un quinto de ruptura. Los valores siguientes pertenecen a la prueba sintética.

| Caso | Extremos M1 del prefijo | Único pivote 1/1 | Cierre siguiente | Resultado |
|---|---|---:|---:|---|
| BUY | Máximos 110, 105, 106, 102 | 106 | 107 | E1 acepta. El rango hasta 110 sigue pendiente. |
| SELL | Mínimos 90, 95, 94, 98 | 94 | 93 | E1 acepta. El rango hasta 90 sigue pendiente. |

La primera vela carece de vecina izquierda dentro del prefijo. El tercer extremo se confirma al cerrar la cuarta vela. Al cierre de la quinta se puede demostrar la ruptura, pero sigue faltando otro pivote confirmado del mismo tipo. Comparar con el primer extremo del rango aceptaría ambos casos. Exigir dos pivotes confirmados del tramo no los aceptaría. La diferencia afecta la reserva única, la apertura y la población emparejada. También existe una [prueba explícita de separación entre diagnóstico y señal](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqSetupPersistenceTests.cs#L115).

## Decisión necesaria y estado económico

Para desbloquear la comparación, la definición debe fijar qué predecesor M1 acredita la relación LH/HL, qué sucede cuando falta y si la recuperación completa sin referencia interna válida sigue siendo suficiente. Esas decisiones no se deducen del diagnóstico E1. La excepción experimental de [AGENTS.md](../../AGENTS.md) no resuelve por sí sola la selección. El propietario pidió detener la implementación si se necesitaba inventar definiciones.

El [control original](nasdaq-structural-resumption-economic-v1/README.md) conserva 782 fechas, 738 principales, 44 parciales, 73 cierres, −6,9104 R brutos y −0,0947 R por cierre. La [atribución previa](nasdaq-structural-opportunity-consumption-v1/README.md) motiva investigar el instante de confirmación. No aporta el pivote predecesor que falta. Cobertura formal fallida. Control sin avance. Variación de entradas, economía, costes e incertidumbre del candidato N/D. No existe una comparación que permita aplicar el criterio económico de cierre de familia.

## Validación

66 pruebas unitarias existentes superadas con `dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build --no-restore -m:1 -nr:false` y filtro de nombres completos (OR) sobre EarlierCorrectiveBreakRequiresOwnStrictPivotAndAvailableConfirmation, LocalSwingBreakIsOnlyADiagnostic, M1RealignmentCandidateTests, NasdaqHumanM1RealignmentTests, M5StructuralStopLossCandidateTests y NasdaqStructuralResumptionTests. El binario Application usado coincide con el sello original. SHA-256 `7b94cf82b0a9f48f6f7c0abef4dcd0ae7744c19371998a9c964b010f47d99612`. Fuente del control `7f868663208fbce98d008b64cac9271d89b43755702841fccf0f4cfd84464fb9`.

Cero reproducciones históricas nuevas, descargas, optimizaciones o cambios de motor. Sin acceso a Validation ni HeldOut. Sin promoción a Integrated V6, Demo, admisión canónica o ejecución de broker.
