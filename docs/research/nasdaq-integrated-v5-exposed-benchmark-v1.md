# US100 · benchmark retrospectivo expuesto de Integrated V5

24 de diciembre de 2026. Base `80d46c836dfc2e83ca2b32cb7b6617e477922360`.
`ExposedHistoricalRetrospectiveBenchmark`. **Dos pasadas idénticas, seis saldos brutos negativos.**
V5 abrió más posiciones. Ambos objetivos de V5 obtuvieron menos R que V4
en la muestra. Hasta las 11:00 Bogotá se resolvieron 54, 77 y 87 posiciones en
V4, V5 TP-A y V5 TP-B respectivamente. Los saldos fueron −1,092887,
−4,263606 y −6,448338 R. El contraste hasta las 11:30 tampoco favoreció V5.
No hay evidencia de rentabilidad independiente. Son resultados descriptivos
de un histórico conocido con reloj condicional y costes sin acreditar.

## Alcance sellado

| Recurso | SHA-256 |
|---|---|
| [Protocolo específico](nasdaq-integrated-v5-exposed-benchmark-v1-protocol.md) | `245775a4a39dfcfdabcac47fcfba943180528fbae4c9ede827cbd71b481012c2` |
| [Manifiesto del benchmark](nasdaq-integrated-v5-exposed-benchmark-v1-scope.json) | `1ff3014981942cb43ab5e81b3debef1e7a78550856a1b15b21e0653584e5ec03` |
| [Freeze V5](nasdaq-integrated-v5-causal-lifecycle-v1-freeze.json) | `6cc2744dad2a32a007ed7b37d15d2ba893b939dd9c47e6eab0da71dac6faad77` |
| [Protocolo independiente](nasdaq-integrated-v5-independent-economics-v1-protocol.md) | `50ae82962e65d557ffdd35abb8ea7a2cf85d8fed626d06a6973fa5e08856c85d` |
| [Exclusión de H-RETRO-04](nasdaq-h-retro-04-custody-v1-decision.json) | `c23176b4a62bc82d98c596cb05025e78fa2186bafb36fb2c0b3db9c893286210` |
| Manifiesto previo de procedencia | `99099ddc7e387a2c204fd350bd99a2adfdd1ecdaa9700f982798beff79cac217` |
| [Control de Development](nasdaq-integrated-v5-independent-economics-v1-development.json) | `bbf4c9aec3bc5bb8751929f926cc6b807302b3ac659abc80fc4a321a388f9a98` |

Las huellas de archivos de texto versionados usan UTF-8 con LF. Se cotejaron
los registros de acceso anteriores, nombres de sesiones, vínculos de cohorte,
16 manifiestos y referencias a 64 originales. Los 102.596.644 bytes lógicos
inventariados corresponden a 1.398.275 M1, 281.722 M5, 23.520 H1 y 6.154 H4
declaradas. Antes de firmar solo se contrastaron identificadores y tamaños.
Tras verificar la firma R2, el Worker comprobó los hashes de los 64 originales
en el área sellada, los 16 manifiestos de adquisición y sus 16 paquetes. Sin descarga.

## Cobertura verificada y cribado previo

Reproducir con `python -B tools/research/screen_nasdaq_exposed_benchmark.py`
desde el repositorio en la estación autorizada para metadatos. Comparar stdout
normalizado a LF con el manifiesto. Un segundo cálculo local por intervalos
entre huecos coincidió en los 30 hashes de fecha, motivo y horizonte de las
cinco cohortes, tres relojes y dos cortes. Ambos usan la misma fuente documental.
El ejecutable confirmó además los diez calendarios +3 con las barras
de ambas pasadas. Elegibilidad aquí significa cobertura para evaluar,
incluidas las fechas que no generaron una operación.

| Cohorte | Fechas | Hasta 11:00 | Hasta 11:30 |
|---|---:|---:|---:|
| 2022 | 260 | 239 | 239 |
| 2023 | 260 | 176 | 175 |
| 2024 | 262 | 253 | 253 |
| Enero a 23 sep 2025 | 190 | 169 | 169 |
| Octubre a diciembre 2025 | 66 | 63 | 63 |
| 24, 25, 26, 29 y 30 sep 2025, solo prefijo | 5 | 0 | 0 |
| Total bajo +3 condicional | 1.043 | 900 | 899 |

Por primer motivo, se excluyen 5 fechas de prefijo,
2 de alcance H4, 22 de H1, 15/16 de M5 y 99/99 de M1. En el primer corte,
79 de las 99 ausencias M1 corresponden a 2023. Las 693 fechas antiguas
dependían de otros requisitos H4 y de 18 H1, 114 M5 y 570 M1. El alcance
actual es el del [protocolo específico](nasdaq-integrated-v5-exposed-benchmark-v1-protocol.md).
De las 1.038 fechas con nombre de sesión, a +3 hay 1.025 cierres H4
exactamente a preparación y 790 prefijos continuos de diez H4. La existencia
de un cierre y la continuidad de diez velas son diagnósticos distintos.
En ambos cortes 701 prefijos M1 llegan a las 16:00 Bogotá y el resto
de los cubiertos termina antes. Ninguno llega a medianoche sin interrupción.
Los huecos por sí solos no indican el motivo ni el número de posiciones censuradas.

