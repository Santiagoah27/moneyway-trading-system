# Nasdaq · réplica histórica direccional de cinco ciclos

**29/12/2026 · Decisión de investigación: archivar la hipótesis positiva de High.** El diferencial bruto High − Reference pasó de **+14,697 pb** en el descubrimiento a **−7,157 pb** en la réplica. High perdió frente a la referencia incondicional y presentó media negativa incluso antes de penalizar el spread. La asociación positiva queda sin replicar. El veredicto estadístico congelado es `Inconclusive`. Los controles económicos y de estabilidad impiden avanzar.

[Contrato de cobertura](amendment.md) · [Contraste y criterios](../nasdaq-independent-directional-replication-v2/amendment.md) · [Recuperación 67](recovery-067.md) · [Comparación por periodo](comparison.tsv) · [Excepciones](exceptions.tsv)

## Comparación económica

USATECH.IDX/USD M1 de JForex4 Demo. High significa que el rango Bid entre 09:30 y 10:00 ET dividido por la primera apertura Bid supera estrictamente el de la jornada de contado previa. Reference incluye los empates. Se observa el retorno firmado en puntos básicos (pb) desde el cierre de la M1 de 09:59 ET hasta el de 15:59 o 12:59 ET. Cada observación pesa igual dentro de su estado. Se mantienen el calendario y los dos grupos sin buscar otros horizontes.

| Muestra y estado | n | Alzas | Media | Mediana | Spread S | Media tras S | Ask inicial a Bid final |
|---|---:|---:|---:|---:|---:|---:|---:|
| Descubrimiento High | 343 | 58,02 % | +9,702 | +13,003 | 1,320 | +8,382 | N/D |
| Descubrimiento Reference | 402 | 52,49 % | −4,996 | +4,420 | 1,336 | −6,332 | N/D |
| Descubrimiento incondicional | 745 | 55,03 % | +1,771 | +8,269 | 1,329 | +0,442 | N/D |
| Réplica High | 605 | 52,89 % | −2,312 | +3,742 | 3,051 | −5,362 | −4,990 |
| Réplica Reference | 628 | 59,24 % | +4,845 | +9,248 | 3,016 | +1,829 | +2,228 |
| Réplica incondicional | 1.233 | 56,12 % | +1,333 | +6,185 | 3,033 | −1,700 | −1,314 |

Hubo 320 alzas en High, un empate y 372 alzas en Reference. La diferencia de frecuencias pasó de +5,53 a −6,34 puntos porcentuales. High quedó 3,645 pb por debajo de la media incondicional bruta. El signo negativo ya estaba presente en el diferencial bruto. Al restar S, el diferencial entre estados fue −7,191 pb, frente a +14,714 en el descubrimiento. Midiendo el cruce Ask inicial a Bid final fue −7,219 pb.

S es el mayor de los dos spreads de cierre observados, normalizado por el Bid inicial. Restarlo es una sensibilidad descriptiva. La segunda aproximación usa el Ask inicial directamente y no vuelve a descontar S. Los precios de cierre no acreditan disponibilidad tras conocer la señal. Sin órdenes, fills, latencia, cargos y conversión reconciliados, el retorno neto ejecutable es N/D. No trasladar los costes a OANDA.

El [descubrimiento](../nasdaq-opening-range-state-v1/README.md) abarca diciembre de 2018 a noviembre de 2021. Se reutilizaron exclusivamente las etiquetas derivadas mediante [el resumen previo](../../../tools/research/directional_replication_v2/compare.py), sin reprocesar las 782 fechas ni sus precios. Son 745 etiquetas conocidas, con incumplimiento formal en C3. El contraste de frecuencia quedó fuera de la jerarquía confirmatoria y las medias firmadas fueron retrospectivas. Sus intervalos de frecuencia incluyen cero y no estiman la incertidumbre de las medias. No se conservó el Ask inicial separado.

## Estabilidad e incertidumbre

| Diciembre–noviembre | Δ bruta, pb | Aporte al Δ global | Δ al retirar el ciclo | High tras S | High Ask a Bid |
|---|---:|---:|---:|---:|---:|
| 2013–14 | −15,388 | −3,027 | −5,134 | −12,003 | −11,338 |
| 2014–15 | −6,536 | −1,264 | −7,312 | −5,017 | −4,611 |
| 2015–16 | +11,834 | +2,367 | −11,959 | +5,680 | +6,163 |
| 2016–17 | +0,627 | −0,016 | −8,973 | +3,634 | +3,830 |
| 2017–18 | −25,521 | −5,216 | −2,353 | −17,663 | −17,543 |

Los aportes se calculan con denominadores globales por grupo. Esto permite que un aporte difiera en signo del diferencial local. El último ciclo concentra la mayor contribución negativa. Al retirar por separado cualquiera de los cinco ciclos, el diferencial sigue siendo negativo. No se exigió unanimidad anual.

| Comprobación | Descubrimiento | Réplica |
|---|---:|---:|
| Meses con Δ positiva | 24/36 | 22/60 |
| Semestres con Δ positiva | 5/6 | 3/10 |
| Ciclos con Δ positiva | 3/3 | 2/5 |
| Δ sin el día de mayor aporte positivo | +13,413 | −7,734 |
| Δ sin el mes de mayor aporte positivo | +12,010 | −10,020 |

