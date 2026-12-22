# Nasdaq · identidad causal de setups convergentes y reserva V1

**Una equivalencia defendible de tres.** El 29 de octubre LL y AL sustentan
una sola oportunidad experimental BUY con dos procedencias elegibles. La
consolidación añade una apertura modelada por +0,161197 R bruto tanto en V2
como en V3. Es la misma observación económica. El 13 y 24 de agosto siguen
bloqueados. Ninguno de los tres casos demuestra dos oportunidades estratégicas
independientes. No hay muestra suficiente para inferir rentabilidad.

`EXP-NQ-CAUSAL-CONVERGENT-SETUP-IDENTITY-RESERVATION-V1` · `candidate` ·
US100 Development · 21 diciembre 2026 · base dev
`9fd0670333c489562cc8e634fe4d42770876810f`.

[Protocolo predeclarado](nasdaq-causal-convergent-setup-identity-reservation-v1-protocol.md) ·
[Resultados por sesión y grupo](nasdaq-causal-convergent-setup-identity-reservation-v1.ndjson) ·
[Motor aislado](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqConvergentSetupReservation.cs) ·
[Control V2](nasdaq-integrated-development-v2.md) ·
[Control V3](nasdaq-integrated-v3-causal-comparison-v1.md).

## Auditoría del contrato

La [especificación auditada §6.2](../strategies/nasdaq/strategy-specification.md)
establece que antes de la confirmación una extensión relevante del mismo lado
mantiene un único setup pendiente y puede sustituir la referencia M5. Dos
extremos conservan sus identidades. Una vela que demuestra dos penetraciones
no fija su orden intravela. La toma opuesta invalidante y el contacto del
objetivo impiden la reactivación. La selección algorítmica de relevancia y
la equivalencia de rutas de este estudio no están confirmadas por el mentor.

- [Cruce](nasdaq-observable-liquidity-crossing-v1.md) e
  [Integrated V1](nasdaq-integrated-causal-experimental-lifecycle-v1.md)
  asignan `fecha/categoría/evidencia M1` al primer cruce demostrado de cada
  referencia. Una observación anterior de orden incierto permanece registrada.
  El número de intervalos demostrados tampoco identifica operaciones.
- [Vigencia y anclas](nasdaq-causal-candidate-validity-anchor-replacement-v1.md)
  controla extensiones, reemplazos y eventos simultáneos.
  `NasdaqSimultaneousConfirmationResearch` separa el ID físico de mercado y
  la referencia de la afirmación. [Downstream](nasdaq-integrated-causal-downstream-fvg-m1-v1.md)
  conserva la zona IFVG y su invalidación, FVG de continuación, intentos y
  realineación. Solo la primera señal documental completa entra en
  [geometría](nasdaq-integrated-causal-entry-structural-protection-v1.md).
- [V2](nasdaq-integrated-development-v2-protocol.md) conserva dos políticas
  de objetivo de sesión. La A se establece al disponer del ancla y la B al
  cruce. Ambas usan TP B y SL A. Se mantiene la detección original de contacto,
  incluida la espera posterior a la señal. Objetivo de sesión y TP estructural
  tienen contratos diferentes.
- [V3](nasdaq-integrated-v3-causal-comparison-v1-protocol.md) congela la
  decisión de F en el primer cruce observable, con veto de alternativa opuesta.
  Ninguna ruta excluida vuelve a entrar. V2 mantiene la lectura diagnóstica.
  El análisis de convergencia exige además cobertura para probar equivalencia.
- [Resultado V1](nasdaq-integrated-causal-trade-outcome-v1.md) agrupa las
  geometrías por lado y hora de cierre de señal. `SessionReservation` consume
  la primera disponibilidad en la ventana, incluso si el intento se rechaza.
  Con varios grupos en el mismo instante se mantiene el conflicto entre
  setups. Con un grupo compara geometría, pivote activo, ID técnico del
  candidato y referencias TP. En los tres días coinciden todos salvo el ID
  del candidato. Ese predicado explica `ConflictingSetupEvidence` en los tres.
  Es conservador y no resuelve por sí mismo la identidad estratégica.

