# Nasdaq · Estudio causal integrado de Development V1

De 64 sesiones expuestas, una produjo una entrada contrafactual en Integrated V1. El TP aportó +0,290248 R bruto. La única venta resuelta tenía dirección H4 del episodio contradicha e invalidación SC sin definir. Esta muestra no estima rentabilidad independiente ni autoriza señal, admisión o ejecución.

## Protocolo y reproducción

[Protocolo](nasdaq-integrated-development-v1.json) sellado antes del replay, SHA-256 UTF-8 LF `80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38`. Base 6fde2a421f248a521f19f2390051d348a6091a9f. El registro ADR 0030 y los paquetes fijan 21 fechas de julio, 21 de agosto y 22 de octubre. El ejecutor contrasta bytes de los paquetes, identidad, fechas y los doce pares de hashes de originales y metadatos declarados. No necesita abrir originales externos. Diciembre queda fuera de la muestra.

Desde la raíz, usar un directorio de salida nuevo y los tres paquetes autorizados en las rutas relativas del protocolo.

```powershell
$env:MONEYWAY_BINDING_DEVELOPMENT_ROOT = 'C:/MoneyWay/session'
$env:MONEYWAY_STUDY_PROTOCOL = (Resolve-Path docs/research/nasdaq-integrated-development-v1.json).Path
$env:MONEYWAY_STUDY_OUTPUT = 'C:/MoneyWay/session/reproduction-integrated-v1'
$env:DOTNET_PROCESSOR_COUNT = '1'
dotnet test tests/integration/MoneyWay.IntegrationTests -m:1 -p:UseSharedCompilation=false --filter FullyQualifiedName~NasdaqIntegratedDevelopmentStudy
python -B tools/research/summarize_integrated_development.py "$env:MONEYWAY_STUDY_OUTPUT/sessions.ndjson"
```

[Sesiones emparejadas](nasdaq-integrated-development-v1-sessions.ndjson) con identificadores, intervalos, bloqueos y operaciones en UTC. SHA-256 normalizado LF `57798ddb0c7323a9b572ae87ad34a3071587b7ae9ec7cc406b067e1acfe9bacb`. [Métricas y distribuciones completas](nasdaq-integrated-development-v1-metrics.json). Cada ejecución genera además una traza JSON gzip por día con evidencia, progresión completa, ramas, proyecciones originales y seguimiento. Las trazas voluminosas se conservan fuera de Git.

El primer intento del ejecutor consultó elegibilidad a las 08:30 y devolvió InsufficientCoverage en las 64 fechas. En ese instante la última M1 cierra el contexto previo y NasdaqLiquidityTakeEligibility exige al menos un minuto de ventana cerrado. Se corrigió la invocación del ejecutor manteniendo el sello. El cursor consume los 210 prefijos 08:00–11:29, incluido el de apertura. Solo se omite la llamada de decisión sin minutos observables a las 08:30. La primera decisión usa a las 08:31 la M1 abierta a las 08:30. Se coteja el prefijo truncado hasta las 08:35 y la cobertura a las 11:30 sin admitir eventos de ese cierre. Se reproducen los 1.253 intervalos y 136 referencias de la [comparación previa](nasdaq-observable-crossing-paired-development-results-v1.md).

## Embudo

UTC+3 condicional, disponibilidad nominal al cierre y 15 H1 estrictas. Cobertura M1/M5 desde Londres hasta las 11:30 completa en 64/64. UTC y UTC+2 fallan el inventario H1 en 64/64 cada uno. La cobertura H4 se evalúa por separado. Una categoría puede originar un candidato por día. Repeticiones no abren nuevas oportunidades independientes.

| Etapa | Julio | Agosto | Octubre | Candidatos | Sesiones de 64 |
|---|---:|---:|---:|---:|---:|
| Cruce B demostrado | 44 | 46 | 46 | 136 de 256 referencias | 63 |
| Confirmación M5 compatible | 21 | 31 | 22 | 74 | 46 |
| Arbitraje resuelto | 13 | 22 | 11 | 46 | 32 |
| Continuación FVG observada | 6 | 13 | 8 | 27 | 18 |
| Retroceso M1 | 6 | 11 | 6 | 23 | 16 |
| Realineación documental | 1 | 6 | 4 | 11 | 7 |
| Geometría | 0 | 2 | 1 | 3 | 2 |

Dos sesiones reservaron un intento cada una. Una reserva rechazada, una entrada y 63 sesiones sin entrada. El 20 de agosto careció de cruce demostrado. Las columnas mensuales del embudo cuentan candidatos.

## Diagnóstico

