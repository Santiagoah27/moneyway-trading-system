# Nasdaq H4 · relevancia y linaje de referencias estructurales V1

Estado `candidate`, ID `EXP-NQ-H4-STRUCTURAL-REFERENCE-LINEAGE-V1`. El estudio
identificó 18 extremos físicos con al menos un vínculo único en los episodios de
Development. La unión C incorporó una dirección donde antes faltaba en 9 claves,
pero creó 5 conflictos adicionales y no resolvió ninguno de los dos conflictos
vigentes del control. Conservar A para las comparaciones y B/C como diagnóstico
aislado. No promover a puerta direccional de Integrated V3.

[Protocolo previo](nasdaq-h4-structural-reference-lineage-v1-protocol.md) ·
[Resultados por día y corte](nasdaq-h4-structural-reference-lineage-v1.ndjson) ·
[Control congelado](nasdaq-h4-scenario-structural-validity-v1.md) ·
[Integrated V2](nasdaq-integrated-development-v2.md).

## Autoridad, límite y auditoría previa

La solicitud del propietario del 21 de diciembre de 2026 sustituye la recomendación
previa de adjudicación visual por investigación algorítmica aislada. No sustituye
ninguna regla del mentor. La [especificación auditada](../strategies/nasdaq/strategy-specification.md)
y los ADR 0019–0024 separan la validación posterior de un giro, la pertenencia de
velas, la geometría corporal y la protección por mecha. La nueva ruptura puede validar
el retroceso desde su cierre. Perder un HL validado por cierre estrictamente inferior
a StructuralPrice destruye la estructura alcista sin validar automáticamente el LL.
Se respeta el alcance particular de ADR 0026. Nuestra simetría de pivotes en ambos
sentidos es una hipótesis MoneyWay bajo ADR 0027. Falta la identidad de los miembros
del cuerpo validado, la cronología del giro y la zona relevante del mentor.
StructuralPrice queda nulo y la calificación estratégica en human_validation_required.
La especificación externa H4 Scenario and Structural Validity V1 mantiene SHA-256
`62718926ae95e831816af5dd108300d43c2b2943839bcfb9fcf1e773a21cf951`.

1. H4MarketStructureCandidate usa StrictConfirmedPivots y compara los dos últimos
   altos y bajos de cada perfil 1/1, 2/2 y 3/3. HH y HL simultáneos clasifican
   alcista, LH y LL bajista. Igualdad o ambigüedad no prueban una tendencia.
2. H4ContextCandidate selecciona el pivote por lado confirmado al abrir. Distingue
   salto, continuación y ruptura por cierre estricto. H4CausalContextResearch conserva
   eventos aun sin dos pares. El control no exigía un retroceso confirmado entre
   el extremo roto y su ruptura para cada aporte histórico.
3. NasdaqH4DirectionalCompatibility exige procedencia, grilla H4 y prefijo cerrado.
   NasdaqH4ScenarioValidity registra disponibilidad máxima del prefijo, exclusiones y
   orden incierto. Assessment de persistencia (AssessPreparation) toma el primer
   cierre adverso desde la confirmación del par. Su extremo es geométrico.
4. A0 une estructura, alineación, persistencia, Wickfill y escenario retenido.
   A es la vigencia C anterior, que solo retira la contribución histórica probadamente
   rota. La ventana de diez barras y la [extensión continua](nasdaq-h4-persistent-episode-v1.md)
   permanecen separadas. La [compatibilidad](nasdaq-causal-h4-directional-compatibility-v1.md)
   compara cada conjunto con una sonda posterior. Integrated V1 y V2 no consumen el
   candidato nuevo. Conservan H4/HumanDirectionRequired y sus propios contratos.
5. La carencia era relacional. No bastaba con observar el último par, ni con saber
   que el escenario lo cruzó, para atribuir un mínimo o máximo a ese movimiento
   o contar una misma ruptura en varias escalas. Se reutilizaron el lector, los
   controles y los eventos, sin implementar un segundo detector de pivotes.

## Fundamentos y límites externos