### A, B y C del estudio

En cada una de las cuatro combinaciones de versión y objetivo se evalúan
tres ramas. Los nombres B y C del archivo histórico V2 corresponden a sesión
A y sesión B respectivamente. `filtered=false` representa V2 y `true` V3.

1. **A** reproduce el motor congelado y sus reservas. Se fijan los dos archivos
   previos. El cursor canónico y la proyección autorizada cargan las mismas
   series H1, M5, M1 y H4 de Development. Se verifican las puertas, claves,
   terminales, geometrías y resultados contra las trazas históricas.
2. **B** añade un registro de procedencias y recalcula la decisión original
   con todas las entradas observables, incluidas las rechazadas. Coinciden
   exactamente reserva, razón y desenlace de A y B en **256 de 256**
   combinaciones de día y configuración. Las etapas previas se comparten.
3. **C** solo proyecta una oportunidad cuando la equivalencia está demostrada
   al corte. No se altera la cronología de mercado ni la decisión anterior
   de cada candidato. Se exige reproducir el rechazo original al mismo
   instante con el prefijo de entradas, sin observaciones de ejecución
   posteriores. Se proyecta la primera procedencia ordenada por disponibilidad
   e identidad al simulador legado. Los empates de toma impiden consolidar.
   Se comprueba que la reserva y sus identificadores sigan siendo los mismos.
   Las demás procedencias permanecen en el grupo. No se concede reentrada.

La única variable experimental es la identidad en la reserva. Se mantienen
las mismas 64 sesiones, 136 claves, 210 prefijos diarios, 209 pasos, cortes
originales y ventana experimental [08:30,11:30) Bogotá. Se conserva la
frontera humana de las 11:00. El reloj UTC+3 y la visibilidad al cierre
son hipótesis retrospectivas. No autentican recepción ni cotización.
ADR 0027–0030 permiten este contraste aislado. Los bloqueos de validación
humana, validez general del candidato, autenticación temporal y precio
ejecutable permanecen en la traza. La elegibilidad que se prueba aquí es
exclusivamente la de una simulación documental bajo el brazo correspondiente.
Nunca se deduce elegibilidad estratégica de la geometría.

## Identidad y seguridad causal

| Objeto | Evidencia preservada |
|---|---|
| Procedencia | ID técnico, categoría, referencia contextual H1, nivel, ID y apertura de la M1 de toma, primera disponibilidad, intervalos, estado H4 y bloqueos individuales |
| Ancla | M5 inicial, cada reemplazo, extremo activo, congelación y huella de referencias estructurales |
| Disparador | Evento de mercado, clave de zona IFVG, cierre confirmado, dirección y vigencia. SC sin invalidación definida no habilita consolidación |
| Continuación | Identidad y formación del FVG confirmante, estados sucesivos, zona origen, inversiones y cobertura |
| Retroceso y realineación | Identidad del intento que realinea, inicio, señal M1, hora y evidencia disponible |
| Objetivos | Conjunto ordenado de IDs del objetivo, precio y selección por procedencia, ausencia de contacto, pivote SL e IDs de TP intactos |
| Oportunidad | SHA-256 de la identidad común, incluida configuración, paquete, geometría y huella de la continuidad causal |
| Reserva | SHA-256 del candidato experimental, instante, uso o ausencia de filtro, oportunidad y todos los candidatos ordenados |

