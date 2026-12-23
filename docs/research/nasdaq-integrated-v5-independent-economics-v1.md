# Nasdaq Integrated V5 · evaluación económica independiente V1

**Preparación técnica con Development. Evaluación independiente bloqueada
antes de la consulta.** El [paquete de custodia](nasdaq-integrated-v5-independent-economics-v1-custody-request.json)
solicita únicamente calificación y adquisición separada. El
[inventario](nasdaq-integrated-v5-independent-economics-v1-inventory.json)
es preliminar. No se ha examinado H-RETRO-04, Validation ni HeldOut.
No hay estimación de rentabilidad independiente ni autorización para Demo 1.1.

## Alcance y autoridad

Checkpoint `1111e1b59cf386af25edc302fcc2b1d03438e271`.
La orden del propietario del 23 de diciembre de 2026 congela la optimización
y autoriza la preparación técnica. El [freeze de V5](nasdaq-integrated-v5-causal-lifecycle-v1-freeze.json)
continúa en `candidate / human_validation_required`. No amplía el
[ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md),
el [0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md)
ni el [0030](../decisions/0030-authorize-retrospective-development-datasets.md).
[0033](../decisions/0033-propose-isolated-nasdaq-independent-evaluation.md)
sigue propuesto. La [autorización de V4](nasdaq-integrated-v4-independent-economics-v1-approval.json)
tampoco libera precios. Se mantienen separados concepto, implementación,
hipótesis de disponibilidad y evidencia económica.

| Componente | Tratamiento |
|---|---|
| [Runner V4](../../src/backend/MoneyWay.Worker/NasdaqV4EconomicRunner.cs) | Sin cambios. Se reutilizan su sello de población, calendario nominal y comprobación de disyunción. Adaptación local de la carga privada, cortes y bucle sin ampliar la lista de cinco paquetes |
| [Runner V5](../../src/backend/MoneyWay.Worker/NasdaqV5EconomicRunner.cs) | Solo pruebas offline. Antes de leer exige permiso Development exacto, protocolo, sellos, fuentes, registro, fechas y procedencias. Tras verificar hash de cada paquete comprueba identidad, mallas y proyección. El observador de pruebas verifica los resultados después de cada replay, nunca los usa para decidir |
| [Economía](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqV5Economics.cs) | Reutiliza V4EconomicDay.Session, NasdaqV4Economics.Arm, QuantitativeSessionMetrics y ResearchBlockPlan. La decisión y potencia V4 de dos hipótesis no se transfieren. Cada contraste usa las mismas fechas e índices y ventanas de observación, con sumas y conteos por bloque |
| [Protocolo](nasdaq-integrated-v5-independent-economics-v1-protocol.md) | Versión técnica fijada antes del replay. Familia de cinco pruebas propuesta, no ratificada. Jerarquía, costes, límites y ampliación predeclarados |
| [Calificación y costes](nasdaq-integrated-v5-independent-economics-v1-qualification.md) | Requisitos para datos nuevos y memoria, sin lector nuevo. La integración actual llama al contrato de costes con evidencia ausente. La vinculación de fuentes futuras requiere su propia revisión |

## Reproducción de control

[Resultado completo de Development](nasdaq-integrated-v5-independent-economics-v1-development.json),
SHA-256 `bbf4c9aec3bc5bb8751929f926cc6b807302b3ac659abc80fc4a321a388f9a98`.
75 fechas y 152 candidatos por serie, 147 cruces distintos. 28 series,
2.100 filas y nueve comparaciones. Oráculo de posiciones y trayectorias
[original](nasdaq-integrated-v5-causal-lifecycle-v1.ndjson) y
[métricas originales](nasdaq-integrated-v5-causal-lifecycle-v1-metrics.json).
Comparación exacta de brazos completos antes de redondear. Recálculo separado
de cada retorno, exposición, omisión, grupos y descomposición desde el ledger.

| Ventana auditada | V4 objetivo B (X) | V5 TP-A (A) | V5 TP-B (B) |
|---|---:|---:|---:|
| Cubiertas / excluidas | 75 / 0 | 75 / 0 | 75 / 0 |
| Sin apertura / abiertas | 70 / 5 | 66 / 9 | 66 / 9 |
| Frecuencia | 6,67 % | 12 % | 12 % |
| Positivas / negativas / incompletas | 4 / 1 / 0 | 7 / 2 / 0 | 6 / 2 / 1 |
| R bruto cerrado | 0,979031 | 3,003433 | 6,698221 |
| R por resuelta | 0,195806 | 0,333715 | 0,837278 |
| R por sesión con retorno | 0,013054 | 0,040046 | 0,090516 |
| Denominador de sesión | 75 | 75 | 74 |
| Profit Factor | 1,979031 | 2,501716 | 4,349110 |
| Máximo drawdown cerrado en R | 1 | 1 | 1 |
| Minutos observados | 88 | 151 | 508 |
| Media MAE / MFE en R | 0,3371 / 0,4467 | 0,4700 / 0,6298 | 0,4730 / 1,1975 |
| Sin mejor ganadora en R | 0,211425 | 0,862983 | 3,001592 |
| Sensibilidad 0,05 / 0,10 R por cierre | 0,7290 / 0,4790 | 2,5534 / 2,1034 | 6,2982 / 5,8982 |
| Neto acreditado | N/D | N/D | N/D |

