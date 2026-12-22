# Integrated V4 · validación técnica del protocolo económico V1

**Development expuesto. Evaluación independiente sin autorizar ni ejecutar.**
El [protocolo congelado](nasdaq-integrated-v4-independent-economics-v1-protocol.md)
y la [configuración sellada](nasdaq-integrated-v4-independent-economics-v1-configuration.json)
se fijaron antes de ejecutar el runner. Los resultados de V4 ya eran
conocidos. La repetición comprueba equivalencia y reproducibilidad.
El [ADR 0033 propuesto](../decisions/0033-propose-isolated-nasdaq-independent-evaluation.md)
mantiene cerrada la vía independiente.

## Implementación y validación

El [adaptador offline](../../src/backend/MoneyWay.Worker/NasdaqV4EconomicRunner.cs)
solo lee cinco rutas Development selladas bajo C:/MoneyWay/session.
Rechaza el resto de particiones antes de llamar al lector de configuración.
Verifica el SHA-256 incorporado, todas las autorizaciones, el calendario,
los límites nativos y los pins de fuente, incluidos los del paquete
legado de octubre. Lee cada paquete con ReadPinned, contrasta la identidad,
proyecta UTC+3 y ejecuta NasdaqIntegratedV4.Replay con los prefijos del
cursor. El control económico congelado no alimenta el replay. El código
vive fuera del arranque y de los servicios de Demo. El punto de invocación
reproducible es la prueba offline de integración indicada abajo.

[El cálculo](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqV4Economics.cs)
reutiliza QuantitativeSessionMetrics, QuantitativeInference y
QuantitativeBlockBootstrap. Cuatro libros de 75 fechas, 152 candidatos
y 147 cruces por brazo. Las 300 reservas o abstenciones, aperturas,
rechazos, protecciones, cierres y horizontes coinciden con el
[control](nasdaq-integrated-v4-causal-lifecycle-v1.ndjson).
Los seis contrastes usan parejas de fechas. A y B comparten las cuatro
aperturas ganadoras. Solo B añade el 18 de septiembre. La diferencia
media A menos B fue +0,013333 R/sesión. El contraste de ventanas da
cero para cada objetivo. Véase el [libro completo](nasdaq-integrated-v4-independent-economics-v1-development.json).

| Métrica por ventana | A | B |
|---|---:|---:|
| Sesiones válidas sin apertura | 71 | 70 |
| Abiertas y resueltas | 4 | 5 |
| Ganadoras / perdedoras / planas / incompletas | 4/0/0/0 | 4/1/0/0 |
| Frecuencia | 5,33% | 6,67% |
| R bruto de cierres | +1,979031 | +0,979031 |
| Media por sesión | +0,026387 | +0,013054 |
| Media / mediana por posición | +0,494758 / +0,421381 | +0,195806 / +0,403035 |
| Ganancia / pérdida media en R | +0,494758 / N/D | +0,494758 / −1 |
| PF / drawdown máximo en R | N/D / 0 | 1,979031 / 1 |
| Racha máxima ganancias / pérdidas | 4 / 0 | 2 / 1 |
| Sin la mejor ganadora, R total | +1,211425 | +0,211425 |
| BUY / SELL en R | +1,207332 / +0,771699 | +0,207332 / +0,771699 |
| Julio / agosto en R de operaciones | N/D / +1,136269 | N/D / +1,136269 |
| Septiembre / octubre | N/D / +0,842761 | −1 / +0,842761 |
| Hipótesis 0,05 R por cierre | +1,779031 | +0,729031 |
| Hipótesis 0,10 R por cierre | +1,579031 | +0,479031 |
| Neto verificable | N/D | N/D |

Las distancias absolutas entrada–SL fueron 65,1, 28,4, 53,1 (solo B),
59,3 y 73 puntos por orden de apertura. La respuesta monetaria US100
del 4 de diciembre, SHA-256
`266794a9ec9e847c0be134a87ee2c29835a698ed75adb8106352c2703bac621c`,
registró Bid 26.794,8, Ask 26.796,9 y spread 2,1 puntos. Ambas lecturas
mostraron tick y punto 0,1, stops level 5 puntos de plataforma,
CFDLEVERAGE, contrato 1, tick de beneficio/pérdida 0,1 USD, cuenta USD,
volumen mínimo y paso 0,01, máximo 300 y límite 1.000. Lecturas
[secuenciales](../market-data/mt5-monetary-instrument-evidence-v1.md)
sin vínculo causal con estas entradas o salidas. Sin capacidad restante
ni volumen de operación acreditados, el riesgo monetario queda N/D.
El spread observado no se extrapola. Faltan tarifa individual, comisiones,
deslizamiento, fills y conciliación por evento. No se consultó el broker.

## Interpretación

Límites unilaterales básicos de 97,5% por objetivo, en R/sesión.
Cada cálculo tuvo 49.999 réplicas definidas para la media. Los límites
son descriptivos en la población expuesta y sensibles a huecos entre
meses. No interpretar la pareja de límites como un intervalo bilateral
del 97,5%.

