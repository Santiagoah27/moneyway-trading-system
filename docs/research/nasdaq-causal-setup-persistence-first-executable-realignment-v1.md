# Nasdaq · Persistencia causal y primera realineación ejecutable V1

**En Development, terminar al primer cierre M1 sin SL descarta primeras entradas
modelables.** Con objetivo B se conservan las cinco operaciones de V4 y se añaden
cinco bajo el contrato SC original, cuatro con B1 o B2. Una de las nuevas
operaciones pierde 1 R. La elección de B frente a C cambia tres aperturas y
ninguna fecha. La muestra es pequeña y reutilizada. No establece rentabilidad,
intención del mentor, ejecución real ni autorización estratégica.

## Alcance y evidencia

Hipótesis MoneyWay `candidate`, US100 OANDA, 75 fechas y 152 candidatos
Development por configuración. UTC+3 nominal con disponibilidad al cierre,
sin autenticación histórica. Objetivos de sesión A y B independientes. H4
contextual, arbitraje, FVG opcional, SL-A estricto 1/1, TP-B y simulador de V4.
Los resultados coinciden en las ventanas [08:30,11:00) y [08:30,11:30) Bogotá.
No sumar ventanas, objetivos ni contrastes SC como operaciones independientes.

| Archivo UTF-8 LF | SHA-256 |
|---|---|
| [Protocolo congelado](nasdaq-causal-setup-persistence-first-executable-realignment-v1-protocol.md) | `4e81ca593b5620edfe2c8b82c78cbdbea4aeeaa6e0cc472ff004cf7cb2974087` |
| [Cronologías y operaciones](nasdaq-causal-setup-persistence-first-executable-realignment-v1.ndjson) | `208f2aa1a5067b6beb525ae09193af6ef824477fda56d005a5e0d791c9af2acf` |
| [Métricas de 48 configuraciones](nasdaq-causal-setup-persistence-first-executable-realignment-v1-metrics.json) | `b59e3df821facad0017f2fde9a1a202b0d5c243a258d50ceec47f04520319ad7` |

## Qué termina y qué persiste

El [detector M1](../../src/backend/MoneyWay.Application/Research/Nasdaq/M1RealignmentCandidate.cs)
conserva todos los intentos disponibles en cada scan. El cuerpo opuesto inicia
el tramo, los neutrales anteriores al primer cuerpo alineado amplían el rango.
El primer cuerpo alineado congela los extremos. Hace falta cierre estrictamente
fuera del rango. Un nuevo cuerpo opuesto después del primer alineado interrumpe
el intento y comienza otro. La ventana y cobertura condicionan cada confirmación.

[OptionalContinuation](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqOptionalContinuation.cs)
corta el recorrido al primer DocumentaryRealignment. Advance rechaza una
realineación ya observada y Follow devuelve inmediatamente la geometría o su
bloqueo. IntegratedEntry también consume el primer cierre. La traza recortada
carece de los intentos futuros. El downstream original puede guardar un scan
con ancla FVG o ninguno. Se reutiliza el que coincide en ancla, perfil y corte.
Los demás prefijos continúan con el mismo detector desde el disparador original.

La [especificación §§13–15](../strategies/nasdaq/strategy-specification.md)
distingue ruptura del swing correctivo y protección estructural. La terminación
al primer cierre sin geometría procede del protocolo experimental de FVG opcional.
La igualdad de hechos de calidad y pullback revisada en el material humano no
define una regla de simultaneidad SL/M1. La suficiencia conjunta de ambos
cierres en B es una hipótesis explícita. El offset del stop queda sin resolver.

El [comparador aislado](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqSetupPersistence.cs)
mantiene el escenario y termina ante un veto. La primera protección se vigila
por cierre estricto. El [cálculo de geometría](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqPersistenceGeometry.cs)
vuelve a seleccionar el SL vigente y TP-B al nuevo corte. Un contacto con el TP
original durante la espera cancela antes de elegir otro. El objetivo de sesión
sigue ligado a sus referencias originales. Un cierre conjunto de señal y
cancelación se registra sin inferir el orden. La primera reserva de cada fecha
es definitiva aun si se rechaza. D usa el cierre actual sin reutilizar la primera
cotización y carece de ruta para generar una nueva reserva.

