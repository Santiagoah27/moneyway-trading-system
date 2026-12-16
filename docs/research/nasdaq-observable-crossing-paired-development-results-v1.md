# Estudio emparejado de cruces Nasdaq V1

Con cobertura completa bajo UTC+3, exigir un cruce demostrable reduce las selecciones de 150 a 136 referencias. Excluir además el exceso previo observado reduce 136 a 87. UTC+0 y UTC+2 quedan fuera de la comparación por inventario H1 de Asia incompleto. Los resultados describen referencias y evidencia, sin inferir operaciones ni rendimiento.

## Protocolo, datos y reproducción

[Protocolo predeclarado](nasdaq-observable-crossing-paired-development-protocol-v1.md), SHA-256 UTF-8 con LF `1ec02df006b9f74581b82e0a0de563f2fb069800c0db074f7699f32b66680875`. Se usaron las 64 fechas registradas de julio (21), agosto (21) y octubre (22), con los tres hashes del protocolo. Coincidieron también los 12 originales nativos H4/H1/M5/M1 y sus 12 archivos de metadatos con los pines de los paquetes. Solo H1/M5/M1 intervienen en el contraste. Los recuentos de velas H1/M5/M1 de los paquetes fueron 518/6.216/31.079, 552/6.624/33.120 y 621/7.452/37.260, respectivamente.

Para cada paquete, ejecutar el Worker de desarrollo con el hash del protocolo y una carpeta externa al paquete. El modo verifica la autorización antes de leer el paquete y reutiliza el proyector existente.

```text
dotnet src/backend/MoneyWay.Worker/bin/Debug/net10.0/MoneyWay.Worker.dll nasdaq-retrospective-development --packet <ruta-absoluta> --sha256 <hash-del-paquete> --output <directorio-aislado> --compare-observable-liquidity-crossings
```

Las entradas locales fueron `nasdaq-retrospective-development-202607-202608-v1/2026-07/authorized-retrospective-packet-v1.json`, el archivo homónimo de `2026-08` y `nasdaq-retrospective-development-202610-v1/retrospective-packet-v1.json`, bajo `C:/MoneyWay/session`. Cada mes generó un JSON de 266.615, 272.868 y 282.226 bytes, respectivamente, bajo `C:/MoneyWay/session/nasdaq-observable-crossing-paired-development-v1-1ec02df0/2026-MM`. La repetición en el mismo destino pasó la verificación de contenido idéntico del publicador.

| Mes | SHA-256 de `nasdaq-observable-liquidity-crossings.json` |
|---|---|
| Julio | `4968bf90f3ce88d57b34dec9c1143582ec406f04043a8f769af7a67e1db93b0b` |
| Agosto | `fec188706c2c515210f691579db6d53739828280d822daf291d5f4b86865f361` |
| Octubre | `91669d91679c9f45706ba0166ee36dc9b09888e807300df61941f173839e2d59` |

## Denominadores y comparaciones

Cada hipótesis conserva 64 fechas y 256 referencias nominales. En UTC+0 y UTC+2, Londres estuvo completo pero Asia incompleto en las 64 fechas de cada hipótesis. El denominador emparejado fue cero en ambas, en todos los meses. En UTC+3 las 64 fechas y 256 referencias tuvieron inventario completo, cobertura M1/M5 y reconciliación. Se verificaron 768 filas nominales en total, correspondientes a las mismas 64 fechas bajo tres hipótesis.

Se computa cada referencia dentro de `hypotheses[].sessions[]` con `m1M5AggregationMatches == true`. A selecciona si `e2` está presente. B y C seleccionan con estado `DemonstratedCrossing`. Continuación, ambigüedad y repetición cuentan referencias con al menos un intervalo de continuación, al menos un intervalo ambiguo y más de un intervalo de cruce demostrado, respectivamente. Excluidas cuenta `ExcludedObservedPreWindowExceedance`. El acuerdo binario incluye ausencia de selección en ambos brazos.

