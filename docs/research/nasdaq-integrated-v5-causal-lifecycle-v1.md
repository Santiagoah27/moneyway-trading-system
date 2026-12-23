# Nasdaq Integrated V5 · lifecycle causal experimental

**Motor candidato reproducido en Development.** TP-A y TP-B conservan las
mismas nueve aperturas y el riesgo inicial. En ocho operaciones resueltas
en ambos brazos, TP-B realiza +4,161058 R adicionales. El 25 de agosto
queda abierto al horizonte de TP-B y las dos ganancias del 2 y 7 de octubre
aportan 94,92 % de su saldo realizado. Se congelan ambas hipótesis.
Ninguna queda seleccionada como ganadora independiente.

[Manifiesto y matriz de trazabilidad](nasdaq-integrated-v5-causal-lifecycle-v1-manifest.md)
· [Sesiones y cronologías](nasdaq-integrated-v5-causal-lifecycle-v1.ndjson)
· [Funnel, métricas y pares](nasdaq-integrated-v5-causal-lifecycle-v1-metrics.json)
· [Paquete de congelación](nasdaq-integrated-v5-causal-lifecycle-v1-freeze.json).

## Motor y disponibilidad

`EXP-NQ-INTEGRATED-V5-CAUSAL-LIFECYCLE` contrato 1, `candidate`,
`human_validation_required`. El [orquestador](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqIntegratedV5.cs)
recibe mercado acotado, ventana, AsOfUtc, proyección canónica y, opcionalmente,
un subconjunto de la matriz. El límite mínimo para materializar el informe
es el cierre de adquisición. Se reproducen prefijos progresivos desde
preparación. No se ofrece un servicio incremental en vivo. El horizonte
del resultado puede extenderse más allá del corte de entradas.
Sin disco, red, reloj de pared o broker dentro del motor.

1. `NasdaqIntegratedV4.Replay` conserva el cursor multitemporal,
   StrategyReplayContext, evidencia estricta y las rutas de ambos objetivos.
   V5 captura los mismos prefijos. Obtiene las decisiones de las velas sin
   leer resultados previos. Los oráculos se cotejan en el adaptador de pruebas.
2. H4 contextual mantiene escenarios, linaje, contribuciones, roturas,
   oposiciones, soporte y cobertura. Un contexto indeterminado sigue
   indeterminado. Los 15 H1 de preparación y la malla M5/M1 son estrictos.
   La proyección requiere disponibilidad nominal al cierre y procedencia
   ligada al mismo paquete, día, instrumento y proveedor. Se mantiene
   la diferencia con observación prospectiva y con admisión canónica.
3. Extremos AH, AL, LH, LL, consumo y vigencia del objetivo contextual
   permanecen separados del TP final. El objetivo B se selecciona al
   cruce, el A usa la selección del control. La M1 de las 08:30 aún
   describe el intervalo anterior. Las penetraciones preexistentes no
   acreditan por sí mismas un cruce nuevo.
4. La memoria no reintroduce referencias con anterioridad insuficiente.
   Se conserva el primer evento único SC o IFVG, incluido su linaje.
   Una inversión independiente sin precedencia demostrada permanece
   documental. Los empates de cierre conservan `EqualCloseUnknownOrder`.
   La reasignación de ancla se coteja con cada revisión de la SC.
5. Se reconstruye el origen SC por clave, paquete y ancla. B1 usa el
   cierre adverso de M5 contra el extremo de la M5 decisiva. B2 usa
   penetración por extremo de M5 al cierre. El control retiene la
   invalidación sin definir. Los bloqueadores originales de V4 se conservan
   como evidencia de procedencia. El veto experimental se identifica en
   la configuración, trayectoria y decisión de apertura correspondientes.
6. FVG opcional con ancla en el trigger. Una ausencia limpia permite
   observar el pullback. Una inversión material, pérdida de contexto,
   consumo o colisión conserva su cancelación o incertidumbre. El primer
   intento sin protección alimenta el recorrido C de persistencia.
   `NasdaqProtectionTiming` corta ese recorrido en su primera oportunidad
   admitida o veto. P1 permite inicio antes de la protección cuando sigue
   siendo posterior o igual al primer intento. T1 permite disponibilidad
   conjunta a cierre, sin ordenar eventos intrabar. El SL-A usa
   `NasdaqActiveStructuralStop.Select`, BUY HL y SELL LH. Ninguna variante
   multiescala de la investigación contextual reemplaza ese selector.