## De asociaciones a operaciones

El objetivo A parte de 21 señales con objetivo, 11 sin protección en 8 eventos
M5. B parte de 31 señales, 20 sin protección en 15 eventos. Cada celda de la
primera tabla cuenta eventos M5 distintos. Ambas variantes de persistencia
producen los mismos conteos, con horas distintas. La columna de cancelación
incluye colisiones durante la espera y excluye los vetos previos a la espera.

| Objetivo | SC | En espera | Cancelados | Protección | Nueva señal válida | Geometría nueva | Reservas totales | Nuevas aperturas |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| A | Original | 8 | 6 | 2 | 2 | 2 | 9 | 1 |
| A | B1 o B2 | 7 | 5 | 2 | 2 | 2 | 9 | 1 |
| B | Original | 15 | 9 | 6 | 6 | 6 | 14 | 5 |
| B | B1 | 14 | 9 | 5 | 5 | 5 | 13 | 4 |
| B | B2 | 13 | 8 | 5 | 5 | 5 | 13 | 4 |

Las nuevas geometrías de A corresponden a tres asociaciones, un SC y un IFVG
de doble clave. Las de B son siete asociaciones, cuatro SC y dos IFVG, o seis
asociaciones con tres SC y dos IFVG al aplicar los vetos. El 13 de agosto las
dos claves LH y AH confluyen a las 10:26 sin prueba de equivalencia suficiente.
La reserva rechazada por ConflictingSetupEvidence bloquea cualquier nuevo
intento. **Solo el IFVG del 11 de agosto alcanza una apertura**, exclusivamente
con objetivo B. D identifica geometría en los mismos 2, 6 o 5 eventos al
llegar el SL. Sus reservas y posiciones pertenecen íntegramente al control.

Eventos M1 distintos por dirección y minuto durante la extensión. Cada pareja
indica nuevos pullbacks observados / cierres de realineación detectados, antes
de exigir SL, orden y ausencia de veto. A termina en el primer cierre y registra
cero extensiones. D se detiene al llegar la protección.

| Objetivo | SC | B | C | D |
|---|---|---:|---:|---:|
| A | Original | 33/12 | 34/13 | 28/11 |
| A | B1 o B2 | 30/10 | 31/11 | 25/9 |
| B | Original | 68/21 | 77/24 | 57/16 |
| B | B1 | 60/17 | 69/20 | 50/13 |
| B | B2 | 57/16 | 66/19 | 47/12 |

### Por qué cambió el inventario del estudio SL

El estudio previo comparó contra la cotización original y vigiló el soporte
ya seleccionado al primer cierre. En esta espera se sigue seleccionando la
primera continuación elegible si aparece más tarde. El 26 de agosto se fija
a las 09:30 y se invierte a las 09:50, antes del HL/LH de las 10:00. Se pierde
un evento en ambos objetivos respecto a los 3/6 anteriores. En SC original se
añade en B el caso del 4 de septiembre que los vetos experimentales excluyen.
De ahí que coincida el número seis con una composición diferente.

El 15 de julio, 17 de agosto y 21 de septiembre se invalida el IFVG. El 24 y
28 de julio, 19 de agosto y 4 de septiembre SELL se toca el TP local. El 1 de
octubre a las 09:40 el toque coincide con la realineación, sin protección,
y se conserva la abstención. El SC del 24 de julio ya está invalidado por B1
y B2 en su primera señal. En el control SC sigue `ScInvalidationUndefined`.

## Atribución de primeras entradas adicionales

Horas de Bogotá, 2026. Las cinco fechas son del objetivo B. El 7 de octubre
también aparece bajo objetivo A. En cada fila la condición experimental
mantiene la misma toma, ancla, disparador y objetivo, cobertura íntegra, ausencia
limpia de soporte al decidir, TP local original sin consumo durante la espera,
sin toma opuesta ni reserva previa. Se conservan los identificadores y cierres M1
en las cronologías, incluidos intentos prematuros y SL vigente.
El IFVG exige además origen no invalidado. La validez SC original sigue abierta.