A UTC hay cero prefijos cubiertos y a +2 hay dos en ambos cortes. En las proyecciones
UTC y +2 la malla H4 carece de cierre exacto a preparación.
Estas comprobaciones no autentican DST o el reloj. El motor fijo se evalúa
solo bajo +3 condicional. El nombre interno `StrictDevelopment` identifica
el adaptador de coordenadas. No se incorpora una sola fecha al registro de
Development. Los inventarios 2026, Validation y HeldOut quedan fuera del lector.

## Procedimiento y primer paquete firmado

Aplican el [contrato](nasdaq-controlled-retrospective-adapter-v1.md) y la
[orden aislada](../../src/backend/MoneyWay.Worker/NasdaqExposedBenchmarkCommand.cs).
El permiso firmado para Consolidated no cubre estos ensamblados, propósito,
manifiesto y destinos. El registro local, el SID, la firma,
las series originales y los registros detallados se conservan fuera del
repositorio. El primer paquete se encuentra
en `C:/MoneyWay/session/nasdaq-v5-exposed-benchmark-v1-80d46c836dfc`.

| Archivo local | SHA-256 |
|---|---|
| owner-approval.json | `c24ae6c726a4aa587361ff2d4be466e8962cc49ef2369f49c8d6436377a641bf` |
| bin-sha256.json | `5cc221d2605cb3d681c4af6038f4382a976115fb1c9b6798566408bddf04124e` |
| MoneyWay.Worker.dll | `4cf8b18eabc8106ca42f726fad282fb96fede0c299e2a3c8d6749c9e0b6a94c1` |
| MoneyWay.Application.dll | `ab66488277ffcb3c9f42ffa0d15d13fbf68364b2d21d8727eb6afeaa4da9ca09` |
| MoneyWay.Domain.dll | `7e04ba5684fccb968eebb724c8e4396d57dd815568e4819000201e087b900b6c` |

El propietario revisa el alcance, los seis destinos y el SID, firma los
bytes del registro desde su perfil privado y devuelve solo la firma binaria
`owner-approval.sig`. La carpeta de intercambio restringida contiene la misma
solicitud y un procedimiento para depositarla desde el perfil del propietario.
No sustituir el binario firmado por una recompilación. Cada llamada usa
el almacén público de Windows, el SID y las huellas reales de los ensamblados.
Sin firma la comprobación local terminó con código 2 y cero archivos de resultados.

Con firma verificada, comprobar antes y durante cada bloque que siguen libres
10 GiB de disco, 3 GiB de RAM y 6 GiB de margen de compromiso. Vigilar
Windows Update, reinicio pendiente y salud de Demo y collector. Desde la raíz
del paquete R2 descrito más abajo, ejecutar un bloque por llamada con
`dotnet ./bin/MoneyWay.Worker.dll nasdaq-exposed-v5-benchmark`.
Si falla una guarda, preservar el prefijo y detener. El comando registra
accesos por cohorte y pasada, valida hashes de las entradas, recalcula el
calendario +3, avanza como máximo 20 sesiones y comprueba la cadena al
reanudar. Una llamada final exige dos pasadas idénticas por fecha y resumen.
Solo considerar completo con `results/summary/complete.json`, ambos hashes
iguales al del archivo `benchmark.json` y la matriz completa de 6.258 filas.

## Incidente del primer ejecutable

Firma binaria recibida en la carpeta de intercambio del propietario y validada
con la clave pública inscrita. SHA-256
`008c96a6e56de6d4e696340fe51fffeac2f5d44ff6333cd7a03458834814b71a`.
El registro firmado y los tres ensamblados coincidieron. En la primera
llamada firmada de las 09:24:37 a las 09:24:58 Bogotá se verificaron los dos
calendarios completos +3 de 2022 contra las barras. En cada ventana, 239 de
260 sesiones tienen cobertura de entrada, 10 carecen de H1, 5 de M5 y 6 de M1
según la prioridad de exclusión. Esta cifra no mide elegibilidad de un setup.

| Fecha Bogotá | Observación |
|---|---|
| 3 ene 2022 | Seis filas cubiertas. `NoGeometryEligibleSetupInWindow` en las dos ventanas y tres configuraciones. Sin posición |
| 4 ene 2022 | Seis filas `MissingM1`. El prefijo se interrumpe a las 03:25 según la malla condicional. Retorno no disponible |
| 5 ene 2022 | Primera fecha sin checkpoint, con cobertura en ambos cortes. El Worker devolvió código 2 por la guarda de par de V5 |

El Worker registró este mensaje en el primer intento.