7. `NasdaqTargetLifecycle` revalora en el prefijo de señal. TP-A usa el
   M5 inmediato y TP-B la extensión HH/LL con fallback congelado. Se
   reutilizan los comparadores de investigación sin seleccionar por
   resultados. Solo salen las políticas A y B. La política de sesión
   es independiente de las letras de salida. La salida original de V4,
   identificada internamente como B en el selector estructural anterior,
   corresponde al TP-A cercano en esta comparación.
8. Una reserva, con convergencia y veto de identidad. La apertura es
   un minuto posterior a la señal y se acredita al cierre de su M1. La
   comparación exige igualdad de reserva, identidad, apertura, sentido,
   SL y evidencia. Si cambian, se detiene la atribución. La salida usa
   el bracket estático, sin BE, parciales, trailing ni reapertura.
   Riesgo inicial fijo. Sin garantía de precio o latencia de broker.

## Funnel de la pareja principal

Cada ventana contiene las mismas 75 fechas y 152 claves, incluidas las
fechas sin operación. Los conteos de candidatos pueden compartir cruce,
estructura o reserva. Una abstención carece de resultado contrafactual
operable hasta demostrar todas las dependencias.

| Etapa o evidencia | Auditada 11:00 | Experimental 11:30 |
|---|---:|---:|
| Sesiones preparadas con cobertura estricta | 75 | 75 |
| Observaciones de excedencia previa en 67 fechas | 88 | 88 |
| Claves con cruce demostrado | 152 | 152 |
| H4 favorable / contrario / sin cobertura / pendiente humano | 25 / 36 / 31 / 60 | 25 / 36 / 31 / 60 |
| Prefijo de memoria verificado | 104 | 104 |
| Referencia estructural utilizable según V4 | 102 | 102 |
| Candidatos con reemplazo de ancla | 68 | 70 |
| Objetivo B seleccionado | 122 | 122 |
| SC presente, incluyendo simultaneidad | 59 | 63 |
| Alguna inversión observada por la rama independiente | 107 | 113 |
| Inversión sin orden frente a SC | 38 | 42 |
| Empate de cierre sin orden | 35 | 36 |
| Primer trigger único SC / IFVG | 21 / 26 | 24 / 27 |
| Continuación presente en ruta o espera | 2 | 2 |
| Pullback observado | 46 | 50 |
| Primeras realineaciones | 31 | 31 |
| Protección inicial disponible / espera | 11 / 20 | 11 / 20 |
| Persistencia con geometría / fallida / colisión | 6 / 13 / 1 | 6 / 13 / 1 |
| Geometrías | 17 | 17 |
| Reservas / conflictos de identidad | 13 / 4 | 13 / 4 |
| Aperturas / fechas sin apertura | 9 / 66 | 9 / 66 |
| Resueltas TP-A / TP-B | 9 / 8 | 9 / 8 |

El JSON separa unidad, etapa, número evaluado y estados no vacíos
`Passed`, `Failed`, `Waiting`, `NotApplicable`, `DataUnavailable` y
`HumanValidationRequired`. Evaluado excluye los no aplicables.
La presencia de cada componente se mide por separado. El conteo de SC
y el independiente de IFVG se superponen. H4 mide soporte direccional,
sin veto obligatorio. Las 47 identidades de
[igualdad estructural](nasdaq-structural-equality-audit-v1.md) continúan en
`StructuralAvailabilityUnavailable` dentro de los 48 casos del conjunto
ampliado. Las cuatro reservas con conflicto del 29 jul, 13 ago, 24 ago y
29 oct no dan lugar a una segunda reserva.

## Economía observada

Las dos ventanas coinciden en economía por configuración. Se mantienen
separadas por contrato. Las cifras siguientes corresponden a cada una
individualmente. El resultado por 75 fechas es la suma bruta realizada
dividida por la longitud del calendario. No imputa R a la posición censurada
ni constituye el estimando confirmatorio con faltantes. Acierto y media por
operación usan solo cierres. PF indefinido sin pérdidas. DD en R cerrado
desde cero. Cero BE y cero irresueltas en los cuatro brazos de la tabla.