| Fecha, clave y disparador | Primera M1 | Protección | Brazo | Pullback desde | Señal | Apertura y precio | SL / TP | Salida observada | R |
|---|---|---|---|---|---|---|---|---|---:|
| 22 jul LH SC SELL | 09:16 | 09:30 | B | 09:35 | 09:42 | 09:43 · 29041,7 | 29102,6 / 28995,8 | 10:01 | −1 |
| 22 jul LH SC SELL | 09:16 | 09:30 | C | 09:48 | 09:53 | 09:54 · 29043,0 | 29102,6 / 29015,6 | 10:01 | −1 |
| 11 ago AL IFVG BUY | 09:04 | 09:30 | B y C | 09:42 | 09:47 | 09:48 · 29675,8 | 29643,0 / 29689,5 | 09:52 | +0,417683 |
| 25 ago LL SC BUY | 09:48 | 09:50 | B | 09:48 | 09:52 | 09:53 · 29187,3 | 29136,9 / 29210,8 | 10:29 | +0,466270 |
| 25 ago LL SC BUY | 09:48 | 09:50 | C | 10:08 | 10:11 | 10:12 · 29171,0 | 29136,9 / 29202,8 | 10:22 | +0,932551 |
| 4 sep LL SC BUY, solo original | 10:29 | 10:55 | B y C | 10:56 | 10:58 | 10:59 · 29474,5 | 29451,9 / 29489,2 | 11:08 | +0,650442 |
| 7 oct LL SC BUY | 08:57 | 09:15 | B | 09:12 | 09:15 | 09:16 · 30994,4 | 30976,6 / 31032,5 | 09:21 | +2,140449 |
| 7 oct LL SC BUY | 08:57 | 09:15 | C | 09:15 | 09:17 | 09:18 · 31011,1 | 30976,6 / 31032,5 | 09:21 | +0,620290 |

### 25 de agosto · por qué dos minutos importan en este caso

- 09:24, cruce LL. 09:40, SC BUY. La vela M5 09:40–09:45 deja un mínimo
  observable de 29136,9. A las 09:48 el cierre 29167,9 supera 29160,7.
  Todavía falta el vecino derecho del mínimo. No existe SL ni reserva.
- El nuevo tramo empieza a las 09:48 y se observa a las 09:49. A las 09:50
  cierra el vecino derecho y el HL queda disponible. El cierre M1 es 29161,3.
  D mide geometría sin autorizar una entrada. Sin veto intermedio de SC,
  objetivo, toma opuesta o continuación.
- A las 09:51 el cierre 29166,8 sigue por debajo de 29173,0. A las 09:52
  cierra en 29182,9 y B reserva por primera vez. C descarta ese intento por
  su inicio y observa otros desde 09:54, 09:58, 10:03, 10:06 y 10:08.
  Solo el último satisface C a las 10:11. Cada brazo tiene una única apertura.
  Los dos minutos describen esta secuencia y no constituyen una tolerancia.

### Fronteras y diferencias entre B y C

El 22 de julio el SL vigente a la señal procede de un LH más reciente,
confirmado a las 09:40. El inicio 09:35 pasa en B y queda fuera en C aunque
ya hubiera protección a las 09:30. El 7 de octubre ambos cierres se conocen
a las 09:15 sin cancelación concurrente. El modelo B depende solo de esa
disponibilidad conjunta y deja la apertura para las 09:16. No atribuye un
orden intrabar. C exige el tramo completo posterior.

El 4 de septiembre el IFVG SELL de AH realinea a las 09:20. El TP local
29556,2 se consume a las 09:21. No se importa el LH de las escalas superiores.
En LL BUY el SC de las 10:15 pierde vigencia a las 10:20 por B2 y a las 10:35
por B1. Ambas condiciones excluyen la operación adicional del contrato original.
El HL disponible a las 10:55 no puede revivir el escenario. Las 11:00 excluyen
aperturas, sin truncar gestión de posiciones abiertas a las 10:59.

## Economía bruta emparejada

Todas las posiciones originales se conservan. Ningún desenlace incompleto.
G/P cuenta cierres favorables y adversos. Frecuencia sobre 75 sesiones,
expectativa por operación resuelta, drawdown en R. Sin costes acreditados.
PF indefinido cuando no hay pérdidas. D mantiene el control en cada objetivo.

