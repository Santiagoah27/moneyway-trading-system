# Nasdaq · H4 contextual, obligatorio o veto por contradicción

**F obligatorio redujo la exposición sin demostrar ventaja económica.**
En 64 fechas Development retuvo una de tres posiciones. Excluyó dos
ganancias por incertidumbre y no evitó pérdidas observadas. Usar F como
contexto o vetar solo contradicción inequívoca produjo exactamente los
mismos tres cierres, aunque difirió en 36 decisiones de cruce. Esta muestra
no permite decidir entre las políticas ni atribuir capacidad predictiva a F.

`EXP-NQ-H4-CONTEXTUAL-VS-MANDATORY-FILTER-V1` · `candidate` · 21 diciembre 2026.
Base dev `130d0b5f4cc1d77b2048a3375448d741a7de57dd`.
[Protocolo congelado](nasdaq-h4-contextual-vs-mandatory-filter-v1-protocol.md) ·
[Resultados emparejados](nasdaq-h4-contextual-vs-mandatory-filter-v1.ndjson) ·
[Comparador aislado](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqH4PolicyComparison.cs).

## Autoridad y alcance

La [revisión humana registrada del vídeo 3](../strategies/nasdaq/changelog.md)
en torno a 04:25 y 07:50–09:15 y la resolución de
[NQ-Q-SW-006](../strategies/nasdaq/open-questions.md) sustentan la alineación.
Se consultaron los registros de revisión humana. No se hizo una nueva
adjudicación del vídeo original. La [especificación auditada, §§ 6 y 9](../strategies/nasdaq/strategy-specification.md)
exige determinar la dirección permitida en H4 (NQ-H4-001) y usar referencias
relevantes previamente preparadas. Una toma válida de mínimo orienta BUY y
una de máximo SELL. Solo una orientación alineada habilita la espera del
paso 4. Una toma decisiva desalineada en [08:30,11:00) invalida la sesión.
Un cruce posterior alineado no la reactiva. La revisión directa del
3 de octubre (vídeo 3, 04:15–04:30, 07:55–08:25 y 10:35–10:55, §6.2)
sustituye la interpretación previa que permitía otro setup. La lectura humana de los vídeos
2 y 3 admite persistencia entre sesiones hasta transición válida.

Los ADR 0011, 0012, 0019 y 0020–0024 delimitan reconstrucción, snapshots,
cambio de par activo, pertenencia y disponibilidad de evidencia. La geometría
de un giro y su protección tienen funciones distintas. La atribución automática
de miembros de un giro, el papel de perfiles concurrentes y la clasificación F
siguen siendo hipótesis. El alcance de [ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md)
permite medir alternativas en Research. Ninguna de las tres implementa por sí
sola la invalidación humana de la sesión. Incluso A filtra por candidato y usa
una aproximación experimental de la dirección. La extensión hasta 11:30 y la
dependencia experimental del FVG de continuación permanecen congeladas.
La especificación considera opcional el apoyo del FVG. Estas diferencias
limitan cualquier traslado a una estrategia operativa.

## Qué cambia y cuándo

- [Escenarios y vigencia](nasdaq-h4-scenario-structural-validity-v1.md) separa
  la ruptura histórica de su contribución viva. El [linaje](nasdaq-h4-structural-reference-lineage-v1.md)
  conserva vínculos estructurales y oposición independiente.
  En [membresía](nasdaq-h4-causal-structural-turn-membership-v1.md), D describe
  la pertenencia local del giro, sin voto direccional. E conserva vínculos
  únicos cuyo cuerpo sigue vigente. F conserva la oposición previa y consolida
  equivalencias sin inventar precedencia. Se guardan miembros, rutas, pérdidas
  de vigencia y enlaces junto a la sonda de cada candidato.
