# Nasdaq M5 · Origen causal de SC e invalidación estructural

**Resultado experimental inconcluso para promoción.** B1 es la hipótesis
prioritaria para revisión independiente del origen. B1 y B2 pueden medirse
sin trend completo. B1 evita confundir un regreso al nivel roto con la
pérdida por cierre de la toma. No está demostrada su superioridad. Mantener
`ScInvalidationUndefined` y V4. Sin integración en V5.

[Protocolo previo](nasdaq-causal-sc-origin-structural-invalidation-v1-protocol.md)
`f38096f8e03afb79fd7c83936c20540f22896ca19fccfb9319f4b1cc55026f9d`.
[Registro de candidatos, orígenes y eventos](nasdaq-causal-sc-origin-structural-invalidation-v1.ndjson)
`2c73a9da9dcc0579ddd43074b2a5c3578b35b1ffd3aa3583e6f95772dbdc7943`.
[Métricas de 36 configuraciones](nasdaq-causal-sc-origin-structural-invalidation-v1-metrics.json)
`a46be4d7456bea984cc487d94169af8a011e1a4a7eac332ebc8b99b8085a1a6a`.
Hashes SHA-256 de texto UTF-8 LF.

## Autoridad y alcance

La [especificación](../strategies/nasdaq/strategy-specification.md), en
particular el paso 4 y la revisión de Video 3 hacia 08:45–09:20, permite
iniciar la lectura M5 en el extremo de la toma. Una extensión válida del
mismo lado puede sustituir la referencia antes del disparador. La mecha
por sí sola no confirma el cambio. El objetivo opuesto consumido cancela el
setup. Se conserva el primero entre SC e IFVG y la abstención ante empate.
La revisión de Video 2 hacia 08:50–10:15 y Video 3 hacia 08:50–09:15
sustenta el cierre contra un HL/LH ya validado en los casos revisados.
Falta una regla humana universal que identifique protección e invalidación
de SC M5 después de su confirmación. Se revisaron anotaciones auditadas,
sin nueva adjudicación de los vídeos.

La [estructura contextual](contextual-swing-sc-v1.md) aporta el nivel roto.
[El estudio previo](nasdaq-sc-invalidation-v1.md) aporta las pruebas de
cierre, ancla y giro local. [H4](nasdaq-h4-scenario-structural-validity-v1.md)
motiva separar historia y vigencia. No se hereda un detector H4.
[Memoria M5](nasdaq-m5-causal-structural-memory-independent-trigger-v1.md)
preserva las precedencias. Se conservan la [progresión M1](nasdaq-integrated-causal-downstream-fvg-m1-v1.md),
la [protección](nasdaq-integrated-causal-entry-structural-protection-v1.md)
y el [contrato V4](nasdaq-integrated-v4-causal-lifecycle-v1.md).
En la base, el literal aparece en cinco fuentes de Application
(M5ContextualSequence, NasdaqIntegratedDownstream, NasdaqOptionalFvgPathResearch,
NasdaqResearchFvgConfirmation y NasdaqV4Economics), cuatro archivos de pruebas,
nueve Markdown, ocho NDJSON y tres JSON. Se preservan todas esas referencias.

### Fuentes externas complementarias consultadas el 22 de diciembre

