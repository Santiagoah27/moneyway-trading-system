# Nasdaq · Economic Selection & Exposure Attribution V1

**Development expuesto · CoverageBlocked · Selección inconclusa.** Reduced ahorró más en cruces de lo que ganó frente a AlwaysBuy en ambas muestras. A igual frecuencia y proporción de compras, las fechas elegidas aportaron más que los cambios de dirección. La precisión no alcanza el criterio previo de selección consistente. Recomiendo priorizar la **eficiencia de exposición** como objetivo de investigación. Aplazar V3 y cualquier ajuste nuevo.

[Contrato previo](contract.md) · [Conciliación](reconciliation.tsv) · [Componentes](components.tsv) · [Incertidumbre](uncertainty.tsv) · [Exclusión de cada ciclo](leave-cycle-out.tsv) · [Sellos](evidence.json)

## Qué explica el 97 %

Dos lecturas complementarias de los mismos saldos. Las cifras acumuladas son sumas de puntos básicos (pb) con exposición unitaria modelada. No acreditan ejecución, rentabilidad neta ni acumulación de capital.

| Reduced frente a AlwaysBuy | Original | Reciente |
|---|---:|---:|
| Exposiciones / sesiones comunes | 143 / 1.240 | 404 / 1.042 |
| Compras / ventas | 113 / 30 | 337 / 67 |
| Reducción de exposiciones | 88,47 % | 61,23 % |
| Bruto Reduced / bruto AlwaysBuy, pb | 1.682,38 / 2.078,90 | 2.838,04 / 2.921,83 |
| Proporción del bruto | 80,93 % | 97,13 % |
| Efecto bruto de omitir fechas | +801,817107329 | −304,243179293 |
| Efecto de vender en vez de comprar en fechas activas | −1.198,337991976 | +220,453209170 |
| Ahorro de cruces | +1.563,035906643 | +493,116582523 |
| Ajuste total de redondeo hacia la diferencia publicada | +0,000000003 | +0,000000001 |
| **Diferencia bilateral publicada** | **+1.166,515021999** | **+409,326612401** |

En la muestra reciente, abstenerse dejó pasar 304,24 pb brutos. Las ventas compensaron 220,45 pb y quedó un déficit bruto de 83,79 pb. Los cruces evitados convirtieron el déficit en superávit. En la original se invirtieron los signos de ambos efectos brutos. Por tanto, el ahorro se reproduce contablemente y la contribución específica de abstenerse antes de costes cambia de signo. La magnitud del ahorro depende de la frecuencia y del precio del cruce. No demuestra predicción.

## Separar sesgo de mercado, selección y dirección

Cada ciclo conserva su frecuencia, fracción de compras y horizonte. La columna base distribuye esas proporciones uniformemente entre las sesiones comunes del ciclo. Así recoge el sesgo del mercado asociado a esa exposición y su coste esperado por frecuencia. Selección mueve esa mezcla a las sesiones elegidas y reconoce sus costes efectivos. Lado mide el cambio adicional al recuperar la dirección diaria real. Base + selección + lado = bilateral, salvo redondeo de presentación. Mix hace esa segunda referencia para Full, nunca para Reduced. Las proporciones realizadas solo se conocen al final. Ninguna referencia contable es una política ejecutable.

| Muestra y registro | Activas | Base | Selección con costes | Lado | Bilateral | Con 1 pb extra | Con 2 pb extra |
|---|---:|---:|---:|---:|---:|---:|---:|
| Original · V1 expansivo | 377 | −0,387 | +1,006 | +1,804 | +2,423 | +2,119 | +1,815 |
| Original · Reduced | 143 | −0,154 | +1,086 | +0,284 | +1,216 | +1,101 | +0,986 |
| Original · AlwaysBuy | 1.240 | +0,276 | 0 | 0 | +0,276 | −0,724 | −1,724 |
| Original · Mix | 377 | −0,387 | +1,006 | 0 | +0,619 | +0,315 | +0,011 |
| Original · Abstención | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Reciente · V1 congelado | 624 | −0,129 | +0,514 | −0,056 | +0,329 | −0,270 | −0,869 |
| Reciente · V2 anual | 501 | +0,055 | +0,894 | −0,303 | +0,647 | +0,166 | −0,315 |
| Reciente · Reduced | 404 | +0,284 | +1,482 | +0,635 | +2,400 | +2,012 | +1,624 |
| Reciente · AlwaysBuy | 1.042 | +2,007 | 0 | 0 | +2,007 | +1,007 | +0,007 |
| Reciente · Mix | 501 | +0,055 | +0,894 | 0 | +0,949 | +0,469 | −0,012 |
| Reciente · Abstención | 0 | 0 | 0 | 0 | 0 | 0 | 0 |