Para B, el cociente descriptivo original 6,698221/75 = 0,089310 incluye
todas las fechas en el divisor. El estimando predeclarado excluye la
censura del 25 ago, nunca le asigna 0. El tiempo expuesto incluye 367 minutos
observados en esa posición. Las dos mejores del 2 y 7 oct explican
94,9159 % del total B. Julio y septiembre aportan −1 R cada uno en A y B.
Los resultados por mes sin cierres no se presentan como trades de 0 R.

| Izquierda menos derecha | Fechas observables | Entradas idénticas resueltas | R de aperturas exclusivas | Δ ganancias compartidas | Δ pérdidas compartidas | Δ R total | Δ minutos observados |
|---|---:|---:|---:|---:|---:|---:|---:|
| A−X | 75 | 5 | 2,024402 | 0 | 0 | 2,024402 | 63 |
| B−X | 74 | 5 | 3,352117 | 2,367073 | 0 | 5,719190 | 420 |
| B−A | 74 | 8 | 0 | 4,161058 | 0 | 4,161058 | 357 |

TP-B menos TP-A sobre las ocho posiciones conjuntas da exactamente
4,1610577514042461870762551354 R. La operación restante se abrió en
ambos brazos, pero solo A cerró. La diferencia de frecuencia frente a X
es de cuatro aperturas sobre 75, con cuatro cierres adicionales en A y
tres en B. Los tres contrastes replican sus cifras en la ventana secundaria.
Entre ventanas el cambio realizado pareado es cero en cada principal.
Son datos expuestos durante optimización, no observaciones adicionales.

## Capacidad estadística de H-RETRO-04

Cálculo de planificación normal según
[QuantitativeInference](../../src/backend/MoneyWay.Application/Research/Statistics/QuantitativeInference.cs).
Para familia de tamaño m, cuantiles normales z, dispersión s por fecha y
efecto de diseño d = 0,02 R, usar
`ceil(((z(1−0,05/m)+z(0,80))·s/d)²·1,25/0,95)`.
Potencia aproximada a N fechas mediante
`Φ(d·sqrt(N·0,95/1,25)/s−z(1−0,05/m))`.
Con m=2 se reproducen 1.033 y 5.826 fechas para s=0,20 y 0,475.
Con m=5 pasan a 1.321 y 7.449, con potencias de 68,76 % y 12,70 %.
1.043 fechas, si un 95 % sirve, equivaldrían a unas 793 efectivas bajo
el supuesto de dependencia. Ninguna de estas fracciones está demostrada.

| Familia auditada | Fechas Development | s muestral de R por fecha | Correlación pareada | N nominal al 80 % | Potencia a 1.043 | Límites inferiores unilaterales 99 % de Development con bloques 5 / 10 |
|---|---:|---:|---:|---:|---:|---:|
| A | 75 | 0,327440 | — | 3.540 | 27,20 % | −0,0622 / −0,0532 |
| B | 74 | 0,568348 | — | 10.664 | 9,08 % | −0,1177 / −0,1208 |
| A−X | 75 | 0,282813 | 0,504 | 2.641 | 36,87 % | −0,0602 / −0,0602 |
| B−X | 74 | 0,520316 | 0,421 | 8.938 | 10,67 % | −0,1173 / −0,1376 |
| B−A | 74 | 0,317412 | 0,887 | 3.327 | 29,04 % | −0,0658 / −0,0752 |

Reproducir s con desviación muestral, divisor n−1, en ledger.sessionR o
contrasts.pairs.difference omitiendo solo nulos. Calcular con precisión completa.
El intervalo de Wilson 95 % para frecuencia de aperturas bajo independencia
solo orienta la escala, 2,88–14,68 % para X y 6,44–21,26 % para V5.
Con 991 fechas útiles, la tasa puntual V5 sugeriría unas 119 aperturas.
Para cierres de B, 8/75 y banda de referencia 5,50–19,66 % darían desde
unas 55 resueltas, incluso por debajo del piso de 60. B resuelve 8/9,
88,89 % en Development. No se presuponen 30 bloques informativos.
La concentración, series dependientes, heterogeneidad por año, festivos,
censura y costes no observados pueden reducir aún más la información.
1.043 no bastan en ninguno de estos escenarios para el objetivo fijado.
Es posible una estimación descriptiva, sin garantía confirmatoria.
El tamaño para rentabilidad neta sigue sin identificar. Una ampliación
solo podrá decidirse en ciego según el protocolo, antes de revelar economía.

