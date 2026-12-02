# Cobertura H4 y comparación Development

Fecha del informe: 2 de diciembre de 2026. La base es `b467a1f`, merge de `49ddc03` en `main`. El runner `EXP-NQ-H4-DEVELOPMENT-COVERAGE-V1` reproduce la [comparación congelada H4 y liquidez](nasdaq-h4-liquidity-chain-v1.md) por fecha y corte. Conserva los estados, parámetros y controles existentes conforme a [ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md).

## Inventario y elegibilidad

| Evidencia | Identidad y cobertura recuperada | Uso en el experimento |
| --- | --- | --- |
| Original multitemporal de junio | `oanda-global-markets-mt5-demo`, US100. H4/H1/M5/M1: 42/161/1.932/9.660 filas. Representación documental desde el 21 de junio a las 21:00 UTC en H4 y a las 22:00 UTC en los otros marcos, hasta el 30 de junio a las 21:00 UTC. | El 23 de junio es la única fecha multitemporal Development con cortes elegibles localizados. Mapeo UTC revisado para el corte registrado. |
| Artefactos Development adicionales del 23 de junio | Misma identidad y fecha. El contexto amplio incluye 41 H1, 498 M5 y 2.490 M1. También hay dos ventanas revisadas exclusivamente M5. | Aportan contexto y diagnóstico del mismo día. |
| Prefijo H4 MT5 adicional de junio | Cuenta demo `OANDA_Global-Demo-1`, US100. 39 barras nominales en reloj nativo, del 15 de junio a las 00:00 al 23 a las 12:00. Diez coinciden en OHLC y hora nativa con el original. Hay 29 barras adicionales y un intervalo sin filas del 19 a las 20:00 al 22 a las 00:00. | Se excluyó el prefijo adicional por falta de evidencia independiente que vincule todo el intervalo a UTC. El solapamiento acredita identidad de filas y permite cotejo. |
| Captura local del 25 de noviembre | Cuenta demo `OANDA_Global-Demo-1`, US100. 268 recibos verificados. H4: 17 aperturas del 23 a las 00:00 al 25 a las 16:00, sin huecos nativos. H1: 21 del 24 a las 21:00 al 25 a las 18:00, con un hueco. M5: 70 del 25 a las 12:40–18:25. M1: 289 del 25 a las 13:41–18:29. Horas nativas. | Development limitado al inventario de recibos. Mapeo UTC, semántica de publicación y cobertura de sesión pendientes. |

La clasificación registrada de junio reserva el 22, 24 y 26 para revisión cronológica, el 25 para Validation, el 30 para HeldOut y el 29 como MentorExposed. El conjunto de septiembre es de exposición al mentor y su revisión de reloj tiene alcance acotado. El protocolo prospectivo reserva el 23 y el 24 de noviembre para Validation y HeldOut. Se excluyeron los cortes de esas particiones antes de la evaluación. Las fuentes y la clasificación documental previa constan en el [inventario multitemporal](../market-data/nasdaq-multitimeframe-evidence-readiness-v1.md) y el [manifiesto de junio](../data/nasdaq/packages/nasdaq-standard-2026-06-29-documentary-v1.json).

## Diagnóstico y salvaguardas