`Identify` utiliza solo la entrada acotada a la señal, sin leer el resultado ni
el contacto futuro de la ruta completa. El origen y el historial M5 se comparan
por evidencia exacta. Se exige continuidad desde el cruce por M1 cerradas y
disponibles, además de las verificaciones M1/M5 de V2. Se comprueban todas las
referencias opuestas, inversiones, invalidaciones, orden y cobertura. El contacto
con el objetivo desde su selección es inclusivo, incluso por mecha. Cada origen
demuestra su propio tramo. La unión cubre desde la selección más temprana. El
precio común sin fuente y vigencia comunes sería insuficiente.

Todos los competidores del primer instante deben cumplir el contrato. Una
diferencia de dirección, ancla material, evento, continuidad, objetivo o
protección impide la equivalencia. La falta de orden, cobertura o elegibilidad
mantiene el rechazo. Otros tipos de conflicto conservan su razón histórica.
No se selecciona un subconjunto favorable. Los IDs de oportunidad y reserva
quedan nulos sin prueba. El cálculo no recibe el rendimiento para seleccionar
miembros. Una reserva previa rechazada sigue consumiendo el único intento.


## Reconstrucción de las tres reservas

Horas de Bogotá en 2026. Las velas que identifican una zona, pivote o ancla
se nombran por su apertura. La hora de confirmación corresponde a evidencia
cerrada. AH y AL son máximo y mínimo asiáticos. LH y LL son máximo y mínimo
londinenses. El NDJSON conserva las identidades completas en UTC. En la tabla
se abrevia el hash del objetivo de sesión. Las horas de selección siguen el
orden de las referencias indicadas. Las políticas de sesión A y B son
independientes de las ramas de comparación A, B y C.

| Fecha | Procedencias y primera disponibilidad | Objetivo y fuente | Selección sesión A | Selección sesión B |
|---|---|---|---|---|
| 13 ago | LH 29809,6 M1/1786638660 08:32 · AH 29838,6 M1/1786638840 08:35 | 29728,1 `d0308234` | 08:35 ambas | 08:32 y 08:35 |
| 24 ago | AL 29058,5 y LL 29050,2 M1/1787589060 08:32 ambas | 29216,5 `47d45bb5` | 08:35 ambas | 08:32 ambas |
| 29 oct | LL 29420,0 M1/1793291460 08:32 · AL 29350,7 M1/1793291580 08:34 | 29602,4 `7e7a1986` | 08:35 ambas | 08:32 y 08:34 |

En los seis recorridos de V2 se observa `NoEstablishedInvalidation`.
El objetivo permanece vigente desde cada selección hasta la señal. Tampoco
hay evidencia invalidante por toma opuesta, pérdida de la zona IFVG o inversión
del FVG de continuación en el corte. Las referencias del TP siguen intactas.
La ausencia de estas invalidaciones no resuelve por sí sola la secuencia de
las tomas. El pivote del stop y la referencia del TP figuran por separado.

| Fecha | Sentido | Señal M1 y cierre | Precio | SL y pivote | TP y referencia |
|---|---|---|---:|---|---|
| 13 ago | SELL | M1/1786646160 10:37 | 30056,2 | 30146,1 máximo 10:00 | 29778,8 mínimo 08:30 |
| 24 ago | BUY | M1/1787594940 10:10 | 28993,3 | 28886,8 mínimo 09:10 | 29042,9 máximo 09:50 |
| 29 oct | BUY | M1/1793295120 09:33 | 29466,4 | 29364,6 mínimo 09:10 | 29484,9 máximo 09:15 |

### 13 de agosto · orden anterior sin resolver

El ancla común M5 de 08:30 se reemplaza doce veces, cada cinco minutos
desde 08:35 hasta 09:15 y luego a las 09:25, 09:30 y 09:35. Se congela
a las 09:40. Ambas rutas invierten la misma zona alcista de 09:25 con IFVG
bajista confirmado a las 09:45. El FVG bajista de 10:20 se completa a
las 10:35. El retroceso comienza a las 10:35 y se observa a las 10:36.
La realineación llega a las 10:37.