```text
Exposed benchmark blocked: Target policy changed the paired reservation or entry.
```

La fecha se deduce del orden obligatorio de [Batch](../../src/backend/MoneyWay.Worker/NasdaqExposedBenchmarkCommand.cs)
y los dos archivos enlazados. [RequireSameEntry](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqIntegratedV5.cs)
exige igualdad de reserva, claves, convergencia, realineación, disponibilidad,
dirección, instante y precio de entrada, pivote, stop y cierre de evidencia.
El mensaje no identifica el campo ni la ventana. No acredita por sí solo un
defecto estratégico, pérdida o trade omitido. La comparación solo solicita el
par principal. TP-A se contrasta consigo mismo y TP-B contra TP-A. El
[manifiesto congelado](nasdaq-integrated-v5-causal-lifecycle-v1-manifest.md)
exige registrar divergencias y bloquear atribución. La fecha se conserva sin imputar un signo ni sustituir el motor. El Worker sella cada día tras completar las dos ventanas. La primera revisión quedó
sin resumen y no se reutilizó su prefijo para puntuar.

Se preservan bajo el paquete local el enlace de autorización, registro de
acceso, ambos checkpoints y `attempt-1-evidence.json` con la traza y
los hashes de esa primera llamada. SHA-256 de esa constancia
`5f03e2b875c9ec53d92c770e88fe9257e74ad424d7d20e3d5cbf290d1828e4de`.


## Revisión 2 del registro

El propietario autorizó expresamente el diagnóstico sin cambiar V5, conservar
las observaciones individuales válidas y suspender las comparaciones
irresueltas. La [enmienda](nasdaq-integrated-v5-exposed-benchmark-v1-revision-2.json)
se fijó tras observar el fallo del primer bloque. Mantiene las cinco cohortes,
las dos ventanas, los cortes, las tres configuraciones y el protocolo económico
original. No puede considerarse una decisión ciega para el 5 de enero.

| Recurso local de la revisión 2 | SHA-256 |
|---|---|
| Enmienda vinculada al manifiesto | `f998756cfd9237c3a2da0c23500990f94871318eff3831072ac4e5c8a152456e` |
| owner-approval.json | `db3bbaef615c611c4342b5c0d3b2c07d0833b793d847c11ed1d31ad9ebbca3bd` |
| bin-sha256.json | `d88e94e7898a76748b8e5eaf13a8b9be0e9414722af050289de99bd119c5af97` |
| MoneyWay.Worker.dll | `080bea2311bec1d3268b360182250c68b53c3e282072e2f179671cbafc3ca21a` |

Directorio aislado `C:/MoneyWay/session/nasdaq-v5-exposed-benchmark-v1-r2-80d46c836dfc`.
Application y Domain conservan exactamente los bytes y hashes de la primera
ejecución. Los artefactos de la primera ejecución permanecen separados. No se
pueden cruzar firmas, destinos o prefijos de los dos ejecutables.

El [diagnóstico](../../src/backend/MoneyWay.Worker/NasdaqExposedDivergence.cs)
solo se activa ante el rechazo específico de igualdad del motor. Repite TP-A,
vincula de nuevo los orígenes y coteja inventario, timing, cronología y brazo
A contra el mismo cálculo de objetivos previo a la comparación. Exige que el
rechazo del par se reproduzca. Solo permite una diferencia unilateral por
contacto de objetivo en la espera o apertura fuera de su límite si coinciden
reserva, claves, dirección, pivote, stop y realineación. Contrasta ambos vetos
con el evaluador de entrada congelado y solo los dos minutos pertinentes.
Cualquier causa sin demostrar o posible defecto material detiene la ejecución.

En esas fechas B es una observación individual del componente congelado,
anterior a la exigencia de igualdad. El par V5 original sigue rechazado.
Las comparaciones de B con A y de B con V4 en la ventana correspondiente
quedan sin retorno para ambas patas de esa fecha. V4 frente a A conserva
las observaciones disponibles. El registro individual retiene el motivo de
cada rechazo sin inventar R de operación. Los informes exponen por separado
frecuencia de divergencia entre cubiertas, aperturas afectadas, contribución
realizada de cada brazo y total sin esas fechas. Las diferencias de agregados
individuales no estiman un efecto puro del TP.

## Evidencia final de la revisión 2

El propietario firmó el nuevo paquete. Firma SHA-256
`48f2ae67c0821460f785aa492ca5eaa4e39e07b6d8f5bd2674d690db32849d90`.
Bajo `results/summary` del paquete R2 se conservaron los artefactos locales.

| Archivo | Contenido | SHA-256 |
|---|---|---|
| benchmark.json | Las dos ventanas, seis curvas, registros, desglose de periodos, comparaciones, divergencias e incertidumbre | `19232458ddf68bb69c6f7ffb8bc27ab66d7964d244628a8186f73f0c488e278e` |
| complete.json | Doble resultado y vínculo con la autorización | `db597ce3d93fb82ceb0181b6c06d65c9861e87df395f5dfd0525f15151f87adb` |
| curvas.html | Vista local derivada tras verificar el resumen, con ventanas y costes seleccionables | `c8e4d94b89dfc4868f9c252a3b6cae04a232404904387b4e6b1f927c7e0a821c` |

