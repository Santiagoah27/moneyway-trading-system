# Nasdaq H4 · pertenencia causal al giro estructural V1

`EXP-NQ-H4-CAUSAL-STRUCTURAL-TURN-MEMBERSHIP-V1` · US100 · estado `candidate` · 21 de diciembre de 2026.

**CONDITIONAL GO para una comparación integral aislada.** En el episodio, 66 de
145 incidencias sin miembro geométrico previo adquieren una única explicación
corporal bajo D. Solo 42 siguen vigentes al corte. F aporta un lado en 66 de
136 cruces, incluidos cinco en los que también hay una alternativa opuesta
sin resolver. Las dos cifras de 66 tienen denominadores y significados distintos.
El contrato permite medir decisiones y abstenciones. No permite sustituir el
juicio estratégico, certificar equivalencia con el mentor o deducir rentabilidad.

[Protocolo predeclarado](nasdaq-h4-causal-structural-turn-membership-v1-protocol.md) ·
[Traza íntegra por corte](nasdaq-h4-causal-structural-turn-membership-v1.ndjson) ·
[Control y genealogía A0/A/B/C](nasdaq-h4-structural-reference-lineage-v1.md) ·
[Integrated V2 congelado](nasdaq-integrated-development-v2.md).

## Autoridad y auditoría de diseño

Rigen la [especificación auditada](../strategies/nasdaq/strategy-specification.md)
y la revisión humana registrada en los ADR. La especificación externa
`nasdaq-h4-scenario-structural-validity-v1-specification.md` mantiene SHA-256
`62718926ae95e831816af5dd108300d43c2b2943839bcfb9fcf1e773a21cf951`.
El propietario autorizó investigación determinista aislada bajo ADR 0027.
La evidencia revisada manda sobre una primitiva de software o una fuente externa.

| Estado | Base | Alcance aplicado |
|---|---|---|
| confirmed | [0020](../decisions/0020-define-nasdaq-post-completion-active-structural-handoff.md) | Un cierre estricto por encima del precio estructural del HH valida el HL previo. Simétrico LL/LH. El par queda activo en ese cierre. El cierre adverso estricto pierde el soporte estructural. La reversión necesita confirmación propia. |
| confirmed | [0021](../decisions/0021-define-nasdaq-active-extreme-final-cluster-membership.md) | El extremo activo comprende el grupo local final contiguo del giro. El impulso entero carece de esa atribución. Con miembros conocidos, arriba se usa el máximo de los bordes superiores de cuerpo y abajo el mínimo de los inferiores. High/Low sustentan el ancla geométrica. Se conservan todos los empates. |
| confirmed | [0022](../decisions/0022-define-nasdaq-post-completion-active-extreme-evidence-lifecycle.md) y [0023](../decisions/0023-clarify-nasdaq-active-extreme-membership-validity-and-data-availability.md) | Primer cierre correctivo de cuerpo contrario congela el extremo inicial. El doji exacto no inicia. La vela confirmante puede tener dos funciones. Su pertenencia al vértice es un hecho aparte. Exigir serie e identidad exactas, cierre, visibilidad y continuidad en la historia exigida. |
| confirmed | [0024](../decisions/0024-clarify-nasdaq-009-rebuilt-tracking-order.md), 0009, 0013–0016 | Extensión estricta de mecha migra la protección. Puede iniciar la primera vuelta en la misma vela si el cuerpo corresponde. Prima la ruptura, posible incluso antes de la vuelta. El ancla conocida todavía no fija los miembros definitivos. En 009 se resuelven al validar y preceden al cierre validador. |
| context_specific | 0007–0010, 0012, 0019 y 0026 | Respetar la procedencia de corrección directa, colisión direccional 007, precio humano 008 y reconstrucción 009. No trasladar a todas las ramas los requisitos particulares de un ejemplo ni crear un par anterior ficticio. |
| visual_only | 0021 | El freno y la alineación visual cerca del extremo describen la forma. No suministran distancia, tolerancia ni número de velas. |
| unresolved | 0021–0024 | Falta el primer miembro automático del grupo, la lista exacta de una reconstrucción sin evidencia y la prioridad entre escalas. Ni un pivote ni su edad establecen genealogía. |
| human_validation_required | Contrato autorizado | La atribución canónica de miembros y el precio humano de 008 permanecen fuera del alcance. El experimento no pide etiquetas al propietario ni escribe hechos de replay canónico. |
| candidate | D/E/F | Origen local en pivote, intersección corporal, hipótesis de corrección, contraste de invalidación y relaciones descritos abajo. No hay promoción. |

### Fundamentos y transferibilidad

