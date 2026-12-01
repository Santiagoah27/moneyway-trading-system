# Nasdaq · SC M5 con pivote confirmado antes del barrido

Candidato MoneyWay EXP-NQ-M5-PRIOR-CONFIRMED-PIVOT-SC-V1, versión 1.0.0.
Investiga una alternativa al swing discrecional. El informe conserva
AuthenticatedTemporalAvailability, CanonicalAdmissionPermitted y
OperationalSignal en false. [ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md)

## Auditoría de autonomía

Denominador de 12 etapas solicitadas. I significa que existe al menos un
identificador experimental de candidatos sin etiquetas durante el cálculo.
E significa que existe un comparador determinista de al menos una condición
definida de esa etapa. O exige cubrir la etapa íntegra con sus prerrequisitos
en la ruta publicada, sin seleccionar discrecionalmente entradas. Los
resultados condicionales de laboratorio cuentan para I o E y la evaluación
de una afirmación humana aporta únicamente lo que calcula después de recibirla.

| Etapa | Ruta publicada y cálculo con entradas dadas | Identificación y condición en Strategy Lab | I/E/O antes → después |
| --- | --- | --- | --- |
| Estructura H4 | Revisión humana y primitivas de cambio con pares válidos suministrados. Reconstrucción por episodio aún separada del evaluador. | Detecta pivotes y HH/HL o LL/LH con 1/1, 2/2 o 3/3 si alcanza cobertura. | Sí/Sí/No → igual |
| Contexto H4 | Clasificación y dirección revisadas. | V1/V2 reconoce cruce, rechazo y alcance de mecha sobre pivote. V3 conserva continuidad. Vigencia, dirección operativa y Wickfill completo siguen abiertos. | Sí/Sí/No → igual |
| Identificación/relevancia de liquidez | Calcula extremos H1 exactos de Asia/London. Relevancia y referencia estructural dependen de revisión. | Inventario de extremos H1 y trazas de interacción. Varias referencias pueden coexistir. | Sí/Sí/No → igual |
| Toma de liquidez | Comprueba penetración estricta del nivel pertinente revisado. | E1 primera observada, E2 primera cuya M5 abre en ventana, E3 penetración, retorno posterior y nueva penetración en velas distintas. | Sí/Sí/No → igual |
| SC M5 | Step 4 asistido. La candidata 0.2 calcula cierre estricto con swing revisado. | Contextual V1 genera extremos de vela anterior o rango y prueba A/B/C/D-V2 desde ancla 08:00. La feature incorpora un pivote causal móvil con tres perfiles y los compara por separado en la ruta IFVG/M1. | Sí/Sí/No → Sí/Sí/No, nueva familia |
| IFVG | Alternativa humana de Step 4. | FVG previo e inversión por cierre estricto en el borde opuesto. Se conserva invalidación y estado donde se observa. | Sí/Sí/No → igual |
| FVG de continuación | Opcional desde el trigger. Validación y calidad asistidas. | Tres M5 contiguas, geometría C1/C3 y perfil adicional con cierre C2. Ausencia limpia puede continuar en M1. Calidad universal abierta. | Sí/Sí/No → igual |
| Pullback M1 | Selección humana vinculada a trigger exacto. | Primer cuerpo contrario y extremos del intervalo bajo la política versionada, con atención a huecos y dojis. | Sí/Sí/No → igual |
| Realineación M1 | Swing correctivo revisado y validación de cierre. | BodyDirectionTurn o PullbackRangeReclaim desde trigger o ruta de comparación anclada a FVG. | Sí/Sí/No → igual |
| SL estructural | Mecha HL/LH revisada y precio explícito. Comprueba lado protector. | Último pivote protector por perfil 1/1, 2/2 o 3/3. Precio ejecutable y offset quedan fuera. | Sí/Sí/No → igual |
| TP estructural | Objetivo favorable elegido por el operador. Extremos de sesión y toque exacto computables. | Referencia favorable más cercana entre swings M5 o extremos H1. Mitigación y jerarquía de fallback fuera. | Sí/Sí/No → igual |
| Terminación de sesión | Expira automáticamente al corte y cancela por evidencia de liquidez aplicable. Cierre propio/irreentrada exige evidencia de ejecución y cierre. | Cálculo de tiempo e invalidaciones geométricas. Falta identificación autónoma de un cierre propio. | No/Sí/No → igual |