Dos pasadas de 1.038 días, 110 bloques en total. Cada una añade las cinco
fechas de prefijo como N/D al resumir, con 6.258 filas finales por pasada.
Coincidieron los enlaces y los 1.038 pares de archivos diarios completos,
además del SHA-256 del resumen. Una comprobación separada desde las filas
recalculó R por entrada y salida, denominadores, PF, curva, drawdown,
meses, sensibilidades, aportes divergentes y pares. Las seis series contienen
447 cierres sumados solo como control de integridad de las gráficas.

El 5 de enero de 2022 la **misma reserva de compra a las 09:01 Bogotá** dio
dos desenlaces de entrada en ambas ventanas. El máximo de la vela de espera
alcanzó el objetivo A, sin llegar al B. V4 y TP-A rechazaron la entrada por
`TargetTouchedBeforeModeledEntry`. TP-B abrió a las 09:02 con evidencia
a las 09:03 y se resolvió por stop a las 09:34 con −1 R. El diagnóstico
individual quedó en las dos pasadas. El veto de entrada explica el cambio,
sin indicios de defecto material de la estrategia en ese caso. La rigidez
de la comprobación de igualdad sí impedía completar el informe original.
La revisión permite documentarlo y mantiene el rechazo del par.

## Economía realizada por configuración

Las seis series comparten 1.043 fechas nominales. Los montos se expresan en R bruto. Cada columna se lee por separado. TP-A y TP-B designan V5 y V4 conserva el objetivo B. La frecuencia divide aperturas entre sesiones cubiertas. El resultado por sesión usa solo fechas con retorno observable.

| Medida | V4 11:00 | TP-A 11:00 | TP-B 11:00 | V4 11:30 | TP-A 11:30 | TP-B 11:30 |
|---|---:|---:|---:|---:|---:|---:|
| Cubiertas | 900 | 900 | 900 | 899 | 899 | 899 |
| Excluidas | 143 | 143 | 143 | 144 | 144 | 144 |
| Abstenciones | 813 | 773 | 773 | 810 | 765 | 765 |
| Rechazos | 31 | 48 | 37 | 31 | 51 | 39 |
| Aperturas | 56 | 79 | 90 | 58 | 83 | 95 |
| Frecuencia | 6,22 % | 8,78 % | 10,00 % | 6,45 % | 9,23 % | 10,57 % |
| Ganadoras | 32 | 45 | 41 | 33 | 47 | 42 |
| Perdedoras | 22 | 32 | 46 | 23 | 34 | 50 |
| Cierres planos | 0 | 0 | 0 | 0 | 0 | 0 |
| Resueltas | 54 | 77 | 87 | 56 | 81 | 92 |
| Incompletas | 2 | 2 | 3 | 2 | 2 | 3 |
| Ambiguas | 0 | 0 | 0 | 0 | 0 | 0 |
| Sesiones con retorno | 898 | 898 | 897 | 897 | 897 | 896 |
| R bruto | -1,092887 | -4,263606 | -6,448338 | -1,456524 | -3,026069 | -9,811974 |
| R por cierre | -0,020239 | -0,055372 | -0,074119 | -0,026009 | -0,037359 | -0,106652 |
| R por sesión | -0,001217 | -0,004748 | -0,007189 | -0,001624 | -0,003374 | -0,010951 |
| Profit Factor | 0,9503 | 0,8668 | 0,8598 | 0,9367 | 0,9110 | 0,8038 |
| Drawdown máximo | 10,8524 | 14,6427 | 13,2738 | 11,2160 | 15,0064 | 14,9738 |
| Media ganadora | 0,6533 | 0,6164 | 0,9647 | 0,6528 | 0,6590 | 0,9569 |
| Media perdedora | -1,0000 | -1,0000 | -1,0000 | -1,0000 | -1,0000 | -1,0000 |
| Racha de pérdidas | 2 | 3 | 4 | 2 | 2 | 4 |
| MAE medio | 0,6193 | 0,6310 | 0,6940 | 0,6273 | 0,6332 | 0,7069 |
| MFE medio | 0,5246 | 0,5094 | 0,7268 | 0,5204 | 0,5585 | 0,7745 |
| Exposición en minutos | 2266 | 2565 | 4061 | 2329 | 2636 | 4398 |
| Meses positivos | 16 | 17 | 20 | 17 | 18 | 19 |
| Meses negativos | 16 | 18 | 18 | 16 | 17 | 19 |
| Meses planos | 0 | 0 | 0 | 0 | 0 | 0 |
| Meses sin cierre | 16 | 13 | 10 | 15 | 13 | 10 |
| Mejor operación | 5,2347 | 3,5133 | 5,3768 | 5,2347 | 3,5133 | 5,3768 |
| R sin la mejor | -6,3276 | -7,7769 | -11,8251 | -6,6912 | -6,5393 | -15,1888 |
| R sin las dos mejores | -8,2301 | -9,6794 | -15,5181 | -8,5938 | -9,1405 | -18,8817 |
| R con coste 0,05 R | -3,7929 | -8,1136 | -10,7983 | -4,2565 | -7,0761 | -14,4120 |
| R con coste 0,10 R | -6,4929 | -11,9636 | -15,1483 | -7,0565 | -11,1261 | -19,0120 |
| R sin días divergentes | -1,0929 | -4,2636 | -11,1200 | -1,4565 | -3,0261 | -13,4836 |