- El primer bloqueo de cada candidato pertenece al contexto H4. En preparación hay 94 indeterminados, 27 con cobertura insuficiente, nueve contradichos y seis con soporte. Entre estos últimos, dos encuentran conflicto de episodio primero y cuatro requieren validación humana primero. Los 136 conservan requisitos de dirección humana, vigencia y autenticación temporal. Hay 120 con cruces repetidos y 117 con independencia entre categorías pendiente. Las distribuciones independientes incluyen estados transitorios superpuestos.
- Antes de confirmar se pierden 62 candidatos. Igualdad entre disponibilidad estructural y comienzo del cruce en 47 de 136, distribuidos en 38 fechas. Seis colisiones materiales, cuatro tomas opuestas, dos órdenes de cruce irresueltos, dos órdenes del objetivo inciertos y una espera de confirmación. Se registraron 246 sustituciones en 58 candidatos de 42 sesiones. Las tres geometrías proceden de candidatos con sustituciones.
- De 74 confirmaciones, 28 quedan sin arbitraje en 20 sesiones. Las 46 ramas únicas corresponden a 22 SC y 24 IFVG. La invalidación SC sigue pendiente en las 22, incluidas cinco que llegan a evaluación de entrada. No se seleccionó por resultado.
- De las 46, 19 no muestran continuación antes del cierre de su recorrido. Trece invalidaciones de contexto, cinco esperas y un objetivo alcanzado. Cuatro de 27 con FVG carecen de retroceso. De los 23 con retroceso, doce no completan la realineación documental con objetivo vigente. Entre once evaluaciones estructurales hay cinco TP consumidos y tres stops activos ausentes.
- El 24 de agosto AL y LL comparten intervalo 08:31, IFVG, referencia BUY 28.993,3, SL 28.886,8 y TP 29.042,9. La identidad distinta impide reconciliar las evidencias a las 10:10. ConflictingSetupEvidence agota la reserva. V2 se detiene por sustitución y V3 entra con resultado incompleto.
- El 2 de octubre LH cruza a las 08:43, SC a las 09:45, continuación a las 10:00 y señal SELL a las 10:03 con referencia 30.926,7. Apertura 10:04 a 30.920,1 observable a las 10:05. SL 31.049,3, TP 30.882,6, objetivo de sesión 30.642,6. La M1 de 10:08–10:09 alcanza solo TP. R = 37,5 / 129,2. Ambos controles se abstienen por UnresolvedTakeTriggerOrder.

## Comparación emparejada

Los controles se reproducen con [CompareSession y ADR 0030](nasdaq-historical-development-admission-v1.md), mismo día, reloj, M1/M5, H1 y corte. Ambos parten de penetración M5, bracket de sesión y stop activo. V2 se abstiene ante sustitución y V3 admite revisiones compatibles. Integrated exige cruce M1, referencia anterior estricta, seguimiento B, arbitraje único, continuación y swing estructural sin consumir. Los tres aplican apertura diferida y seguimiento M1 continuo hasta primer hueco, límite autorizado o fin del día. El resultado original a las 11:30 se conserva en los controles. Dos operaciones V3 incompletas a las 11:30 del 12 y 29 de octubre terminan en SL durante el seguimiento. Los únicos trades de Integrated y V2 resueltos corresponden a fechas distintas.

| Mes | V2 entradas / resueltas / R | V3 entradas / resueltas / R | Integrated entradas / resueltas / R |
|---|---|---|---|
| Julio | 1 / 0 / — | 2 / 1 / −1 | 0 / 0 / — |
| Agosto | 0 / 0 / — | 3 / 2 / −0,717335 | 0 / 0 / — |
| Octubre | 1 / 1 / +0,472603 | 4 / 4 / −2,527397 | 1 / 1 / +0,290248 |
| Total | 2 / 1 / +0,472603 | 9 / 7 / −4,244732 | 1 / 1 / +0,290248 |

Las tasas de entrada usan todas las sesiones. Los retornos usan solo salidas resueltas. Las incompletas mantienen R nulo. No hubo salidas ambiguas. El factor de beneficio queda indefinido sin pérdidas. El drawdown mide cierres cronológicos desde cero. Faltan costes, cotizaciones ejecutables, autenticación del reloj, corrección versionada de ventana, validación independiente y aprobación humana.

**Siguiente implementación propuesta.** Auditoría causal de las 47 igualdades estructurales con trazabilidad de disponibilidad de cada dependencia y clasificación de orden demostrable. Mantener el límite estricto en toda igualdad sin evidencia adicional. Es la mayor pérdida documental individual. Su frecuencia no permite inferir entradas adicionales.