| Medida | V4 sesión A | V4 sesión B | V5 TP-A | V5 TP-B |
|---|---:|---:|---:|---:|
| Operaciones | 4 | 5 | 9 | 9 |
| Frecuencia | 5,33 % | 6,67 % | 12 % | 12 % |
| Ganadoras / perdedoras / incompletas | 4/0/0 | 4/1/0 | 7/2/0 | 6/2/1 |
| Acierto | 100 % | 80 % | 77,78 % | 75 % |
| R realizado | 1,979031 | 0,979031 | 3,003433 | 6,698221 |
| Media por resuelta | 0,494758 | 0,195806 | 0,333715 | 0,837278 |
| R realizado / 75 | 0,026387 | 0,013054 | 0,040046 | 0,089310 |
| Mediana R | 0,421381 | 0,403035 | 0,417683 | 0,566607 |
| PF | N/D | 1,979031 | 2,501716 | 4,349110 |
| DD | 0 | 1 | 1 | 1 |
| Ganancia media R | 0,494758 | 0,494758 | 0,714776 | 1,449703 |
| Pérdida media R | N/D | −1 | −1 | −1 |
| RR previsto mediano | 0,331984 | 0,397606 | 0,606522 | 1,554152 |
| RR efectivo mediano | 0,421381 | 0,439726 | 0,466270 | 1,664783 |
| MAE media R | 0,171418 | 0,337135 | 0,469955 | 0,472953 |
| MFE media R | 0,494758 | 0,446654 | 0,629798 | 1,197517 |
| Minutos medios expuestos | 7,25 | 17,60 | 16,78 | 56,44 |

Excursiones y exposición incluyen la parte observable de las incompletas.
En el minuto de cierre, el cálculo conservador usa el recorrido acreditado
entre apertura y fill. La envolvente OHLC se mantiene separada en el ledger.

### Atribución sobre las dos ventanas

| Sesión | SC | Timing | n | TP-A bruto | TP-B bruto | Δ B−A en pares resueltos |
|---|---|---|---:|---:|---:|---:|
| B | B1 | P1-T1 | 9 | 3,003433 | 6,698221 | 4,161058 |
| B | B2 | P1-T1 | 9 | 3,003433 | 6,698221 | 4,161058 |
| B | Original | P1-T1 | 10 | 3,653875 | 7,348663 | 4,161058 |
| B | B1 | P0-T0 | 9 | 1,949555 | 4,424780 | 3,407777 |
| B | B1 | P1-T0 | 9 | 1,483273 | 4,424780 | 3,407777 |
| A | B1 | P1-T1 | 5 | 4,119480 | 8,042733 | 3,923253 |

El resultado del contraste de sesión A no cambia la configuración
predeclarada. La cogestión de fechas impide sumar brazos. Los datos por
celda conservan la precisión decimal completa.

### Posiciones y regresiones históricas

Fechas de 2026 y hora efectiva de apertura en Bogotá. La evidencia M1
está disponible al minuto siguiente. Se mantienen las cinco entradas V4
del objetivo B. Las cuatro entradas adicionales proceden de persistencia.

| Fecha | Hora | Lado / evento | Entrada | SL | TP-A / R | TP-B / R | Δ resuelto |
|---|---|---|---:|---:|---|---|---:|
| 22 jul | 09:43 | SELL SC | 29041,7 | 29102,6 | 28995,8 / −1 | 28803,4 / −1 | 0 |
| 11 ago | 09:48 | BUY IFVG | 29675,8 | 29643,0 | 29689,5 / 0,417683 | 29697,3 / 0,655488 | 0,237805 |
| 12 ago | 10:12 | SELL SC | 29776,3 | 29841,4 | 29752,3 / 0,368664 | 29745,2 / 0,477727 | 0,109063 |
| 25 ago | 09:53 | BUY SC | 29187,3 | 29136,9 | 29210,8 / 0,466270 | 29357,1 / incompleta | N/D |
| 31 ago | 09:56 | BUY SC | 29364,3 | 29335,9 | 29386,1 / 0,767606 | 29386,1 / 0,767606 | 0 |
| 18 sep | 10:01 | BUY SC | 29500,4 | 29447,3 | 29588,8 / −1 | 29588,8 / −1 | 0 |
| 02 oct | 09:52 | SELL SC | 30990,0 | 31049,3 | 30966,1 / 0,403035 | 30832,2 / 2,661046 | 2,258010 |
| 07 oct | 09:16 | BUY SC | 30994,4 | 30976,6 | 31032,5 / 2,140449 | 31060,2 / 3,696629 | 1,556180 |
| 21 oct | 08:58 | BUY SC | 29727,5 | 29654,5 | 29759,6 / 0,439726 | 29759,6 / 0,439726 | 0 |