El drawdown se mide desde el máximo acumulado con origen en cero. La curva completa por cierre está en el archivo local de resultados, en `reports[].arms[].breakdown.curve`. Las excursiones y el tiempo observado incluyen trayectorias parciales. Una sesión sin apertura aporta cero si se observó el rechazo o la abstención. Una posición incompleta no aporta R. La racha se interrumpe si falta el retorno.

La cuota de las mejores operaciones sobre saldo positivo es N/D porque todos los saldos son negativos. Retirarlas acentúa las pérdidas. No hay un umbral aprobado para calificar la concentración como excesiva. Las seis expectativas son negativas antes de costes, de modo que el coste de equilibrio algebraico es la fila R por cierre y no existe un coste no negativo que mantenga expectativa positiva. NetR sigue N/D.

## Comparaciones emparejadas

| Corte y diferencia | Pares con R | Sin R | Solo izq. | Solo der. | Misma entrada resuelta | Δ R misma entrada | Δ R total | Δ R/sesión |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 11:00 · TP-A − V4 | 898 | 145 | 28 | 5 | 49 | 0,0000 | -3,1707 | -0,003531 |
| 11:00 · TP-B − V4 | 886 | 157 | 27 | 5 | 49 | -4,2429 | -10,0271 | -0,011317 |
| 11:00 · TP-B − TP-A | 886 | 157 | 0 | 0 | 76 | -6,4510 | -6,4510 | -0,007281 |
| 11:30 · TP-A − V4 | 897 | 146 | 31 | 6 | 50 | 0,0000 | -1,5695 | -0,001750 |
| 11:30 · TP-B − V4 | 884 | 159 | 30 | 6 | 50 | -4,2429 | -12,0271 | -0,013605 |
| 11:30 · TP-B − TP-A | 884 | 159 | 0 | 0 | 80 | -10,0522 | -10,0522 | -0,011371 |

La diferencia TP-A frente a V4 procede de aperturas exclusivas. Los cierres con la misma entrada coinciden en R. En el contraste puro TP-B frente a TP-A, las ganancias compartidas cambian en +4,5490 R y las pérdidas en −11 R hasta las 11:00. Hasta las 11:30 cambian en +1,9478 R y −12 R. La diferencia por pares usa únicamente retornos observables en ambas patas. Una resta directa de saldos mezclaría censura y entradas distintas.

Intervalos básicos descriptivos del 95 % sobre R por sesión o su diferencia. Todos incluyen cero. Se conservaron las 49.999 réplicas por longitud de bloque. La reutilización de datos conocidos impide interpretarlos como validación independiente.

| Serie o contraste | Bloque de 5 | Bloque de 10 |
|---|---:|---:|
| V4 11:00 | -0,01965 a 0,01527 | -0,02006 a 0,01545 |
| TP-A 11:00 | -0,02199 a 0,01212 | -0,02214 a 0,01234 |
| TP-B 11:00 | -0,03266 a 0,01554 | -0,03183 a 0,01490 |
| V4 11:30 | -0,02022 a 0,01517 | -0,02069 a 0,01531 |
| TP-A 11:30 | -0,02107 a 0,01381 | -0,02104 a 0,01358 |
| TP-B 11:30 | -0,03689 a 0,01238 | -0,03611 a 0,01162 |
| 11:00 · TP-A − V4 | -0,02012 a 0,01476 | -0,02036 a 0,01513 |
| 11:00 · TP-B − V4 | -0,03635 a 0,01300 | -0,03495 a 0,01244 |
| 11:00 · TP-B − TP-A | -0,02596 a 0,00985 | -0,02461 a 0,00936 |
| 11:30 · TP-A − V4 | -0,01972 a 0,01737 | -0,01995 a 0,01781 |
| 11:30 · TP-B − V4 | -0,03931 a 0,01129 | -0,03804 a 0,01093 |
| 11:30 · TP-B − TP-A | -0,03169 a 0,00850 | -0,03061 a 0,00848 |

## Todas las divergencias del par