| Objetivo | SC | Brazo | Aperturas | G/P | Frecuencia | R adicional | R total | E[R] | R/sesión | PF | DD |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A | Todos | A y D | 4 | 4/0 | 5,33 % | — | 1,979031 | 0,49476 | 0,02639 | — | 0 |
| A | Todos | B | 5 | 5/0 | 6,67 % | 2,140449 | 4,119480 | 0,82390 | 0,05493 | — | 0 |
| A | Todos | C | 5 | 5/0 | 6,67 % | 0,620290 | 2,599321 | 0,51986 | 0,03466 | — | 0 |
| B | Todos | A y D | 5 | 4/1 | 6,67 % | — | 0,979031 | 0,19581 | 0,01305 | 1,97903 | 1 |
| B | Original | B | 10 | 8/2 | 13,33 % | 2,674845 | 3,653875 | 0,36539 | 0,04872 | 2,82694 | 1 |
| B | Original | C | 10 | 8/2 | 13,33 % | 1,620967 | 2,599997 | 0,26000 | 0,03467 | 2,30000 | 1 |
| B | B1 o B2 | B | 9 | 7/2 | 12,00 % | 2,024402 | 3,003433 | 0,33371 | 0,04005 | 2,50172 | 1 |
| B | B1 o B2 | C | 9 | 7/2 | 12,00 % | 0,970524 | 1,949555 | 0,21662 | 0,02599 | 1,97478 | 1 |

B adelanta tres aperturas en 11, 19 y 2 minutos respectivamente. En el objetivo B
la diferencia agregada B menos C es +1,053878 R bajo las tres condiciones SC.
El 7 de octubre aporta +1,520160 R y el 25 de agosto favorece a C por 0,466281 R.
Sin el 7 de octubre se invierte el signo. La muestra no respalda elegir por R.

## Incertidumbre M1 y siguiente implementación

La ruptura del último swing y la recuperación de todo el rango pueden diferir.
La prueba sintética rompe 109 sin superar 120. El contraste diagnóstico usa
un pivote 1/1 anterior al cierre dentro del tramo correctivo. En estos prefijos
de espera hubo **cero** cierres adicionales con ese criterio. No prueba
equivalencia universal ni resuelve cómo adjudicar el swing. Las referencias
para una revisión independiente son los intentos y extremos en las cronologías,
el [estudio M1](nasdaq-m1-realignment-candidate-v1.md) y la semántica de §14.
Un giro corporal aislado no establece una ruptura.

Para una futura V5 experimental se justifican estados de espera, cancelación
continua, identidad de soporte, nueva señal causal, geometría contemporánea y
reserva única. D sirve solo para diagnóstico. B1 y B2 siguen siendo contrastes.
**Única siguiente implementación recomendada:** una comparación aislada de la
dependencia temporal M1/M5 que separe el efecto de la igualdad de cierres del
efecto de empezar el pullback antes de disponer del SL, manteniendo congelados
el detector, las cancelaciones y los contrastes SC.

## Reproducción y lectura

Usar los cinco paquetes locales autorizados con `MONEYWAY_BINDING_DEVELOPMENT_ROOT`
y `MONEYWAY_STUDY_PROTOCOL` apuntando al [protocolo base](nasdaq-integrated-development-v1.json).
Con build secuencial y sin variable de exportación, ejecutar el
[comparador](../../tests/integration/MoneyWay.IntegrationTests/NasdaqSetupPersistenceDevelopmentTests.cs)
y las [pruebas focalizadas](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqSetupPersistenceTests.cs).

```powershell
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~SetupPersistenceDevelopmentComparison
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --filter FullyQualifiedName~NasdaqSetupPersistenceTests
```

La exportación inicial es de creación exclusiva. En cada fila diaria consultar
`windows[].runs[].inventory` para la ruta de control y unir por clave a
`comparisons[].result.trails[].cuts`. Los instantes UTC identifican los cortes.
`arrival` conserva la primera protección y `stop` muestra el pivote del corte.
`eligible` indica orden, vigencia y SL. La geometría completa figura en
`geometry.geometry`. Las claves de `slot` indican qué candidatos reservaron
y `outcome.entryUtc` acredita la apertura modelada. Los vetos y el estado
terminal dominan sobre cualquier observación simultánea. La correspondencia
con el mercado real y la admisión temporal permanecen sin validar.