Todas las medias están en pb por sesión común. Estrés adicional por exposición, sin volver a decidir. No se deduce otra vez el margen de abstención. Un coste constante adicional se cancela frente a la referencia de igual frecuencia, pero penaliza más a AlwaysBuy.

| Reduced, pb por sesión común | Original | Reciente |
|---|---:|---:|
| Exposición direccional al mercado D | −0,0160 | +0,6061 |
| Coste por frecuencia F | −0,1377 | −0,3224 |
| Selección bruta S | +1,0887 | +1,4830 |
| Diferencia de coste por las fechas C | −0,0028 | −0,0014 |
| Elección diaria de lado L | +0,2840 | +0,6345 |

Los días activos fueron ligeramente más caros que la referencia uniforme. La selección S + C explica el 79,3 % y el 70,0 % del incremento respectivo sobre la base, sin sumarlo al ahorro frente a AlwaysBuy. La dirección se mide aquí frente a la mezcla del ciclo. Eso explica por qué puede aportar frente a esa mezcla aun cuando las ventas destruyen valor frente a comprar en las mismas fechas. El orden de atribución importa. Una mezcla casi neutral reduce por construcción la contribución de selección firmada. Igualar la frecuencia y la mezcla tampoco iguala el riesgo realizado.

## Estabilidad y detectabilidad antes de ampliar el modelo

| Ciclo desde diciembre | Comunes | Activas Reduced | Selección con costes | Lado | Diferencia frente a AlwaysBuy |
|---|---:|---:|---:|---:|---:|
| Original 2016 | 249 | 2 | +0,200 | 0,000 | −2,967 |
| 2017 | 245 | 48 | +2,959 | −2,506 | +4,749 |
| 2018 | 249 | 10 | −0,179 | +0,606 | +0,918 |
| 2019 | 245 | 14 | +1,345 | +1,749 | +1,429 |
| 2020 | 252 | 69 | +1,138 | +1,535 | +0,647 |
| Reciente 2021 | 223 | 138 | −1,087 | +0,761 | −0,526 |
| 2022 | 247 | 87 | +0,964 | +0,709 | −4,556 |
| 2023 | 249 | 59 | −0,598 | +2,147 | +0,526 |
| 2024 | 235 | 88 | +4,150 | −0,071 | +3,432 |
| 2025 parcial | 88 | 32 | +8,201 | −2,294 | +8,117 |

Al retirar un ciclo cada vez, la selección con costes se mantiene entre +0,625 y +1,404 pb por sesión original y entre +0,705 y +2,181 reciente. Los dos últimos ciclos explican conjuntamente el 109,9 % de su saldo reciente. Los cinco mayores aportes diarios positivos representan el 13,23 % y el 8,15 % de todos los aportes positivos de selección. Sin su mejor mes, queda +939,73 y +1.058,98 pb respectivamente. La elección de lado reciente queda en −220,94 pb sin su mejor mes.

La ventaja frente a AlwaysBuy es más frágil. Sin su mejor mes diferencial queda en −104,54 pb original y −664,68 pb reciente. Solo quitar el mejor día diferencial reciente deja −187,79 pb. Quitar por separado el ciclo 2024 o 2025 deja −0,492 o −0,320 pb por sesión reciente. Estas exclusiones solo describen concentración. Se mantienen todas las fechas.