Las 12 fechas distintas comparten causa y campos modificados. TP-A fue alcanzado en la vela de espera y rechazado antes de la apertura simulada. TP-B permitía entrar. Los campos distintos son `EntryUtc`, `EntryPrice` y `EntryEvidenceCloseUtc`. Se conservaron claves, reserva, convergencia, realineación, dirección, pivote y stop. La apertura es hora Bogotá. Cada celda de R corresponde al resultado individual de TP-B. En estas celdas el contraste de TP es N/D. El guion indica que la divergencia no se produjo en ese corte.

| Fecha | Apertura | Sentido | R a 11:00 | R a 11:30 |
|---|---:|---:|---:|---:|
| 2022-01-05 | 09:02 | Compra | -1,000000 | -1,000000 |
| 2022-03-22 | 10:59 | Venta | 1,262997 | 1,262997 |
| 2022-04-07 | 09:21 | Venta | 0,731343 | 0,731343 |
| 2022-06-03 | 11:02 | Compra | — | -1,000000 |
| 2022-08-15 | 09:22 | Venta | -1,000000 | -1,000000 |
| 2022-09-05 | 10:02 | Venta | -1,000000 | -1,000000 |
| 2023-03-20 | 09:49 | Compra | 1,994118 | 1,994118 |
| 2023-06-01 | 08:58 | Compra | 0,041215 | 0,041215 |
| 2024-02-02 | 08:44 | Compra | 0,915956 | 0,915956 |
| 2024-03-26 | 09:29 | Venta | 0,423559 | 0,423559 |
| 2024-09-25 | 09:50 | Venta | 1,839378 | 1,839378 |
| 2024-12-13 | 09:27 | Venta | 0,463087 | 0,463087 |

11/900 (1,22 %) hasta las 11:00 y 12/899 (1,33 %) hasta las 11:30. Todas las aperturas afectadas de TP-B se resolvieron. Aportaron +4,671653 R y +3,671653 R respectivamente. Sin esas fechas, TP-B queda en −11,119991 R y −13,483627 R. V4 y TP-A no abrieron en esas fechas y sus saldos se mantienen. No sumar las ventanas.

## Desglose anual y mensual

Aperturas, cierres resueltos y R realizado por año. En la ventana principal solo 2025 fue positivo en los tres brazos. En el contraste, TP-A fue positivo también en 2022.

| Año | V4 11:00 | TP-A 11:00 | TP-B 11:00 | V4 11:30 | TP-A 11:30 | TP-B 11:30 |
|---|---:|---:|---:|---:|---:|---:|
| 2022 | 15 / 14 / -0,577 | 21 / 20 / -0,944 | 26 / 25 / -3,643 | 15 / 14 / -0,577 | 23 / 22 / 0,657 | 29 / 28 / -6,643 |
| 2023 | 7 / 7 / -0,764 | 9 / 9 / -2,764 | 11 / 11 / -0,158 | 7 / 7 / -0,764 | 10 / 10 / -3,764 | 12 / 12 / -1,158 |
| 2024 | 17 / 17 / -3,690 | 23 / 23 / -4,676 | 27 / 26 / -4,307 | 19 / 19 / -4,054 | 24 / 24 / -4,039 | 28 / 27 / -3,670 |
| 2025 | 17 / 16 / 3,938 | 26 / 25 / 4,120 | 26 / 25 / 1,659 | 17 / 16 / 3,938 | 26 / 25 / 4,120 | 26 / 25 / 1,659 |

R mensual realizado. N/D significa mes sin cierres resueltos, incluso si hubo exposición.