| Objetivo | Bloque | Inferior | Superior |
|---|---:|---:|---:|
| A | 5 | −0,000893 | +0,047400 |
| A | 10 | +0,004426 | +0,042539 |
| B | 5 | −0,021751 | +0,050444 |
| B | 10 | −0,016703 | +0,045583 |

La cobertura intradía y resolución observadas fueron completas, con
cuatro bloques informativos por objetivo. La potencia de diseño con
75 fechas utilizables es aproximadamente 11,79% en el escenario de
referencia. La planificación requiere 1.033 fechas nominales o 5.826
en sensibilidad. La propuesta H-RETRO-04 tiene 1.043 días laborables
de calendario antes de cierres. Con solo diez fechas de margen nominal
en referencia, el calendario no demuestra suficiencia ni retención.
La muestra sigue sin calificar. El custodio debe contrastar exposición
humana, fechas y prefijos, años disponibles, capacidad y potencia
antes de considerar una apertura. El sello del calendario (fechas
ISO, UTF-8 LF) es
`809b928ec1297d0cd1e11a426fbed50ba2918ed833708bd1f605e134e5ce7d3e`.

Todas las posiciones dependen de ScInvalidationUndefined. Ninguna pasa
H4 obligatorio al cruce. Mantener separadas la hipótesis de reloj,
la controversia H4 y la falta de evidencia de ejecución. El neto,
la elegibilidad estratégica y la preparación operativa siguen sin
acreditarse. La ejecución independiente queda bloqueada hasta cumplir
los requisitos del ADR propuesto. No se usaron Validation, HeldOut ni
las siete observaciones inspeccionadas como población de evaluación.

## Reproducción técnica

SDK .NET 10.0.302. Desde la raíz en PowerShell con dependencias ya
restauradas y los paquetes Development registrados en sus rutas exactas.
Mantener ausentes las variables de exportación. En la generación inicial
MONEYWAY_V4_ECONOMIC_EXPORT=1 permitió crear exclusivamente el archivo
nuevo tras contrastar los 300 registros. La repetición exige igualdad
de bytes UTF-8 LF.

```powershell
$env:DOTNET_PROCESSOR_COUNT='1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT='C:/MoneyWay/session'
$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path

dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false --tl:off -v:q
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~NasdaqV4EconomicsTests|FullyQualifiedName~QuantitativeResearchStatisticsTests|FullyQualifiedName~NasdaqIntegratedV4Tests|FullyQualifiedName~NasdaqDemoExecutionCostsTests"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~V4Economic"
dotnet test MoneyWay.sln --no-build -m:1 --tl:off
```

[Pruebas sintéticas](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqV4EconomicsTests.cs)
y [controles de acceso e integración](../../tests/integration/MoneyWay.IntegrationTests/NasdaqV4EconomicRunnerTests.cs).
La secuencia sintética +1, sin apertura, +3, −1, −1, 0 y +1 produce
3 R, media por fecha 3/7, mediana por posición 0,5, PF 2,5, drawdown
2 R y dos ganancias y dos pérdidas consecutivas máximas. Los casos
sin cobertura, incompletos y ambiguos conservan retornos desconocidos.
Se rechazaron mezclas de brazos, dobles fechas, liquidaciones contradictorias,
evidencia futura, sustituciones de configuración y solapamientos de prefijo.
Las llamadas para Validation y HeldOut no alcanzaron siquiera la lectura de
la configuración. La regresión incluye las pruebas de invariancia ante
sufijos del motor original.

Compilación secuencial sin errores ni advertencias. Pasaron 34 pruebas
unitarias focalizadas y 8 de integración focalizadas. La regresión
completa terminó con código 0, 228 de Domain, 3.544 de Application,
1.238 de Integration y 45 de Backtesting aprobadas. Total 5.055, cero
fallos, 17 omisiones condicionadas en Integration. La repetición dentro
de esa suite obtuvo los mismos bytes, SHA-256
`81dc4517871a9326316cf72fce74e4b83dc289d4bf7108de19cbc558c61d04d2`.
Se verificó también por separado cada fila frente al control, la distribución,
la media, la mediana y la sensibilidad aritmética.

## Estado del paquete

El [manifiesto de aprobación](nasdaq-integrated-v4-independent-economics-v1-approval.json)
vincula los artefactos por SHA-256. Su digest se calcula sobre el JSON
exacto con finales LF. El alcance candidato identifica solo fechas y
límites. El inventario independiente firmado, sus hashes de procedencia
y cobertura y la autorización de apertura aún no existen.

| Estado | Valor |
|---|---|
| ProtocolReady | Sí, protocolo técnico congelado |
| RunnerValidated | Sí, sintéticos y Development |
| IndependentEvaluationAuthorized | No |
| IndependentEvaluationExecuted | No |
| EconomicEvidenceSufficient | No |
| CounterfactualEdgeObserved | N/D en población independiente |
| NetProfitabilitySupported | No |
| StrategicEligibilityEstablished | No |
| OperationalPromotionAuthorized | No |