La capacidad publicada de extremo a extremo sin intervención es 0/12 antes y
después. Identificación experimental parcial 11/12 y evaluación parcial 12/12
se mantienen. El cambio medible es una alternativa a la identificación de
SC M5 que participa en la comparación de primer trigger y downstream, sin
editar la estrategia ni consumir etiquetas de operador. El recuento de 13
evaluadores requeridos registrados y gap 0 mide cobertura de otras capacidades.

[Especificación Nasdaq](../strategies/nasdaq/strategy-specification.md) ·
[H4 causal](nasdaq-h4-causal-context-research-v2.md) ·
[Continuidad H4](nasdaq-h4-context-continuity-research-v3.md) ·
[Liquidez y SC contextual](contextual-swing-sc-v1.md) ·
[Geometría IFVG/FVG](nasdaq-m5-fvg-ifvg-candidate-v1.md) ·
[M1](nasdaq-m1-realignment-candidate-v1.md) ·
[Recorrido hasta SL y TP](nasdaq-trigger-anchored-downstream-research-v1.md) ·
[Terminación](../backtesting/nasdaq-supervised-session-termination.md)

## Priorización y fuentes

Elegí SC M5 porque une tomas con M1 y permite reutilizar el detector estricto de
pivotes que ya usa el laboratorio para H4 y SL. La comparación aislada cambia
solo el origen de la referencia SC. La búsqueda de relevancia H4/1H y dirección
afectaría más etapas, pero depende de conceptos y ejemplos todavía abiertos.
FVG, IFVG y M1 ya disponen de detectores candidatos conectados. Hacer otro
detector en esas etapas aportaría menos para este experimento.