- [V3](nasdaq-integrated-v3-causal-comparison-v1.md) fija la sonda al primer
  cruce demostrado por referencia. El corte `Cross.AsOfUtc` exige identidad
  del paquete, vela cerrada y disponibilidad comprobable en ese prefijo.
  El episodio continuo es la única fuente decisional H4. Preparación,
  confirmación y cortes posteriores mantienen su función diagnóstica.
  `NoVisibleProbe` incumple la vinculación y detiene la comparación.
- El F agregado puede ser único y conservar una ruta opuesta aún viable de
  membresía múltiple o insuficiente. Se conservan tanto F como los índices de
  esas alternativas. En ese caso V3 marca `OppositeAlternative` antes de
  declarar compatibilidad o contradicción. Un conflicto retiene evidencia
  de ambos sentidos. Indeterminación significa que no se puede establecer
  dirección con evidencia suficiente para evaluar el episodio. Un hueco de
  historia H4 recibe su propia categoría. Solo `Contrary` acredita aquí
  dirección viva contraria sin alternativa material pendiente.
- [Integrated V2](nasdaq-integrated-development-v2.md) recorre cada ruta
  individual sin usar resultados ajenos hasta la reserva. El comparador
  reutiliza las mismas instancias de ruta para los tres brazos y recalcula
  la reserva en C sobre el subconjunto superviviente. La selección solo
  recibe el estado congelado al cruce. Se preservan niveles, excesos,
  sustituciones de ancla, SC/IFVG, arbitraje, continuación, intentos M1,
  objetivos, SL A, TP B, riesgo, espera y desenlace.
- La [consolidación](nasdaq-causal-convergent-setup-identity-reservation-v1.md)
  exige la prueba positiva original de continuidad para unir procedencias,
  incluida cobertura suficiente. B y C admiten un cruce sin H4 a la siguiente
  etapa experimental, sin otorgarle alineación ni relajar el contrato posterior
  de identidad. La primera reserva consume el intento incluso ante rechazo.
  En los dos objetivos de sesión, los brazos internos `B` y `C` identifican
  respectivamente sesión A y sesión B. La política H4 es un eje distinto.

| Estado al cruce | A Mandatory | B Contextual | C ContradictionOnly |
|---|---|---|---|
| Compatible inequívoco | Sigue | Sigue | Sigue |
| Contrario inequívoco | Veto | Sigue | Veto |
| Indeterminado, conflicto, alternativa opuesta o falta exclusiva de H4 | Veto | Sigue con incertidumbre | Sigue con incertidumbre |

## Población e integridad

El [registro del Worker](../../src/backend/MoneyWay.Worker/NasdaqRetrospectiveAuthorizations.json)
y ADR [0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md)
y [0030](../decisions/0030-authorize-retrospective-development-datasets.md)
solo autorizan estas tres poblaciones. Los cuatro marcos de cada paquete
conservan las huellas de original y metadata del [inventario](nasdaq-integrated-development-v1.json).
Se verificaron paquetes, identidad y pines registrados. Esta ejecución no
hizo una adquisición independiente de los originales.

| Paquete | Jornadas | SHA-256 |
|---|---:|---|
| development-2026-07 | 21 | `1dbe9031fbb500957ed6b6e213be5f66f0f2159096ebdad81d855490a5ce9811` |
| development-2026-08 | 21 | `f74feac2cc7e02c0d5cfd627c77dde7dab99cfc3ad54894d40e3f104d09f59c1` |
| october-development-202610 | 22 | `6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b` |

US100 Demo. El cursor multitemporal fusiona cierres H4/H1/M5/M1 a UTC+3
nominal, con disponibilidad modelada al cierre. Cada día conserva 210
prefijos desde 08:00 y 209 pasos de [08:00,11:30) Bogotá. Se omite la
instantánea 08:30 que cierra el último minuto previo. Cobertura estricta de
15 H1, 114 M5 y 570 M1 en las 64 sesiones. Se retienen los cuatro niveles
diarios y la sesión sin cruce del 20 de agosto. La ventana H4 del episodio
tiene entre 10 y 28 barras requeridas. Hay 51 sesiones con cobertura y 13
con `MissingH4Slots` (27 claves). No se imputa dirección ni se rellenan huecos.
La disponibilidad histórica no autentica recepción real.