| UTC+3 | Sesiones / refs. | A | B | C | Continuación | Ambigüedad | Repetición | Excluidas | Acuerdo A/B · A/C · B/C |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Julio | 21 / 84 | 48 | 44 | 28 | 42 | 37 | 38 | 16 | 80 · 64 · 68 |
| Agosto | 21 / 84 | 50 | 46 | 28 | 46 | 40 | 41 | 18 | 80 · 62 · 66 |
| Octubre | 22 / 88 | 52 | 46 | 31 | 45 | 41 | 41 | 15 | 82 · 67 · 73 |
| Total | 64 / 256 | 150 | 136 | 87 | 133 | 118 | 120 | 49 | 242 · 193 · 207 |

| Referencia UTC+3 | n | A | B | C | Continuación | Ambigüedad | Exceso previo | Excluidas |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Asia High | 64 | 32 | 27 | 13 | 30 | 23 | 27 | 14 |
| Asia Low | 64 | 41 | 34 | 19 | 34 | 32 | 26 | 15 |
| London High | 64 | 33 | 33 | 23 | 32 | 28 | 10 | 10 |
| London Low | 64 | 44 | 42 | 32 | 37 | 35 | 12 | 10 |

Hubo 217 aperturas del lado opuesto y 39 más allá del nivel, 442 intervalos ambiguos, 12.498 intervalos de continuación y 1.253 intervalos con cruce demostrado. Las 118 referencias con algún intervalo ambiguo también tuvieron un cruce demostrado en otro intervalo. Al corte final, B dejó 120 sin cruce demostrado y cero con `UnresolvedOrder` como resultado final. En el patrón conjunto, 87 referencias fueron seleccionadas por los tres brazos, 49 solo por A y B, 14 solo por A y 106 por ninguno. Los desacuerdos binarios A/B, A/C y B/C fueron 14, 63 y 49. En 14 referencias que A y B seleccionaron, el primer cruce demostrado de B cayó en una M5 posterior a la elegida por A.

## Casos comprobables

- **16 de julio, Asia Low 29.432,9.** El primer exceso registrado fue una M1 con mínimo 29.431,0 a las 02:38 Bogotá. La M5 E2 de las 08:30 abrió en 29.303,5 y su máximo fue 29.368,7, enteramente por debajo del nivel. A seleccionó esa vela. B y C quedaron sin cruce demostrado al corte. Evidencia nativa `1m/1784198280` y `5m/1784219400`.
- **3 de julio, Asia High 29.687,8.** Exceso previo a las 04:21, máximo 29.688,0. A seleccionó la M5 de las 08:30, que abrió en 29.723,0. B demostró retorno y recuce en la M1 de las 10:30, con apertura 29.699,1, mínimo 29.687,6 y cierre 29.691,2. C excluyó la referencia por el exceso previo. Evidencia nativa `1m/1783081260`, `5m/1783096200` y `1m/1783103400`. Los cierres nominales son las 04:22, 08:35 y 10:31. La hora real de disponibilidad no se conoce.

## Límites

La cobertura distingue qué hipótesis puede evaluarse con este inventario estricto. Sigue pendiente la acreditación temporal. Se verificaron las fronteras de cierre, el corte exclusivo y la ausencia de disponibilidad autenticada en los JSON. Se conservaron los casos de regresión del 15 y 16 de diciembre. El orden exacto intraminuto y la elegibilidad de niveles previamente excedidos siguen abiertos. No se ejecutaron casos del mentor porque no se verificó un fixture autorizado y compatible con estos prefijos y las cuatro referencias. El estudio no consultó holdout ni simuló operaciones.

El siguiente contraste aislado es medir, en prefijos sucesivos de las mismas sesiones expuestas, cuándo aparece el primer cruce demostrado frente a la primera penetración E2 y si su orden respecto a la confirmación M5 puede resolverse. Mantener fijo el tratamiento de excesos previos.