LH conserva dos intervalos de cruce y `PriorOrderingUnresolved`. AH tiene
uno y carece de ese veto. Aun con tomas demostradas en minutos distintos,
la primera disponibilidad conocida de LH no resuelve la observación previa.
A las 10:37 la continuidad del mismo setup pendiente sigue sin demostrarse.
V2 A/B/C conservan `ConflictingSetupEvidence` por incertidumbre. En V3 ambos
candidatos son `Contrary` al cruce y quedan fuera antes de llegar a reserva.

### 24 de agosto · una vela, dos extremos

Las dos tomas visibles a las 08:32 comparten la misma M1. AL registra cuatro
intervalos y LL cinco. Las dos rutas sustituyen el ancla M5 de 08:30 cuatro
veces hasta 08:50 y la congelan a las 08:55. La zona bajista de 08:55 produce
IFVG alcista a las 09:25. El FVG alcista de 09:25 queda formado a las 09:40.
El primer retroceso se observa a las 09:43. El intento que realinea comienza
a las 10:07 y la señal queda cerrada a las 10:10.

En ese instante coinciden las dos geometrías, pero OHLC no demuestra el
orden de extensión intravela. Falta además cobertura H4 para ambos orígenes.
`SweepOrderUnresolved` e `InsufficientCoverage` bastan cada uno para mantener
el conflicto en V2 C, con igual rechazo en A/B. V3 excluye ambos por
`MissingCoverage`. No se infiere qué hubiese ocurrido abriendo una posición.

### 29 de octubre · una oportunidad con dos procedencias

LL precede a AL. La toma de un nivel estrictamente inferior ocurre antes de
la confirmación. Sus cinco y ocho intervalos pertenecen a las referencias
originales. Ambas rutas sustituyen el ancla M5 de 08:30 por 08:35 y la
congelan a las 08:40. La zona bajista de 08:25 produce el mismo IFVG alcista
a las 09:05. El FVG de 09:10 se completa a las 09:25. El primer retroceso
es observable a las 09:26 y el intento que realinea comienza a las 09:27.
Ambos candidatos pasan F por separado en V3. El tramo adicional de la
política de sesión B desde 08:32 hasta 08:34 queda cubierto sin contacto
con el objetivo. Se prueba la misma vigencia bajo ambas políticas.

A las **09:33** (14:33 UTC) se puede establecer por primera vez la identidad
completa. Un tick antes falta la señal cerrada. En V2 y V3 A/B rechazan por
ID técnico distinto. C sustituye esa restricción por una sola reserva causal
con dos miembros. La divergencia precede al resultado. La ejecución modelada
es BUY 29468,2 a las 09:34. La M1 cerrada a las 09:35 demuestra la apertura
y el contacto exclusivo del TP en 29484,9 (`TargetOnlyInMinute`). Con riesgo
103,6 y recompensa 16,7 resulta **+0,161197 R**. En la señal la relación
geométrica era 18,5 / 101,8 = 0,181729. El resultado usa la apertura posterior.

## Resultados emparejados

64 sesiones con cobertura estricta H1/M5/M1, 63 con cruce demostrado (excepto
el 20 de agosto), 51 con cobertura H4. Los conteos previos a la reserva son
de candidatos. Cada columna aplica por igual a A, B y C hasta geometría.

