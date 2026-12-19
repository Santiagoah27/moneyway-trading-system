# Nasdaq · selección causal del TP estructural V1

**Resultado de Development.** Las 13 ramas bloqueadas por consumo tenían otro pivote M5 confirmado e intacto. Representan 10 candidatos y 9 eventos de mercado en 7 fechas. En la población primaria, B aporta cinco geometrías y una entrada adicional. El 7 de octubre llega a +0,826021 R bruto. Dos entradas constituyen evidencia insuficiente para escoger una política por rentabilidad.

[Protocolo, fuentes y contratos congelados](nasdaq-structural-tp-v1-protocol.md) SHA-256 `51e4e9cc4e107d419261215cd146aa160903364c573c1f174dfaa4be494828b0`. [Inventario por decisión](nasdaq-structural-tp-v1.ndjson) SHA-256 `0de37e48cdb813488ac9ba0854e36a8a5dc7d5e709316454d157b1e392eaf7e9`. [Métricas y uniones](nasdaq-structural-tp-v1-metrics.json). UTF-8 LF. Horas Bogotá, UTC en archivos. US100 CFD OANDA Demo, proyección UTC+3 condicional. Estrategia experimental sin autorización operativa.

## Identidades y alcance

Se recorrieron las 64 sesiones y los 136 candidatos de [Integrated V1](nasdaq-integrated-development-v1.md), conservando estados de [objetivo de sesión](nasdaq-session-target-v1.md), [arbitraje](nasdaq-arbitration-resolution-v1.md), [vigencia SC](nasdaq-sc-invalidation-v1.md) y [dirección](nasdaq-directional-models-v1-paired.ndjson) por clave, sin veto direccional. Los 47 bloqueos de igualdad persisten. La apertura experimental termina a las 11:30, distinta del límite humano 11:00. Cada columna de la siguiente tabla es un recuento propio, sin sumar cohortes.

| Configuración de sesión | Ramas realineadas | Candidatos | Eventos | Fechas |
|---|---:|---:|---:|---:|
| A original, resoluciones únicas | 11 | 11 | 7 | 7 |
| A con sensibilidad compartida | 12 | 12 | 8 | 8 |
| B/D resoluciones únicas | 13 | 13 | 8 | 8 |
| B/D solo compartidas | 9 | 6 | 7 | 5 |
| B/D total | 22 | 19 | 15 | 13 |
| E total y unión de identidades | 27 | 24 | 19 | 17 |

B y D de sesión tienen las mismas ramas y objetivos en la progresión pertinente. Se verifican sus coincidencias antes de agrupar. Frente a las 12 ramas con sesión A, se añaden diez recorridos de siete candidatos. Las observaciones de sesión E incluyen las anteriores y conservan contextos separados incluso si la señal coincide. El control E de sesión mantiene siete geometrías iniciales, seis de resolución única y una compartida. No se convierte una rama compartida en intento.

## Orden y disponibilidad

[NasdaqStructuralTakeProfitCandidate](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqStructuralTakeProfitCandidate.cs) calcula interacción previa, pero ordena los candidatos favorables por distancia sin exigir que estén intactos. [NasdaqIntegratedEntry](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqIntegratedEntry.cs) comprueba contacto sobre los identificadores ya elegidos. Un primero consumido puede ocultar otro válido. B invierte esas dos decisiones conservando el mismo pivote y corte.

En las 22 ramas de sesión B/D se observaron las siguientes referencias favorables. Son observaciones por rama, no niveles independientes.

| Referencia | Intactas | Consumo | Sin historia suficiente | Ambiguas | Pendientes |
|---|---:|---:|---:|---:|---:|
| M5 | 104 | 229 | 0 | 0 | 0 |
| H1 | 3 | 21 | 27 | 11 | 2 |
| H4 | 0 | 4 | 226 | 48 | 12 |
| Sesión | 34 | 10 | 0 | 0 | 0 |

En M5 hubo 228 excesos y un toque exacto. Se retuvo el contacto M1 desde cierre del extremo, junto al estado de ObserveContact. Las primeras dos horas locales no se reconstruyen con datos gruesos. Los pendientes carecen de confirmación aunque exista un extremo visible. No se identifican órdenes en libro. Toda referencia seleccionada tiene cobertura intacta cuando se utiliza en una geometría. No hubo necesidad de respaldo H1/H4 para D. La escasez de historia de mitigación limita la generalización.