## Embudo

Cada celda muestra claves / fechas distintas hasta geometría. En B las
dos cifras de realineación corresponden a objetivo de sesión A y B.
Desde reserva la unidad es la sesión. Ninguna fecha cuenta dos veces por
tener dos referencias o dos configuraciones con el mismo resultado.

| Etapa | A | B | C |
|---|---:|---:|---:|
| Cobertura intradía | 64 fechas | 64 fechas | 64 fechas |
| Referencias de liquidez | 256 / 64 | 256 / 64 | 256 / 64 |
| Cruces | 136 / 63 | 136 / 63 | 136 / 63 |
| Política H4 | 25 / 16 | 136 / 63 | 100 / 52 |
| Estructura M5 | 20 / 15 | 87 / 49 | 68 / 43 |
| Confirmación | 17 / 13 | 74 / 46 | 55 / 38 |
| Arbitraje resuelto | 12 / 9 | 46 / 32 | 36 / 26 |
| FVG | 4 / 3 | 27 / 18 | 19 / 14 |
| Pullback | 4 / 3 | 23 / 16 | 16 / 12 |
| Realineación | 2 / 1 | 11 / 7 o 13 / 8 | 9 / 6 |
| Geometría | 2 / 1 | 8 / 5 | 6 / 4 |
| Reservas | 1 | 5 | 4 |
| Rechazos | 0 | 2 | 1 |
| Aperturas | 1 | 3 | 3 |
| Cierres resueltos | 1 | 3 | 3 |

**Atribución.** A retira 111 de 136 claves (81,62 %). De esas 111,
105 no llegan a geometría en B, cuatro sostienen dos reservas ya irresueltas
y dos son entradas. C retira 36 de 136 (26,47 %). De ellas 34 no llegan a
geometría y las dos restantes ya competían en la reserva irresuelta del
13 de agosto. La reducción de candidatos de C no redujo exposición económica.

| Transición | Pérdida en A | Pérdida en B | Pérdida en C |
|---|---:|---:|---:|
| Admitido → estructura M5 | 5/25 (20,00 %) | 49/136 (36,03 %) | 32/100 (32,00 %) |
| Estructura → confirmación | 3/20 (15,00 %) | 13/87 (14,94 %) | 13/68 (19,12 %) |
| Confirmación → arbitraje | 5/17 (29,41 %) | 28/74 (37,84 %) | 19/55 (34,55 %) |
| Arbitraje → continuación | 8/12 (66,67 %) | 19/46 (41,30 %) | 17/36 (47,22 %) |

La principal dependencia posterior por volumen en B y C es la estructura
M5. En B faltan referencias disponibles en 47 claves. Otras dos conservan
orden irresuelto (AH el 14 de julio y el 7 de agosto). C retiene 31 casos
sin estructura y el del 14 de julio sin orden. Ninguna de estas cifras
equivale a operaciones perdidas. El NDJSON lista cada clave y su terminal.
Las cinco pérdidas de estructura en A son LH 17 jul, LL 6 ago, AL 1 oct,
AH 23 oct y LL 28 oct. En A domina después del filtro el paso a FVG.
Se invalidan seis contextos (dos el 15 jul, uno el 27 ago y uno cada día
15, 23 y 28 oct). Dos siguen esperando el 5 ago. En B se invalidan 13,
cinco esperan y uno consume objetivo. C conserva 12, cuatro y uno.
Después de realinear faltan stops vigentes en tres o cinco rutas B y tres
rutas C. No se relajó ninguna abstención.

## Contexto disponible antes de la decisión

En B una reserva es un intento, incluso cuando no se prueba la identidad
común. Las oportunidades con apertura se cuentan una vez por fecha y política.
La clase se fija al cruce de cada origen. Los grupos de esta muestra tienen
una sola clase compartida. Las fechas por categoría se solapan. El denominador
de frecuencia son las 64 sesiones y el de expectativa los cierres de la clase.

