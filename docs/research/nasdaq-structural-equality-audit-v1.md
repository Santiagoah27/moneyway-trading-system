# Nasdaq · Auditoría de igualdad estructural V1

En [Development V1](nasdaq-integrated-development-v1.md) hay 47 bloqueos de este tipo en 38 de las 64 fechas. Ninguno demuestra disponibilidad estrictamente anterior del contexto completo. Dos permiten documentar una confirmación posterior bajo una pregunta distinta. Ninguno autoriza progresión estratégica.

## Evidencia y relojes

[Registro de los 47 candidatos](nasdaq-structural-equality-audit-v1.ndjson), SHA-256 UTF-8 LF `80f491a2dfdc740a639dfa527ad599cc3c2493a5e3b1a95ad24f2480d483106f`. Una línea por identidad original. Julio 13, agosto 12 y octubre 22. AH 12 y LH 8 corresponden a SELL, AL 9 y LL 18 a BUY. La unidad es el candidato, incluso si dos niveles comparten vela. Todos los tiempos del archivo son UTC, con proyección nominal del proveedor UTC+3 y horario de sesión Bogotá. No hay autenticación temporal.

- `day`, `candidateId`, `category`, `level` y `provenance` identifican fecha, primer cruce demostrado M1, referencia de liquidez, precio y SHA-256 del paquete US100 OANDA Demo. `blockers` es el historial congelado de B, incluye estados transitorios y se usa solo para informar.
- Sea t = `earliest`. La M1 abarca [t, `latest`), con límite superior t + 1 minuto, cuando su OHLC pasa a ser observable nominalmente. No hay instante exacto del tick. En seis filas `open` ya excede el nivel y en 41 abre del lado interior. Ni el orden de precios dentro de M1 ni la apertura acreditan qué información se recibió primero.
- `anchor` es la M5 original [t, t + 5 min). `dependency` identifica la M5 inmediatamente anterior [t − 5 min, t). Los sufijos numéricos M1/M5 conservan el reloj nativo. Para obtener segundos Unix UTC en esta proyección se restan 10800. `nominal` es el máximo de disponibilidad del historial M5 anterior. `recorded` nulo significa que falta un registro independiente de recepción. `cutoff` es el primer cierre evaluable del ancla y `through` el último corte inspeccionado en el contraste.
- En **cada** línea `timing = BoundaryEquality` porque `nominal == earliest`. B exige que tanto la referencia de liquidez como cada M5 cerrada desde las 02:00 hasta t estén disponibles estrictamente antes de t. El nivel ya estaba disponible. La última M5 incumple `available < earliest` y activa `available >= earliest` en `NasdaqCausalCrossingM5Binding.Context`. El rechazo precede a la selección de estructura. B carece de referencia seleccionada en las 47 filas. A las t + 5 la dependencia ya es anterior a la evaluación, pero eso no prueba anterioridad al cruce ni al inicio de la vela que contiene el cruce.

## Referencias inspeccionadas

`families` reconstruye seis alternativas con el prefijo al cierre del ancla mediante [Contextual Swing SC](contextual-swing-sc-v1.md). Se identifican por paquete, familia, lado, precio y todas las aperturas `sources` de M5 propietarias del extremo. Cada fuente cierra cinco minutos después. `available` corresponde a la referencia, separada de la formación del extremo y de la comprobación de vigencia del conjunto. `status` corresponde al corte inicial. Un valor ausente no se sustituye.

| Familia | Universo y condición | Resultado sobre las 47 filas |
|---|---|---|
| Previous | High BUY o Low SELL de la M5 inmediatamente anterior | 47 igualdades |
| Range | Máximo BUY o mínimo SELL de [08:00, t), incluyendo empates | 47 igualdades aunque el extremo sea anterior |
| [Swing A/B/C/D V2](m5-inclusive-confirmation-v2.md) | Ancla fija de las 08:00, retroceso establecido y continuación estricta por cierre, incluyendo la barra de confirmación | 57 anteriores, 24 iguales y 107 sin referencia entre 188 variantes |

En estructura ascendente para SELL se necesita un retroceso bajista por cuerpo (A), mínimo menor al anterior (B), ambos (C) o alguno (D), seguido del cierre sobre el High fijo. Se usa el Low inclusivo. BUY invierte dirección, desigualdades y extremo. `pullback` indica la apertura de inicio, `confirmed` el cierre de continuación del detector y `pivot` su estado. En 67 variantes faltó retroceso antes de continuar y en 40 faltó continuación. De las 57 anteriores, cuatro ya estaban rotas por cierre. Había algún pivote anterior en 16 candidatos y alguno anterior no obsoleto en 15. Una comprobación de vigencia que ignorara la última M5 cambiaría la selección. No hay soporte para preferir retrospectivamente ese subconjunto.

## Clasificación causal

La clase primaria es igualdad nominal sin orden demostrado (47). La resolución histórica insuficiente es la causa de la incertidumbre real en esas mismas 47 filas. No se suman categorías superpuestas. El clasificador contrasta la disponibilidad con los dos límites de M1. Distingue ausencia, anterioridad estricta, igualdad inferior, solapamiento hasta el límite superior inclusive y disponibilidad posterior. Un sello posterior de recepción tampoco fecharía por sí solo la formación del pivote.

