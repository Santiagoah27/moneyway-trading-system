# Vínculo causal experimental del cruce observable y la M5

`EXP-NQ-CAUSAL-CROSSING-M5-BINDING-V1` es una hipótesis de investigación aislada. La autoridad del concepto sigue en la revisión humana. Esta implementación no activa estrategias, admite evidencia canónica ni emite señales. No se atribuye al mentor la selección B ni el uso de estas hipótesis estructurales.

## Contrato reproducible

`NasdaqCausalCrossingM5Binding.Evaluate` recibe fecha operativa, corte UTC explícito, proveedor demo, US100, velas observadas con identificador y disponibilidad, y procedencia. Se aplica el reloj de Bogotá de `NasdaqTradingWindowAlignment`. Cada llamada reconstruye el prefijo sin estado. Los tiempos siguientes son locales.

- Usa el inventario H1 completo de 15 horas hasta las 08:00, Asia y Londres disponibles al cierre de cada sesión. Requiere M1 y M5 continuas desde Londres con una fila por intervalo cerrado. El alcance documental no admite excepciones por cierre del proveedor. En la ventana se exige reconciliación OHLC M1/M5. Los faltantes y conflictos bloquean la comparación.
- Reutiliza [contraste B](nasdaq-observable-liquidity-crossing-v1.md) por referencia, sin excluir excesos previos. Considera únicamente el primer cruce demostrado, conserva los demás intervalos y las ambigüedades previas en el contraste. No infiere un instante de cruce. El primer corte de soporte es la máxima disponibilidad declarada del prefijo necesario hasta el cierre M1. Puede preceder al cierre del ancla.
- El ancla es la única M5 cerrada que contiene íntegramente esa M1. Si aún está abierta no se anticipan sus extremos ni sus confirmaciones. Los cierres y soportes a las 11:30 quedan fuera de selección. Cuando cambia el ancla, el cierre del primer disparador de E2 se informa por separado como referencia cronológica.
- Se congela la estructura al abrir el ancla B. Una M5 anterior recibida después de esa apertura impide reconstruirla como conocida entonces. Se reutilizan las familias de `EvaluateSelections` y la secuencia contextual con la [configuración del estudio](nasdaq-causal-crossing-m5-development-protocol-v1.md). La inversión exige la formación FVG visible y el cierre opuesto estricto. La formación de la zona está en `OriginZone.Formation`. La formación intrabar del disparador permanece desconocida.
- Se retienen todas las afirmaciones verificadas y compatibles del primer cierre M5, incluidas las diagnósticas del mismo cierre del ancla. SC e IFVG simultáneos dejan `ArbitrationUnresolved`. No se consulta el resultado posterior para elegir. La frontera M1 estrictamente anterior al cierre demuestra orden documental, incluso en la misma M5. Una apertura M1 estrictamente posterior demuestra el orden inverso. Contacto o solapamiento conservan la incertidumbre.
- `FirstVerifiedAvailabilityUtc` queda desconocida. La disponibilidad nominal de Development y el soporte declarado de una vela tardía no autentican recepción contemporánea. `InsufficientSpecification` y la exigencia de validación humana permanecen independientes del orden, incluso con una sola rama. No hay progresión.

## Regresiones limitadas

Los paquetes del [protocolo emparejado](nasdaq-observable-crossing-paired-development-protocol-v1.md) se proyectan bajo UTC+3 condicional, sin acreditar ese reloj. El corte final es 11:30. Las horas M1 indican cierre nominal.

| Fecha 2026 | Nivel | M1 | Apertura B | Primer cierre contextual B | V2 y V3 |
|---|---|---|---|---|---|
| 8 julio | Asia Low | 08:31 | 08:30 | 08:35 SC e IFVG | UnresolvedTakeTriggerOrder |
| 21 julio | Asia High | 08:32 | 08:30 | 08:35 SC e IFVG | UnresolvedTakeTriggerOrder |
| 14 agosto | Asia High | 08:31 | 08:30 | 08:35 SC e IFVG | UnresolvedTakeTriggerOrder |
| 6 octubre | London High | 08:31 | 08:30 | 08:35 SC e IFVG | UnresolvedTakeTriggerOrder |
| 3 julio | Asia High | 10:31 | 10:30 | 10:35 SC | ExclusiveWindowEnd |

El 3 de julio, el cierre E2 de las 08:35 originó un SC a las 09:15. Ese SC precede al cruce y queda fuera del vínculo B. La referencia estructural del nuevo SC se selecciona a las 10:30.

Las publicaciones originales de diciembre se verifican por SHA-256, frontera y bloqueos de ambas versiones. El 15, recibo 15687, se conservan dos intervalos de Asia High y la incertidumbre de London High. El 16, recibo 17075, no se demuestra recuce de Asia High. Ambos conservan `UnresolvedTakeTriggerOrder`. Son regresiones de preservación con los extractos M1/M5 existentes, sin reconstruir un inventario H1 alternativo. Los [ticks retrospectivos del 15](nasdaq-observable-liquidity-crossing-v1.md) son exclusivamente una referencia diagnóstica externa y no forman parte de las entradas.

Para ejecutar la prueba local se define `MONEYWAY_BINDING_DEVELOPMENT_ROOT` con el directorio que contiene los tres paquetes y las dos publicaciones. La prueba se omite explícitamente si falta la variable.

```powershell
dotnet test tests/integration/MoneyWay.IntegrationTests --filter FullyQualifiedName~NasdaqCrossingBindingDevelopmentTests
dotnet test tests/unit/MoneyWay.Application.UnitTests --filter "FullyQualifiedName~NasdaqCausalCrossingM5BindingTests|FullyQualifiedName~NasdaqLiquidityTakeEligibilityTests"
```

La integración completa sigue pendiente del arbitraje SC/IFVG, de evidencia humana sobre el orden efectivo dentro de una M5 y de la validación independiente del reloj, disponibilidad y selección de referencias. Cualquier promoción requiere revisión y aprobación según ADR 0027. Estas pruebas no evalúan frecuencia ni rendimiento.