| Etapa | V2 sesión A | V2 sesión B | V3 sesión A | V3 sesión B |
|---|---:|---:|---:|---:|
| Cruces | 136 | 136 | 136 | 136 |
| Tras H4 | 136 | 136 | 25 | 25 |
| Estructura M5 | 87 | 87 | 20 | 20 |
| Confirmación | 74 | 74 | 17 | 17 |
| Arbitraje resuelto | 46 | 46 | 12 | 12 |
| FVG | 27 | 27 | 4 | 4 |
| Retroceso | 23 | 23 | 4 | 4 |
| Realineación | 11 | 13 | 2 | 2 |
| Geometría | 8 | 8 | 2 | 2 |
| Grupos potenciales vistos en B | 3 | 3 | 1 | 1 |
| Equivalentes / contradictorios / irresueltos | 1 / 0 / 2 | 1 / 0 / 2 | 1 / 0 / 0 | 1 / 0 / 0 |
| Reservas A/B → C | 5 → 5 | 5 → 5 | 1 → 1 | 1 → 1 |
| Consolidadas en C | 1 | 1 | 1 | 1 |
| Rechazos A/B → C | 3 → 2 | 3 → 2 | 1 → 0 | 1 → 0 |
| Aperturas A/B → C | 2 → 3 | 2 → 3 | 0 → 1 | 0 → 1 |
| Días con cambio A frente a C | 1 | 1 | 1 | 1 |

Las cuatro configuraciones contienen ocho observaciones de grupo, cada una
con dos procedencias. Cuatro son irresueltas y cuatro representan la misma
oportunidad del 29 de octubre. En cada configuración se evita proyectar una
segunda ruta de ejecución en C. Se observaron cero aperturas duplicadas en
las tres ramas. El control ya rechazaba el grupo completo, por lo que no
se atribuye al cambio la eliminación de un doble trade histórico.
`supportingPathCount=1` cuenta la proyección al simulador. El registro de
procedencias es `group.members`. La reserva conserva hora y clave de primera
señal incluso en los cuatro cambios de decisión.

## Economía del simulador

Resultados por política de objetivo. Las dos políticas dan las mismas
operaciones y desenlaces. Una fecha sin apertura queda sin R individual.
La media por sesión divide el total observado por las 64 fechas de exposición.

| Métrica | V2 A/B | V2 C | V3 A/B | V3 C |
|---|---:|---:|---:|---:|
| Operaciones resueltas | 2 | 3 | 0 | 1 |
| Ganadoras | 2 | 3 | 0 | 1 |
| Perdedoras / planas / incompletas | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 |
| Sesiones sin entrada | 62 | 61 | 64 | 63 |
| Frecuencia | 3,125 % | 4,6875 % | 0 % | 1,5625 % |
| R bruto | +1,116269 | +1,277466 | N/D | +0,161197 |
| Esperanza muestral por cierre (R) | +0,558134 | +0,425822 | N/D | +0,161197 |
| Mediana (R) | +0,558134 | +0,290248 | N/D | +0,161197 |
| R bruto por sesión | +0,017442 | +0,019960 | N/D | +0,002519 |
| Acierto | 100 % | 100 % | N/D | 100 % |
| Drawdown máximo de cierres (R) | 0 | 0 | N/D | 0 |
| Profit factor y R neto | N/D | N/D | N/D | N/D |

Sin pérdidas no se estima el factor de beneficio. Faltan costes, spread,
deslizamiento y precio ejecutable. El drawdown solo recoge cierres modelados.
El incremento de frecuencia es **1,5625 puntos porcentuales** en ambos casos.
V2 conserva ambas ganancias y añade +0,161197 R. La nueva entrada tiene
menor rendimiento que las dos originales. V3 obtiene su primer cierre.
Su control carece de R comparable y la contribución nueva es +0,161197 R.

| Mes y sesiones | V2 A/B → C | V3 A/B → C |
|---|---|---|
| Julio · 21 | 0 → 0 aperturas, R N/D | 0 → 0 aperturas, R N/D |
| Agosto · 21 | 0 → 0 aperturas, R N/D | 0 → 0 aperturas, R N/D |
| Octubre · 22 | 2 → 3 aperturas, 9,09 % → 13,64 %, +1,116269 → +1,277466 R | 0 → 1 apertura, 0 % → 4,55 %, N/D → +0,161197 R |

