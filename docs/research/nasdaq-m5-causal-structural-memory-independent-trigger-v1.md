# Nasdaq · Memoria estructural M5 y evidencia independiente de disparadores

**D recupera información sobre IFVG. Ninguna hipótesis recupera un primer
disparador ni una posición.** De 152 cruces, el comparador demuestra un
primer evento único en 51. Los 42 diagnósticos adicionales con inversión
compatible conservan incertidumbre sobre SC. B no identifica una referencia
legítima que el control haya descartado por exigir anterioridad estricta.

[Protocolo previo](nasdaq-m5-causal-structural-memory-independent-trigger-v1-protocol.md)
· [Detalle de 75 jornadas](nasdaq-m5-causal-structural-memory-independent-trigger-v1.ndjson)
· [Comparador aislado](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqM5CausalMemory.cs)
· [Reproducción](../../tests/integration/MoneyWay.IntegrationTests/NasdaqM5CausalMemoryDevelopmentTests.cs)

## Autoridad y alcance

La [regla humana](../strategies/nasdaq/strategy-specification.md) exige el
primer SC o IFVG tras una toma válida. La automatización del pivote, el
cruce observable como punto de partida y las cuatro configuraciones son
hipótesis de MoneyWay. La evidencia Development procede de US100 en MT5
OANDA Demo. El reloj +3 es el modelo retrospectivo de los controles,
con disponibilidad nominal al cierre. No acredita recepción contemporánea,
orden intravela ni elegibilidad canónica. La clasificación de H4 se conserva
como contexto, sin veto. Sin datos independientes ni observaciones nuevas.

El paquete de cada sesión, sus límites y la huella de sus originales se
vinculan mediante los inventarios del protocolo. Las siete observaciones
prospectivas quedan fuera de la población. Se mantienen las pruebas de
regresión con evidencia local, sin desplegar el experimento.

## Dónde se pierde información

1. La vía normal en `NasdaqCausalCrossingM5Binding` verifica H1, continuidad
   M1/M5, agregación, referencia y cruce. Al congelar el contexto antes
   del cruce, una sola M5 anterior disponible justo al inicio del intervalo
   M1 interrumpe la construcción de SC y de la secuencia que contiene IFVG.
   `NasdaqM5StructuralAvailabilityResearch` distingue esa pregunta de una
   evaluación posterior al cierre del ancla.
2. `NasdaqCrossingConfirmationFollowUp` pierde el contexto compartido.
   `NasdaqIntegratedCausalLifecycle` fija `StructuralAvailabilityUnavailable`
   en 48 claves de 39 fechas. En otras dos la M1 del cruce cierra con la
   confirmación M5. Hay prefijo estructural completo pero no se establece
   el orden. De ahí la diferencia entre 104 prefijos completos y 102
   transiciones estructurales en el embudo.
3. De las 102, ocho terminan con eventos materiales al mismo corte, cuatro
   por toma opuesta y dos por orden de objetivo irresuelto. Una permanece a
   la espera. Se conservan los 287 reemplazos registrados en 70 claves por
   el contrato de vigencia. Se mantiene la separación entre una detención
   documental y una invalidación estratégica confirmada.
4. Los primeros cierres compatibles son 87. Hay 56 claves con SC y 61 con
   IFVG, con 30 compartidas. El arbitraje por evento y referencia deja
   24 SC y 27 IFVG únicas. De las 36 pendientes, 30 presentan ambas clases,
   dos tienen referencias SC múltiples sin inversión y cuatro tienen
   varios orígenes IFVG sin SC. Ningún resultado posterior desempata.
5. `NasdaqIntegratedDownstream` conserva las dependencias e invalidaciones
   del disparador elegido, incluida la identidad de la zona invertida.
   Una inversión diagnóstica sin precedencia no se entrega a este recorrido.

## Comparación factorial por candidato

| Medida | A | B | D | BD |
|---|---:|---:|---:|---:|
| Cruces | 152 | 152 | 152 | 152 |
| Transición estructural | 102 | 102 | 102 | 102 |
| Claves con memoria explícita reutilizada | — | 49 | — | 49 |
| Claves antes excluidas recuperadas por memoria | — | 0 | — | 0 |
| SC en cierre compatible | 56 | 56 | 56 | 56 |
| IFVG en cierre compatible | 61 | 61 | 61 | 61 |
| Rama IFVG evaluada por separado | — | — | 152 | 152 |
| Inversiones adicionales documentadas en claves sin transición | — | — | 46 | 46 |
| De ellas, compatibles sin precedencia SC | — | — | 42 | 42 |
| Primer cierre compatible | 87 | 87 | 87 | 87 |
| Primer disparador único demostrado | 51 | 51 | 51 | 51 |
| Arbitraje pendiente en cierre compatible | 36 | 36 | 36 | 36 |
| Pérdidas de admisión frente al control | 0 | 0 | 0 | 0 |
| Nuevas posiciones | 0 | 0 | 0 | 0 |