- El 13 ago conserva conflicto AH/LH a las 10:26. El 25 ago la primera
  realineación sin SL ocurre a las 09:48, la señal protegida a las 09:52
  y el fill a las 09:53. En TP-B la censura a las 16:00 conserva R nulo.
- El 26 ago se observa soporte a las 09:30 y su inversión a las 09:50
  cancela las dos asociaciones. El 4 sep coinciden en la fecha un consumo
  local a las 09:21 y una invalidación SC en otra ruta a las 10:35 bajo
  B1. Tanto B1 como B2 impiden la reserva.
- El 7 oct el primer intento a las 08:57 carece de SL. A las 09:15
  coinciden disponibilidad de protección y realineación. La decisión al
  cierre no concede un fill en la vela anterior. La realineación del
  2 oct y los tres casos de igualdad de objetivos conservan sus resultados.

### Concentración, exclusiones y costes

| R bruto | V4 A | V4 B | V5 TP-A | V5 TP-B |
|---|---:|---:|---:|---:|
| Julio (21 fechas) | — | — | −1 | −1 |
| Agosto (21) | 1,136269 | 1,136269 | 2,020222 | 1,900820 |
| Septiembre (11) | — | −1 | −1 | −1 |
| Octubre (22) | 0,842761 | 0,842761 | 2,983211 | 6,797401 |
| BUY | 1,207332 | 0,207332 | 3,231734 | 4,559449 |
| SELL | 0,771699 | 0,771699 | −0,228301 | 2,138772 |
| SC | 1,979031 | 0,979031 | 2,585750 | 6,042733 |
| IFVG | — | — | 0,417683 | 0,655488 |
| LOO mínimo | 1,211425 | 0,211425 | 0,862983 | 3,001592 |
| LOO máximo | 1,979031 | 1,979031 | 4,003433 | 7,698221 |
| Sin 2 y 7 oct | 1,575995 | 0,575995 | 0,459948 | 0,340546 |
| Sensibilidad 0,05 R por cierre | 1,779031 | 0,729031 | 2,553433 | 6,298221 |
| Sensibilidad 0,10 R por cierre | 1,579031 | 0,479031 | 2,103433 | 5,898221 |

El guion significa ausencia de operaciones. LOO omite una fecha por vez.
El 2 y 7 de octubre generan +6,357675 R en TP-B. Sin ambas, a 0,10 R
hipotéticos por cierre, TP-B baja a −0,259454 R. El coste real y NetR
permanecen N/D. La sensibilidad no acredita fills, spread o deslizamiento.

## Reproducción y auditoría

[Pruebas de configuración](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqIntegratedV5Tests.cs),
[replay y contraste histórico](../../tests/integration/MoneyWay.IntegrationTests/NasdaqIntegratedV5DevelopmentTests.cs),
[cronología](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqV5Timeline.cs) y
[agregación](../../tests/integration/MoneyWay.IntegrationTests/NasdaqV5MetricsTests.cs).

La clave de cada fila es fecha, SHA-256 de paquete y ventana. `property`
remite a la sección homónima de la [traza V4](nasdaq-integrated-v4-causal-lifecycle-v1.ndjson)
reproducida íntegramente, incluidos niveles, contexto H4, linaje, memoria
y rutas. `preWindow` separa disponibilidad de primera observación en el
replay. Cada `series.label` identifica configuración. `arm` incluye
reserva, resultado, comparación y excursiones. Los campos `signals`,
`timing` y `timeline` son referencias SHA-256 locales a `tables` para
compartir estructuras idénticas. Usar serialización compacta de System.Text.Json
con los ajustes de la prueba. Las referencias nulas de V4 remiten al control
original. En cada transición, la identidad de configuración y paquete
se hereda del contenedor, la clave identifica candidato o sesión, y
`availableAtUtc` limita el conocimiento. Los eventos de una misma marca
se ordenan para presentación, sin precedencia económica intrabar. Los
bloqueadores del control original permanecen en evidencia. El estado
de reserva no autoriza una orden.

En métricas, `summary` usa la misma agregación que el control de calidad
de objetivos. Para cada política, `pairs.a` es TP-A y `pairs.b` es el
brazo de esa fila, incluida la comparación consigo mismo. La comparación
TP-B menos TP-A se lee en las filas de política B. `lost` y `gained` son
cambios de resolución. `economics.incomplete` agrupa todos los desenlaces
sin cierre, separados en `unfinished` y `ambiguous`.

