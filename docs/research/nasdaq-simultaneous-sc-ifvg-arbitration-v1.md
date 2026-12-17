# Arbitraje experimental de SC e IFVG simultáneos

`EXP-NQ-SIMULTANEOUS-SC-IFVG-ARBITRATION-V1` compara la evidencia del [vínculo causal B](nasdaq-causal-crossing-m5-binding-v1.md) de `806222e`. Es una hipótesis de investigación de MoneyWay. La autoridad de las reglas operativas y la revisión humana siguen pendientes. El componente es determinista, sin estado y aislado del registro de estrategias activas.

## Contrato de comparación

`NasdaqSimultaneousConfirmationResearch.Compare(report, category, scope)` consume un informe generado al corte solicitado por el vínculo B. Cada llamada corresponde a una referencia. Para reproducir otro corte se reconstruye primero el informe de ese prefijo. Se mantienen sus exigencias de cobertura, el primer cruce demostrado, el ancla y los detectores de confirmación. La hora de soporte es la del prefijo declarado y no acredita recepción contemporánea en Development.

| Hipótesis | Resultado |
|---|---|
| A · Base congelada | `BaselineArbitrationUnresolved` conserva la coexistencia de ramas del vínculo B. |
| B · Ramas independientes | `StructuralChanges` e `Inversions` conservan todas las afirmaciones visibles, agrupadas por evento y referencia. |
| C · Cierre compartido | `SharedClose` permite un evento conjunto si ambas ramas respaldan la misma observación compatible. `TriggerDependentLifecycle` conserva la selección irresuelta por las dependencias del origen IFVG. |

El evento conjunto comunica dirección, cruce, ancla, cierre, soporte y todos los eventos fuente. Carece de rama ganadora. La formación de los disparadores sigue sin hora conocida. El orden efectivo y la selección estratégica permanecen irresueltos incluso cuando existe un cierre compartido. Toda comparación exige validación humana y deniega progresión y admisión canónica.

## Identidad y causalidad

Se reutiliza `NasdaqConditionalLifecycleConfirmationEvidence.From` para conservar el identificador de detector, el de mercado, la vela, la referencia estructural congelada y la formación de zona. Los eventos SC se subdividen por lado, precio y corte de selección. Dos detectores del mismo nivel congelado conservan sus fuentes individuales. Para IFVG se conserva el identificador de formación junto con el de mercado. Una copia exacta se contabiliza como duplicada y permanece trazable. Un mismo identificador de afirmación con contenido diferente o velas incompatibles para un mismo evento producen conflicto.

El comparador exige coincidencia de referencia de liquidez, intervalo M1, evidencia, ancla M5, procedencia, dirección, vela de confirmación, cierre y disponibilidad de soporte. El intervalo debe terminar estrictamente antes de la confirmación. Solo se considera evidencia visible al corte, con estructura disponible a la apertura del ancla y zona formada antes de la inversión. La hipótesis conservadora C exige un único nivel estructural compatible. Varias zonas IFVG distintas pueden documentar el mismo cierre conservando cada origen. Esta convención requiere validación independiente. Ninguna coincidencia de horas prueba precedencia intrabar.

`InspectPublication` solo describe identidades ya disponibles en una publicación E2 fijada por hash al corte indicado. Al faltar el vínculo B, A queda sin evaluar y C devuelve `MissingCrossingBinding`. Esta vía no sustituye el inventario de cobertura del candidato.

## Dependencias observadas en el código

- `M5ContextualSequence` asocia el FVG de continuación al identificador de confirmación, excluye la zona invertida de origen y consulta su invalidación y pérdida de evidencia.
- `NasdaqConditionalH1LifecycleProjector.ConfirmationPath` exige un disparador único y acuerdo antes de iniciar la búsqueda de pullback y realineación M1. El escaneo usa cierre y dirección, pero el lifecycle sigue vigilando la zona del disparador.
- La referencia SC y el origen IFVG son objetos diferentes. El objetivo se fija con la toma y la dirección. La protección usa la estructura M5 y la realineación elegible en la simulación. Compartir el cierre no demuestra que las ramas mantengan la misma vigencia hasta esa etapa.

Por ello el resultado compartido solo representa el hecho documental. No sustituye a `NasdaqConditionalLifecycleTrigger`. El comparador no utiliza resultados ni recorridos posteriores para desempatar.

## Regresiones

Paquetes fijados por hash, reloj UTC+3 condicional, ventana de Bogotá y corte de cobertura 11:30 del [protocolo causal](nasdaq-causal-crossing-m5-development-protocol-v1.md). El conteo SC distingue referencias dentro de una identidad de mercado.

| Fecha 2026 | Afirmaciones SC / IFVG | Grupos SC / zonas | Hipótesis C documental |
|---|---|---|---|
| 8 julio | 2 / 1 | 1 / 1 | Cierre compartido 08:35 |
| 21 julio | 6 / 2 | 2 / 2 | Referencias estructurales distintas |
| 14 agosto | 2 / 1 | 1 / 1 | Cierre compartido 08:35 |
| 6 octubre | 1 / 2 | 1 / 2 | Cierre compartido 08:35 |
| 3 julio | 1 / 0 | 1 / 0 | Solo SC a las 10:35 con ancla 10:30. El SC E2 de las 09:15 queda separado. |

Los cuatro casos simultáneos conservan `UnresolvedTakeTriggerOrder` en V2/V3. El 3 de julio conserva `ExclusiveWindowEnd`. Las publicaciones del 15, 16 y 17 de diciembre en los recibos 15687, 17075 y 18455 mantienen la abstención por orden en ambas versiones.

El 17 a las 08:35, la publicación `32a34abc30d9be8af1a2cf53b9dcfc549ae47021afcc2a07f2abf8e4564cdae9` acredita cuatro afirmaciones y tres eventos bajistas. Previous y Range comparten 26.694,5. Las dos zonas alcistas se formaron a las 04:30 y 04:35, entre 26.675,5 y 26.687,5 y entre 26.686,8 y 26.700,1 respectivamente. El cierre fue 26.643,1. El mínimo M5 de 26.641,5 supera Asia High de 26.606,6 durante todo el intervalo. Falta un cruce demostrado. El inventario de 14 H1 bajo cierre condicional del proveedor es incompatible con las 15 H1 completas exigidas por el vínculo. La compatibilidad de cobertura queda pendiente de integración independiente.

El recibo 18512 documenta por separado el cruce de London High de 26.785,6 en la M1 de las 09:31. La prueba conserva el hash de la sonda y el extracto de apertura 26.768,7 y máximo 26.808,4 para una investigación futura. El bloqueo original persiste. El extracto queda fuera de la comparación de las 08:35.

## Verificación independiente

Ejecutar las pruebas de `NasdaqSimultaneousConfirmationResearchTests` y `NasdaqCrossingBindingDevelopmentTests` con `MONEYWAY_BINDING_DEVELOPMENT_ROOT` apuntando al directorio local que contiene los tres paquetes Development y las cuatro publicaciones de diciembre. Sin esa variable la integración local se omite explícitamente.

La promoción requiere revisión de las fuentes originales, validación independiente de identidades, cobertura y disponibilidad temporal, definición de precedencia o equivalencia estratégica y aprobación humana según ADR 0027. La evaluación de resultados financieros queda fuera del alcance.