## Validación y reproducción permitida

Pruebas [unitarias](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqV5EconomicsTests.cs)
y de [integración](../../tests/integration/MoneyWay.IntegrationTests/NasdaqV5EconomicRunnerTests.cs).
Todos los comandos desde la raíz del checkout local con Development autorizado,
en serie. Sin el interruptor de exportación se recomputa y compara byte a byte
el resultado de referencia normalizado LF.

```powershell
$env:DOTNET_PROCESSOR_COUNT='1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT='C:/MoneyWay/session'
$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path
dotnet restore MoneyWay.sln --disable-parallel -m:1 --tl:off -v:minimal
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false --tl:off -v:q
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~NasdaqV5Econom|FullyQualifiedName~NasdaqIntegratedV5|FullyQualifiedName~NasdaqDemoExecutionCosts|FullyQualifiedName~NasdaqV4Econom|FullyQualifiedName~Quantitative"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~V5EconomicAuthorization|FullyQualifiedName~V5EconomicChanged|FullyQualifiedName~V5PrefixAndIsolation|FullyQualifiedName~V4EconomicCalendar|FullyQualifiedName~V4EconomicRejects" --logger "console;verbosity=detailed"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~V5EconomicDevelopment" --logger "console;verbosity=detailed"
```

La primera exportación se realizó en archivo nuevo y la segunda ejecución
comparó el mismo SHA-256. Las 37 unitarias y 15 integraciones focalizadas
pasaron. Incluyen permisos antes de E/S, sustitución de motor, configuración y
sellos, disyunción y prefijos sin sufijos futuros, orden de fechas y brazos,
censura, costes ausentes y equivalencia de intervalos con el cálculo original.
Una prueba sintética inicialmente exigía dos desenlaces incompatibles para
la misma posición. Se corrigió el TP del fixture incompleto y se preservó
el rechazo de contradicciones. Build sin errores ni advertencias.

Regresión sin filtros sobre los mismos cuatro ensamblados. Se ejecutó
`dotnet test MoneyWay.sln --no-build -m:1 --tl:off`. Dominio y aplicación terminaron. Se interrumpió
el primer intento de integración al cruzar la guarda de RAM mientras se
instalaba KB5143899. No se contabiliza ese intento parcial. Sin recompilar,
se completaron los dos proyectos restantes de forma secuencial.

```powershell
$env:DOTNET_GCConserveMemory='7'
$env:DOTNET_gcServer='0'
dotnet vstest tests/backtesting/MoneyWay.Backtesting.Tests/bin/Debug/net10.0/MoneyWay.Backtesting.Tests.dll
dotnet vstest tests/integration/MoneyWay.IntegrationTests/bin/Debug/net10.0/MoneyWay.IntegrationTests.dll
```

| Proyecto | Aprobadas | Fallos | Omitidas |
|---|---:|---:|---:|
| Dominio | 228 | 0 | 0 |
| Aplicación | 3.613 | 0 | 0 |
| Backtesting | 45 | 0 | 0 |
| Integración | 1.254 | 0 | 17 |
| **Total sin duplicar focalizadas** | **5.140** | **0** | **17** |

Se mantienen las omisiones condicionadas por paquetes externos,
PostgreSQL y ejecución optativa. No se habilitaron fuentes adicionales.
La documentación de esta ejecución sirve para validar el adaptador local.
No sustituye la futura transcripción firmada del lector aislado.

| Medición en Bogotá | Disco libre GiB | RAM disponible MiB | Margen de compromiso GiB |
|---|---:|---:|---:|
| Verificación inicial | 25,326 | 3.668 | 10,097 |
| Interrupción a las 17:31:33 | 24,019 | 3.048 | 9,387 |
| Mínimos muestreados en integración completa | 23,144 | 3.536 | 9,309 |
| Verificación 18:38:10 | 23,912 | 4.021 | 10,276 |

La segunda lectura antes de cancelar mostró 2.993 MiB disponibles.
El último intento completo de integración transcurrió de 17:33:38 a
18:37:59. No se intervino Windows Update, los procesos de la Demo ni el
collector. El último recibo anterior a la pausa, 24476, enlazó con 24477
a las 18:00:57. Verificados ambos y 24478, además de las siete publicaciones
finales y sus límites. A las 18:38:10 el registro 24515 mantenía la cadena,
el mismo run y el bloqueo operacional. Reinicio del sistema aún pendiente.

## Entrega a custodia

La única decisión solicitada es la firma separada de la petición de
adquisición por SHA-256, con todos los campos de custodia, bloques y
decisión de protocolo documentados. Ningún campo nulo equivale a permiso.
El SHA-256 del paquete se calcula sobre sus bytes UTF-8 LF y se entrega
fuera de él. Mantener cerrada la lectura para el runner hasta que existan
población definitiva, autorización independiente y registro externo. Ningún
resultado de este informe modifica estrategias, activa Demo 1.1 o constituye
una recomendación de inversión.