| F al cruce | Claves / fechas | Geometrías | Reservas | Entradas / ganadoras | Frecuencia | R bruto | R por cierre |
|---|---:|---:|---:|---:|---:|---:|---:|
| Compatible inequívoco | 25 / 16 | 2 | 1 | 1 / 1 | 1,5625 % | +0,161197 | +0,161197 |
| Contrario inequívoco | 36 / 22 | 2 | 1 | 0 / 0 | 0 % | N/D | N/D |
| Indeterminado | 31 / 14 | 1 | 1 | 1 / 1 | 1,5625 % | +0,290248 | +0,290248 |
| Conflicto | 12 / 5 | 0 | 0 | 0 / 0 | 0 % | N/D | N/D |
| Alternativa opuesta | 5 / 4 | 1 | 1 | 1 / 1 | 1,5625 % | +0,826021 | +0,826021 |
| Cobertura H4 insuficiente | 27 / 13 | 2 | 1 | 0 / 0 | 0 % | N/D | N/D |

En cada clase hay cero pérdidas, empates e incompletas. Ninguna tiene más
de una apertura. F permite documentar acuerdo, incertidumbre y oposición,
además de cuantificar a qué rutas se renuncia. La capacidad predictiva no
se puede estimar con fiabilidad. En particular, no hay posición contextual
contraria cuyo desenlace permita valorar el veto de C.

### Cinco candidatos con alternativa opuesta

En todos A veta al primer cruce y B/C preservan la ruta. El enlace opuesto
de índice 2 se interpreta solo en su episodio. En 8 y 16 de octubre una
clasificación agregada contraria no basta para justificar el veto de C.

| Fecha 2026 · Bogotá | Clave de toma | F agregado respecto a la toma | Resultado B y C |
|---|---|---|---|
| 7 oct 08:38 | LL M1/1791391020 | Compatible BUY | BUY modelada |
| 8 oct 08:36 | AL M1/1791477300 | Compatible BUY | Sin estructura M5 |
| 8 oct 09:21 | LH M1/1791480000 | Contrario a SELL | Sin estructura M5 |
| 9 oct 08:31 | LL M1/1791563400 | Compatible BUY | Sin estructura M5 |
| 16 oct 08:36 | AL M1/1792168500 | Contrario a BUY | Sin estructura M5 |

### Reservas y diferencias económicas

Horas de Bogotá. La primera diferencia respecto de B es la hora de la
exclusión por H4. La señal y el desenlace posterior no la causan.

| Fecha | Origen y primera disponibilidad | A | B | C |
|---|---|---|---|---|
| 13 ago | LH 08:32 y AH 08:35, contrarios | Ambos vetados | Rechazo 10:37 por orden previo de LH sin resolver | Ambos vetados |
| 24 ago | AL y LL 08:32, sin cobertura H4 | Ambos vetados | Rechazo 10:10 por cobertura y orden intravela | Mismo rechazo |
| 2 oct | LH 08:44, indeterminado | Vetado | SELL +0,290248 R | Igual que B |
| 7 oct | LL 08:38, alternativa SELL | Vetado | BUY +0,826021 R | Igual que B |
| 29 oct | LL 08:32, AL 08:34, ambos compatibles | BUY +0,161197 R | Igual que A | Igual que A |

El rechazo original del 13 de agosto sigue visible en el control contextual.
`OrderingUnresolved` impide probar la continuidad, aunque coincidan precios.
El 24 de agosto el minuto compartido M1/1787589060 no demuestra la secuencia
de barrido. `SweepOrderUnresolved` subsiste independientemente de la falta
de cobertura. Ninguna de las dos reservas da derecho a reentrada. No hay
resultado económico imputado a ninguna.