[CMC Markets Funded](https://cmcmarketsfunded.com/academy/smart-money-concepts/market-structure/) permite distinguir continuidad
y cambio de estructura. [Fidelity](https://www.fidelity.com/learning-center/trading-investing/technical-analysis/technical-indicator-guide/pivot-points-high-low) explica la dependencia de
ambos flancos de un pivote. [Dow Theory en StockCharts](https://chartschool.stockcharts.com/table-of-contents/market-analysis/dow-theory)
motiva separar movimientos concurrentes de escalas distintas. No se infiere
una jerarquía a partir de 1/1, 2/2 y 3/3. [Lo, Mamaysky y Wang](https://www.nber.org/papers/w7613)
muestran cómo transformar patrones visuales en hipótesis contrastables. No
transferimos su algoritmo ni inferencia sobre acciones al US100.
[TradingView](https://www.tradingview.com/support/solutions/43000591664-zigzag-indicator/) documenta el retraso y las proyecciones revisables
de Zig Zag. Se mantiene la hora de confirmación y se excluyen proyecciones.

La distinción entre [cuerpo y mechas](https://chartschool.stockcharts.com/table-of-contents/chart-analysis/candlestick-charts/introduction-to-candlesticks)
permite separar los dos conjuntos de propietarios. La discusión de
[zonas y penetraciones transitorias](https://chartschool.stockcharts.com/table-of-contents/chart-analysis/support-and-resistance)
motiva contrastar cierres y extremos. Ninguna fuente determina el primer miembro
del freno del mentor ni demuestra que compartir un precio de cuerpo sea necesario
o suficiente. El precio común es una hipótesis contrastable sin tolerancia. Otras
posibilidades son el contacto entre vecinos, que permite deriva sin intersección
global, y el extremo opuesto confirmado del control B, que exige flanco derecho.
No se importan indicadores, umbrales ni parámetros de estas fuentes.

## Contrato experimental congelado

1. Se conserva la cadena de `StrictConfirmedPivots`, `H4MarketStructureCandidate`,
   `H4ContextCandidate`, `H4CausalContextResearch`, persistencia y
   `NasdaqH4DirectionalCompatibility`. `NasdaqH4ScenarioValidity` y
   `NasdaqH4StructuralReferenceLineage` aportan el prefijo, pivotes, vigencia,
   exclusiones y referencias físicas por perfil. A0 es la unión original,
   A la vigencia, B las protecciones geométricas y C el combinado anterior.
   Los cuatro se evalúan sin cambios. El motor nuevo solo analiza eventos
   Breakout ya emitidos. No busca todos los cruces corporales posibles.
2. **D, Structural Turn Membership.** La vela extrema del pivote roto es la
   semilla condicional. En BUY, desde esa vela hasta el primer cuerpo bajista
   inclusive, exigir que tal cuerpo haya cerrado antes de abrir la ruptura.
   Invertir para SELL. Para el origen se admite historia anterior a la semilla
   dentro de la ventana. Enumerar todos los intervalos contiguos maximales que
   la contienen, respetan el extremo y cumplen
   `max(min(O,C)) <= min(max(O,C))`. Maximal significa que ninguna extensión
   conserva la condición. Un cuerpo ancho puede dar dos alternativas incompatibles.
   Se conservan ambas. Un cierre estricto anterior tras la semilla descarta
   atribuir la primera ruptura corporal al evento geométrico posterior. Una
   extensión previa de la mecha de origen también corta la atribución.
3. En la corrección directa se incluyen cuerpos correctivos y dojis hasta el
   primer cuerpo de impulso, excluido. Su mecha puede ser dueña del ancla.
   Permitir que ese terminal coincida con el cierre validador es experimental.
   Una extensión posterior reinicia la vuelta. En colisión final 007 se usa
   la vela direccional y 008 sin precio se abstiene. Para 009 se ensayan todos
   los grupos maximales alrededor de la última migración desde el inicio
   correctivo, con ancla exacta y sin la vela validadora. La contigüidad
   en esta rama es una restricción candidata adicional a 0009. Se reutilizan
   `CorrectionBodyDirectionCalculator`, `CandleBodyDirectionCalculator`,
   `CorrectionCandidateTurnCalculator`, `StructuralCandidateExtremeCalculator`,
   `StructuralTurnGeometryCalculator` y `StructuralBodyCloseBreakCalculator`.
4. **E, Membership-Based Structural Reference.** Solo ruta única con orden
   resuelto y precios ordenados. Excluir dobles extremos y eventos sin orden
   demostrable en el mismo perfil. La pérdida es el primer cierre estricto
   posterior contra StructuralPrice del giro. Medir en paralelo la pérdida
   contra ProtectionAnchor. Ninguna mecha aislada o igualdad invalida. Un
   regreso no reactiva esa identidad. No se deriva un SL. D no clasifica
   direcciones por sí sola.
5. **F, Membership-Based Lineage.** Comparar conjuntos, no contar votos.
   Mismo lado, ruptura, miembros de origen y de giro y dueños del ancla
   definen equivalencia. Distinguir inclusión estricta de miembros,
   solapamiento parcial, dependencia compartida y disyunción documental
   (flancos incluidos, intervalos separados incluso del límite contiguo).
   El resto queda irresuelto. Una oposición vigente se conserva. F añade
   veto de conflicto si A ya acreditaba concurrencia o si B acreditaba
   oposición independiente. Este veto nunca aporta un lado único. No se
   incorpora automáticamente una dirección aislada de A o C.

### Reloj e identidad

Paquetes Development autorizados por hash, US100 H4, UTC+3 nominal, preparación
13 UTC. La disponibilidad al cierre es retrospectiva y condicional. No hay
autenticación histórica de entrega. Se conserva cada `AsOfUtc` y cada hueco.
Apertura del extremo, confirmación del pivote por flanco derecho, máximo de
disponibilidad del prefijo, primera corrección, terminal, migraciones, miembros
y ruptura son datos distintos. La igualdad en la apertura permite visibilidad
sin asignar orden intravela. Solo una vez visibles todos los requisitos y el
cierre de ruptura se establece la protección. El testigo de descarte anterior
es una comprobación al corte, nunca una señal retroactiva. Las pérdidas solo
usan el sufijo ya cerrado dentro del mismo corte. El alcance es local a cada
ventana. No se propaga una vigencia fuera de la historia disponible.

## Resultados emparejados

64 fechas, 63 con candidatos, 136 claves y 385 observaciones por horizonte.
El 20 de agosto participa en la preparación sin ninguna clave. Hay 13 fechas
con `MissingH4Slots` y 27 claves afectadas en cada horizonte. Se mantiene la
cobertura exigida. Los dos horizontes contienen las mismas claves.

### Membresía y vigencia

Una incidencia es una fecha, perfil y evento del control. Se cuentan todas las
rutas conservadas antes de la decisión. Una ruta puede seguir siendo inutilizable
por orden incierto. Una observación de un mismo evento en otro día vuelve a contar.

| Horizonte y perfil | Incidencias | Únicas | Múltiples | Insuficientes | Sin inicio | Vivas |
|---|---:|---:|---:|---:|---:|---:|
| Diez · 1/1 | 43 | 17 | 5 | 17 | 4 | 15 |
| Diez · 2/2 | 12 | 6 | 1 | 5 | 0 | 5 |
| Diez · 3/3 | 8 | 3 | 1 | 4 | 0 | 3 |
| Diez · total | 63 | 26 | 7 | 26 | 4 | 24 |
| Episodio · 1/1 | 121 | 53 | 9 | 50 | 9 | 36 |
| Episodio · 2/2 | 49 | 22 | 4 | 23 | 0 | 16 |
| Episodio · 3/3 | 41 | 13 | 3 | 25 | 0 | 11 |
| Episodio · total | 211 | 88 | 16 | 98 | 9 | 63 |

| Medida | Diez | Episodio |
|---|---:|---:|
| Incidencias con alguna ruta / rutas guardadas | 39 / 46 | 121 / 137 |
| Días con alguna ruta / con alguna única | 23 / 16 | 43 / 39 |
| Sin ruta compatible / ruta de orden incierto | 20 / 6 | 81 / 17 |
| Únicas directas / reconstruidas 009 | 26 / 0 | 82 / 6 |
| Participaciones de cuerpo de giro / velas físicas distintas | 39 / 25 | 156 / 35 |
| Precios de giro únicos por incidencia / distintos físicamente | 26 / 17 | 88 / 21 |
| Ancla aportada solo por una vela ajena al cuerpo del giro | 17 | 57 |
| Pérdidas por cuerpo / por ancla | 2 / 1 | 25 / 24 |
| Identidades de giro por fecha sin duplicación de perfil | 18 | 57 |
| De esas identidades, vigentes / perdidas | 16 / 2 | 40 / 17 |
| Identidades físicas en todo el horizonte | 17 | 21 |
| Alguna vez vivas / alguna vez perdidas | 15 / 2 | 18 / 8 |

La identidad física usa lado, apertura de ruptura, miembros de origen y giro
y dueños del ancla en la serie. Se sustituyen índices locales por aperturas UTC.
Las 21 identidades de episodio también tienen 21 precios de giro distintos.
Cinco aparecen tanto vivas como perdidas en días sucesivos. En las 88 incidencias
únicas el precio corporal difiere del ancla. En 19 las dos pérdidas coinciden,
en cinco el cuerpo se pierde antes y en una solo se pierde el cuerpo. En 63
ninguna pérdida es visible. No se confunde un extremo geométrico con un miembro.

De los 49 vínculos vivos B de episodio, 19 conservan ruta única viva y el mismo
dueño físico de ancla. En 29 falta secuencia compatible y en uno hay varias.
Al comparar extremos por lado y vela en toda la muestra, de los 18 extremos
físicos vivos alguna vez en B, seis aparecen como ancla de ruta única en D y 12
quedan solo geométricos respecto de esas rutas. D aporta otras 15 anclas físicas.
La intersección global no implica coincidencia en cada fecha.

| Partición exclusiva de NoMember | Diez | Episodio |
|---|---:|---:|
| Ruta única bajo D | 21 | 66 |
| Varias secuencias | 6 | 13 |
| Insuficientes, sin ruta | 12 | 46 |
| Insuficientes, orden sin demostrar | 4 | 11 |
| Sin cierre correctivo previo disponible | 4 | 9 |
| Total | 47 | 145 |

De las 66 únicas de episodio, 42 sobreviven y 24 ya se perdieron. Hay 42,
16 y 8 únicas por perfil 1/1, 2/2 y 3/3. Las 57 insuficientes son distintas de
las nueve sin inicio. Estas últimas no prueban entrega tardía ni que un dato
futuro complete el evento. Las dos incidencias MultipleMembers anteriores
tienen ruta única bajo D. De las nueve Unordered anteriores, siete quedan
insuficientes y dos tienen alternativas múltiples. Ninguna se promueve.

La protección en episodio tarda 8–32 horas desde la apertura correctiva,
4–20 desde la apertura del dueño de la mecha y 0–16 desde la disponibilidad
de la geometría del giro. En 28 de 88, geometría y protección se conocen
juntas (22 directas y seis 009). En 34 la confirmación disponible del pivote
coincide con la apertura de la ruptura. En diez velas los tres intervalos son
8–24, 4–20 y 0–16 horas y hay 13 igualdades de pivote. Comparar con 12–36
horas de B exige recordar el cambio de ancla y de población.

### Relaciones F

| Pares por fecha y perfil entre rutas únicas | Diez | Episodio | Ambas vivas en episodio |
|---|---:|---:|---:|
| Equivalentes, miembros y ancla compartidos | 10 | 40 | 30 |
| Dependencia compartida | 3 | 37 | 6 |
| Solapamiento parcial de miembros | 0 | 0 | 0 |
| Inclusión estricta | 0 | 0 | 0 |
| Independientes | 0 | 15 | 3 |
| Irresueltos | 1 | 3 | 1 |

La duplicación se mide por pares. Tres copias producen tres pares y dos
copias sobrantes. No se restan 40 a 88. Dos de los tres pares independientes
vivos se oponen, el tercero comparte lado. Los dos opuestos son el mismo par
físico del 30 y 31 de julio. Las 37 dependencias compartidas incluyen 31
opuestas sin vigencia simultánea. La ausencia de inclusiones y solapamientos
parciales reales limita su validación a casos sintéticos. Las relaciones
no resueltas de rutas descartadas permanecen en la traza de D, fuera de estos pares.

### Compatibilidad por clave al cruce

| Horizonte | Modelo | Compatible | Contradictoria | Indeterminada | Conflicto | Sin cobertura |
|---|---|---:|---:|---:|---:|---:|
| Diez | A0 original | 6 | 9 | 94 | 0 | 27 |
| Diez | A vigencia | 6 | 9 | 94 | 0 | 27 |
| Diez | B protección | 5 | 9 | 95 | 0 | 27 |
| Diez | C combinado | 11 | 15 | 83 | 0 | 27 |
| Diez | E referencia | 8 | 18 | 83 | 0 | 27 |
| Diez | F linaje | 8 | 18 | 83 | 0 | 27 |
| Episodio | A0 original | 20 | 26 | 47 | 16 | 27 |
| Episodio | A vigencia | 20 | 29 | 54 | 6 | 27 |
| Episodio | B protección | 17 | 25 | 63 | 4 | 27 |
| Episodio | C combinado | 21 | 32 | 45 | 11 | 27 |
| Episodio | E referencia | 28 | 40 | 36 | 5 | 27 |
| Episodio | F linaje | 28 | 38 | 31 | 12 | 27 |

### Conjuntos por fecha al preparar

| Horizonte | Modelo | BUY | SELL | Ninguno | Ambos | Hueco |
|---|---|---:|---:|---:|---:|---:|
| Diez | A0 y A, cada uno | 6 | 3 | 42 | 0 | 13 |
| Diez | B | 4 | 5 | 42 | 0 | 13 |
| Diez | C, E y F, cada uno | 9 | 6 | 36 | 0 | 13 |
| Episodio | A0 | 15 | 8 | 21 | 7 | 13 |
| Episodio | A | 13 | 13 | 23 | 2 | 13 |
| Episodio | B | 10 | 9 | 29 | 3 | 13 |
| Episodio | C | 14 | 12 | 19 | 6 | 13 |
| Episodio | E | 18 | 15 | 16 | 2 | 13 |
| Episodio | F | 18 | 14 | 14 | 5 | 13 |

B→E cambia 54 claves en 28 fechas de episodio. E→F añade siete conflictos
en tres fechas por veto, cinco antes indeterminadas y dos contradictorias.
Colapsar equivalentes nunca genera una dirección nueva. B→F cambia 53 claves
en 27 fechas, C→F 33 en 17, A0→F 42 en 22 y A→F 39 en 20. En diez velas
B→F cambia 24 claves en 16 fechas, C→F 24 en 14 y E→F ninguna. Los totales
iguales por fecha de C y F en diez velas ocultan sustituciones.

| Cambio en episodio | B→F | C→F |
|---|---:|---:|
| Indeterminada a contradictoria | 20 | 12 |
| Indeterminada a compatible | 13 | 5 |
| Indeterminada a conflicto | 6 | 4 |
| Contradictoria a indeterminada | 5 | 5 |
| Contradictoria a compatible | 1 | 3 |
| Contradictoria a conflicto | 2 | 0 |
| Compatible a contradictoria | 0 | 1 |
| Compatible a conflicto | 3 | 0 |
| Conflicto a indeterminada | 2 | 2 |
| Conflicto a contradictoria | 1 | 1 |

| Etapa de F, episodio | Compatible | Contradictoria | Indeterminada | Conflicto | Hueco | Sin sonda definida |
|---|---:|---:|---:|---:|---:|---:|
| Preparation | 0 | 0 | 31 | 12 | 27 | 66 |
| Cross | 28 | 38 | 31 | 12 | 27 | 0 |
| Confirmation | 18 | 19 | 17 | 5 | 15 | 0 |
| Fvg | 5 | 9 | 8 | 2 | 3 | 0 |
| Realignment | 3 | 2 | 4 | 0 | 2 | 0 |
| Decision | 0 | 0 | 1 | 0 | 0 | 0 |

Cada fecha tiene un único cierre H4 aplicable en estos cortes. El contexto
permanece idéntico, cambia la población que llega a cada etapa. La sonda se
introduce desde Cross. La columna sin sonda recoge `InsufficientSpecification`
cuando existía un lado sin dirección candidata visible. La evaluación de
preparación por clave nunca usa su futura dirección para resolverla.

## Reconstrucción de episodios

Fechas de 2026. Horas UTC nominales expresadas como día/hora dentro del mes.
Los tiempos de vela indican **apertura**, las rupturas y pérdidas indican
**cierre**. Restar cinco horas para Bogotá. En cada par de precios del giro
se presenta primero StructuralPrice y después ProtectionAnchor. Los índices
en corchetes son referencias locales de `sources` en episodio, empezando en
cero. Los enlaces se identifican con `link` dentro del mismo contexto.

### 10 de julio · cuatro claves

Los enlaces 1 y 2 SELL parten de [7,8] y [11,12]. Los cuerpos [8] del 07/05
y [12] del 07/21 fijan 29467,1 / 29551,8 y 29354,8 / 29369,3. Se rompe
29432,7 con 29351,9 el 07/17 y 29148,0 con 28821,9 el 08/09. Pierden
vigencia el 09/09 y 09/05 respectivamente. El BUY geométrico que protege
28722,0 sobre 29369,3 cambia de extremo de origen en la vela 08/21.
Falta corrección previa en el enlace 4 y hay dos orígenes para el SELL 5.
E se abstiene. A conserva SELL y escenario BUY con vértice compartido en
2/2 y 3/3. F mantiene el conflicto por veto. Independencia sin demostrar.

### 16 de julio · una clave

El BUY que B asocia a 29132,3 ya había cruzado el cuerpo en la vela 14/09.
El nuevo BUY [9,10] con giro [11] del 14/17 y ancla [12] protege
29633,5 / 29580,5 al romper 29660,3 con 29752,6 el 15/01. Sus dos copias
pierden vigencia el 15/17. Ese cierre 29351,3 bajo 29629,7 valida SELL
desde [11,12] con cuerpos [12,13] del 14/21 y 15/01, ancla [14] y
29855,6 / 29895,9. Comparten dependencias. El cierre posterior 29231,2
admite dos orígenes (29351,0 y 29351,3). F devuelve SELL frente a BUY.
La supervivencia de un lado bajo D no resuelve la independencia del antiguo
par geométrico de B.

### 22 y 23 de julio · dos claves y una clave

El 22, BUY de origen [3,4] y SELL de [10] tienen rupturas geométricas
29173,9 sobre 29034,7 el 21/17 y 28859,7 bajo 28907,1 el 22/13.
Sus protecciones B son 28544,3 y 29205,0. Los cierres 28897,8 sobre
28866,8 el 21/05 y 28952,7 bajo 29015,0 el 22/09 ya habían consumido
las referencias corporales. D no valida miembros de protección para esos
eventos. Los tres BUY geométricos repiten un mínimo. B presenta intervalos
solapados, F queda indeterminado para ambas sondas SELL.

El 23, el SELL de [17,18] ya perdió 28965,1 con 28959,5 el 23/09.
Los orígenes SELL 2/2 y 3/3 de la vela 22/09 se reinician con la mecha
23/05 antes del cierre 28643,6 del 23/13. E no asigna protección.
Se conserva el conflicto independiente de B por el BUY anterior y la
ruptura de 28803,4 que protegió 29184,7. Los seis pares de perfiles son una
oposición física. F la retiene por veto, sin adjudicársela a D.

### 29, 30 y 31 de julio

El 29, SELL 0 tiene origen [0,1], cuerpos [1,2] del 27/01 y 27/05 y ancla
[3] del 27/09. El 27/17 se rompe 28463,2 con 27914,8 y sigue vivo
28601,7 / 28627,7. El otro SELL tiene cruce corporal previo. E contradice
las dos sondas BUY. En A sobreviven 27521,5 y 28056,8 en persistencias
opuestas. Este último extremo se comparte entre perfiles. F mantiene
conflicto por concurrencia, sin prueba nueva de independencia.

El 30/13, BUY 2 rompe 27432,4 con 27691,9 desde [18,19]. El cuerpo [19]
del 30/01 y la mecha [20] del 30/05 fijan 27332,7 / 27223,9. Coexiste
con SELL 0 en intervalos disjuntos. Ambos siguen vigentes el 31. Son dos
observaciones del mismo conflicto independiente, una y cuatro claves.
El conflicto del 30 en C se obtenía por otras referencias. La coincidencia
del resultado no implica genealogía común.

### 2 de octubre · SELL 20261002/LH/M1/1790959380

1. En el enlace 5, el origen [11,12] del 29 de septiembre a las 17 y 21
   tiene borde 30435,7. El cierre 30481,8 del 30 a las 13 lo supera antes
   del cierre 30559,9 del 1 de octubre a la 01 que B asocia a la mecha
   30279,7 de [15]. La protección de B continúa, D descarta esa atribución.
2. Enlaces 1 y 6, origen [16,17], corrección [17] del 30 de septiembre a
   las 17. El 1 de octubre a las 05 el cierre 30756,3 supera 30628,4 y
   protege 30489,3 / 30409,2. D identifica dos copias del mismo giro. El
   cierre 30373,0 del 1 a las 17 pierde ambas coordenadas. No crea SELL.
   El enlace 2 SELL carece de cuerpo correctivo anterior a su ruptura.
3. Enlaces 3, 7 y 8. El origen [19,20] del 1 a la 01 y 05 alcanza
   30922,2 con borde corporal 30756,5. La secuencia correctiva observable
   [20,21,22] abre a las 05, 09 y 13, con borde inferior 30373,0 y mínimo
   30304,1 en [22]. [23] a las 17 sería el terminal alcista, con mínimo
   30367,5. Es una descripción condicional de cuerpos y mechas. Ninguna
   ruta aceptada de D les atribuye la protección del evento [27].
4. El 2 a las 09 UTC (04 Bogotá), [26] ya cierra en 30792,4 sobre
   30756,5. A las 13 UTC (08 Bogotá) [27] cierra en 30944,8 sobre 30922,2.
   Es una ruptura geométrica válida en el control. No se inventa un evento
   previo de D para [26]. En el control, 2/2 y 3/3 replican la protección
   geométrica 30304,1, 1/1 no resuelve el orden. Las protecciones 30279,7
   y 30304,1 tienen orígenes, rupturas y dueños distintos. D no demuestra
   dos giros corporales válidos ni su independencia. No aparece un SELL
   contemporáneo independiente.
5. A0/A/B/C mantienen BUY en episodio y contradicen SELL a las 08:44,
   09:45, 10:00 y 10:03 Bogotá (realineación y decisión). E/F quedan
   indeterminados en ambos horizontes. El veto F protege conflictos
   simultáneos, no todos los lados únicos del control. La contradicción
   geométrica sigue documentada y no se declara que SELL pasara el filtro.
   No se toca el resultado económico de Integrated V2.

### 7 de octubre · una clave

Origen [0,1], cuerpos [1,2,3] del 05/01 al 05/09 y ancla [3].
El 05/17 el cierre 31033,2 supera 30962,9 y protege 30771,8 / 30735,8.
El 07/13 se pierde el soporte geométrico 31094 con 31043,5. El SELL
desde [6,7,8] que rompe 31125,0 con ese cierre tiene cuerpos [8,9,10]
del 06/05 al 06/13 y 31315,6 / 31400,7. Su orden es incierto y no se
selecciona. F conserva BUY compatible. C conserva SELL. La inversión de
lado se extiende al 8 y 9. El mecanismo es la exclusión de una alternativa
y la conservación de otra anterior, sin demostrar que la primera fuese falsa.

### 23 de octubre · cuatro claves

BUY [12] con cuerpos [12,13,14] del 20/21 al 21/05 y ancla [15] protege
29588,0 / 29570,0 tras 29914,3 sobre 29799,7 el 21/17. El 22/05,
29465,7 invalida ambos niveles y rompe 29587,9. SELL [14,15] con cuerpos
[15,16] del 21/09 y 21/13 y ancla [17] conserva 29914,3 / 29958,2.
Seis pares equivalentes y nueve dependencias cruzadas, ningún par opuesto
vivo. La agregación de estructura vencida en A0 ya quedaba acreditada por A.
Es la única resolución de causa demostrada entre los siete conflictos originales.
F conserva SELL, dos compatibles y dos contradictorias.

### 30 de octubre · dos claves

BUY [4,5,6,7], cuerpo [7] del 27/01 y ancla [8] protege 29285,5 / 29152,2
al superar 29404,6 con 29462,5 el 27/13. Sus dos copias se pierden con
29088,1 el 29/21. El SELL con ancla 30044,6 admite [17,18] o [16,17],
con precios 29753,3 y 29765,3. Otro SELL ya cruzó el cuerpo. El SELL único
vigente parte de [24,25], cuerpo [25] del 30/01 y ancla [26], rompe 28826,7
con 28686,2 el 30/13 y protege 28881,6 / 28932,3. Es independiente del
BUY perdido. F contradice ambas sondas. No demuestra por qué la alineación
histórica de A0 era opuesta.

### Balance de conflictos y controles

En las 16 claves de los siete días conflictivos A0, F mantiene seis conflictos,
apoya tres, contradice cinco y deja dos indeterminadas. Cinco días pierden la
etiqueta, pero solo el 23 de octubre (cuatro claves) tiene resolución causal
de la agregación original. Cero resoluciones adicionales demostradas. De los
cinco días conflictivos finales, dos heredan concurrencia de A, uno independencia
geométrica de B y dos una misma oposición independiente en E. Independencia
documental no implica independencia estadística. No se ha demostrado que
eliminar un duplicado resuelva por sí solo una oposición.

Los seis controles históricos incluyen el 3 de julio con ambigüedad histórica
(F sin lado), el 29 de julio, el 7 de agosto con ruptura BUY y pares mixtos
2/2 (F BUY), el 26 de agosto provisional (F sin lado), y el 2 y 7 de octubre.
Sus resultados de control se conservaron incluso cuando F discrepa.

## Decisión de integración

**GO diagnóstico. CONDITIONAL GO para comparación integral.** D, E y F son
funciones trazables con abstención reproducible. No hace falta bloquear la
medición hasta disponer de una clasificación visual. La transferencia económica
y la autoridad del criterio de selección permanecen sin demostrar.

- F tiene 28 compatibles, 38 contradictorias y 70 claves sin un lado utilizable
  (31 indeterminadas, 12 conflictivas y 27 sin cobertura). Una caída del número
  de indeterminaciones no mide acierto.
- Las incidencias de secuencia múltiple afectan a 23 claves de diez fechas,
  el orden incierto a 30 de trece y la ausencia de inicio a 18 de nueve.
  Las categorías se solapan y un evento incierto no bloquea automáticamente
  otro evento del día. Hay 75 incidencias sin ruta por ruptura corporal
  anterior y seis por reinicio. El primer fenómeno alcanza 66 claves en
  30 fechas. La selección heredada de eventos geométricos deja fuera las
  rupturas puramente corporales.
- Cinco claves de cuatro fechas tienen un solo lado F y conservan alguna ruta
  opuesta sin pérdida corporal pero no admisible. El 7–9 de octubre son
  cuatro claves de orden incierto y el 16 de octubre una con alternativas
  múltiples. La inversión C→F del 7–9 exige informar esas divergencias en
  los resultados integrados. No se eligió una variante para favorecerlas.

**Una sola implementación siguiente propuesta.** Comparador experimental
emparejado Integrated V3 contra [Integrated V2](nasdaq-integrated-development-v2.md)
congelado. Preinscribir una rama sombra que registre D/E y simule el filtro F
de episodio desde el cruce visible. Solo compatibilidad explícita permitiría
continuar en esa rama de simulación, sin resolver una puerta humana o canónica.
Conservar todas las otras reglas, datos, claves, horarios y cortes, incluida
la gestión de entradas, SL, TP y resultados incompletos. Registrar ambas
decisiones y la primera divergencia en cada clave, operaciones retenidas y
excluidas, abstenciones, cobertura, resultados resueltos y R pareada solo
cuando exista. Incluir las cinco claves sensibles de forma identificable.
Sin ajustar por ganancias, cambiar V2, activar reglas o utilizar el holdout.
Esta comparación queda propuesta y sin implementar.

## Índice de transiciones individuales

En la [traza NDJSON](nasdaq-h4-causal-structural-turn-membership-v1.ndjson) cada línea contiene una fecha,
el identificador de paquete y sello. Unir `comparisons[].comparison.close` con
`contexts` de la misma línea. Índice 0 para diez y 1 para episodio.
`turns[link]` coincide con el enlace del [control](nasdaq-h4-structural-reference-lineage-v1.ndjson)
en su mismo orden. `sources` contiene los testigos de apertura, cierre,
disponibilidad y OHLC. `pivot`, `correctionStart`, `break`, `members`,
`bodyOwners`, `anchorOwners`, `terminal`, `migrations`, `firstTurn`,
`bodyLoss`, `wickLoss` y `witness` apuntan a sus índices. Las aristas
apuntan a enlaces. Conservar los índices locales evita proyectar hacia
atrás un grupo descubierto en un horizonte distinto.

Cada sonda se identifica por lado B (BUY) o S (SELL) seguido del sufijo de
la clave. Anteponer AAAAMMDD/ al sufijo. En el mismo orden, cada bloque de
seis letras da A0, A, B, C, E y F en Cross. S compatible, X contradictoria,
I indeterminada, C conflicto y G hueco. D explica cada resultado de E/F
por enlace en orden desde cero. Tras el lado, `+` vivo, `x` perdido, `*`
múltiple, `?` orden irresuelto, `n` sin inicio, `p` cruce corporal previo y
`r` reinicio de origen. `veto` conserva concurrencia anterior, `gap` impide
evaluar y el guion indica lista vacía. Los estados individuales posteriores
se conservan en la traza aunque no haya nuevas velas H4.

| Mes-día | Sondas | Diez | Episodio | D en diez | D en episodio |
|---|---|---|---|---|---|
| 07-03 | SLH/M1/1783096200, SAH/M1/1783103400 | IIIIII IIIIII | IIIIII IIIIII | `S?` | `S?` |
| 07-06 | BLL/M1/1783355400, SLH/M1/1783355640, SAH/M1/1783357860 | GGGGGG GGGGGG GGGGGG | GGGGGG GGGGGG GGGGGG | `gap` | `gap` |
| 07-07 | BLL/M1/1783441800, BAL/M1/1783441980 | IIIIII IIIIII | IIIIII IIIIII | `Sp` | `Sp` |
| 07-08 | BAL/M1/1783528200 | IIIIXX | IIIIXX | `S+ S+ Sp Sp` | `Sp S+ S+ Sp Sp` |
| 07-09 | SLH/M1/1783614900, SAH/M1/1783617660 | IIXXII IIXXII | IIXXII IIXXII | `Br Bn` | `Sp Sx Sx Br Bn Sp Sp` |
| 07-10 | SLH/M1/1783701060, SAH/M1/1783702320, BAL/M1/1783704720, BLL/M1/1783704780 | IIIIII IIIIII IIIIII IIIIII | CCXCIC CCXCIC CCSCIC CCSCIC | `S*` | `Sp Sx Sx Br Bn S* Sp Sp veto` |
| 07-13 | BLL/M1/1783960800, BAL/M1/1783961100 | GGGGGG GGGGGG | GGGGGG GGGGGG | `gap` | `gap` |
| 07-14 | SAH/M1/1784048940 | IIIIII | IIIIII | `Sx` | `Sx` |
| 07-15 | BLL/M1/1784133480, BAL/M1/1784136120 | SSISSS SSISSS | SSSSSS SSSSSS | `B+ B+` | `Sx Bp B+ B+` |
| 07-16 | BLL/M1/1784220060 | IIIIII | CXCCXX | `S* S* S*` | `Sx Bp Bx S+ S* Bx S* S*` |
| 07-17 | BLL/M1/1784306040, BAL/M1/1784307660, SLH/M1/1784308200 | IIIIII IIIIII IIIIII | IIXXXX IIXXXX IISSSS | `-` | `Sx Bp Bx S+ S* Bx S* S*` |
| 07-20 | SLH/M1/1784565120, SAH/M1/1784566860 | GGGGGG GGGGGG | GGGGGG GGGGGG | `gap` | `gap` |
| 07-21 | SAH/M1/1784651460, SLH/M1/1784651760, BLL/M1/1784653500 | IIIIII IIIIII IIIIII | IIIIII IIIIII IIIIII | `-` | `-` |
| 07-22 | SLH/M1/1784738520, SAH/M1/1784744820 | IISSII IISSII | CSCCII CSCCII | `Sp` | `Bp Sp Bp Bp` |
| 07-23 | BLL/M1/1784824500 | IIXXII | XXCCIC | `Sp Sr Sr` | `Bp Sp Sp Bp Sr Bp Sr veto` |
| 07-24 | BLL/M1/1784910600, BAL/M1/1784911320 | IIIIII IIIIII | XXXXII XXXXII | `-` | `Bp Sp Sp Bp Sr Bp Sr` |
| 07-27 | BAL/M1/1785169920 | GGGGGG | GGGGGG | `gap` | `gap` |
| 07-28 | BAL/M1/1785256620, BLL/M1/1785256620, SLH/M1/1785264360 | IIIIXX IIIIXX IIIISS | IIIIXX IIIIXX IIIISS | `S+` | `S+` |
| 07-29 | BLL/M1/1785343620, BAL/M1/1785345180 | SSISII SSISII | CCICXC CCICXC | `-` | `S+ Sp veto` |
| 07-30 | SLH/M1/1785429180 | XXIXXX | XXSCCC | `S* B+` | `S+ S* B+ S* Sp Sp` |
| 07-31 | SAH/M1/1785515400, SLH/M1/1785515520, BLL/M1/1785516240, BAL/M1/1785516480 | IIIIXX IIIIXX IIIISS IIIISS | IIIICC IIIICC IIIICC IIIICC | `B+` | `S+ S* B+ S* B? Sp Sp B?` |
| 08-03 | BLL/M1/1785774600, BAL/M1/1785775020, SLH/M1/1785777480, SAH/M1/1785778560 | GGGGGG GGGGGG GGGGGG GGGGGG | GGGGGG GGGGGG GGGGGG GGGGGG | `gap` | `gap` |
| 08-04 | SLH/M1/1785861000 | IIIIXX | IIIIXX | `B+` | `B+` |
| 08-05 | SAH/M1/1785947400, SLH/M1/1785947400, BLL/M1/1785952380, BAL/M1/1785953880 | IIIIII IIIIII IIIIII IIIIII | XXIXXX XXIXXX SSISSS SSISSS | `-` | `B+` |
| 08-06 | BLL/M1/1786033800, BAL/M1/1786034460, SLH/M1/1786036020, SAH/M1/1786039800 | IIIIII IIIIII IIIIII IIIIII | SIIISS SIIISS XIIIXX XIIIXX | `Sp` | `B+ Sp` |
| 08-07 | SAH/M1/1786122240 | IIIIXX | XXIXXX | `B+ Bp Bp` | `B+ Sp Sp B+ Bp Bp` |
| 08-10 | BAL/M1/1786379400, BLL/M1/1786379640 | GGGGGG GGGGGG | GGGGGG GGGGGG | `gap` | `gap` |
| 08-11 | BLL/M1/1786466100, BAL/M1/1786466760 | IIIIII IIIIII | IIIIII IIIIII | `-` | `-` |
| 08-12 | SLH/M1/1786552620 | XXXXXX | XXXXXX | `Sx B+ B+ B+` | `Sx B+ Sp B+ Sp B+` |
| 08-13 | SLH/M1/1786638660, SAH/M1/1786638840 | IIIIII IIIIII | XXXXXX XXXXXX | `-` | `Sx B+ Sp B+ Sp B+ Bp` |
| 08-14 | SAH/M1/1786725000, BLL/M1/1786725420, SLH/M1/1786726080, BAL/M1/1786730340 | XXIXII SSISII XXIXII SSISII | XXXXXX SSSSSS XXXXXX SSSSSS | `Bp` | `Sx B+ Bp Sp B+ B+ Sp B+ Bp B+` |
| 08-17 | BLL/M1/1786984680, BAL/M1/1786984740 | GGGGGG GGGGGG | GGGGGG GGGGGG | `gap` | `gap` |
| 08-18 | BLL/M1/1787070600 | IIIIXX | IIIIXX | `S+` | `S+` |
| 08-19 | SAH/M1/1787157660, BLL/M1/1787158140, BAL/M1/1787158260 | IIIIII IIIIII IIIIII | IIIISS IIIIXX IIIIXX | `Sn` | `S+ Sn` |
| 08-20 | - | - | - | `Sp Sp Sp` | `S+ Sn Sp Sp Sp` |
| 08-21 | SAH/M1/1787329860, BLL/M1/1787329920, BAL/M1/1787331240 | IIIIII IIIIII IIIIII | SSSSSS XXXXXX XXXXXX | `-` | `S+ Sn Sp Sp Sp Sp Sp` |
| 08-24 | BAL/M1/1787589060, BLL/M1/1787589060 | GGGGGG GGGGGG | GGGGGG GGGGGG | `gap` | `gap` |
| 08-25 | SAH/M1/1787675400, BLL/M1/1787678580 | IIIIII IIIIII | IIIIII IIIIII | `-` | `-` |
| 08-26 | SLH/M1/1787761860, SAH/M1/1787762640 | IIIIII IIIIII | IIIIII IIIIII | `S*` | `S*` |
| 08-27 | BLL/M1/1787848320 | IIIIII | IISSSS | `-` | `S* B+ B+ B+` |
| 08-28 | BAL/M1/1787934660, BLL/M1/1787934660, SLH/M1/1787935200, SAH/M1/1787938680 | IIIIII IIIIII IIIIII IIIIII | SSSSSS SSSSSS XXXXXX XXXXXX | `-` | `S* B+ B+ B+` |
| 08-31 | BLL/M1/1788195960 | GGGGGG | GGGGGG | `gap` | `gap` |
| 10-01 | BLL/M1/1790872260, BAL/M1/1790874000 | IISSSS IISSSS | SSSSSS SSSSSS | `B+ B+` | `Bp B+ Bp Bp B+` |
| 10-02 | SLH/M1/1790959380 | IIXXII | XXXXII | `Sn Bp Bp` | `Bp Bx Sn Bp Bp Bp Bx Bp Bp` |
| 10-05 | SLH/M1/1791217860, SAH/M1/1791218700 | GGGGGG GGGGGG | GGGGGG GGGGGG | `gap` | `gap` |
| 10-06 | SLH/M1/1791304200 | IIIIXX | IIIIXX | `B+ B?` | `B+ B?` |
| 10-07 | BLL/M1/1791391020 | IIIIII | CXIXSS | `B? S?` | `B+ B? S?` |
| 10-08 | BAL/M1/1791477300, SLH/M1/1791480000 | IIIIII IIIIII | XXIXSS SSISXX | `-` | `B+ B? S?` |
| 10-09 | BLL/M1/1791563400 | IIIIII | XXXXSS | `-` | `B+ B? S? Sp Sp Sp` |
| 10-12 | BLL/M1/1791822600 | GGGGGG | GGGGGG | `gap` | `gap` |
| 10-13 | BLL/M1/1791909060, BAL/M1/1791909120, SLH/M1/1791909660 | IIIIII IIIIII IIIIII | IIIIII IIIIII IIIIII | `-` | `-` |
| 10-14 | BLL/M1/1791995400 | XXIXXX | XXIXXX | `Bn S? S+ S+` | `Bn S? S+ S+` |
| 10-15 | BLL/M1/1792081800, BAL/M1/1792082040, SLH/M1/1792086120 | IIIIII IIIIII IIIIII | IIIIXX IIIIXX IIIISS | `-` | `Bn S? S+ S+` |
| 10-16 | BAL/M1/1792168500 | IIIIII | XXIXXX | `B*` | `Bn S? B* S+ S+` |
| 10-19 | SLH/M1/1792427580, BLL/M1/1792429380, SAH/M1/1792430100 | GGGGGG GGGGGG GGGGGG | GGGGGG GGGGGG GGGGGG | `gap` | `gap` |
| 10-20 | BAL/M1/1792513800, BLL/M1/1792514400, SLH/M1/1792516080, SAH/M1/1792517100 | IIIIII IIIIII IIIIII IIIIII | IIIIII IIIIII IIIIII IIIIII | `S? Sp` | `S? Sp` |
| 10-21 | BAL/M1/1792600980, SLH/M1/1792602120, SAH/M1/1792607700 | IIIIII IIIIII IIIIII | IIIIII IIIIII IIIIII | `-` | `S? Sp` |
| 10-22 | BAL/M1/1792686600, SLH/M1/1792686840, BLL/M1/1792689720 | IIXXXX IISSSS IIXXXX | SIXXXX XISSSS SIXXXX | `S+ S+ S+` | `S? Sp Bx S+ Bx S+ Bx S+` |
| 10-23 | BAL/M1/1792773000, BLL/M1/1792773000, SAH/M1/1792777200, SLH/M1/1792777560 | IIIIII IIIIII IIIIII IIIIII | CXXXXX CXXXXX CSSSSS CSSSSS | `-` | `S? Sp Bx S+ Bx S+ Bx S+` |
| 10-26 | SAH/M1/1793035020, SLH/M1/1793035080 | GGGGGG GGGGGG | GGGGGG GGGGGG | `gap` | `gap` |
| 10-27 | SAH/M1/1793118600, SLH/M1/1793118840 | XXIXXX XXIXXX | XXIXXX XXIXXX | `B+ B+` | `B+ B+` |
| 10-28 | BLL/M1/1793205000, BAL/M1/1793206080 | IIIIII IIIIII | SSISSS SSISSS | `Bp` | `B+ Bp B+` |
| 10-29 | BLL/M1/1793291460, BAL/M1/1793291580 | IIIIII IIIIII | SSISSS SSISSS | `-` | `B+ Bp B+` |
| 10-30 | BLL/M1/1793377800, BAL/M1/1793379480 | XXXXXX XXXXXX | CXXXXX CXXXXX | `Sp S+` | `Bx Bp Sp S+ Bx Sp S*` |

## Reproducción y validación

Base limpia en dev y origin/dev `4948908ee96807d18fe4d03fe8804e62d12acdfd`.
SHA-256 sobre UTF-8 LF. [Población](nasdaq-integrated-development-v1.json)
`80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38`.
[Protocolo previo D/E/F](nasdaq-h4-causal-structural-turn-membership-v1-protocol.md)
`6efe6d748c8efc0a27991a6b52b18a6db5563d95379e3d0408aa417040a00d03`.
Reproducción del control anterior de 777127 bytes
`08b1b9e26b1628ad6af48b5b5c56c7fc283f77d97504e063b362fb4fb43542ff`.
Dos ejecuciones nuevas idénticas de 838874 bytes
`0375e0875ad19941265e47b711c99dfdfaa9b82bc6d04eb36b1e8b64b5cdccf5`.

Desde la raíz, usar los paquetes autorizados y ejecutar secuencialmente
con las variables de exportación sin definir. Solo la generación inicial
usó `MONEYWAY_TURN_EXPORT=1` con creación exclusiva. Para repetir la comprobación
ejecutar dos veces el filtro de membresía. Detenerse ante cualquier fallo.
Exigir observación cerrada, disco libre ≥10 GiB, RAM disponible ≥3072 MiB y
margen de compromiso ≥6 GiB antes y después de cada etapa.

```powershell
$env:DOTNET_PROCESSOR_COUNT='1';$env:DOTNET_CLI_USE_MSBUILD_SERVER='0';$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT='C:/MoneyWay/session';$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path
dotnet restore MoneyWay.sln --disable-parallel -m:1
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false -v:q
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --filter "FullyQualifiedName~H4"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqH4ScenarioValidityDevelopmentTests
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqH4LineageDevelopmentTests --logger "console;verbosity=detailed"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqH4TurnMembershipDevelopmentTests --logger "console;verbosity=detailed"
dotnet test MoneyWay.sln --no-build -m:1
```

Compilación sin errores ni advertencias. Pasaron 281 pruebas unitarias H4,
los controles de escenarios y linaje y las dos ejecuciones nuevas. Las pruebas
sintéticas incluyen simetría, igualdad y demora de un tick, corrección ausente,
alternativas, migración y colisión, mecha terminal, orden, determinismo,
sufijo futuro, pérdidas, no resurrección, inclusión, solapamiento y oposición.
La comparación histórica verifica controles en cada corte, identidad de
paquetes, cobertura, fechas, sondas y ausencia de permisos estratégicos.
Una lectura independiente de la traza verificó los 385 cortes, 274 incidencias
entre horizontes, 183 rutas, 366 primeras pérdidas o ausencias de pérdida y
2988 clasificaciones con sonda. No constituye validación externa del algoritmo.

La regresión secuencial completa del 21 de diciembre aprobó 4986 pruebas.
Dominio 228, aplicación 3492, integración 1221 y backtesting 45. Cero fallos.
Las 17 omisiones condicionadas corresponden a evidencia histórica local (13),
PostgreSQL aislado (3) y exportación opcional V1 (1). El estudio emparejado
V1/V2 y las regresiones de diciembre permanecieron habilitados. El holdout,
los resultados prospectivos de diciembre y el replay sin validar no alimentaron
la selección ni el contraste D/E/F.

| Medición global | Disco libre GiB | RAM libre MiB | Compromiso GiB | Margen GiB |
|---|---:|---:|---:|---:|
| Preflight | 11,06 | 5198 | 13,13 | 12,20 |
| Antes de regresión | 11,05 | 5790 | 12,93 | 12,40 |
| Al terminar regresión | 11,05 | 5415 | 12,98 | 12,35 |

Mínimos observados en el seguimiento de regresión de 11,03 GiB libres,
4472 MiB disponibles y 11,30 GiB de margen. Son muestras, no medición
continua. Observación finalizada de forma natural antes de empezar. MT5
8056, Worker 5844, API 20388 y frontend 16804 conservaron identidad.
HTTP 200 en salud, estado y frontend. Recibo 21716 de run-000000020653
completo y estable con hash de sonda y enlace anterior correctos. Verificados
el recibo final 21416, diario y publicación del lunes y el hash del replay
sin validar. Se preservaron ejecución deshabilitada, admisión cerrada, Demo,
datos originales, versiones activas, tareas y releases.