- El runner exige el SHA-256 de un registro documental versionado, revalida el registro y su evidencia mediante la ruta existente y conserva la identidad de cada serie. Usa únicamente velas del intervalo registrado que hayan cerrado al corte. H4 queda fijado al cierre de preparación de las 08:00 Bogotá. Los escenarios Development compatibles comparten el mismo registro y se ejecutan por separado.
- Separa falta de mapeo o preparación todavía inobservable, cobertura con huecos y un prefijo menor a la vecindad de un pivote. Los perfiles 1/1, 2/2 y 3/3 necesitan 3, 5 y 7 velas respectivamente para **una** vecindad. La formación de dos máximos y dos mínimos confirmados depende de sus precios y tiempos. El número de velas requerido para observar una estructura se desconoce de antemano.
- Reproduce V2 para distinguir una referencia provisional, un evento reciente y la confirmación del pivote. Reutiliza la persistencia de la comparación H4 con filtro direccional, ambigüedad y protección por cierre invalidante. La duración observada empieza cuando se confirma el último pivote del par ya clasificado y termina en preparación o en el cierre invalidante. El runner informa también cuándo hay dirección persistente sin un evento reciente. El estudio [V3 de continuidad](nasdaq-h4-context-continuity-research-v3.md) aporta esa distinción como diagnóstico. El candidato congelado carece de caducidad por edad.
- Las fechas del extremo, cierre nominal y confirmación se preservan en las observaciones. Un dato posterior al corte puede ampliar el inventario de fuentes, mientras el resultado del corte permanece igual. La prueba de dos fechas sintéticas también demuestra que el runner distingue una dirección persistente de un prefijo sin pivotes suficientes y excluye un corte reservado antes de evaluarlo.
- Como antecedentes metodológicos, Hamilton describe confirmación de tendencias mediante secuencias de máximos y mínimos y Tsang et al. formalizan uno de varios enfoques reproducibles de cambio direccional. El aviso técnico de TradingView documenta el error de mostrar un pivote retrospectivamente como visible en su barra de formación. Se prefirió comparar los perfiles congelados. Una definición de cambio direccional por umbral probaría otra hipótesis y requeriría diseño y evaluación propios. [Hamilton](https://archive.org/details/stockmarketbarom00hami) · [Tsang et al.](https://doi.org/10.1002/isaf.1552) · [TradingView](https://www.tradingview.com/pine-script-docs/concepts/repainting/#plotting-in-the-past)

## Resultados y reproducción

Se ejecutaron dos cortes documentales en una sola fecha real.

| Corte UTC del 23 de junio | H4/H1/M5/M1 con cierre dentro de cobertura | Máximos/mínimos confirmados en 1/1, 2/2 y 3/3 | Dirección H4 disponible |
| --- | --- | --- | --- |
| 14:00 | 10 / 16 / 84 / 420 | 2/1, 1/0, 1/0 | 0/3 |
| 16:30 | 10 / 18 / 114 / 570 | 2/1, 1/0, 1/0 | 0/3 |

H4 abarcó 40 horas consecutivas desde el 21 a las 21:00 hasta el 23 a las 13:00 UTC. Las seis combinaciones corte/perfil superaron la vecindad mínima y se abstuvieron por `InsufficientConfirmedPivots`. El 1/1 quedó a un mínimo confirmado del inventario requerido. Ningún perfil llegó a evaluar una dirección persistente ni su duración. Dentro del prefijo evaluado, la falta del inventario confirmado explica la abstención. El efecto de ampliar la historia todavía requiere el mapeo revisado.

En ambos cortes el brazo H4 terminó en `UnconfirmedH4Structure`, sin referencias elegibles, tomas, disparadores M5, retrocesos o realineamientos M1 ni geometría SL/TP. El control de inventario H1 llegó a cuatro referencias y dos tomas, sin disparador elegible. Su diagnóstico conserva por separado orden toma/disparo sin resolver, toma fuera de ventana y ausencia de evento. El control congelado condicionado a disparadores produjo cinco disparadores M5 con seis realineamientos distintos, tres con SL, seis con TP y tres con ambas referencias. Esas observaciones condicionadas explican la cobertura de etapas posteriores cuando hay una entrada previa válida.

La ejecución anterior exponía la abstención de los tres perfiles en el informe de integración. El nuevo runner añade dos cortes reproducibles, diagnóstico del primer bloqueo y mediciones comparables por sesión. La segunda fecha del control es sintética. El universo real evaluado sigue siendo una sesión.

Para reproducir, partir del registro local de junio del [flujo de preparación documental](../market-data/nasdaq-multitimeframe-evidence-readiness-v1.md). Conservar originales, mapeos, procedencia y los inicios registrados al agregar el corte de las 14:00 UTC junto al de las 16:30. Generar un registro independiente con `nasdaq-evidence-readiness` y ejecutar lo siguiente. El resultado es `nasdaq-h4-development-coverage.json`.

```powershell
$pin = (Get-FileHash -LiteralPath $registration).Hash.ToLowerInvariant()
dotnet run --project src/backend/MoneyWay.Worker -- nasdaq-h4-development --registration $registration --sha256 $pin --output $absoluteOutputDirectory
```

La ejecución registrada usó el SHA-256 `2e29be395636c96997ef8bc8f068546ac75893bf63f6e9286839feb9c47020a2`. Dos ejecuciones del mismo registro produjeron el SHA-256 de informe `0cf41dbb0f260ba0903f2d02e62b430d9475f7fc3cb8840220359792f3448436`. Registrar de nuevo el paquete cambia la huella del registro porque incluye la fecha de registro.

## Próximo experimento

Tras autorización separada, obtener un documento primario del proveedor o evidencia original pareada reloj MT5/UTC para las barras H4 de US100 en `OANDA_Global-Demo-1` desde el 15 de junio a las 00:00 hasta el 22 a las 00:00 hora nativa. La evidencia debe aclarar el campo de tiempo, posibles cambios de reloj y si el intervalo del 19 a las 20:00 al 22 a las 00:00 fue un cierre documentado o faltan barras originales. Preservar el archivo y su hash, verificar las diez filas solapadas y registrar el intervalo usando el importador existente. Repetir la comparación con y sin el prefijo para medir si confirma el par a tiempo o si persiste la abstención. La captura del 25 de noviembre ofrece una segunda fecha real una vez resueltos el reloj y la cobertura sincronizada. Los resultados documentales quedan dentro de investigación Development.
