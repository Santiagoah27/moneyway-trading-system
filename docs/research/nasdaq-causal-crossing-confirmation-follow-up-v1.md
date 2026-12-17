# Nasdaq · seguimiento causal del cruce hasta la confirmación M5 V1

`EXP-NQ-CAUSAL-CROSSING-CONFIRMATION-FOLLOW-UP-V1` · investigación experimental MoneyWay.
El resultado documental es reproducible con los prefijos indicados. La vigencia estratégica sigue
`unresolved` y requiere revisión humana. Sin admisión canónica ni progresión.

## Contrato y procedencia

[Contextual Swing SC](contextual-swing-sc-v1.md) ya busca el primer cierre estricto posterior
con la referencia congelada. Descarta una referencia rota antes del evento y evita reutilizar la
continuación de una ruptura de la propia ancla. `EvaluateM5ContextualSequenceUseCase` ya incorpora
las inversiones de zonas M5 del perfil `MiddleCloseConfirmation` visibles en el corte, incluidas
zonas formadas después del cruce. El [vínculo](nasdaq-causal-crossing-m5-binding-v1.md) agrupa las
primeras afirmaciones verificadas compatibles por cierre. Un observador opcional recoge selecciones
y diagnósticos del cálculo original, sin duplicar los detectores ni modificar su geometría.

`NasdaqCrossingConfirmationFollowUp.Evaluate` usa el corte explícito de replay
(`StrategyReplayContext.AsOfUtc` en el llamador canónico). Para los recibos originales el adaptador
aislado del Worker verifica la [proyección condicional](nasdaq-conditional-h1-coverage-compatibility-v1.md)
y emplea el tiempo candidato del host. Cada prefijo queda vinculado a publicación, sesión, diario,
manifiesto, secuencias y hashes de evidencia. La disponibilidad registrada sigue sin autenticación
temporal independiente. La vía ordinaria conserva 15 H1 y la condicional exige el cierre documentado
para admitir las otras 14. Un bloqueo del adaptador impide construir ese corte.

- Se aplica [B](nasdaq-causal-m5-structural-reference-availability-v1.md) sin tolerancias.
  La referencia y todas las dependencias estructurales deben estar disponibles estrictamente antes
  del inicio de la M1 del cruce. Las pruebas posteriores de confirmación entran solo al recibirse.
- `Follow` consume los cortes en orden, desde la recepción del ancla cerrada. Verifica la continuidad
  de M5, el prefijo previo completo, la sesión, el nivel y lado, las fuentes, el primer cruce, el ancla
  y las selecciones estructurales. Cada corte conserva su propio OHLC, disponibilidad, evidencia M1,
  referencias, afirmaciones, zonas y [arbitraje](nasdaq-simultaneous-sc-ifvg-arbitration-v1.md)
  de cierre compartido y de dependencia del disparador.
- Se distinguen la primera afirmación observada, incluso de dirección contraria, el primer grupo
  documental compatible y la elegibilidad estratégica, que queda sin establecer. Una coincidencia
  de ramas no resuelve sus requisitos individuales. El recorrido termina ante confirmación, bloqueo,
  invalidación observable o límite exclusivo de las 11:30 Bogotá. Un prefijo truncado queda pendiente.
- Para las M5 posteriores se registra la penetración estricta M1 de referencias opuestas con el
  predicado del proyector existente. Detiene el diagnóstico y si coincide con confirmación en el mismo
  corte se conserva el conflicto. No se presupone objetivo activo ni disparador previo. Se compara cada
  M5 con el extremo del ancla original mediante `Extends` de V3. Una extensión deja pendiente la
  sustitución estratégica y permite continuar únicamente el diagnóstico con ancla fija. Comparar con
  el máximo original no implica que cada vela marque un nuevo máximo de sesión.

## London High · 17 de diciembre de 2026

Nivel 26.785,6. La M5 anterior se recibió a las 09:30:09.263867 (18510), antes de la M1
09:31–09:32, recibida a las 09:32:07.108952 (18512). Ancla original 09:30–09:35.
Se conservan dos intervalos demostrados desde el primer corte evaluado, siempre vinculados
al primero. Las dos selecciones estructurales permanecen en 26.675,8 y 26.626,0.
Los tiempos de la tabla son de Bogotá (UTC−5). Los precios se muestran a una décima.