| Mes | V4 11:00 | TP-A 11:00 | TP-B 11:00 | V4 11:30 | TP-A 11:30 | TP-B 11:30 |
|---|---:|---:|---:|---:|---:|---:|
| 2022-01 | 0,331 | 2,310 | -1,741 | 0,331 | 1,310 | -2,741 |
| 2022-02 | -0,318 | -0,833 | -2,000 | -0,318 | 1,768 | -3,000 |
| 2022-03 | 1,903 | 0,903 | 2,166 | 1,903 | 0,903 | 2,166 |
| 2022-04 | N/D | N/D | 0,731 | N/D | N/D | 0,731 |
| 2022-05 | 1,367 | 1,367 | 1,367 | 1,367 | 1,367 | 1,367 |
| 2022-06 | 0,989 | 0,989 | 0,989 | 0,989 | 0,989 | -0,011 |
| 2022-07 | -0,849 | -0,849 | -0,849 | -0,849 | -0,849 | -0,849 |
| 2022-08 | -1,000 | -1,000 | -2,000 | -1,000 | -1,000 | -2,000 |
| 2022-09 | N/D | -2,000 | -3,000 | N/D | -2,000 | -3,000 |
| 2022-10 | -1,000 | 0,168 | 2,693 | -1,000 | 0,168 | 2,693 |
| 2022-11 | N/D | N/D | N/D | N/D | N/D | N/D |
| 2022-12 | -2,000 | -2,000 | -2,000 | -2,000 | -2,000 | -2,000 |
| 2023-01 | 0,556 | -0,444 | -0,148 | 0,556 | -0,444 | -0,148 |
| 2023-02 | N/D | N/D | N/D | N/D | N/D | N/D |
| 2023-03 | N/D | N/D | 1,994 | N/D | N/D | 1,994 |
| 2023-04 | N/D | N/D | N/D | N/D | N/D | N/D |
| 2023-05 | -1,000 | -2,000 | -2,000 | -1,000 | -2,000 | -2,000 |
| 2023-06 | N/D | N/D | 0,041 | N/D | N/D | 0,041 |
| 2023-07 | N/D | N/D | N/D | N/D | N/D | N/D |
| 2023-08 | 0,129 | 0,129 | 0,129 | 0,129 | 0,129 | 0,129 |
| 2023-09 | -0,687 | -0,687 | -0,413 | -0,687 | -1,687 | -1,413 |
| 2023-10 | 0,238 | 0,238 | 0,238 | 0,238 | 0,238 | 0,238 |
| 2023-11 | N/D | N/D | N/D | N/D | N/D | N/D |
| 2023-12 | N/D | N/D | N/D | N/D | N/D | N/D |
| 2024-01 | N/D | N/D | N/D | N/D | N/D | N/D |
| 2024-02 | N/D | 0,405 | 0,916 | -1,000 | 0,405 | 0,916 |
| 2024-03 | -1,000 | -1,000 | -0,576 | -1,000 | -1,000 | -0,576 |
| 2024-04 | -1,000 | N/D | N/D | -1,000 | N/D | N/D |
| 2024-05 | 1,036 | -0,705 | -2,542 | 1,036 | -0,705 | -2,542 |
| 2024-06 | -0,728 | 0,452 | 0,452 | -0,728 | 0,452 | 0,452 |
| 2024-07 | -2,000 | -2,000 | -2,000 | -2,000 | -2,000 | -2,000 |
| 2024-08 | 0,800 | -0,200 | -0,185 | 0,800 | -0,200 | -0,185 |
| 2024-09 | -1,000 | -1,000 | 0,839 | -1,000 | -1,000 | 0,839 |
| 2024-10 | -0,532 | -1,532 | -3,000 | 0,105 | -0,895 | -2,364 |
| 2024-11 | 0,232 | 0,232 | 0,622 | 0,232 | 0,232 | 0,622 |
| 2024-12 | 0,502 | 0,672 | 1,167 | 0,502 | 0,672 | 1,167 |
| 2025-01 | -1,000 | 2,513 | 2,584 | -1,000 | 2,513 | 2,584 |
| 2025-02 | N/D | 0,287 | 0,287 | N/D | 0,287 | 0,287 |
| 2025-03 | 1,601 | 2,735 | 0,521 | 1,601 | 2,735 | 0,521 |
| 2025-04 | 3,235 | -2,000 | -2,000 | 3,235 | -2,000 | -2,000 |
| 2025-05 | 0,403 | -0,597 | -0,597 | 0,403 | -0,597 | -0,597 |
| 2025-06 | N/D | -0,268 | -3,000 | N/D | -0,268 | -3,000 |
| 2025-07 | 0,361 | 0,361 | 0,361 | 0,361 | 0,361 | 0,361 |
| 2025-08 | N/D | N/D | N/D | N/D | N/D | N/D |
| 2025-09 | N/D | N/D | N/D | N/D | N/D | N/D |
| 2025-10 | -0,919 | 0,831 | -0,658 | -0,919 | 0,831 | -0,658 |
| 2025-11 | -0,513 | -0,513 | 3,377 | -0,513 | -0,513 | 3,377 |
| 2025-12 | 0,771 | 0,771 | 0,785 | 0,771 | 0,771 | 0,785 |

## Límites y decisión sobre Demo 1.1

El [esquema original](../../tools/research/prepare_nasdaq_retrospective.py)
contempla un campo de spread por barra. El paquete autorizado solo proyecta
OHLC y volumen de ticks. No se demuestran Bid/Ask contemporáneos al evento,
fijación de comisiones, financiación, ejecuciones y deslizamientos por fecha.
Los resultados no permiten estimar NetR. La selección R2 se documentó tras
la primera interrupción, con exposición previa a la población. No se corrigió
el reloj a posteriori, no se optimizaron parámetros y no hubo consulta a
Validation, HeldOut o a una población independiente.

La [propuesta 2017–2020](nasdaq-integrated-v5-exposed-benchmark-v1-protocol.md)
quedó definida solo en metadatos antes de resultados. Ninguna de las 1.044
fechas se ha solicitado ni calificado. El [registro de exposición](nasdaq-h-retro-04-custody-v1.md)
requiere corroboración externa de todos los intervalos, exportaciones, accesos
y prefijos. La retención de US100 en esos años es desconocida. Como mínimo,
un custodio ajeno al desarrollo y la selección debe cotejar los registros y
controlar efectivamente almacenamiento, claves y exportación antes de consultar
precios. Otra cuenta bajo la misma administración no demuestra aislamiento.