| Fecha | Reserva | Entrada modelada | SL | TP | TP observable |
|---|---|---|---:|---:|---|
| 2 oct | 10:03 | SELL 30920,1 a las 10:04 | 31049,3 | 30882,6 | 10:09 |
| 7 oct | 09:32 | BUY 31042,7 a las 09:33 | 30976,6 | 31097,3 | 10:36 |
| 29 oct | 09:33 | BUY 29468,2 a las 09:34 | 29364,6 | 29484,9 | 09:35 |

Los dos primeros recorridos mantienen la limitación previa de invalidación
SC sin determinar. El 29 de octubre conserva el IFVG y la consolidación
demostrada a las 09:33 con dos orígenes, un intento y una única posición.
Los tres cierres tienen `TargetOnlyInMinute`. Se preserva la espera de
un minuto y se mide el riesgo desde el precio de apertura modelado.

## Resultado económico por política

Las dos configuraciones de objetivo produjeron las mismas posiciones.
La tabla se aplica a cada una por separado. Las columnas comparten los
mismos hechos económicos. Sumarlas duplicaría observaciones.

| Medida | A | B | C |
|---|---:|---:|---:|
| Operaciones / cierres | 1 / 1 | 3 / 3 | 3 / 3 |
| Ganadoras | 1 | 3 | 3 |
| Perdedoras / planas / incompletas | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 |
| Frecuencia | 1,5625 % | 4,6875 % | 4,6875 % |
| Acierto | 100 % | 100 % | 100 % |
| R bruto | +0,161197 | +1,277466 | +1,277466 |
| Media por cierre | +0,161197 | +0,425822 | +0,425822 |
| Mediana | +0,161197 | +0,290248 | +0,290248 |
| Ganancia media | +0,161197 | +0,425822 | +0,425822 |
| Pérdida media / Profit Factor | N/D | N/D | N/D |
| Drawdown máximo de cierres | 0 R | 0 R | 0 R |
| R bruto por sesión | +0,002519 | +0,019960 | +0,019960 |
| R neto | N/D | N/D | N/D |
| Conservadas frente a B | 1 | 3 | 3 |
| Ganadoras excluidas frente a B | 2 | 0 | 0 |
| Pérdidas evitadas frente a B | 0 | 0 | 0 |
| Nuevas o sustituidas frente a B | 0 | 0 | 0 |

A reduce 3,125 puntos porcentuales la frecuencia y pierde 1,116269 R bruto
frente a B. C empata con B. El R por sesión divide por toda la población,
sin asignar R individual a fechas sin trade. Las pérdidas medias y el factor
carecen de denominador. El drawdown solo mide cierres. Faltan cotizaciones
ejecutables, spread, costes y deslizamiento. No se anualiza.

| Mes | Sesiones | Cruces que siguen A / B / C | Operaciones A / B / C | R bruto A / B / C |
|---|---:|---|---|---|
| Julio | 21 | 4 / 44 / 38 | 0 / 0 / 0 | N/D en los tres |
| Agosto | 21 | 11 / 46 / 28 | 0 / 0 / 0 | N/D en los tres |
| Octubre | 22 | 10 / 46 / 34 | 1 / 3 / 3 | +0,161197 / +1,277466 / +1,277466 |

En octubre las frecuencias son 4,55 %, 13,64 % y 13,64 %. Las tres
operaciones eran conocidas antes de fijar el protocolo y se concentran
en el mismo mes. El empate B/C no demuestra equivalencia predictiva.
No hay evidencia suficiente para promover una política, interpretar F como
regla del mentor ni iniciar una evaluación definitiva en el holdout.

## Población adicional y siguiente implementación

No existe otra población disjunta en el registro aprobado. No se consultó
evidencia adicional ni el holdout. **Se solicita autorización separada**
para adquirir y preparar dos bloques Development de septiembre de 2026.
El [control de exposición](../../src/backend/MoneyWay.Worker/NasdaqEvidenceReadinessCommand.cs)
marca el 8 de septiembre como expuesto al mentor. Se excluye también de la
historia previa bajo los tres desplazamientos. El paquete de octubre ya ocupa
datos crudos desde el 24 de septiembre.