| Cierre M5 | Recibo | Disponibilidad | Máximo | Cierre | Diagnóstico del corte |
| --- | ---: | --- | ---: | ---: | --- |
| 09:35 | 18515 | 09:35:07.591692 | 26828,1 | 26823,6 | IFVG alcista incompatible |
| 09:40 | 18520 | 09:40:08.209880 | 26881,6 | 26874,9 | Sin afirmaciones |
| 09:45 | 18525 | 09:45:08.029877 | 26908,7 | 26899,0 | Sin afirmaciones |
| 09:50 | 18530 | 09:50:06.271183 | 26998,9 | 26981,6 | Sin afirmaciones |
| 09:55 | 18535 | 09:55:09.100777 | 27003,1 | 26986,5 | Sin afirmaciones |
| 10:00 | 18540 | 10:00:08.610655 | 27033,0 | 27012,2 | Sin afirmaciones |
| 10:05 | 18545 | 10:05:08.684262 | 27049,6 | 27037,2 | Sin afirmaciones |
| 10:10 | 18550 | 10:10:07.052477 | 27092,7 | 27070,7 | Sin afirmaciones |
| 10:15 | 18555 | 10:15:07.208751 | 27117,9 | 27108,6 | Sin afirmaciones |
| 10:20 | 18560 | 10:20:07.789690 | 27114,5 | 27083,5 | Sin afirmaciones |
| 10:25 | 18565 | 10:25:06.435110 | 27095,5 | 27054,7 | Sin afirmaciones |
| 10:30 | 18570 | 10:30:08.042632 | 27093,7 | 27060,7 | Sin afirmaciones |
| 10:35 | 18575 | 10:35:07.756274 | 27072,0 | 27058,2 | Sin afirmaciones |
| 10:40 | 18580 | 10:40:07.881610 | 27065,4 | 27040,7 | IFVG bajista compatible |

Todos los cortes conservan cobertura condicional. Los primeros trece devuelven
`ConfirmationUnavailable`. La IFVG de las 09:35 invierte una zona de 07:35
(26.758,9–26.761,3) y se excluye por `DirectionMismatch`. Ninguna vela posterior
hasta las 10:35 arroja otra afirmación. La zona alcista 27.049,6–27.069,7 de las
10:15 (recibo 18555) se invierte al cerrar la M5 10:35–10:40 en 27.040,7.
El primer soporte es 18580, 15:40:07.881610 UTC, entre 68 y 69 minutos más
7,881610 segundos después del intervalo del cruce. Resultado `CrossingBeforeConfirmation`,
una IFVG bajista, cero SC, `SingleBranch`. La búsqueda termina ahí. No se usan cierres
posteriores para elegir esa vela.

Ninguna penetración contraria observada tras el ancla. Desde 18520 las trece M5 posteriores
superan el máximo original de 26.828,1. Esto plantea una posible sustitución desde las 09:40.
V2 y V3 tratan las extensiones de forma diferente. La vigencia del primer cruce a las 10:40
no queda probada. Las publicaciones originales de ambas ramas mantienen
`UnresolvedTakeTriggerOrder`. No hay confirmación estratégicamente elegible demostrada.

## Verificación y límites

`NasdaqConditionalH1CoverageTests.LondonHighFollowUp` fija hashes y consume las publicaciones
en orden hasta el primer resultado. El 15 conserva referencias distintas. Se reutilizan las
regresiones de cobertura del 14, orden del 16, Asia High del 17 y las 64 sesiones expuestas
de Development, incluidos los cuatro empates rechazados por B. Las pruebas sintéticas cubren
ancla y cierres posteriores, SC, IFVG, simultaneidad, penetración opuesta, evidencia cambiada,
cortes omitidos, retrasos, límite exclusivo e invariancia ante observaciones futuras.

El diagnóstico no valida las reglas del mentor, el orden intrabar ni la pertinencia direccional.
Los [pendientes H4](../strategies/nasdaq/open-questions.md) requieren evidencia independiente
de la IFVG observada. No se altera H4, el ciclo desplegado, las versiones activas ni la ejecución.