No hay dependencia máxima estrictamente anterior, solapamiento interior, pivote posterior que explique el rechazo, error de comparación demostrado ni otra causa primaria. Tampoco existe secuencia independiente de recepción frente al tick de cruce. M1 es la resolución más fina de estos paquetes. Una secuencia de eventos y recepción verificable podría establecer precedencia. No se imputa latencia, se cambia la desigualdad ni se infiere orden entre relojes. La condición de B es conservadora para todo el historial, pero correcta para su propia pregunta.

La [especificación auditada](../strategies/nasdaq/strategy-specification.md) exige toma alineada y primera confirmación SC o IFVG. El instante universal de congelación no está establecido por evidencia del mentor. [Disponibilidad V1](nasdaq-causal-m5-structural-reference-availability-v1.md) distingue A (apertura nominal), B (antes del cruce) y C (evaluación de confirmación). A admite coincidencia nominal y C no prueba conocimiento previo. Ninguna fuente externa puede reconstruir recepciones ausentes de estos paquetes ni decidir la intención del mentor.

## Contraste prospectivo

`EXP-NQ-PROSPECTIVE-ANCHOR-CLOSE-STRUCTURE-V1`, estado `candidate` de MoneyWay bajo ADR 0027, 0029 y 0030. Interpretación estratégica `human_validation_required`. Solo Development estricto. Sin integración operativa.

1. Reproducir B y exigir igualdad nominal del cierre previo con el inicio de la M1 y del ancla. Reconstruir el corte del cierre del ancla incluso ante un prefijo posterior. Exigir cobertura continua, congruencia M1/M5, identidad del cruce y evidencia disponible al corte. Usar C para inspeccionar las mismas familias con geometría limitada a M5 previas al ancla. El OHLC del ancla no forma la referencia.
2. Congelar allí para observar exclusivamente velas posteriores. Una primera confirmación en la propia ancla detiene el contraste. No se recicla una segunda señal. Evaluar prefijos M5 cerrados hasta el primer evento o antes de las 11:30 exclusivas. Detener ante extensión, toma opuesta, colisión o tiempo de soporte incierto. No reemplazar anclas.
3. Exigir soporte al cierre posterior, cruce estrictamente anterior a la confirmación y una sola evidencia compatible según el [arbitraje existente](nasdaq-simultaneous-sc-ifvg-arbitration-v1.md). `claims` y `arbitration` documentan la primera evidencia visible, incluso si `state` impide aceptarla.

| Estado terminal del contraste | Candidatos | Interpretación |
|---|---:|---|
| AnchorRevisionRequired | 31 | Extensión anterior a la confirmación |
| SameAnchorConfirmation | 7 | Usarla sería retroactivo |
| ArbitrationRequired | 6 | Tres con referencias distintas y tres con cierre compartido |
| MaterialEventsAtSameCut | 1 | Sin prioridad intrabar demostrada |
| ProspectiveDocumentaryConfirmation | 2 | Confirmación posterior única, solo documental |

El 3 de julio LH cruza en 08:30–08:31, fija contexto a las 08:35 y muestra SC Previous sobre Low 29703,5 a las 09:15 Bogotá. H4 indeterminado e invalidación SC pendiente. El 19 de octubre AH cruza en 09:15–09:16, fija contexto a las 09:20 y muestra IFVG a las 09:35. Cobertura H4 insuficiente. No se reemplazó ninguna referencia de B ni se movió ningún cruce. Los dos casos agregan observabilidad, 45 se abstienen en el contraste y los 47 permanecen bloqueados en B.

El contraste no evalúa el resto de la vigencia, objetivo, continuación FVG por rama, realineación, SL/TP o resultados. Conserva la incertidumbre de independencia y de autenticación. No hay admisión, órdenes ni cambios de ledger. En las 47 preparaciones H4 hay 35 indeterminadas, ocho insuficientes y cuatro contradichas. En los 136 candidatos hay 130 sin soporte de preparación frente a 28 arbitrajes pendientes. La prioridad es verificar evidencia causal H4. La venta del 2 de octubre sigue siendo contrafactual por contradicción H4 del episodio e invalidación SC sin definir.

## Reproducción y controles

Base `88d6c0bd026d94fc14286698a594cdbf6b40e378`. En `C:/MoneyWay/session` se conservaron los 64 fallos InsufficientCoverage de `integrated-v1-1`. La traza del 3 de julio termina a las 08:30 con cero minutos cerrados de ventana. El ejecutor corregido consume 210 prefijos, omite solo la decisión de las 08:30, inicia elegibilidad a las 08:31 y verifica cobertura hasta las 11:30 por separado. Las 64 parejas gzip y el inventario de `integrated-v1-2` y `integrated-v1-3` coincidieron por SHA-256. En los 38 días afectados se comprobó la transición de las 08:31 y en las 47 identidades el estado original al cierre del ancla. El inventario coincide con el congelado, incluidos controles V2/V3 y resultado del 2 de octubre.

La prueba fija los hashes del protocolo y del inventario, valida paquetes, recorre el cursor canónico H4/H1/M5/M1 y compara el registro completo normalizado LF. No necesita reproducir resultados ni abrir la reserva independiente. Diciembre permanece fuera del inventario.

```powershell
$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT = 'C:/MoneyWay/session'
dotnet test tests/integration/MoneyWay.IntegrationTests -m:1 --filter FullyQualifiedName~NasdaqStructuralEqualityDevelopmentTests
```

Para exportar una copia independiente se puede definir `MONEYWAY_EQUALITY_EXPORT` con una ruta nueva. La comparación ordinaria exige esa variable sin definir.