| Fecha | V2 A/B | V2 C | V3 A/B | V3 C |
|---|---:|---:|---|---|
| 2 oct · SELL 10:04 a 30920,1 · TP visible 10:09 | +0,290248 | +0,290248 | F indeterminado | Igual |
| 7 oct · BUY 09:33 a 31042,7 · TP visible 10:36 | +0,826021 | +0,826021 | Alternativa opuesta | Igual |
| 29 oct · BUY 09:34 a 29468,2 · TP visible 09:35 | Conflicto | +0,161197 | Conflicto | +0,161197 |

Los otros 61 días quedan sin apertura en las cuatro configuraciones.
El NDJSON identifica para cada fecha el paquete y horizonte. `runs` contiene
`arm`, `filtered`, claves y embudo, el grupo si procede, primer instante de
divergencia, igualdad A/B, decisiones `ab` y `c` y comparación `pair`. La última
línea resume los resultados mensuales y totales. Cruzar día, brazo y clave
con los controles enlazados para rastrear las rutas excluidas.

## Interpretación y decisión

- **Técnica.** Se demuestra una restricción artificial en un caso dentro del
  contrato experimental. Dos siguen sin prueba suficiente. Ninguno demuestra
  una contradicción material entre oportunidades ni dos setups independientes.
  Las pruebas de conflicto material se realizan también con controles sintéticos.
- **Económica.** Evidencia insuficiente. Solo hay una nueva observación
  económica y las tres ganancias se concentran en octubre. Los dos cierres
  conservados en V2 siguen dependiendo de SC sin vigencia resuelta. Una mayor
  frecuencia y un bruto acumulado superior no establecen una mejora general.
- **Estratégica.** Sin promoción. En V2 el mayor recorte absoluto anterior a
  geometría es la estructura M5 (49 de 136, 47 sin disponibilidad y dos sin
  orden). En V3 F excluye 111 de 136 (81,62 %), con 36 contrarios, 31
  indeterminados, 27 sin cobertura, 12 conflictos y cinco alternativas
  opuestas. Solo 25 candidatos en 16 fechas siguen. Entre los 12 que
  resuelven arbitraje, seis pierden contexto y dos esperan antes de FVG.
  F excluye las dos ganancias originales sin evitar pérdidas observadas en
  esta muestra. No demuestra que el filtro carezca de valor fuera de ella.

**Única implementación siguiente propuesta.** Comparador integrado emparejado
sobre otra población Development disjunta, predeclarada y autorizada. Mantener
la consolidación fija y contrastar el mismo H4 como diagnóstico frente a veto
obligatorio, contando por separado exclusiones por cobertura, oportunidades
retenidas y eliminadas y pérdidas evitadas. Sin redefinir H4, abrir el holdout
ni reutilizar los desenlaces de diciembre.

## Validación y reproducción

| Artefacto | SHA-256 UTF-8 LF |
|---|---|
| Inventario Development V1 | `80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38` |
| V2 congelado | `31bb3ae05e22e46854d6422c734e65d42438ac1f673ce5a7a3e9101aa9a20c79` |
| V3 congelado | `b59e5a8c904cad97a1223e979405882f262e36ae5571b62530124e10743bc267` |
| Protocolo de convergencia | `c37e0e4e279da7f6fb3d036c3fb43d0664a1e9d8f316a40c844241b34e95c9c5` |
| Comparación de convergencia, 196586 bytes | `e606bef7db258a4fbd64007667d0c16fdf701ce5ea34a773fc6951bdb9c3e782` |

Desde la raíz en PowerShell, con observación cerrada y guardas comprobadas
antes y después de cada paso. Detener ante un error. La exportación inicial
usó `MONEYWAY_RESERVATION_EXPORT=1` con creación exclusiva. Dejarla sin definir
para reproducir en memoria y comparar contra el archivo existente. Ejecutar
dos veces el filtro de integración para repetir el contraste.