| Fuente | Traducción comprobable y límite |
| --- | --- |
| Brock, Lakonishok y LeBaron | Una ruptura puede formalizarse contra un rango previo. Contextual V1 conserva ese control. Aquí cambia el nivel a un pivote confirmado y se exige un cierre estricto posterior a la toma. Medir primera ruptura por episodio y latencia. Su estudio histórico del Dow no aporta una regla Nasdaq del mentor. [Artículo original](https://doi.org/10.1111/j.1540-6261.1992.tb04681.x) |
| TradingView | Un pivote con R barras a la derecha puede dibujarse sobre la vela extrema, pero solo se conoce en el cierre del vecino R. Mantener ambos tiempos y comparar prefijos con el mismo corte. Los perfiles del experimento vienen del código de MoneyWay. [Documentación oficial](https://www.tradingview.com/pine-script-docs/concepts/repainting/#plotting-in-the-past) |
| Tsang, Ma y Chinthalapati | Directional Change confirma retrospectivamente un extremo al superar un umbral contrario. Sirve como comparación futura de abstención y latencia sin pivote fijo si se predefine el umbral. Esta variante conserva barras simétricas. [Artículo original](https://doi.org/10.1002/isaf.1552) |
| LuxAlgo | La geometría de tres velas y el cambio de rol de una zona ofrecen un comparador IFVG. MoneyWay usa el cierre de C3 y una vela posterior que cierra más allá del borde opuesto. Las convenciones de mitigación y filtros del proveedor no fijan reglas operativas Nasdaq. [FVG](https://www.luxalgo.com/library/concept/fair-value-gap/) · [Inversión FVG](https://www.luxalgo.com/library/concept/inversion-fvg/) |
| White | Reusar la misma serie para elegir y juzgar parámetros sesga la comparación. Mantener los tres perfiles preexistentes, congelar un protocolo futuro y comparar por episodio con etiquetas independientes. [Artículo original](https://doi.org/10.1111/1468-0262.00152) |

Implied FVG permanece fuera como sustituto de Inversion FVG. Los controles de
vela previa y rango no se tratan como swings revisados. Las etiquetas A/B/C/D
existentes describen extremos de episodios de continuación ya expuestos. La
inclusión de la vela confirmadora dio 2/2 frente a 1/2 en ese conjunto, cuyo
contrato de anotación es distinto al primer SC contextual. [Comparación
inclusiva](m5-inclusive-confirmation-v2.md) · [Auditoría de triggers](nasdaq-m5-trigger-evidence-research-v1.md)

## Algoritmo y comparación fija

1. Generar el mismo inventario y las mismas tomas E1/E2/E3 del comparador
   contextual desde las series H1/M5 originales. Mantener cada referencia
   competitiva y las identidades de otras penetraciones en la misma vela.
2. Exigir M5 de cinco minutos en la cuadrícula, contiguas desde 08:00 Bogotá
   hasta la apertura de la vela de la toma. Mirar solo velas cuyo cierre esté
   en el prefijo. Buscar el último pivote estricto confirmado de lado opuesto
   al nivel barrido. Igualdad con un vecino no confirma. Un pivote exterior
   puede existir para ambos lados y cada episodio consulta el suyo.
3. Preservar todo el vecindario, nivel, hora extrema, cierre del último
   vecino y momento de selección. Si hubo ruptura del pivote tras su
   confirmación y antes de la toma, abstenerse por referencia obsoleta.
   Una ruptura en el cierre de la toma conserva el orden intrabar como
   indeterminado. En ambos casos una continuación posterior no rescata la
   referencia.
4. Buscar el primer cierre estricto en una M5 posterior al barrido. Un
   hueco antes de confirmar detiene el análisis. Separar ausencia de pivote,
   espera de ruptura y falta de datos. La hora de detección es el cierre
   real de la vela observada en el conjunto documental.
5. Pasar cada variante de SC por el mismo comparador existente de IFVG y la
   misma proyección M1 anclada al trigger. Comparar el conjunto de primeras
   identidades de mercado y realineamientos deduplicados. Mantener empates.

El setup no necesita etiquetas como entrada. Contextual V1 conserva sus
seis alternativas H1/H2/H3, reunidas en un solo brazo de control. Los brazos
nuevos son 1/1, 2/2 y 3/3. Se fijan los mismos perfiles de FVG GeometryOnly,
FormationAfterConfirmation y SameCloseDiagnostic, con las tres políticas de
ventana existentes. La ventana experimental de esos perfiles termina a las
11:30 Bogotá y no altera la ventana canónica. Se conservan los dos perfiles
M1 existentes. Partir el análisis a las 08:00, congelar el último pivote,
invertir la dirección según el lado barrido y abstenerse sin reemplazo son
hipótesis de investigación, sin atribuirlas al mentor. La ruta publicada
describe un cierre decisivo. Este experimento solo mide cierre estricto,
sin un umbral de cuerpo o desplazamiento.

## Fuente y reproducción

Solo se ejecuta el Development expuesto de 2026-06-23 vía Worker. Usa el
US100 original de OANDA Global Markets MT5 Demo y mapeo nominal UTC, con
H1/M5/M1 separados. El Worker valida el hash
3ecd8aec92c7ba5b5f36b27cc41d709512bf11797259be799c9f050aaf06a67c
del [paquete Development](../../src/frontend/moneyway-web/src/research/context/data/june23-context.json).
Cortes fijados de 14:00 UTC y 16:30 UTC. June 22, 24 y 26 permanecen
reservados para revisión. June 25 Validation y June 30 HeldOut conservan su
separación. June 29 y September 8 tienen exposición previa y otros alcances.
El protocolo prospectivo de noviembre conserva su propio registro. [Revisión
contextual](contextual-sc-validation-v1.md) · [Protocolo](nasdaq-pre-registered-validation-protocol-v1.md)

~~~powershell
$source = (Resolve-Path 'src/frontend/moneyway-web/src/research/context/data/june23-context.json').Path
$out = Join-Path $env:TEMP ('moneyway-prior-pivot-' + [guid]::NewGuid())
dotnet run --no-build --no-launch-profile --project src/backend/MoneyWay.Worker -- nasdaq-session-liquidity --input $source --output $out --compare-prior-pivot-sc-v1 --cutoff-utc 2026-06-23T16:30:00Z
~~~

## Resultados de Development

Corte 16:30 UTC. Hay 12 combinaciones nivel/política de toma, seis con toma
seleccionada. Las seis representan cuatro tomas de nivel en tres velas.
Los conteos de rutas cruzan tres políticas de ventana y dos perfiles M1.
Las 72 rutas por brazo incluyen ausencias. Los realineamientos distintos están
deduplicados por identidad de mercado.

| Brazo | Referencia en tomas seleccionadas | SC en tomas seleccionadas | SC elegibles distintos | Primeros triggers distintos | Realineamientos M1 distintos |
| --- | ---: | ---: | ---: | ---: | ---: |
| Contextual V1 | 6/6 | 2/6 | 2 | 5 | 6 |
| Pivote 1/1 | 4/6 | 0/6 | 0 | 4 | 4 |
| Pivote 2/2 | 0/6 | 0/6 | 0 | 4 | 4 |
| Pivote 3/3 | 0/6 | 0/6 | 0 | 4 | 4 |

En 1/1, cuatro resultados corresponden al mismo nivel 29519.6 y a la misma
vela de barrido de las 13:30–13:35 UTC, bajo AL/LL y E2/E3. El extremo cerró a
13:25 y el vecino de confirmación a 13:30. La latencia del pivote fue de
cinco minutos. La ruptura coincidió con el cierre del barrido y quedó como
orden intrabar indeterminado. Los otros dos episodios no tenían pivote. En
2/2 y 3/3 las seis tomas carecían de pivote confirmado al abrir la vela.
Las 12 inversiones elegibles distintas y las 32 asociaciones con
realineamiento se mantuvieron por brazo. Cambió la diversidad de eventos.

En el emparejamiento por episodio, política y perfil M1, cada brazo de pivote
cambió cuatro de las 72 rutas frente al control. Dos cambiaron de primer
trigger 07:10 a 08:45, con M1 sin cambio. Dos pasaron del SC de 13:35 al IFVG
de 13:50 y desplazaron M1 de 13:38/13:41 a 13:56/13:58. Estas son diferencias
contra un comparador, con cero nuevas detecciones SC en esta muestra. Las
etiquetas archivadas de continuación no tienen correspondencia con estos
episodios. Acuerdo humano, falsos positivos y falsos negativos quedan sin
estimación en Development. Los controles sintéticos sí fijan resultados
esperados de ambas direcciones, igualdad, hueco, referencia obsoleta y
ausencia de orden intrabar.

El corte 14:00 produjo los mismos conteos y las mismas 32 filas con primer
evento por brazo hasta ese instante. El control sintético de prefijo compara
todo el reporte al anexar y mutar tanto la vela abierta como el sufijo
posterior. Dos corridas a 16:30 produjeron el mismo SHA-256.

| Corte | SHA-256 del reporte |
| --- | --- |
| 14:00 UTC | 956d1544781e48b3c274849e520ef34ae38ee86dbf48ef8ce7e22216d9e8b6fd |
| 16:30 UTC | 881fc0c3a44025d763d51ef3c273f52315aa74cd799c2ea7f09ddeac119039c4 |

La especificación permite un Step 4 en la misma vela cuando evidencia
explícita acredita toma antes de confirmación. El candidato solo dispone
de OHLC documental y se abstiene en ese caso. Tampoco modela el reemplazo
del extremo por extensiones posteriores ni determina relevancia o dirección
H4. Los caminos que comienzan antes de la apertura pertenecen a políticas
diagnósticas, con su ventana explícita. [Especificación §12](../strategies/nasdaq/strategy-specification.md#12-5m-inversion)

## Siguiente experimento

Probar un filtro previo de relevancia de extremos H1 basado en un par H4
confirmado y persistente. Congelar el criterio antes del cálculo. Contrastar
inventario completo frente a permitir solo lows en el lado alcista y highs
en el bajista. Retener ambigüedad entre Asia/London y abstenerse si la vigencia
H4 no tiene evidencia causal. Informar cambios en tomas, primer trigger y M1
separando cobertura de calidad. Esto reutiliza H4 V3 y los comparadores
M5/M1 sin escoger un perfil de pivote a partir del 23 de junio. Para medir
errores reales, definir por adelantado el episodio, nivel, primer instante
observable y conjunto de identidades aceptables. Obtener referencias
independientes antes de revelar variantes, usar varios días y mantener
intacto el conjunto final. El cálculo experimental se puede ejecutar sin
etiquetas de operador y con fuentes documentales acotadas.