.NET 10, `DOTNET_PROCESSOR_COUNT=1`, `DOTNET_CLI_USE_MSBUILD_SERVER=0`,
`MONEYWAY_BINDING_DEVELOPMENT_ROOT` en la raíz de los cinco paquetes
autorizados y `MONEYWAY_STUDY_PROTOCOL` en
[el inventario Development](nasdaq-integrated-development-v1.json).
Ejecutar en serie sin variables de exportación. La generación inicial
con `MONEYWAY_V5_EXPORT=1` utiliza creación exclusiva. La verificación
ordinaria recalcula y exige coincidencia exacta.

```powershell
dotnet restore MoneyWay.sln --disable-parallel -m:1 --tl:off -v:minimal
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false --tl:off -v:q
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~NasdaqIntegratedV5|FullyQualifiedName~NasdaqIntegratedV4|FullyQualifiedName~NasdaqScOrigin|FullyQualifiedName~NasdaqSetupPersistence|FullyQualifiedName~NasdaqProtectionTiming|FullyQualifiedName~NasdaqContextualStop|FullyQualifiedName~NasdaqTargetQuality|FullyQualifiedName~NasdaqStructuralBreakEven|FullyQualifiedName~NasdaqH4PolicyComparison|FullyQualifiedName~NasdaqH4ScenarioValidity|FullyQualifiedName~NasdaqH4CausalStructuralTurnMembership|FullyQualifiedName~NasdaqH4StructuralReferenceLineage|FullyQualifiedName~NasdaqOptionalContinuation|FullyQualifiedName~NasdaqM5CausalMemory|FullyQualifiedName~NasdaqStructuralEquality|FullyQualifiedName~NasdaqV4Economics|FullyQualifiedName~NasdaqActiveStructuralStop|FullyQualifiedName~NasdaqConvergentSetup"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~V5PrefixAndIsolation" --logger "console;verbosity=detailed"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~IntegratedV4Development" --logger "console;verbosity=detailed"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~TargetQualityDevelopmentComparison" --logger "console;verbosity=detailed"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~IntegratedV5Development" --logger "console;verbosity=detailed"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --tl:off --filter "FullyQualifiedName~IntegratedV5Development" --logger "console;verbosity=detailed"
dotnet test MoneyWay.sln --no-build -m:1 --tl:off
```

| Evidencia | SHA-256 UTF-8 LF |
|---|---|
| Manifiesto anterior a la comparación | `5e3ea5d19f6ec34903106f38cc0d020c4b0588104d27346ee978be869fb00c56` |
| Control V4 | `4382b622288a20f8ba59ab307a25898796ed929aaa56953d055b3e6619546eac` |
| Resultados y cronologías V5 | `dd9f3acad5060aa3bb4de15481de8fa143db01df6bde56e20c279af62abbc595` |
| Métricas V5 | `b9f1c1e400754330ab81703dd1cc1b664ca52eca4c809360172fd8d07ad09a3d` |

El paquete liga árbol base y hashes de todas las adiciones de código y
pruebas, dependencias, artefactos y contratos. El hash del propio paquete
se registra externamente para evitar autorreferencia. El binario de un
runner independiente todavía requiere acreditación separada.

El build final concluyó sin errores ni advertencias. Pasaron 144 pruebas
unitarias focalizadas y la integración de aislamiento. El 25 ago y el 7 oct
se reprodujeron en ambos órdenes, con la matriz invertida y el par aislado.
Se compararon inventarios con y sin sufijo al mismo corte y los eventos
anteriores al cierre con el replay extendido. Se rechazaron malla truncada,
fecha ajena y corte prematuro. La comprobación metamórfica es muestral.
El contraste de controles es exhaustivo para las 75 fechas.
Las dos reproducciones finales coinciden byte a byte. La segunda versión
de la cronología especifica el soporte FVG, separa vetos de procedencia
y fecha los conflictos de identidad al reservar. Las 2.100 filas y todas
las métricas económicas se cotejaron con la primera versión sin cambios
fuera de las referencias de cronología y su digest. Una lectura adicional
verificó 3.648 asociaciones candidato/configuración V5 y 52.796 transiciones,
incluidas las de sesión. Son réplicas relacionadas sobre 152 claves.