- [CME Group, Support and Resistance](https://www.cmegroup.com/education/courses/trading-and-analysis/support-and-resistance)
  describe reacciones alrededor de niveles previos.
  [Fidelity, Identifying Chart Patterns, láminas 11–13](https://www.fidelity.com/bin-public/060_www_fidelity_com/documents/learning-center/Idenitfying-Chart-Patterns.pdf)
  distingue filtros de confirmación y rupturas falsas o fallidas.
  [Grimes, The Failure Test](https://www.adamhgrimes.com/failure-test-2/)
  analiza el retorno rápido después de exceder un pivote. A ensaya el
  regreso por cierre sin añadir un parámetro de rapidez.
- [StockCharts, Dow Theory](https://chartschool.stockcharts.com/table-of-contents/market-analysis/dow-theory)
  distingue reacción secundaria y tendencia. Sus escalas no se transfieren
  a cinco minutos. [LuxAlgo, Change of Character](https://www.luxalgo.com/library/concept/change-of-character/)
  documenta el problema de elegir el swing significativo y los quiebres
  internos en retrocesos. C1 solo acredita un cambio local bajo su proxy.
- [XAU Society, Protected highs and lows](https://xausociety.com/price-action-library/protected-high-low/)
  describe una convención de protección por ruptura posterior y la diferencia
  entre extremo y cierre. Es terminología educativa de practicantes,
  con menor autoridad que la revisión humana. No valida el instrumento,
  la rentabilidad ni la selección de pivotes de MoneyWay.

## Método

El [componente puro](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqScOrigin.cs)
aplica cada política a la misma ruta ya reproducida. Recalcula los cortes
M5 con NasdaqCrossingConfirmationFollowUp y NasdaqCausalCandidateValidity
sobre los paquetes autorizados. Contrasta clave, primer evento, fuente,
cruce, secuencia de anclas y hora con V4. Usa la referencia de la aserción
congelada del evento agrupado. NasdaqScInvalidation valida su vínculo,
StrictConfirmedPivots identifica extremos y StructuralBodyCloseBreakCalculator
comprueba los cierres. El prefijo incluye solo velas disponibles hasta el
corte, con tiempo nominal de observación igual al cierre bajo +3.
Los eventos guardan evidencia, precio, extremo y tiempos. Un cierre
favorable posterior no elimina la pérdida. No hay selección por desenlace.

El experimento estima el efecto directo de un veto sobre la reserva V4.
Tras invalidar no se reasigna el hueco. La traza de control sigue visible
para comparar hitos que ya no se alcanzarían. Una ausencia de protección
en Prior, C1 o C2 se identifica como ReferencePending y conserva solo
el escenario condicionado. Un hueco o duplicado es Unavailable y detiene
la comparación histórica. No hubo tales errores en las rutas aplicables.
El control conserva su bloqueo. Sin trading, señales ni admisión.

## Embudo emparejado

Cada celda doble expresa **corte 11:00 / corte 11:30** Bogotá. Ambos objetivos
comparten estos conteos. En el segundo, la pérdida del 18/09 extiende su
evaluación hasta abrir y no cambia la clasificación. Recuentos por clave,
salvo donde se indica evento. Cada ventana incluye 75 sesiones y 152 claves.
Hay 59/63 claves con alguna aserción SC, incluso dentro de colisiones.
Solo 21/24 son el primer disparador SC único resuelto. Se conservan
26/27 IFVG resueltas y 35/36 arbitrajes pendientes sin aplicarles el veto.

| Métrica | Control | A | B1 | B2 | C1 | C2 | Body | Prior | B2Minute |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| SC aplicables |21/24|21/24|21/24|21/24|21/24|21/24|21/24|21/24|21/24|
| Referencia de prueba identificada |—|21/24|21/24|21/24|1/1|0/0|21/24|2/2|21/24|
| Referencia pendiente |—|0|0|0|20/23|21/24|0|19/22|0|
| Pérdidas demostradas bajo la política |—|10/11|1/1|2/2|1/1|0|2/2|0|2/2|
| Eventos únicos perdidos |—|9/10|1/1|2/2|1/1|0|2/2|0|2/2|
| Mediana a pérdida, minutos |—|5|25|7,5|30|—|15|—|7|
| Pullbacks iniciados SC |20/23|20/23|20/23|20/23|20/23|20/23|20/23|20/23|20/23|
| Realineaciones SC preservadas |20/21|10/10|19/20|18/19|19/20|20/21|18/19|20/21|18/19|
| Retests con realineación preservados |14/15|4/4|13/14|12/13|13/14|14/15|12/13|14/15|12/13|
| Realineaciones incluidas IFVG |39/40|29/29|38/39|37/38|38/39|39/40|37/38|39/40|37/38|
| Pérdida previa a apertura que efectivamente existía |—|3|0|0|0|0|0|0|0|

Los 17/19 eventos SC distintos tienen origen identificable en su M5
decisiva, 100% de las claves aplicables. Hubo sustitución en 19/22 claves.
El cuerpo difiere de la mecha en todas. La identificación del ancla
no demuestra que su extremo pertenezca al tick decisivo. En 5/7 claves
no cerró otra M5 antes del límite de la ruta. Con B1 hubo 15/16 con
seguimiento M5 sin pérdida y 1/1 con pérdida. Contar el resto como
vigencia confirmada inflaría la cobertura.

Se define retest descriptivo como un contacto o paso por el precio roto
después del SC y antes del fin de la ruta control con realineación.
No implica que ese retest sea legítimo para el mentor. Todas las pérdidas
ocurrieron durante pullback antes de la realineación. Cero antes del
pullback, en la propia realineación, durante espera de apertura o en
colisión de apertura. La latencia mide disponibilidad, sin hora intrabar
inventada. La ventana corta excluye las dos claves del 05/08 a las 11:25
y la del 14/08 a las 11:00. Solo esta última añade una pérdida A a las
11:10, sin objetivo y sin entrada.

### Desglose de pérdidas por clave

Los dos objetivos coinciden. Doble valor únicamente donde cambia por
ventana. B2Minute coincide en conteos con B2. Prior y C2 no registran
pérdidas en ningún grupo por la limitada disponibilidad de referencias.

| Grupo | SC | A | B1 | B2 | C1 | Body |
|---|---:|---:|---:|---:|---:|---:|
| Julio |6|4|1|1|1|1|
| Agosto |7/10|3/4|0|0|0|0|
| Septiembre |2|1|0|1|0|1|
| Octubre |6|2|0|0|0|0|
| BUY |15/18|8/9|1|2|1|2|
| SELL |6|2|0|0|0|0|
| Asia High |1|0|0|0|0|0|
| Asia Low |5/7|3/4|1|1|1|1|
| London High |5|2|0|0|0|0|
| London Low |10/11|5|1|1|0|1|

### Atribución del origen y mecanismo

- 24/07 BUY Asia Low. SC 09:10 sobre 28.232,9, ancla 28.174,1.
  A las 09:20 el mínimo 28.165,5 cruza el origen, cierre 28.197,7.
  B2 invalida 15 minutos antes que B1. El cierre 09:35 de 28.170,4
  rompe el extremo. C1 pierde el pivote 28.165,5 a las 09:40.
  A registra recuperación sin reactivación. Realineación control 09:47.
- 04/09 BUY London Low. SC 10:15 sobre 29.491,7. Mínimo 29.455,8
  inferior a 29.459,7 a las 10:19 por M1, 10:20 por M5. Cierre M5
  29.463,1 superior al extremo e inferior al cuerpo 29.478,1.
  B2 invalida por mecha y Body por coordenada. B1 conserva la ruta.
  Realineación 10:29. En ambos días faltaba SL activo. No se evitó
  una pérdida modelada. Las dos contradicciones B2 se recuperan por
  cierre favorable posterior antes del fin del control.
- C1 solo pudo contrastarse en julio. C2 no maduró y Prior solo estuvo
  disponible para dos claves del 21/10. Exigir esas confirmaciones para
  comenzar M1 bloquearía la mayoría de los SC. En la ventana corta A
  perdió también las claves del 22/07, 29/07 (dos orígenes de liquidez),
  25/08 y 22/10, sin operación de control además de las descritas abajo.

## Impacto económico emparejado

Las dos ventanas coinciden. Cada par expresa **objetivo A / objetivo B**.
No sumar configuraciones. El contraste usa IntegratedEconomics sobre 75
fechas por configuración. Los no trades no reciben resultado de operación.

| Métrica | Control | A | B1 | B2 | C1 | C2 |
|---|---:|---:|---:|---:|---:|---:|
| Posiciones |4/5|1/2|4/5|4/5|4/5|4/5|
| Ganadoras |4/4|1/1|4/4|4/4|4/4|4/4|
| Perdedoras |0/1|0/1|0/1|0/1|0/1|0/1|
| Planas e incompletas |0|0|0|0|0|0|
| Acierto % |100/80|100/50|100/80|100/80|100/80|100/80|
| R bruto |1,979031/0,979031|0,403035/−0,596965|1,979031/0,979031|1,979031/0,979031|1,979031/0,979031|1,979031/0,979031|
| R por cierre |0,494758/0,195806|0,403035/−0,298482|0,494758/0,195806|0,494758/0,195806|0,494758/0,195806|0,494758/0,195806|
| R por sesión |0,026387/0,013054|0,005374/−0,007960|0,026387/0,013054|0,026387/0,013054|0,026387/0,013054|0,026387/0,013054|
| PF |—/1,979031|—/0,403035|—/1,979031|—/1,979031|—/1,979031|—/1,979031|
| Drawdown R |0/1|0/1|0/1|0/1|0/1|0/1|
| Posiciones con prueba pendiente específica |—|0|0|0|4/5|4/5|

Body, Prior y B2Minute replican la economía del control. Prior conserva
3/4 posiciones con prueba pendiente, Body y B2Minute ninguna. Sin las
condicionadas, Prior solo describe el 21/10 (+0,439726 R), C1 y C2
no tienen operaciones acreditables por sus propias pruebas. Este
desglose no constituye un nuevo simulador. Todo resultado continúa
condicionado por H4 contextual, reloj nominal y vigencia no aprobada.
Neto N/D. Frecuencia 5,33%/6,67% en control y 1,33%/2,67% en A.

### Caso a caso

Horarios de Bogotá. Confirmación e invalidación corresponden al cierre
y a disponibilidad nominal simultánea en el modelo. Orden temporal
entre velas únicamente. Los tres cambios se producen durante pullback
M1, después del primer intento y antes de la primera realineación.
Las tres posiciones son comunes a ambos objetivos y ventanas.

| Fecha y liquidez | Lado | SC | Nivel roto | Origen mecha / cuerpo | Pullback | Pérdida A, cierre | Realinea / abre | R control | Resultado A |
|---|---|---|---:|---|---|---|---|---:|---|
| 12/08 London High | SELL |10:05|29.766,4|29.882,1 / 29.874,8|10:06|10:10, 29.784,1|10:11 / 10:12|+0,368664|Ganadora omitida|
| 31/08 London Low | BUY |09:45|29.376,3|29.307,1 / 29.318,2|09:46|09:50, 29.341,1|09:55 / 09:56|+0,767606|Ganadora omitida|
| 21/10 Asia Low | BUY |08:50|29.733,8|29.614,3 / 29.662,5|08:51|08:55, 29.684,3|08:57 / 08:58|+0,439726|Ganadora omitida|
| 02/10 London High | SELL |09:45|31.020,2|31.058,2 / 31.055,2|09:47|—|09:51 / 09:52|+0,403035|Sin cambio|
| 18/09 London Low, solo objetivo B | BUY |09:55|29.500,0|29.438,5 / 29.463,3|09:56|—|10:00 / 10:01|−1,000000|Sin cambio|

A invalida por cierre más allá de la referencia de confirmación aunque
el extremo decisivo permanezca intacto. Ningún brazo evita la perdedora.
Por mes, julio no aporta posiciones. A suprime agosto (+1,136269 R en
control) y reduce octubre de +0,842761 a +0,403035 R. Septiembre aporta
−1 R solo al objetivo B. Por sentido, BUY pasa de +1,207332/+0,207332
a sin entrada/−1 R. SELL pasa de +0,771699 a +0,403035 R en ambos.
Las demás hipótesis conservan la distribución del control.

## Decisión

A es el veto más amplio y el de mayor riesgo de sobreexclusión. Un retest
puede coexistir con la posterior realineación modelada. B1 pierde solo
cuando se demuestra un cierre fuera del origen. B2 detecta antes la
penetración que ese criterio tolera. Ningún juicio humano independiente
permite contar falsos positivos reales ni declarar que una pérdida sea
estratégicamente correcta. Cambiar de mecha a cuerpo produce una pérdida
adicional el 04/09. Cambiar de cierre a extremo produce esa misma pérdida
por otro mecanismo y anticipa la del 24/07. C1 llega tarde en su único
caso y C2 carece de referencia durante el breve seguimiento. No se exige
clasificación completa inicial.

Se puede calcular un diagnóstico B1 reproducible junto al bloqueo, sin
reemplazarlo. El modelo no identifica el tick decisivo, no verifica su
pertenencia al vértice del mentor y no demuestra qué cierre o penetración
justifica invalidar. Las pérdidas B1/B2 carecen de materialidad económica
en esta muestra. Una posición ganadora no prueba la vigencia estructural.
La única implementación siguiente recomendada es una revisión ciega de
origen y vigencia M5 en Development con cortes secuenciales, etiquetas
humanas independientes de toma, protección, retest e invalidación,
sin mostrar desenlaces ni políticas hasta sellar las etiquetas. Preservar
las discrepancias y la abstención antes de considerar V5.

## Reproducción

[Pruebas unitarias](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqScOriginTests.cs)
y [contraste histórico](../../tests/integration/MoneyWay.IntegrationTests/NasdaqScOriginDevelopmentTests.cs).
SDK 10.0.302, nueve assets existentes. En la raíz con insumos autorizados
y sin variables de exportación, ejecutar secuencialmente.

```powershell
$env:DOTNET_PROCESSOR_COUNT='1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT='C:/MoneyWay/session'
$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path

dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false --tl:off -v:q
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~NasdaqScOriginTests|FullyQualifiedName~NasdaqScInvalidationTests|FullyQualifiedName~NasdaqIntegratedV4Tests|FullyQualifiedName~NasdaqOptionalContinuationTests|FullyQualifiedName~NasdaqCausalCandidateValidityTests|FullyQualifiedName~NasdaqM5CausalMemoryTests"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~IntegratedV4Development" --logger "console;verbosity=normal"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~ScOriginDevelopmentComparison" --logger "console;verbosity=normal"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~ScOriginDevelopmentComparison" --logger "console;verbosity=normal"
dotnet test MoneyWay.sln --no-build -m:1 --tl:off
```

MONEYWAY_SC_ORIGIN_EXPORT=1 se usó exclusivamente al crear los archivos
nuevos. El control se reprodujo antes del contraste. Una primera lectura
encontró SC nulo para claves no evaluadas. Se preservó el valor original.
La comprobación de métricas detectó CRLF en el formato con sangría. Se
fijó LF sin cambiar valores y se verificó el SHA-256 de las dos salidas
en dos procesos nuevos. Se contrastó cada corte con su prefijo truncado.
Las pruebas sintéticas ejercitan espejo BUY/SELL, igualdad, pérdida por
mecha o cierre, recuperación, revisión, secuencia incierta, colisiones,
soporte tardío, evidencia faltante, duplicados, C1/C2 y aislamiento.
La conservación de las decisiones M1, FVG, cancelaciones y protección
se comprueba con el control exacto y el veto sin nueva reserva.

Compilación con 0 errores y 0 advertencias. Pasaron las 35 pruebas
focalizadas, la reproducción V4 y las dos comparaciones independientes.
Regresión completa con código 0. Domain 228, Application 3.549,
Integration 1.239 y Backtesting 45. Total 5.061 aprobadas y cero fallos.
Las 17 omisiones de integración corresponden a 13 casos sin entrada
local validada del mentor, 3 sin base PostgreSQL aislada explícita y
1 replay de inventario anterior sin directorio nuevo de exportación.
No se habilitaron dependencias opcionales. El protocolo independiente,
sus nueve artefactos y los pins V4 permanecen intactos.