La columna de memoria explícita distingue la instrumentación de B y BD.
La misma historia observable subyace a las cuatro configuraciones.
Se calcula una vez la trayectoria común y se verifica la equivalencia
antes de compartir los resultados. Cada clave contiene las cuatro decisiones.
Un cambio de identidad, origen admitido, resolución o elegibilidad hace
fallar la comparación. El experimento no generaliza la equivalencia a otra
población.

### B · Qué se puede conservar

Se reconstruyen las fuentes desde las 08:00 hasta la última M5 cerrada
y demostrablemente disponible antes de empezar la M1 de cruce. Se retienen
el propietario del extremo, precio, instante de formación, confirmación,
máximo de disponibilidad hasta confirmación y rotura estricta previa.
El conjunto registra el último cierre continuo verificable y el soporte
exigido por el ancla. Cada dependencia se localiza por paquete y apertura
nativa. Las propiedades temporales usan UTC. El identificador de vela
conserva los segundos originales del proveedor.

En 49 claves ya admitidas hay 174 referencias de variantes confirmadas
vigentes. Distintos detectores pueden describir el mismo extremo. En
17 claves se observan 56 variantes obsoletas por rotura previa. Esto
descarta esas referencias, sin cancelar automáticamente las demás.
No cambió la selección completa de ninguna trayectoria admitida.

Se reproduce el conjunto de 16 claves con 57 variantes confirmadas antes
del cruce dentro de las igualdades originales. La revisión anterior
encontró 15 claves con algún pivote que seguía sin rotura **al inspeccionar
también la última M5**. Cuatro variantes mostraron una rotura. En el
prefijo estrictamente anterior, las 57 quedan con vigencia desconocida
hasta la frontera. La confirmación antigua no demuestra que siguieran
vigentes. La igualdad de septiembre no aporta otro pivote ya confirmado.
Previous exige exactamente la vela anterior y Range toda la ventana,
incluidos los empates. No se usa una versión más antigua de esas familias.
El motor conserva los estados de las revisiones posteriores sin reasignar
el cruce inicial.

### D · Qué se puede evaluar por separado

`EvaluateM5ContextualSequenceUseCase` recibe el barrido verificado y una
lista vacía de comparaciones SC. El perfil `MiddleCloseConfirmation`
conserva la formación de tres velas, geometría, cierre opuesto estricto,
estado de inversión y procedencia. La inversión debe seguir vigente en su
corte. Se conserva el conjunto completo de orígenes de ese cierre.

En las rutas admitidas, la comprobación independiente se hace al corte
del primer cierre compatible o del último estado evaluado usando el ancla
del control. Se comprueba igualdad de orígenes en las 87 confirmaciones.
En las 48 igualdades el seguimiento documental avanza por cortes M5
hasta la primera inversión, colisión, cancelación o fin. Las revisiones
son condicionales porque una SC desconocida pudo haber terminado la ruta.
La validez de una SC ausente nunca se recupera retrospectivamente.

- 42 claves presentan inversión compatible sin orden SC demostrable.
  En 14 se conserva el ancla original y en 28 se observan revisiones.
  Son 49 vínculos a 43 orígenes distintos. Seis claves invierten al cierre
  del propio barrido y 36 después. En seis hay varias zonas.
- Dos igualdades tienen inversión y colisión material. Otras dos terminan
  sin inversión, una por toma opuesta y una por objetivo alcanzado.
- Los dos casos adicionales de orden M1/M5 incierto también contienen
  inversión. Así se explican las 46 claves documentadas fuera de las 102.
- En total hay inversión en 113 de los 152 cortes inspeccionados. Son
  las 61 confirmaciones con IFVG, seis inversiones en trayectorias ya
  detenidas por eventos materiales, oposición u objetivo, y las 46
  anteriores. En 39 cortes no se observa inversión. Ausencia en un corte
  no equivale a ausencia durante toda la sesión.

No sumar los 42 diagnósticos a los 36 arbitrajes pendientes como si
pertenecieran al mismo denominador. En los primeros falta una historia
completa de SC. En los segundos hay varios eventos conocidos al mismo cierre.

## Desgloses

Cada fila corresponde a una partición de las mismas claves. Pivote cuenta
claves con al menos una variante reutilizable. Rota indica alguna variante
obsoleta. Par indica ambas clases de disparador al primer cierre compatible.
Extra incluye colisiones y coincidencias con la M1 del cruce. Sin orden
es el subconjunto adicional con inversión compatible y SC sin demostrar.