| TP | Selección | Cambios de precio sobre 22 | Geometrías primarias sobre 11 | Geometrías B/D sobre 22 | Bloqueos TP que superan el filtro sobre 13 |
|---|---|---:|---:|---:|---:|
| A | M5 cercano congelado | 0 | 3 | 3 | 0 |
| B | M5 intacto cercano | 18 | 8 | 16 | 13 |
| C | Extensión HH/LL prioritaria | 22 | 8 | 16 | 13 |
| D | B con respaldo H1/H4 | 18 | 8 | 16 | 13 |
| E | Objetivo activo de sesión intacto | 22 | 8 | 16 | 13 |
| F | Control simétrico a la señal | 22 | 8 | 16 | 13 |

Los cambios de selección incluyen propuestas sin stop. Hay 13 cambios de B con geometría y cinco cambios sin stop, que no progresan. F es un control de distancia, no evidencia de otra referencia estructural. C prefiere un HH/LL confirmado respecto del pivote previo, sin exigir una tendencia mayor ni escoger máximos de recompensa. La evidencia humana no fija estos algoritmos. B resuelve el orden de selección sin añadir un parámetro.

### Trece bloqueos con sesión B/D

| Fecha | Candidato y rama | n | TP A consumido | TP B intacto | Resultado de elegibilidad |
|---|---|---:|---:|---:|---|
| 20 jul | AH SC | 1 | 28722 | 28697,7 | Compartida |
| 10 ago | LL SC | 1 | 29781,6 | 29797,6 | Compartida |
| 13 ago | LH y AH IFVG | 2 | 29815,3 | 29778,8 | Conflicto |
| 21 ago | LL y AL, SC e IFVG | 4 | 29375,2 | 29415,5 | Compartidas |
| 7 oct | LL SC | 1 | 31052,8 | 31097,3 | Entrada contrafactual |
| 27 oct | LH SC e IFVG | 2 | 29366,5 | 29269,5 | Compartidas |
| 29 oct | LL y AL IFVG | 2 | 29473,7 | 29484,9 | Conflicto |

Las cinco geometrías nuevas de la comparación primaria corresponden al 13 de agosto y 7 y 29 de octubre. Las ocho compartidas adicionales no participan en la reserva. Las tres geometrías originales permanecen. El 24 de agosto persiste el conflicto AL/LL. En los conflictos coexisten identidades de candidato diferentes, sin duplicar exposición.

## Geometría, intentos y economía

En el índice de resultados la primera letra designa la política de sesión y la segunda el TP. AA es Integrated, AB es sesión original con TP B, BA es sensibilidad de sesión B/D con TP original. EA es el control de sesión previo. A–F a continuación siempre designan TP. Las métricas económicas emparejadas de las sesiones A y B/D coinciden para cada TP. Se incluyen todas las fechas y competidores de resolución única. Se preservan el rechazo en espera M1, apertura diferida, huecos, conflicto de evidencias, validación de stop y zonas, resolución intraminuto y horizonte del [contrato original](nasdaq-integrated-causal-trade-outcome-v1.md).

| TP | n señales primarias con geometría | Mediana riesgo | Mediana recompensa | Ratio mediano señal | Ratios efectivos al abrir, 2 y 7 oct |
|---|---:|---:|---:|---:|---|
| A | 3 | 106,5 | 49,6 | 0,466 | 0,290 / sin entrada |
| B/D | 8 | 101,8 | 49,6 | 0,466 | 0,290 / 0,826 |
| C | 8 | 101,8 | 72,25 | 0,620 | 0,680 / 2,865 |
| E | 8 | 101,8 | 223,2 | 2,207 | 2,148 / 3,387 |
| F | 8 | 101,8 | 101,8 | 1,000 | 0,898 / 1,136 |