| Bloque propuesto | Intervalo crudo semiabierto de septiembre | Fechas operativas propuestas |
|---|---|---|
| 1 | [01 08:00, 08 00:00) | 3, 4 y 7 |
| 2 | [09 08:00, 23 20:00) | 11, 14, 15, 16, 17, 18, 21 y 22 |

Son 11 jornadas propuestas por calendario y separación de evidencia. Solicitar
US100 OANDA_Global-Demo-1 de la misma fuente, H4/H1/M5/M1 originales con
enteros nativos, metadatos y hashes. Verificar cobertura, al menos 40 horas
de historia H4 y los horizontes completos bajo las proyecciones de 0, 3
y 2 horas. Revisar la disjunción de fechas y evidencia, incluidos extremos y
calentamiento, con el registro vigente. Fijar SHA-256 de archivos, paquetes
y protocolo, aprobar el alta en el registro y conservar toda ausencia o día
sin posición. La disponibilidad de estas barras aún no está verificada.

**Única implementación recomendada.** Tras autorización, extender esta
comparación emparejada a ambos bloques con las tres políticas y dependencias
congeladas y publicar cada población por separado. Para una validación
independiente posterior faltan una muestra sin exposición previa con suficientes
cierres en las clases discrepantes, control de pérdidas, cobertura y
disponibilidad temporal verificables, condiciones de ejecución, criterios
previos de decisión y revisión humana de los desacuerdos. Esta ampliación
seguiría siendo Development.

## Trazabilidad y reproducción

Cada línea diaria del NDJSON contiene fecha, paquete, horizonte y cortes
`cuts`. En cada corte, `gate.key` une la ruta con la [traza V3](nasdaq-integrated-v3-causal-comparison-v1.ndjson).
`membership` conserva D por enlace en el episodio de la [traza de membresía](nasdaq-h4-causal-structural-turn-membership-v1.ndjson).
`gate.cross` contiene E, F, disponibilidad, enlaces vivos, alternativas y
bloqueo de cobertura. `mandatoryDivergenceUtc` y `vetoDivergenceUtc` sitúan
la primera exclusión de A y C frente a B. Un nulo indica que la clave
sobrevive al filtro. Los seis `runs` por fecha conservan rutas admitidas,
terminales, embudo y primera reserva con sus orígenes antes de proyectar la
identidad. `decision` conserva intento y resultado. `pair` compara la
posición con B. La última línea incluye las métricas y estratos.

| Evidencia UTF-8 LF | SHA-256 |
|---|---|
| H4 D/E/F | `0375e0875ad19941265e47b711c99dfdfaa9b82bc6d04eb36b1e8b64b5cdccf5` |
| Integrated V2 | `31bb3ae05e22e46854d6422c734e65d42438ac1f673ce5a7a3e9101aa9a20c79` |
| Integrated V3 | `b59e5a8c904cad97a1223e979405882f262e36ae5571b62530124e10743bc267` |
| Convergencia | `e606bef7db258a4fbd64007667d0c16fdf701ce5ea34a773fc6951bdb9c3e782` |
| Protocolo | `7c2cb6a9d9444cd31f323b5c9fc27cedead39cf26d2f708dc1a9ad0ca25b3ac7` |
| Comparación, 658809 bytes | `9f73865ef3b936c623de8f6d207417dc462f406a53d5a7d613a05ea0af57b6f2` |

Desde la raíz en PowerShell y fuera de observación. Comprobar guardas en cada
paso y detener ante error. La creación inicial exclusiva usó
`MONEYWAY_H4_POLICY_EXPORT=1`. Dejarla sin definir para comparar en memoria
contra el resultado publicado. Ejecutar dos veces el filtro de integración.