| Grupo | Cruces | Estructura | Pivote | Rota | SC | IFVG | Par | Compatibles | Únicos | Pendientes | Extra | Sin orden |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Julio | 44 | 30 | 11 | 6 | 14 | 14 | 7 | 21 | 13 | 8 | 13 | 11 |
| Agosto | 46 | 33 | 13 | 9 | 19 | 21 | 9 | 31 | 22 | 9 | 12 | 11 |
| Septiembre | 16 | 15 | 10 | 0 | 8 | 11 | 6 | 13 | 5 | 8 | 1 | 1 |
| Octubre | 46 | 24 | 15 | 2 | 15 | 15 | 8 | 22 | 11 | 11 | 20 | 19 |
| BUY | 82 | 55 | 29 | 8 | 34 | 30 | 14 | 50 | 32 | 18 | 24 | 23 |
| SELL | 70 | 47 | 20 | 9 | 22 | 31 | 16 | 37 | 19 | 18 | 22 | 19 |
| Asia | 68 | 44 | 23 | 9 | 24 | 28 | 14 | 38 | 20 | 18 | 22 | 19 |
| Londres | 84 | 58 | 26 | 8 | 32 | 33 | 16 | 49 | 31 | 18 | 24 | 23 |

## Recorrido común y resultados

Los objetivos A y B corresponden a los brazos internos B y C de Integrated
V2. Las cifras emparejadas son objetivo A / objetivo B. En 72 sesiones se
observó al menos un cruce. Los días 20 de agosto, 7 y 17 de septiembre
permanecen en los denominadores. Los 51 primeros eventos únicos corresponden
a 36 sesiones. Un mismo movimiento puede vincular varias referencias.

| Grupo | FVG | Pullback | Realineación | Geometría |
|---|---:|---:|---:|---:|
| Julio | 6 | 6 | 1/1 | 0/0 |
| Agosto | 13 | 11 | 6/8 | 4/4 |
| Septiembre | 3 | 3 | 0/1 | 0/1 |
| Octubre | 8 | 6 | 4/4 | 4/4 |
| BUY | 21 | 19 | 6/9 | 5/6 |
| SELL | 9 | 7 | 5/5 | 3/3 |
| Asia | 12 | 11 | 5/6 | 3/3 |
| Londres | 18 | 15 | 6/8 | 5/6 |
| Total | 30 | 26 | 11/14 | 8/9 |

Desde reserva se cuentan fechas. Se comparte el resultado económico de
las cuatro configuraciones porque se reprodujeron el mismo conjunto de
claves resueltas, los estados terminales y la reserva consolidada en ambas
configuraciones de objetivos. Cero posiciones nuevas, reemplazadas o perdidas.

| Métrica por 75 fechas | Objetivo A | Objetivo B |
|---|---:|---:|
| Reservas / rechazos | 5/2 | 6/2 |
| Entradas / frecuencia | 3 / 4,00% | 4 / 5,33% |
| Ganadoras / perdedoras | 3/0 | 3/1 |
| Planas / incompletas | 0/0 | 0/0 |
| R bruto | +1,277466 | +0,277466 |
| Media / mediana R | 0,425822 / 0,290248 | 0,069366 / 0,225722 |
| Profit Factor | N/D | 1,277466 |
| Drawdown de cierres R | 0 | 1 |
| R por sesión | 0,017033 | 0,003700 |

Las dos reservas de agosto (13 y 24) mantienen `ConflictingSetupEvidence`.
En julio y agosto no hay cierres a los que asignar R. Octubre aporta tres
ganancias en ambas configuraciones. El 2 corresponde a LH SELL, el 7 a LL
BUY y el 29 a AL y LL BUY consolidadas en una sola posición. El 4 de
septiembre aporta una pérdida solo con el objetivo B. No se suman estos
resultados entre objetivos, políticas o procedencias de liquidez. No hay
estimación de neto, costes o riesgo intraposición. El factor sin pérdidas
carece de denominador. Esta muestra no acredita rentabilidad.

### Casos y frontera humana

- 3 de julio, AH SELL. El cruce está disponible a las 10:31 Bogotá. Existe
  memoria de pivote anterior y falta vigencia demostrable a las 10:30. Tres
  revisiones documentales después, la zona 29698,7–29704,5 se invierte a las
  11:15. La falta de SC inicial sigue sin resolver el orden.
- 6 de julio, LL BUY. Cruce observable a las 08:31 y tres orígenes IFVG en
  el cierre del barrido a las 08:35. No se elige uno por conveniencia.
- 14 de julio y 7 de agosto, AH SELL. El cruce y el cierre M5 comparten
  frontera a las 09:10 y 09:05, respectivamente. Conocer las inversiones
  no ordena esos dos eventos.
- 21 de julio, AH SELL. Dos referencias SC y dos zonas IFVG a las 08:35.
  Se conserva el arbitraje pendiente. La cantidad de afirmaciones no decide.