Riesgo y recompensa en puntos. La mediana de los ratios se obtiene por fila. En B/D de sesión, TP B y C usan los mismos 16 stops de 70,6 a 161,1 puntos, mediana 89,9. La mediana de recompensa/riesgo sube de 1,009 a 1,476 con C. La muestra primaria de ocho señales con B abarca 0,182–3,086. El desplazamiento de apertura cambia ambos lados de la geometría. F mantiene el precio simétrico original y no recalcula 1 R tras conocer el fill.

| TP | Reservas / rechazos | Entradas | TP / SL / incompletas | R bruto resuelto | Esperanza R por resuelta | Caída R cerrada |
|---|---|---:|---|---:|---:|---:|
| A | 2 / 1 | 1 | 1 / 0 / 0 | +0,290248 | +0,290248 | 0 |
| B/D | 5 / 3 | 2 | 2 / 0 / 0 | +1,116269 | +0,558134 | 0 |
| C | 5 / 3 | 2 | 1 / 0 / 1 | +0,680341 | +0,680341 | 0 |
| E | 5 / 3 | 2 | 0 / 0 / 2 | — | — | — |
| F | 5 / 3 | 2 | 2 / 0 / 0 | +2,033990 | +1,016995 | 0 |

Frecuencia por sesión A 1/64 (1,5625 %), abstención 63/64. B–F 2/64 (3,125 %), abstención 62/64. Ninguna salida intraminuto ambigua. Todas las resueltas primarias son TP, tasas 1/1, 2/2, 1/1, 2/2, sin denominador y 2/2 respectivamente. La media ganadora coincide con la esperanza cuando existe. Media perdedora y factor bruto indefinidos sin pérdidas. Los incompletos y rechazos carecen de R. Una caída cero de las operaciones cerradas no mide excursión adversa ni el riesgo pendiente. El resultado de C no es comparable sin considerar su censura. No hay costes supuestos ni estimación neta.

El control EA, separado, reproduce 4 reservas, dos conflictos, TP y SL, 2/64 entradas, 50 % de acierto, −0,709752 R bruto, esperanza −0,354876 R, medias +0,290248 y −1, factor 0,290248 y caída máxima cerrada 1 R. No se cruzó esta sensibilidad económica con las demás salidas.

## Casos críticos y regresiones

- 20 julio AH SELL. Cruce 09:01, SC/IFVG 09:15, IFVG invalidada 09:30, FVG 09:55 y realineación 09:57. A conserva 28722 conocido 03:00 y contactado 03:32. Dos M5 intactos a T, 28697,7 conocido 04:15 y 28640,5 conocido 02:25, este último coincide en precio con el objetivo de sesión pero conserva identidad M5. B/C/D toman 28697,7. Señal 28731, stop 28892,1, riesgo 161,1, recompensa 33,3 y ratio 0,207. El arbitraje compartido impide autorizar un intento.
- 2 octubre LH SELL. Apertura 10:04 a 30920,1 con SL 31049,3 y riesgo 129,2. A/B/D mantienen 30882,6, recompensa 37,5 y +0,290248 R. C usa 30832,2 y resuelve +0,680341 R. E usa 30642,6 y queda incompleta. F fija 30804,1 y obtiene +0,897833 R. Persiste contradicción del episodio H4. La disponibilidad se midió a las 10:03 con cierre 30926,7.
- 7 octubre LL BUY. A selecciona 31052,8 confirmado 06:35 y tocado 06:59. B/D usan 31097,3 confirmado a las 06:00. Señal 09:32, apertura 09:33 a 31042,7, stop 30976,6, riesgo 66,1 y recompensa 54,6. TP observado 10:36, +0,826021 R. C fija 31232,1 y E 31266,6. Ambas incompletas al corte de las 16:00. F obtiene +1,136157 R. El conflicto de evidencia H4 del episodio, independencia del cruce y vigencia siguen sin resolverse.
- 14 agosto AL BUY, sesión E. Señal 11:25 a 30011,7, SL 29970. A/B/D conservan TP 30026,5. C propone 30195,9 en estructura, E se abstiene sin objetivo y F propone 30053,4. Solo se preserva el resultado original. Entrada 11:26 a 30015,4, riesgo 45,4 y recompensa 11,1, −1 R. Fuera de la ventana humana y dentro de la extensión experimental. AH mantiene el bloqueo de igualdad.
- Inventario original y V2/V3 preservados por hash, sin reoptimizar. Diciembre UTC+2 condicional se mantiene separado. El 14 cobertura M1 insuficiente 14290, el 15 referencias distintas 15687, el 16 orden incierto 17075, el 17 invalidación IFVG 18585 y el 18 reemplazo de ancla y arbitraje bloqueados en 19922. Ver [regresiones de arbitraje](nasdaq-arbitration-resolution-v1.md).