```powershell
$env:DOTNET_PROCESSOR_COUNT='1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT='C:/MoneyWay/session'
$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path
dotnet restore MoneyWay.sln --disable-parallel -m:1 -v:q
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false -v:q
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --filter "FullyQualifiedName~NasdaqH4PolicyComparisonTests"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqH4PolicyComparisonTests --logger "console;verbosity=detailed"
dotnet test MoneyWay.sln --no-build -m:1
```

Compilación sin errores ni advertencias. Las nueve [pruebas unitarias](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqH4PolicyComparisonTests.cs)
cubren el papel de cada estado, alternativas en los dos sentidos, dirección
sin enlaces vivos, evidencia tardía, falta de sonda y magnitudes indefinidas.
La [integración](../../tests/integration/MoneyWay.IntegrationTests/NasdaqH4PolicyComparisonTests.cs) reproduce las
64 fechas con 136 claves y conserva los cinco casos de alternativa opuesta.
Se rechaza un prefijo intradía incompleto y se comprueba la invariancia de
cortes y reserva del 29 de octubre retirando el sufijo posterior a la ventana.
El contrato de invalidación se sigue probando en las suites congeladas.
Se verificó identidad de las rutas compartidas, terminales y geometrías,
consolidación y ausencia de duplicación. Las dos ejecuciones focalizadas
produjeron el mismo hash.

Una comprobación adicional de los archivos contrastó las 384 combinaciones
fecha/objetivo/política, los 256 controles exactos A/B, 456 incidencias de
membresía por clave (pueden compartir enlaces), las primeras divergencias,
las seis series económicas, 18 agregados mensuales y 12 estratos. Se
recalculó R desde los precios sin imputar resultados a intentos rechazados.

La regresión de solución terminó con 5015 aprobadas (228 dominio, 3518
aplicación, 1224 integración y 45 backtesting), cero fallos y 17 omisiones
condicionadas (13 de evidencia histórica local, tres de PostgreSQL aislado
y una exportación opcional V1). Se mantuvieron los estudios anteriores y
el replay externo sin validar. Ningún acceso al holdout.

## Recursos y separación operacional

| Momento | Disco libre GiB | RAM disponible MiB | Margen de compromiso GiB |
|---|---:|---:|---:|
| Preflight | 10,801 | 5078 | 11,897 |
| Antes de restore | 10,796 | 5265 | 11,974 |
| Después de restore | 10,796 | 5256 | 11,971 |
| Antes de compilar | 10,796 | 5277 | 11,973 |
| Después de compilar | 10,796 | 5509 | 12,005 |
| Antes de unitarias | 10,796 | 5502 | 11,991 |
| Después de unitarias | 10,796 | 5472 | 11,970 |
| Antes de evaluación 1 | 10,796 | 5493 | 11,992 |
| Después de evaluación 1 | 10,797 | 5622 | 12,027 |
| Antes de evaluación 2 | 10,797 | 5628 | 12,034 |
| Después de evaluación 2 | 10,796 | 5497 | 11,978 |
| Antes de regresión | 10,795 | 5456 | 11,936 |
| Después de regresión | 10,618 | 5383 | 11,996 |

Mediciones globales discretas. Los mínimos muestreados de 10,603 GiB libres,
4132 MiB de RAM y 10,718 GiB de margen superan las guardas de 10 GiB,
3072 MiB y 6 GiB. Después de la regresión había 13,332 GiB comprometidos.
La variación global del disco no identifica al proceso que consumió espacio.

A las 23:13 Bogotá del lunes, la tarea del martes seguía Ready para las
01:30, sin observación activa. Se verificó el sello del paquete y el bloqueo
del publisher. MT5 8056, Worker 7672, API 11468 y frontend 21064 conservaron
identidad. Salud, estado y frontend respondieron HTTP 200. Recibo 22031 del
collector original `run-000000020653` completo y estable, con sonda y enlace
anterior verificados. Ejecución de broker y admisión canónica deshabilitadas.
Sin despliegue, modificación de tareas ni reinicios.