- [CMC Funded, Market structure](https://cmcmarketsfunded.com/academy/smart-money-concepts/market-structure/) vincula el swing protegido
  a la ruptura posterior y distingue el retroceso interno de perder la referencia
  externa. Un nuevo extremo necesita participar en el avance antes de actualizar la
  protección. Su ejemplo no resuelve múltiples participantes. Aquí se retienen
  protecciones coexistentes y se estudia participación sin exigir un HL/LH previo.
- [Fidelity, Pivot Points High/Low](https://www.fidelity.com/learning-center/trading-investing/technical-analysis/technical-indicator-guide/pivot-points-high-low) ilustra el coste de esperar
  ambos flancos. Más vecinos cambian sensibilidad y retraso. Conservamos los perfiles
  existentes y la fecha de confirmación separada de la fecha del extremo.
- [StockCharts, Dow Theory](https://chartschool.stockcharts.com/table-of-contents/market-analysis/dow-theory) distingue movimiento primario,
  reacción secundaria y oscilaciones menores. Una corrección aislada no confirma
  reversión. No se importan plazos ni se presume que ampliar el flanco cambie de escala.
- [Lo, Mamaysky y Wang, NBER 7613](https://www.nber.org/papers/w7613) convierten patrones visuales
  en definiciones computables y contrastables. Su regresión no paramétrica y su
  muestra de acciones estadounidenses no validan estos pivotes ni este instrumento.
- [Osler, Federal Reserve Bank of New York](https://www.newyorkfed.org/research/epr/00v06n2/0007osle.html) observa que la
  capacidad predictiva de niveles técnicos intradía varía entre divisas y firmas.
  Justifica separar evidencia de nivel y generalización al US100.
- [TradingView, Zig Zag](https://www.tradingview.com/support/solutions/43000591664-zigzag-indicator/) documenta proyecciones revisables,
  retraso y dibujo retrospectivo. Motivó controlar sufijos y no retrotraer la
  disponibilidad. No se utilizó Zig Zag, su desviación mínima ni su política de empates.

## Contratos y lectura de la traza

B usa solo extremos opuestos del mismo perfil, estrictamente entre aperturas,
con confirmación conocida al abrir la ruptura. Conserva los candidatos ambiguos.
Doble extremo o eventos simultáneos quedan sin ordenar. Un máximo BUY roto no es
la protección, lo es el mínimo único que participó, de forma simétrica para SELL.
Si ya se perdió por cierre antes de la ruptura queda previamente invalidado.
El primer cierre adverso posterior termina la vigencia sin resurrección. No se
selecciona por recencia. C conserva A y añade las direcciones vivas de B una sola
vez. Por construcción C nunca convierte una oposición viva de A en consenso.
El orden de enumeración no confiere prioridad.

Una línea por día contiene dataset, paquete, reloj, sello, preparation, contexts y
comparisons. En cada cierre la posición 0 corresponde a ventana y 1 a episodio.
Los 385 cortes por candidato solo necesitaron un cierre H4 distinto por día.
El 20 de agosto conserva preparación sin candidato. Todas las horas del artefacto
son UTC. La apertura nativa nominal está en el ID H4. La coordenada física se
identifica dentro de paquete y ventana por vela, lado y su precio inmutable.
Cada perfil registra sus fechas de formación, confirmación y conocimiento. En los
provisionales las dos últimas son nulas. En links, BrokenKey es el extremo superado,
BreakId la vela que lo supera y Candidates los miembros disponibles al abrir.
ProtectedFromUtc es el primer instante atribuible al vínculo y no retrocede al
pivote. Se conservan pérdida, testigo y conocimiento. Exclusion conserva el motivo
del control si rechazó el evento. El campo state distingue los demás bloqueos.
Las relaciones y dependencies usan índices desde cero sobre links. Dependencies
indica vértices comunes con el par del control, no causalidad para todas sus familias.
Los aportes y su incertidumbre se conservan por separado. La sonda se añade desde
Cross. Cada comparación incluye resultados A0/A/B/C contra la misma clave y lado.

## Resultados

### Candidatos en Cross

| Horizonte y brazo | Compatible | Contradictoria | Indeterminada | Conflicto | Sin historia |
|---|---:|---:|---:|---:|---:|
| Ventana A0 y A | 6 | 9 | 94 | 0 | 27 |
| Ventana B | 5 | 9 | 95 | 0 | 27 |
| Ventana C | 11 | 15 | 83 | 0 | 27 |
| Episodio A0 | 20 | 26 | 47 | 16 | 27 |
| Episodio A | 20 | 29 | 54 | 6 | 27 |
| Episodio B | 17 | 25 | 63 | 4 | 27 |
| Episodio C | 21 | 32 | 45 | 11 | 27 |

### Fechas en preparación sin sonda

| Horizonte y brazo | BUY | SELL | Sin lado | Ambos | Sin historia |
|---|---:|---:|---:|---:|---:|
| Ventana A0 y A | 6 | 3 | 42 | 0 | 13 |
| Ventana B | 4 | 5 | 42 | 0 | 13 |
| Ventana C | 9 | 6 | 36 | 0 | 13 |
| Episodio A0 | 15 | 8 | 21 | 7 | 13 |
| Episodio A | 13 | 13 | 23 | 2 | 13 |
| Episodio B | 10 | 9 | 29 | 3 | 13 |
| Episodio C | 14 | 12 | 19 | 6 | 13 |

En episodio A→B cambian 36 claves en 19 fechas. De las compatibles 7 pierden lado
y 2 pasan a conflicto. De las contradictorias 9 pierden lado, 2 pasan a conflicto y
1 a compatible. De las indeterminadas 3 pasan a compatible y 6 a contradictoria.
De los conflictos 2 pasan a compatible, 2 a contradictoria y 2 a indeterminada.
B omite familias de evidencia y esos seis cambios no demuestran resolución.

En A→C cambian 14 claves en 8 fechas. Nueve indeterminadas adquieren lado
(3 compatibles, 6 contradictorias) el 9 y 17 de julio, 27 de agosto y 22 de octubre.
Otras 5 adquieren oposición (2 antes compatibles, 3 contradictorias) el 16, 22,
23 y 30 de julio. Contra A0 cambian 22 claves. La ventana A→B cambia 23 claves
en 12 fechas y A→C cambia 11 en 6 fechas (5 a compatible, 6 a contradictoria).
Los cambios de episodio A→B y A→C en Confirmation, Fvg, Realignment y Decision
son 17/8 de 74, 5/2 de 27, 3/0 de 11 y 0/0 de 1. Son cortes repetidos.

### Referencias y vínculos

| Unidad, sumada por fecha | Ventana | Episodio |
|---|---:|---:|
| Pivotes confirmados por perfil | 294 | 688 |
| Extremos confirmados distintos | 173 | 370 |
| Compartidos entre perfiles | 72 | 180 |
| Provisionales por perfil | 153 | 153 |
| Extremos solo provisionales | 45 | 45 |
| Rupturas por vela y referencia | 46 | 143 |
| Incidencias de ruptura por perfil | 63 | 211 |
| Sin miembro confirmado | 47 | 145 |
| Múltiples candidatos | 0 | 2 |
| Orden incierto | 4 | 9 |
| Vínculos vivos / rotos | 12 / 0 | 49 / 6 |
| Protecciones distintas vivas / perdidas | 9 / 0 | 31 / 4 |
| Pares de vínculos con vértice común | 23 | 112 |
| Pares que comparten ruptura | 22 | 89 |
| Pares duplicados con protección | 4 | 24 |
| Pares independientes / anidados | 0 / 0 | 6 / 0 |

Las relaciones se solapan. Las 35 protecciones de episodio por fecha corresponden
a 18 extremos físicos distintos al deduplicar por paquete entre fechas. Hubo
protección en 23 fechas y al menos una viva en 22. Cuatro extremos se invalidaron.
Los 370 extremos confirmados corresponden a 149 únicos por paquete. Los dos casos
de varios candidatos aparecen el 27 y 28 de agosto. En 55 activaciones por perfil
la protección fue conocible 12, 16, 20, 24, 28 o 36 horas después de la apertura
del extremo (6, 10, 28, 8, 1 y 2 incidencias). En 17 la confirmación o su
disponibilidad coincidió con la apertura de ruptura. Se admite visibilidad en el
límite, sin inferir orden intravela. Son disponibilidades nominales, sin autenticación.

## Reconstrucción de los siete episodios A0

Precios en puntos. Las letras A/B/C designan vigencia anterior, protección por vínculo
y unión conservadora. Un lado observable describe soporte, no permiso.

| Fecha de 2026 y claves | Evidencia de episodio al corte | A / B / C |
|---|---|---|
| 10 jul · 4 | El 1/1 pierde 29622,9. 2/2 y 3/3 comparten 29811,7 y 28722,0, conservan estructura SELL y escenario retenido BUY. La ruptura de 29369,3 protege 28722,0 en 1/1. Concurrencia entre familias heredada, con vértice común. | Ambos / BUY / Ambos |
| 16 jul · 1 | La pérdida de 29235,6 afecta al 2/2. Ese bajo es común a tres perfiles. 1/1 conserva el mínimo 29132,3 por ruptura de 29620,1 y el alto 29895,9 por pérdida de 29580,5. Los intervalos de evidencia se tocan. Independencia irresuelta. | SELL / Ambos / Ambos |
| 22 jul · 2 | 1/1 pierde 28907,1. La ruptura de 29034,7 protege 28544,3 en los tres perfiles, una sola identidad. La pérdida de 28907,1 protege 29205,0, alto compartido. Intervalos solapados. | SELL / Ambos / Ambos |
| 29 jul · 2 | El 1/1 alcista conserva 27521,5. El 3/3 bajista protege 28056,8, alto compartido con 1/1 y 2/2. Las rupturas observadas no tienen miembro único. Sobrevive la concurrencia de persistencias, sin nueva prueba de independencia. | Ambos / Ninguno / Ambos |
| 7 oct · 1 | El 1/1 histórico alcista pierde 31094 con cierre 31043,5. El alto 31400,7 es común a los tres perfiles. El vínculo SELL tiene orden incierto, por lo que B se abstiene. A conserva el escenario. Su independencia sigue irresuelta. | SELL / Ninguno / SELL |
| 23 oct · 4 | 3/3 pierde 29570,0. El SELL 1/1 sigue intacto y el quiebre protege 29958,2, alto común con el par perdido. Se mantiene la atribución previa a la agregación de estructura vencida. | SELL / SELL / SELL |
| 30 oct · 2 | 2/2 pierde 29350,7, 1/1 conserva SELL. B protege 29631,8 y 30044,6 tras perder 29350,7 y 29152,2. El alto 30044,6 también pertenecía al par roto. El acuerdo SELL no aclara la independencia de la alineación anterior. | SELL / SELL / SELL |

De 16 claves originalmente conflictivas, 9 conservan ambos lados en C, 5 contradicen la
sonda y 2 la apoyan. Solo un episodio de agregación queda demostrado (23 octubre).
Dos son concurrentes según el control (10 y 29 julio), cuatro siguen sin atribución
concluyente. Que C tenga un solo lado el 7 y 30 de octubre no resuelve su genealogía.
Ninguno de los siete prueba dos vínculos vivos con intervalos disjuntos. Fuera de
los siete, el 23 de julio se documenta una oposición independiente entre la ruptura
de 29034,7 que protege 28544,3 y la pérdida de 28803,4 que protege 29184,7.
Los seis pares independientes corresponden a esa misma oposición replicada en
tres y dos perfiles. El 30 de julio hay nueva oposición a BUY por pérdida de
27479,9 con protección 28056,8, de dependencia incierta. C tiene así tres fechas
concurrentes (7 claves) y tres con oposición irresuelta (4 claves). No hubo
anidamiento estricto real ni conflictos atribuibles solo a duplicación.

### 2 de octubre

La sonda SELL `20261002/LH/M1/1790959380` contradice BUY de episodio en A0, A, B y C
desde el cruce de 08:44 Bogotá, en confirmación 09:45, FVG 10:00 y realineación y
decisión 10:03. A las 08:00 el cierre 30944,8 superó 30922,2. El bajo 30304,1 del
1 de octubre a las 08:00 se confirmó a las 16:00 y 20:00 y el día 2 a las 00:00
en 1/1, 2/2 y 3/3. Solo adquirió la relación de protección al cierre del día 2 a
las 08:00. 1/1 mantiene ambigüedad de orden. 2/2 y 3/3 repiten el mismo vínculo.
Otra protección BUY de 30279,7 sigue viva. La pérdida anterior de 30409,2 en 1/1
no invalida ninguna de ellas. En ventana A no aportaba lado, B y C sí aportan BUY.
La contradicción tiene respaldo geométrico contemporáneo. No se demuestra selección
errónea, protección perdida determinante ni estructura interna contraria. El resultado
favorable posterior documentado en Integrated V2 no intervino en el análisis.

Se conservaron además el 3 de julio con ambigüedad histórica, 7 de agosto con
ruptura alcista y pares mixtos 2/2 y 26 de agosto con estructura provisional.
Junto a 29 julio, 2 y 7 octubre completan los seis controles previos.

## Alcance y siguiente implementación

La participación temporal hace explícita una hipótesis verificable, pero no
identifica el giro corporal del mentor. La política conserva protecciones antiguas
si no existe cierre adverso, incluso ante una nueva ruptura opuesta. Si se pierde
historia al cambiar de ventana, se deja de observar el vínculo y no se puede inferir
su continuidad fuera del intervalo. El indicador de concurrencia heredado distingue
familias, no independencia estadística. Una relación de intervalo disjunto es una
prueba más estrecha, tampoco estadística. Sin muestras anidadas reales, ese criterio
solo tiene cobertura sintética. No hubo selección por rendimiento ni prueba de
rentabilidad independiente.

La única implementación propuesta para una investigación posterior es un comparador
causal de pertenencia al giro que reconstruya los miembros corporales entre origen
y ruptura con los eventos de reinicio y colisión de ADR 0020–0024. Mantener todas
las secuencias compatibles si el orden es incierto y contrastar la identidad de
protección por cuerpo contra la referencia geométrica congelada sin cambiar el motor
operativo. La hipótesis es que el turno validado discrimina miembros que el intervalo
temporal por sí solo deja ambiguos.

## Reproducción y validación

SHA-256 LF del protocolo `752f015d3b1e61c00b52b16d786350af65ae2575987852547ee712070675ec72`.
Dos evaluaciones reprodujeron los 777127 bytes, SHA-256 LF
`08b1b9e26b1628ad6af48b5b5c56c7fc283f77d97504e063b362fb4fb43542ff`.
La primera usó MONEYWAY_LINEAGE_EXPORT=1 y creación exclusiva. Para verificar, dejar
sin definir las variables de exportación. En la raíz del repositorio ejecutar en
orden, detener ante fallos y verificar las guardas antes y después de cada etapa.

```powershell
$env:DOTNET_PROCESSOR_COUNT='1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT='C:/MoneyWay/session'
$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path
dotnet restore MoneyWay.sln --disable-parallel -m:1
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --filter FullyQualifiedName~H4
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqH4ScenarioValidityDevelopmentTests
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqH4LineageDevelopmentTests --logger "console;verbosity=detailed"
dotnet test MoneyWay.sln --no-build -m:1
```

Compilación limpia. Pasaron 271 unitarias focalizadas y ambos controles H4 previos.
La regresión del 21 de diciembre de 2026 aprobó 4975 pruebas (228 dominio, 3482
aplicación, 1220 integración, 45 backtesting), cero fallos. Las 17 omitidas exigen
evidencia local del mentor (13), PostgreSQL aislado (3) o exportación V1 opcional
(1). El control emparejado V1/V2 y las regresiones de recibos de diciembre quedaron
habilitados. Se contrastaron los dos resultados históricos A0/A en cada corte.
No se usó diciembre para definir hipótesis ni se leyó el holdout.

En el preflight había 11,21 GiB libres, 4953 MiB de RAM disponible y 11,72 GiB de
margen comprometido. Los mínimos muestreados fueron 11,19 GiB, 3606 MiB y 10,42 GiB,
respectivamente. Al terminar la regresión había 11,22 GiB, 5424 MiB y 12,33 GiB.
Son mediciones globales, sin atribuir variaciones al compilador. Cierre natural de
la observación y hashes del recibo 21416, diario y publicación final verificados.
Demo y MT5 conservaron identidad, API y frontend HTTP 200, collector en el mismo run.
Sin cambios de despliegue, tareas, broker ni admisión.