## Diagnóstico de protección

Los seis bloqueos en cuatro eventos carecían de HL BUY o LH SELL que sobreviviera hasta T. Se conserva el algoritmo de [stop activo](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqActiveStructuralStop.cs). Todos los pivotes de la relación exigida habían sufrido cierre adverso. No falló por hueco de la serie, por descarte final del lado protector ni por preferir un pivote sobre otro todavía apto.

| Fecha y referencia | T | Pivotes del lado | HL/LH rotos sobre confirmados | Última pérdida | Extremo sin flanco derecho |
|---|---|---:|---:|---|---:|
| 24 jul AL | 10:11 | 20 | 7/7 | 08:30 | 28226,7 |
| 27 jul AL | 11:11 | 22 | 10/10 | 10:35 | — |
| 19 ago LL/AL | 09:54 | 17 | 8/8 | 08:50 | 29459,1 |
| 26 ago LH/AH | 09:46 | 24 | 12/12 | 08:45 | 29183,9 |

El último pivote confirmado del lado protector era LL en las tres compras y HH en la venta. No satisface la relación exigida. En cinco ramas de tres eventos un extremo potencialmente compatible espera el flanco derecho. Se desconoce si se validaría. En los cuatro eventos la última pérdida fue anterior al FVG, por lo que reducir solo la demora M1 no recupera ese stop. La evidencia sugiere un problema de disponibilidad estructural en el corte de entrada. No justifica relajar SL ni inferir rentabilidad al esperar.

## Reproducción y límites

Con MONEYWAY_BINDING_DEVELOPMENT_ROOT en C:/MoneyWay/session y MONEYWAY_TP_EXPORT ausente, ejecutar `dotnet test tests/integration/MoneyWay.IntegrationTests -m:1 --filter FullyQualifiedName~NasdaqStructuralExitDevelopmentTests`. Una ruta de exportación nueva permite crear el inventario. Verifica hashes de paquetes y trazas duplicadas originales, precios e identidades de sesión, confirmación, comparación con sufijo futuro, protección, ramas y economía congelada. Los adaptadores de reserva solo leen los identificadores propuestos y la geometría de la alternativa. El diagnóstico de selección alternativo reside en ExitStudy, no en los metadatos originales de entrada. `python -B tools/research/summarize_structural_exit.py` reconstruye el JSON de métricas y verifica identidad de salida hasta resolución, regresiones y nulos. Los vectores representan n, mínimo, mediana y máximo. En los datos de H1/H4 pendientes, known describe la última fuente visible, no confirmación del pivote.

Registro de validación. La primera exportación de comparación se completó. La primera batería focalizada tuvo 458 éxitos y un fallo en ClosedMinuteGridIsRequiredAndFutureSuffixCannotChangeHistory. La señal sintética BUY usaba una vela plana, rechazada correctamente por la primitiva de stop. Se ajustó únicamente el cierre del fixture a 101 con apertura 100 en la vela de decisión y su M5. Contrato, evaluador y resultados históricos intactos.

Se mantienen restricciones de autenticación temporal, dirección, disponibilidad e igualdad, ancla, independencia, vigencia SC, arbitraje, calidad de cotizaciones, costes y validación externa. Sin holdout ni promoción. Hay base para ensamblar una comparación integrada restringida, con pocos resultados económicamente observables. Ningún brazo queda elegido por rentabilidad.

**Siguiente implementación única propuesta.** Estudio causal de disponibilidad del SL estructural M5 en la realineación. Registrar el instante de confirmación estricta del HL/LH pendiente y comparar la abstención original con una espera prospectiva que solo admita una nueva señal M1 válida tras la confirmación, si sigue vivo el mismo contexto. Conservar consumos, invalidaciones y límites, sin reescribir la entrada original ni sustituir automáticamente por otro tipo de pivote.