- 4 de septiembre, LL BUY. Tras una revisión, SC única a las 10:15. La
  continuación aparece a las 11:15, el pullback a las 11:16 y la realineación
  a las 11:21 con objetivo B. Entrada a las 11:22 y pérdida de 1 R. Es la
  regresión económica de septiembre y se preserva incluso fuera del límite
  auditado.

La ventana experimental sigue siendo [08:30,11:30). En [11:00,11:30)
no se inicia ningún cruce nuevo. Hay cinco cierres compatibles, de los
cuales cuatro son únicos (tres SC y una IFVG) y uno queda pendiente.
Además, cuatro de las 42 inversiones sin orden SC aparecen en este tramo.
En cada objetivo seis claves alcanzan FVG y cinco pullback en el tramo
tardío. Solo el objetivo B añade una realineación y una entrada en él.
Es un desglose temporal del mismo control, sin recalcular rutas con otro
corte.

## Decisión para V4

Conservar como diagnóstico la trazabilidad de formación, confirmación,
vigencia y fuentes y el cálculo independiente de inversiones. La rama
desconocida debe seguir diferenciada de una rama evaluada sin señal.
No promover una exclusión menos estricta, un nuevo pivote de respaldo o
una prioridad por IFVG. El estudio no autentica la secuencia M1/M5, no
resuelve la relevancia estratégica de las familias ni valida confirmaciones
simultáneas por su desenlace.

El siguiente contraste de mayor impacto es **FVG de continuación opcional
con M1 desde el primer disparador demostrado**. Los pasos 5 y 6 auditados
admiten ausencia limpia de FVG. El control retorna
`WaitingForContinuationFvg` antes de escanear M1 y ancla el escaneo a
la formación de esa zona. Entre las 51 claves resueltas hay 21 sin FVG
registrado. Quince terminan por invalidación del disparador, una por
objetivo alcanzado y cinco esperan FVG al corte. No pueden contarse como
21 operaciones recuperables. El contraste deberá mantener invalidaciones,
ventanas y datos faltantes, sin adelantar el soporte de una zona futura.
Esta línea queda sin implementar.

## Reproducción

El protocolo se congeló antes de calcular las alternativas. Las dos
evaluaciones coinciden en SHA-256 UTF-8 LF.

- Protocolo `c1d51d00e6dc811a15f48119febfd80c2803b22f55c5a189be45ea20467f0ee7`.
- Resultado `b7f8d736517dd4a82b5d0a2c66fea7da559275dcd17df005bfadff0dea483373`.

Usar las raíces externas y paquetes del [control de septiembre](nasdaq-extended-development-h4-policy-replication-v1.md).
Mantener `MONEYWAY_BINDING_DEVELOPMENT_ROOT` apuntando a la raíz de
evidencia. Dejar sin definir `MONEYWAY_M5_FACTORIAL_EXPORT`. Un valor de
`1` solo permite exportación inicial a un archivo inexistente.

```powershell
$env:DOTNET_PROCESSOR_COUNT='1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path
dotnet restore MoneyWay.sln --disable-parallel -m:1
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --filter "FullyQualifiedName~NasdaqM5CausalMemoryTests|FullyQualifiedName~NasdaqArbitrationResolutionTests|FullyQualifiedName~NasdaqCausalCandidateValidityTests|FullyQualifiedName~NasdaqSimultaneousConfirmationResearchTests|FullyQualifiedName~NasdaqCausalCrossingM5BindingTests|FullyQualifiedName~NasdaqIntegratedCausalLifecycleTests"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqH4PolicyComparisonTests --logger "console;verbosity=detailed"
dotnet test MoneyWay.sln --no-build -m:1 --tl:off
```

Tras la desinstalación de Visual Studio Community por el propietario,
se restauraron los nueve proyectos con el SDK independiente 10.0.302.
Se reprodujeron ambos controles sellados. La compilación secuencial dio
cero errores y advertencias. Pasaron 53 pruebas focalizadas. Se comprobaron
simetría, igualdad y demora de disponibilidad, rotura de pivote,
sustitución, toma opuesta, colisiones, arbitraje, huecos, duplicados y
estabilidad al retirar información futura. El control de regresión conserva
la comparación por día y por objetivo.

La regresión secuencial completa terminó con 5.029 aprobaciones, cero
fallos y 17 omisiones. Pasaron 228 pruebas de dominio, 3.528 de aplicación,
1.228 de integración y 45 de backtesting. Las 17 omitidas corresponden a
integración. Se cotejaron los 150 recorridos por objetivo, las 608 decisiones
y las 47 igualdades del inventario original. Los mínimos muestreados durante
el trabajo fueron 10,156 GiB de disco libre, 3.375 MiB de RAM disponible
y 9,47 GiB de margen de compromiso.