```powershell
$env:DOTNET_PROCESSOR_COUNT='1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT='C:/MoneyWay/session'
$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path
dotnet restore MoneyWay.sln --disable-parallel -m:1 -v:q
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false -v:q
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --filter "FullyQualifiedName~NasdaqConvergentSetupReservationTests"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqConvergentSetupReservationTests --logger "console;verbosity=detailed"
dotnet test MoneyWay.sln --no-build -m:1
```

La primera compilación detectó problemas de visibilidad entre proyectos y un
diagnóstico xUnit2031. Se corrigieron antes de medir resultados. El punto de
entrada toma la comparación completa para evitar que se le entregue una
selección de candidatos. La compilación corregida y la recompilación de
integración tras añadir controles negativos terminaron sin errores ni avisos.

Las siete [pruebas unitarias](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqConvergentSetupReservationTests.cs)
cubren de dos a cuatro procedencias, orden inverso, objetivos escalonados,
dirección y dependencias distintas, incertidumbre, duplicación, exclusión
y consumo del primer intento. La [prueba de integración](../../tests/integration/MoneyWay.IntegrationTests/NasdaqConvergentSetupReservationTests.cs)
reproduce las tres fechas y los controles completos. Compara el prefijo en
el instante de reserva sin datos posteriores de ejecución, el corte un tick
antes, la permutación de rutas y la decisión al horizonte. Al alterar un solo
origen se verificaron vetos por objetivo consumido, invalidación, evidencia
tardía, falta de elegibilidad, cobertura y H4 contrario en V3.

Dos ejecuciones focalizadas dieron idéntico SHA-256. Una lectura adicional
contrastó 256 decisiones, 16 procedencias y los ocho grupos contra los
artefactos previos y recalculó R de la apertura nueva a partir de precios.

La regresión de solución terminó con 5005 aprobadas (228 dominio, 3509
aplicación, 1223 integración, 45 backtesting), cero fallos y 17 omisiones
condicionadas (13 de evidencia histórica local, tres de PostgreSQL aislado y
una exportación opcional V1). Sin cambios en las regresiones de diciembre,
los controles congelados ni los estudios H4. Se conservó el replay externo
sin validar con SHA-256
`b1bef3ef07bff61ae8f8c44c009ebbe462aaa6b5e97f8560482382868e31086f`.
No se accedió al holdout.

## Recursos y separación operacional

| Momento | Disco libre GiB | RAM disponible MiB | Margen de compromiso GiB |
|---|---:|---:|---:|
| Preflight | 10,819 | 5276 | 11,995 |
| Antes de restore | 10,827 | 5392 | 12,194 |
| Después de restore | 10,827 | 5368 | 12,185 |
| Antes de compilación de solución corregida | 10,823 | 5424 | 12,155 |
| Después de compilación | 10,822 | 5575 | 12,275 |
| Antes de estudio 1 | 10,822 | 5820 | 12,274 |
| Después de estudio 1 | 10,821 | 5790 | 12,329 |
| Antes de estudio 2 | 10,820 | 5705 | 12,292 |
| Después de estudio 2 | 10,820 | 5668 | 12,241 |
| Antes de regresión | 10,820 | 5663 | 12,229 |
| Después de regresión | 10,823 | 5596 | 12,307 |

Mediciones globales discretas. Durante la regresión se muestrearon mínimos
de 10,812 GiB libres, 4352 MiB disponibles y 11,066 GiB de margen, por encima
de las guardas respectivas de 10 GiB, 3072 MiB y 6 GiB. Al cierre de la suite
había 13,022 GiB comprometidos.

La observación había finalizado por límite horario. Se comprobaron el recibo
final 21416, el diario, la publicación y la especificación H4 externa.
MT5 8056, Worker 5844, API 20388 y frontend 16804 respondían. Salud, estado
y frontend HTTP 200. Collector `run-000000020653` con recibos de control
21923 y 21964 completos y estables, sonda y enlace anterior verificados.
Ejecución y admisión canónica deshabilitadas. Ningún cambio en Demo, tareas
o publicadores.