En la réplica las retiradas predefinidas corresponden al 13/01/2016 y a enero de 2016. Ambas mitades de 30 meses fallaron. Antes del 01/06/2016, Δ fue −5,731 pb y High marcó −5,115 tras S y −4,552 de Ask a Bid. Desde esa fecha fueron −8,601, −5,613 y −5,435 pb, respectivamente. Los 60 meses tuvieron observaciones en ambos grupos. El [TSV](comparison.tsv) presenta tamaños, frecuencias como fracciones y magnitudes en pb. Los ciclos y semestres se numeran desde el diciembre inicial de cada población.

| Bloques nominales | Límite inferior unilateral 95 % | Límite superior unilateral 95 % |
|---|---:|---:|
| 5 fechas | −14,854 pb | +0,088 pb |
| 10 fechas | −15,133 pb | −0,113 pb |

Método básico, 49.999 remuestreos por longitud, PCG64 con semilla 20261203, máscaras y estados fijos. Son límites unilaterales separados. El protocolo exige ambos inferiores positivos para respaldar el signo y ambos superiores no positivos para contradecirlo. Ninguna decisión se cumple. Ambos superiores quedan por debajo del escenario de planificación de +10 pb. La potencia prevista para ese escenario era 44,9 % central y 30,1 % prudente. Es una réplica histórica de estimación con separación temporal y sin exposición económica previa conocida. La custodia fue funcional, sin custodio humano independiente. No acredita validación financiera.

## Cobertura y faltantes

| Ciclo | Válidas / abiertas | Cobertura V3 | Mínimo V3 | Válidas / nominales | Tasa nominal | No evaluables | Censuradas |
|---|---:|---:|---:|---:|---:|---:|---:|
| 2013–14 | 243/251 | 96,81 % | 239 | 243/260 | 93,46 % | 8 | 0 |
| 2014–15 | 241/252 | 95,63 % | 240 | 241/261 | 92,34 % | 6 | 5 |
| 2015–16 | 250/253 | 98,81 % | 241 | 250/262 | 95,42 % | 2 | 1 |
| 2016–17 | 251/252 | 99,60 % | 240 | 251/261 | 96,17 % | 0 | 1 |
| 2017–18 | 248/252 | 98,41 % | 240 | 248/261 | 95,02 % | 3 | 1 |
| **Global** | **1.233/1.260** | **97,86 %** | **1.197** | **1.233/1.305** | **94,48 %** | **19** | **8** |

Se conservaron las 1.305 fechas, los 45 cierres programados y las 11 sesiones breves. El 29/11/2013 solo aporta contexto. Pasan todos los mínimos V3. La métrica nominal falla globalmente y en los dos primeros ciclos. Se conserva el [bloqueo histórico V2](../nasdaq-independent-directional-replication-v2/README.md).

Diez aperturas desconocidas afectan a diez fechas y a sus diez sucesoras, con una coincidencia. Dos de los diez cierres desconocidos ya pertenecen al grupo no evaluable. Quedan ocho etiquetas censuradas con estado conocido, tres High y cinco Reference. Las 27 excepciones se conservan sin imputación. Se mantienen 156 observaciones con extremos válidos e incertidumbre interior, suficientes para el contraste de extremos. No se deduce continuidad intradía. Hay concentración temporal de faltantes, 20 de 27 en la primera mitad y cuatro cierres seguidos en noviembre de 2015. Su efecto económico es desconocido y no se presume ausencia de sesgo.

## Custodia y reproducción

29/12/2026, Bogotá. La continuación autorizada desde el commit `b557af78211c696eec0d484f2192e916f2f139c1` emitió 137 solicitudes únicas entre las 08:47:59 y las 08:50:24. Total acumulado de 204 envíos, 203 resultados y acuses originales y una recuperación local diferenciada. Se conservaron 102 pares, 2.631.270 filas por lado, 5.262.540 en total y 288.322.527 bytes CSV privados. Las 34 filas de volumen cero con variación corresponden a los mismos 17 minutos de Bid y Ask del 20/07/2015. No afectan a las dependencias temporales.

El [verificador de custodia](../../../tools/research/directional_replication_v3/recovery/audit.py) cotejó secuencias, hashes, permisos, cronología, anomalías, máscara, cobertura y ambos pases sin pedir datos ni recalcular retornos. La ejecución mantuvo mínimos de 18,606 GiB de disco, 4,093 GiB de RAM disponible y 10,443 GiB de margen de compromiso. Crecimiento privado máximo de JForex de 24,16 MiB. El cierre de reproducción consta a las 08:51:22. La ubicación privada es `C:/MoneyWay/session/nq-direction-v3-77fc59cf/quarantine/`.

| Registro | SHA-256 |
|---|---|
| Índice de archivo | `908df09b19873d122bfe8d0590df08a8ce1e301fbaf04a277b13d2977ef3081c` |
| Cobertura y admisión | `7cddeab5efdacbe6c22d2f0854ad480c73bfb7230afbee6a7e34a66cc0332c06` |
| Estimación y reproducción, idénticas | `23b8ba82f429ac3d8164538134ddff77ad1d77c32a6cf86f694196bc88f3d60c` |
| Comparación TSV, LF | `12c8e4dfb6327c6e9065858f48e4846b1aa7dcad61a2a3f9da04a8788c1530cc` |
| Excepciones TSV, LF | `0d8e931efaef0f2495cf27159f74a19ef49253111a50ba4f99e11a164469ba07` |

**Recomendación única.** Archivar esta hipótesis direccional positiva sin promoverla a estrategia ni invertir la señal a partir de la muestra ya expuesta. No se abrió una nueva investigación.