La doble reproducción y el diagnóstico justifican preparar técnicamente
**Demo 1.1 solo como ensayo de paper trading aislado**, para medir causalidad
y costes de forma prospectiva. La excepción sigue activa en el motor original.
Antes de conectar una versión debe existir una política explícita de parada
y registro ante divergencias, con aprobación y paridad verificadas.
Debe distinguir recibos reales de cierres modelados, verificar paridad causal,
reinicio, deduplicación y costes prospectivos en aislamiento. Sigue pendiente
la validación independiente. No se autoriza señal, admisión canónica, broker
ni modificación de estrategias.

## Validación técnica

- El control previo de Development cotejó las 2.100 filas de las 28 series
  sobre 75 sesiones y reprodujo el SHA-256 del resultado congelado.
- Restauración secuencial al día. Compilación con cero errores y advertencias.
  Pasaron 36 pruebas focalizadas. Incluyen la verificación del manifiesto
  anterior autorizado para metadatos, sustituciones de firma y destino,
  bloqueo de otros conjuntos, prefijo de 40 h, cortes estrictos,
  censura, seis resultados de reserva o abstención contra el oráculo de Development
  del 25 de agosto de 2026 y reanudación con rechazo de alteraciones.
  Repetir en esa estación con `MONEYWAY_EXPOSED_METADATA=1` y
  `MONEYWAY_BINDING_DEVELOPMENT_ROOT=C:/MoneyWay/session`.
- Regresión secuencial de la solución sobre los mismos binarios. Pasaron
  228 pruebas de dominio y 3.613 de aplicación. A las 09:19:09 de Bogotá
  la guarda detectó 2.661 MiB libres durante integración. Se canceló ese
  intento, sin reiniciar servicios ni modificar el equipo.
  Tras recuperar memoria pasaron las 45 pruebas de backtesting. El segundo
  intento de integración de la primera revisión se interrumpió al recibir
  el nuevo alcance del propietario para validar después el ejecutable final.
- R2 compiló con cero advertencias y errores. De 41 pruebas focalizadas,
  una falló inicialmente por modificar en memoria una vela M1 sintética
  sin reflejarla en M5. Se actualizó el agregado de la prueba, sin cambiar
  el historial, V5 ni la comprobación de cobertura. Pasaron las 41,
  incluidas las cuatro combinaciones de compra, venta, toque en espera y
  apertura fuera del objetivo, y la comprobación de posiciones individuales
  y diferencias nulas sobre el ejemplo sintético.
- Regresión final R2 con `dotnet test MoneyWay.sln --no-build -m:1 --tl:off`
  de 12:40 a 14:45 Bogotá. Dominio 228, aplicación 3.613, integración 1.268,
  backtesting 45. En total 5.154 aprobadas, cero fallos y 17 omitidas por
  condiciones de entorno en integración. Incluyen exportaciones opcionales,
  material local y PostgreSQL aislado. Las omitidas no cuentan como aprobadas.
  El comando de supervisión devolvió código 1 en la comprobación de frescura
  posterior a las cuatro suites. Se revisó el recibo y su contexto por separado.

## Recursos y operación

| Etapa | GiB libres | RAM disponible MiB | Margen de compromiso GiB |
|---|---:|---:|---:|
| Mínimos muestreados durante la reproducción R2 | 22,767 | 4.002 | 9,753 |
| Mínimos muestreados durante la regresión final | 22,662 | 3.259 | 9,312 |
| Comprobación de las 14:45:28 Bogotá | 22,737 | 4.626 | 10,331 |

Los mínimos de cada columna pueden corresponder a instantes distintos.
Windows Update y CBS señalaron reinicio pendiente. MT5, Worker, API y
frontend conservaron sus procesos. API y frontend respondieron HTTP 200.
Se verificaron los siete informes finales y sus recibos límite. Al superar
125 segundos sin nueva captura se identificó el recibo 25631 de las
13:13:02, con muestra completa y hashes del predecesor y de la captura
coincidentes. La última apertura M1 es compatible con el cierre anticipado
de índices estadounidenses a las 13:14 del 24 de diciembre según el
[calendario de OANDA Global Markets](https://www.oanda.com/bvi-en/cfds/holiday-trading-hours/).
Se mantuvo identificada la advertencia y se comprobó el hash del último
recibo durante la pausa. No se acredita conexión ininterrumpida ni reapertura.
La ejecución y admisión canónica siguieron deshabilitadas. Sin reinicio,
despliegue, programación de observaciones ni acceso a órdenes.

| Indicador | Estado |
|---|---|
| ExposedHistoricalBenchmarkComplete | true |
| IntegratedV5Preserved | true |
| IndependentPopulationQualified | false |
| IndependentEvaluationExecuted | false |
| IndependentProfitabilityEstablished | false |
| Demo11TechnicalPreparationRecommended | true, solo preparación experimental aislada |
| BrokerExecutionDisabled | true |
