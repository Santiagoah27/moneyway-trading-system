# Cruce observable y confirmación M5 en Development

**Resultado.** El cruce observable aporta orden documental en siete referencias donde E2 deja sin resolver el cierre compartido. Cuatro pertenecen a cuatro sesiones que V2 y V3 bloquean efectivamente con `UnresolvedTakeTriggerOrder`. Las cuatro conservan afirmaciones simultáneas SC e IFVG. También hay 13 referencias con orden nominal favorable en A que pierden esa relación en B. El estudio no habilita progresión ni demuestra que se pueda trasladar una confirmación a otra ancla.

[Protocolo previo](nasdaq-causal-crossing-m5-development-protocol-v1.md), SHA-256 UTF-8 con LF `5e22b3d2765d3945846e7d1862bf9e788d011a734feffc554af7b2453fa75ea3`. Se usaron exactamente los tres paquetes y 64 fechas enlazados en ese protocolo. Se verificó automáticamente la coincidencia de las selecciones A/B con el estudio emparejado previo, la disponibilidad nominal antes del límite exclusivo y la ausencia de disponibilidad autenticada. La consulta M5 conserva el primer corte que soporta las afirmaciones. La salida de la comparación contiene 768 filas nominales. UTC+0 y UTC+2 conservan 64 fechas y 256 referencias cada una, todas con inventario H1 incompleto. UTC+3 aporta las únicas 64 fechas y 256 referencias comparables. Esa cobertura no acredita el mapeo.

## Orden por referencia bajo UTC+3

`A < M5` compara el intervalo E2 con el cierre. `B < M5` cuenta el cruce estricto demostrado antes de la confirmación común, incluidas las mismas M5 cuando la M1 cierra estrictamente antes. `Mejora documental` es la intersección de A irresuelto y cruce B demostrado antes del mismo cierre, conservando el ancla M5. `Bloqueo real coincidente` limita esa métrica al grupo iniciador congelado que efectivamente quedó bloqueado en ambos V2/V3. `Restricción nueva` exige A favorable y B sin orden favorable.

| Grupo | Referencias | A / B seleccionadas | A < M5 | A misma M5 irresuelta | B < M5 | De ellas en misma M5 | B después | B orden irresuelto | B en M5 posterior al ancla | Mejora documental / bloqueo real coincidente | Restricción nueva |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Julio | 84 | 48 / 44 | 41 | 7 | 37 | 3 | 6 | 1 | 7 | 3 / 2 | 7 |
| Agosto | 84 | 50 / 46 | 40 | 6 | 39 | 3 | 4 | 0 | 5 | 2 / 1 | 3 |
| Octubre | 88 | 52 / 46 | 44 | 6 | 43 | 3 | 0 | 1 | 2 | 2 / 1 | 3 |
| **Total** | **256** | **150 / 136** | **125** | **19** | **119** | **9** | **10** | **2** | **14** | **7 / 4** | **13** |
| Máximos | 128 | 65 / 60 | 52 | 11 | 51 | 4 | 8 | 0 | 8 | 4 / 3 | 5 |
| Mínimos | 128 | 85 / 76 | 73 | 8 | 68 | 5 | 2 | 2 | 6 | 3 / 1 | 8 |

En 56/64 sesiones A tuvo alguna referencia anterior a la confirmación. B la tuvo en 57/64. A dejó 19 referencias irresueltas en 15 sesiones. B dejó dos en dos sesiones, ambas también irresueltas con A. La reducción de 19 a dos no equivale a 17 resoluciones favorables. De las otras 17, siete quedaron antes, cuatro después y seis sin cruce demostrado. A quedó sin penetración en 106 referencias y sin confirmación aplicable en seis de sus 150 selecciones. B quedó sin cruce demostrado en 120 referencias y sin confirmación aplicable en cinco de sus 136 selecciones.

En 24 referencias la primera M5 de A quedó enteramente más allá del nivel. En 14 casos B llegó en otra M5, diez después del cierre de confirmación de referencia, dos con límite compartido y dos antes del cierre de otra M5 de confirmación. De las 136 selecciones compartidas, el primer cierre M1 de B llegó 1–4 minutos antes que el cierre E2 en 109, coincidió en 13 y llegó 1–116 minutos después en 14. En siete referencias con A favorable, B no tuvo cruce demostrado y en otras seis la confirmación común precedió al cruce. Son 13 referencias en 13 sesiones.