| Reduced, pb por sesión | Media | Desviación diaria | Límite inferior 95 % (5 / 10) | Efecto detectable al 80 % (5 / 10) |
|---|---:|---:|---:|---:|
| Selección original | 1,086 | 21,03 | −0,039 / −0,038 | 1,663 / 1,659 |
| Selección reciente | 1,482 | 37,17 | −0,412 / −0,432 | 2,569 / 2,372 |
| Lado original | 0,284 | 32,50 | −1,040 / −1,135 | 2,027 / 1,957 |
| Lado reciente | 0,635 | 59,70 | −2,182 / −2,335 | 4,545 / 4,729 |
| Frente a AlwaysBuy original | 0,941 | 93,70 | −2,760 / −2,680 | 5,919 / 5,564 |
| Frente a AlwaysBuy reciente | 0,393 | 100,70 | −4,862 / −5,353 | 7,368 / 7,575 |

4.999 remuestreos por longitud de bloque nominal (5 y 10) y población, conjuntos entre brazos y estratificados por ciclo. Límites unilaterales básicos. El efecto detectable orientativo usa 2,486475 errores estándar. Faltan la incertidumbre del entrenamiento, la selección previa de Reduced, la exposición repetida y los datos ausentes. Los límites no son simultáneos. Los componentes son asociaciones descriptivas sin identificación causal del mecanismo económico. No hay confirmación independiente ni prueba de ausencia de señal.

**Decisión.** La selección no supera los cuatro límites inferiores exigidos. Tampoco se sostiene una prioridad de predicción direccional por la evidencia disponible. Antes de invertir en otro modelo, la pregunta económica prioritaria es cuánto retorno bilateral adicional permite conservar la exposición selectiva frente a igual participación y mezcla, descontando la mera reducción de cruces y vigilando el coste de oportunidad frente a AlwaysBuy. Exigir un efecto plausible detectable con el presupuesto de datos antes de autorizar otro ajuste. Sin promoción, nueva hipótesis ni cambio de umbrales.

## Trazabilidad y verificación

- [Original](../nasdaq-conditional-expectation-v1/README.md), diciembre de 2016 a noviembre de 2021. 1.240/1.258 abiertas comunes (98,57 %). Full publicado usa 1.241 conocidas, Reduced 1.242. El fallo histórico de entrenamiento 715/756 sigue vigente.
- [Reciente](../nasdaq-ridge-annual-v2/README.md), diciembre de 2021 a noviembre de 2026, parcial. 1.042/1.254 abiertas comunes (83,09 %). Full, Frozen y Reduced usan 1.044 conocidas en origen. No se extrapola la muestra parcial. No se agregan ambos periodos.
- La diferencia de denominadores corresponde a abstenciones reales sin etiqueta de mercado. Conservan su cero en los registros de origen. Los comparadores necesitan precio y decisión común. Las fechas desconocidas conservan hueco en los bloques. InterceptOnly se abstuvo siempre. El saldo original marcado ND de ese control se conserva como ND en publishedBp y la exposición contable nula vale cero.
- Se verificaron ambas identidades por fila con el medio de entrada como denominador. El coste bilateral es simétrico en estos registros. Cada unidad Nano equivale a 10⁻⁹ pb. Para las 66 conciliaciones, grossNano − costNano = identityNano. Sumando ledgerMinusIdentityNano se obtiene ledgerNano y añadiendo publishedMinusLedgerNano se recupera publishedNano. Ejemplo reciente de Reduced en estas unidades, 2.500.619.533.246 − 15 + 4 = 2.500.619.533.235. Las fracciones exactas preservan Mix. Los cuadros del texto redondean solo para lectura.
- [Programa](../../../tools/research/nasdaq_selection_attribution.py) y [seis pruebas sintéticas](../../../tests/tools/test_nasdaq_selection_attribution.py). En el entorno privado autorizado con NumPy 2.5.5 y un hilo BLAS, ejecutar `python -B tests/tools/test_nasdaq_selection_attribution.py -v` y `python -B tools/research/nasdaq_selection_attribution.py` con destino nuevo en una copia de trabajo aislada, conservando contract.md y sin sobrescribir evidencia. El programa compara las dos pasadas antes de escribir. Se verificaron las cuatro copias privadas contra los sellos publicados y dos resultados idénticos de atribución. Sin precios privados en Git, nuevos ajustes, descargas ni interacción operativa.