Regresión completa en serie con 5.128 aprobadas (228 dominio, 3.609
aplicación, 1.246 integración y 45 backtesting), cero fallos y 17 omisiones
preexistentes por material local, PostgreSQL de pruebas o exportación
optativa. Las pruebas nuevas se ejecutaron. En 201 muestras de validación,
mínimos de 25,310 GiB libres, 3.365 MiB de RAM disponible y 9,347 GiB de
margen de compromiso.

## Handoff · Nasdaq Integrated V5 Independent Economic Evaluation

**Motor congelado y reproducible. Acceso e inferencia independientes
pendientes.** No hay evidencia fuera de muestra. No repetir la selección
sobre las 75 sesiones ni utilizar diciembre para calibrar el candidato.

1. Revisar y aceptar por separado la propuesta de
   [ADR 0033](../decisions/0033-propose-isolated-nasdaq-independent-evaluation.md).
   El [protocolo V4](nasdaq-integrated-v4-independent-economics-v1-protocol.md)
   es antecedente metodológico. El runner V4 admite solo Development.
   Su rechazo previo a la lectura debe seguir vigente. El protocolo y la
   autorización V4 no permiten abrir una población para V5.
2. Calificar primero metadatos bajo custodia independiente y autorización
   expresa. H-RETRO-04 propone 1.043 días laborables de 2022–2025 con
   prefijo nativo desde 27 dic 2021 y fin exclusivo 1 ene 2026 08:00.
   Sigue sin calificar. Verificar retención, huecos, cierres documentados,
   duplicados, sincronía, proveedor, clase de cuenta, instrumentos,
   rangos nativos y proyectados con calentamiento, exposición humana
   y accesos externos. Desconocimiento de exposición bloquea calificación.
   Sin sustitución de fechas, resultados parciales ni incorporación de
   Validation o HeldOut.
3. Reutilizar del [adaptador V4](../../src/backend/MoneyWay.Worker/NasdaqV4EconomicRunner.cs)
   validación de identidad, mallas, conversión nominal una vez, horizonte
   y separación del lector. Adaptar inventario de autorización, sellos,
   invocación V5, identificadores de los dos TP, ledger y comparación
   por posición. Antes de abrir exigir lector aislado revisado con
   registro externo de confianza, inventario, protocolo, binario y
   transcripción fijados por hash, aprobación de alcance y liberación
   única de propietario y custodio. Registrar exposición antes de lectura
   y divulgar el informe completo atómicamente. El motor no recibe las
   etiquetas de resultados de los controles.
4. Reutilizar [métricas e inferencia](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqV4Economics.cs)
   con calendario de mercado, cobertura y causas de censura. Mantener
   abstención observable a cero por sesión, cierre acreditado fuera del
   denominador de mercado e incompletas sin retorno imputado. Preservar
   niveles de confianza separados para SC experimental y pendientes
   humanos. Predeclarar estimandos y familia de multiplicidad para el
   par auditado y su diferencia antes de acceder. La ventana extendida
   no rescata el resultado. El protocolo previo contemplaba 95 % de
   cobertura, 90 % de resolución, 60 cierres, 30 bloques de cinco con
   cierres, potencia de planificación 80 %, bootstrap móvil 5/10 con
   49.999 réplicas comunes y corrección por dos hipótesis. Recalificar
   potencia, dependencia, censura y multiplicidad para V5. Los pisos
   por sí solos no autorizan conclusiones.
5. Estimar costes con evidencia contemporánea verificable de bid/ask,
   spread, comisión, deslizamiento, horarios y especificaciones del
   instrumento. Mantener separados sensibilidad y neto. Ante un defecto
   material, conservar corrida, identidades, causa y exposición antes de
   cualquier decisión humana de repetición.

### Frontera para una futura Demo 1.1

La separación actual comprende mercado y proyección, contexto y estrategia,
estado de sesión y reserva, posición hipotética, bracket fijo, simulación
y diagnóstico. El ledger de investigación es un artefacto de pruebas.
No se escribe en el ledger operativo. Una Demo futura necesitará un
adaptador de recibos con disponibilidad real y recuperación por identidad,
estado incremental con persistencia idempotente y conciliación de la
reserva y posición, simulación y costes bajo su propio contrato, y un
publicador de solo lectura hacia API/UI con versión y hashes. Exigir antes
validación independiente y decisión humana. No se ha desplegado, conectado
al broker ni alterado la UI, la Demo 1.0 o versiones ACTIVE.