## Casos y bloqueo posterior

- **6 de julio, London Low 29.578,3.** Primer caso documental favorable. M1 de las 08:30 abre en 29.633,1 y baja a 29.575,9. El cierre M1 de las 08:31 establece el cruce antes del cierre M5 de las 08:35. El lifecycle congelado se detuvo antes por `OppositeReferencesAtFirstTake`.
- **8 de julio, Asia Low 29.079,2.** Primer caso con coincidencia real del bloqueo. La M1 de las 08:30 abrió en 29.013,7, alcanzó un máximo de 29.089,3 y cerró por debajo del nivel. Quedó disponible nominalmente a las 08:31, antes de la confirmación común a las 08:35. V2/V3 reportaron `UnresolvedTakeTriggerOrder`. El **21 de julio, 14 de agosto y 6 de octubre** completan los cuatro casos y, al igual que el 8 de julio, preservan afirmaciones SC e IFVG simultáneas. La cronología documental no resuelve por sí sola cuál confirmación usar.
- **3 de julio, Asia High 29.687,8.** E2 cerró a las 08:35, el SC de referencia a las 09:15 y el cruce B se demostró a las 10:31. La confirmación del ancla E2 no puede servir para autorizar la secuencia de otro cruce posterior.
- **23 de julio, London Low 28.612,3.** La confirmación cerró a las 08:35. B se apoya en la M1 que abre a las 08:35. El límite compartido conserva el orden irresuelto y la M5 del ancla cambia.

Los motivos finales del lifecycle congelado incluyen objetivo alcanzado antes de selección (15 sesiones en ambos) y arbitraje del primer disparador (6 V2, 10 V3). V2 se detuvo en reemplazo de ancla irresuelto en 25, mientras que V3 registró, entre otros motivos, un caso de orden de reemplazo irresuelto. Los stops congelados son observaciones de referencia, no un recorrido del candidato B. No se ejecutó simulación ni se modificó downstream.

## Reproducción y alcance

```text
dotnet src/backend/MoneyWay.Worker/bin/Debug/net10.0/MoneyWay.Worker.dll nasdaq-retrospective-development --packet <paquete-absoluto> --sha256 <sha256-del-paquete> --output <directorio-aislado> --compare-causal-liquidity-m5
```

Los paquetes y rutas fuente son los del [estudio anterior](nasdaq-observable-crossing-paired-development-results-v1.md). Las salidas `nasdaq-causal-liquidity-m5.json` están en las carpetas mensuales de `C:/MoneyWay/session/nasdaq-causal-liquidity-m5-development-v1-5e22b3d2`. Los tres JSON suman 1.034.370 bytes. Dos ejecuciones por mes tardaron aproximadamente 22 segundos en conjunto y reprodujeron los mismos bytes.

| Mes | SHA-256 |
|---|---|
| Julio | `4800c282aa9988205485778d09bb886c7de9e9c6f128d9dc3921ea36380cc7ee` |
| Agosto | `3d52336b2280d00a976af68825141cca73565e81fe873bd41f577d1e93e6ac53` |
| Octubre | `4d3334098bad31ff87f5cf355fd5e2f937d0d6001e2f4011103576777e36006b` |

Los hashes de las publicaciones originales de diciembre 15 y 16 siguen coincidiendo y ambos candidatos conservan sus abstenciones. El CSV retrospectivo no se usó como entrada. Los eventos de Londres del 16 a las 09:15 y 09:52 permanecen fuera de este estudio. No se consultó holdout.

La siguiente implementación es un vínculo experimental aislado entre el cruce B y las afirmaciones SC/IFVG de su propia M5 de anclaje, verificable en el prefijo y capaz de conservar la abstención ante afirmaciones simultáneas sin una regla de arbitraje aprobada. La integración de lifecycle sigue pendiente de ese vínculo y de evidencia admisible para la secuencia dentro de la misma M5.
