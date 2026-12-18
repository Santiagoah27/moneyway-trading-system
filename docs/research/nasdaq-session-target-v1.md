# Objetivo de sesión Nasdaq · comparación causal Development V1

**Resultado.** A deja sin objetivo 26 candidatos para los que B y D encuentran otra referencia de sesión intacta. Los diez avances documentales adicionales de rama terminan en siete TP consumidos y tres stops no disponibles. No aumenta la cantidad de geometrías ni de entradas bajo B, C o D. E incorpora una pérdida modelada en la extensión experimental posterior a las 11:00. No se valida una ventaja económica ni se promueve una regla.

[Fuentes y protocolo congelado](nasdaq-session-target-v1-protocol.md) SHA-256 UTF-8 LF `64fa8e39f4dfbbe6af671c5074a6eb402a413a1fa6a80fb4abddca785924c313`. [Inventario y comparación por candidato](nasdaq-session-target-v1.ndjson) `b34d1394bacb702ec7ca664801c183c9a605fdac43c8d270688815e0560d711a`. [Métricas emparejadas](nasdaq-session-target-v1-metrics.json). Todos los resultados son de investigación condicional US100 CFD OANDA Demo, servidor UTC+3 interpretado, horas del informe en Bogotá y del inventario en UTC. Los niveles son referencias de precio observables. Se desconocen las órdenes y la profundidad.

## Diagnóstico y población

En [V2/V3](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqConditionalH1LifecycleProjector.cs) el cierre de la primera toma determina la referencia favorable más cercana. [Integrated V1](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqIntegratedCausalLifecycle.cs) usa el cierre del ancla inicial. Ambos agrupan por precio antes de buscar contacto histórico inclusivo. Un primer grupo ya tocado impide considerar el segundo. La evidencia humana respalda buscar el primer nivel relevante futuro. La detección automática de relevancia, incluido el respaldo H1/H4, conserva autoridad experimental.

Se mantuvieron 64 sesiones y 136 candidatos, 131 minutos de cruce distintos. 74 compatibles en 59 instantes de confirmación. 46 resueltos en 32 fechas y 28 empates. Se estudian por separado 21 empates compatibles con 47 ramas documentales. Se mantienen siete incompatibilidades sin elegir referencia. Total en A de 67 candidatos con recorrido en 45 fechas, 93 ramas, 75 eventos únicos. B/C/D cortan un candidato compartido antes de confirmar, quedan 91 ramas y 73 eventos. Se conservan los diagnósticos por identidad y etapa del [estudio direccional](nasdaq-directional-models-v1-paired.ndjson), sin veto. SC pendiente e IFVG por zona, sin incorporar simultáneamente las hipótesis de invalidación SC.

| Cohorte por identidad de candidato | n | Alternativa B/D | Alternativa C |
|---|---:|---:|---:|
| SC con consumo previo | 24 | 14 | 2 |
| SC con TargetNotEstablished al límite | 13 | 7 | 1 |
| Arbitraje compatible con consumo previo | 15 | 11 | 4 |
| Unión de las tres | 26 | 16 | 4 |
| Toda la población con consumo previo en A | 48 | 26 | 8 |

Los 13 pertenecen a los 24. Los 15 comparten 13 identidades con los 24 y siete con los 13. La unión incluye además dos casos exclusivamente IFVG. El límite de los 13 es el de [SC V1](nasdaq-sc-invalidation-v1.md). El 19 de agosto incluye dos esperas sin objetivo antes de una toma opuesta posterior. En el inventario congelado solo cuatro candidatos primarios terminan con esa etiqueta como último estado.

## Disponibilidad en la creación

A llega a selección en 87 candidatos. En 49 no se evalúa por 47 igualdades de disponibilidad estructural y dos casos de orden pendiente. B/C/D registran su inventario al crear el candidato incluso cuando otro bloqueo impide avanzar. Sus objetivos en esos casos son solo diagnósticos.

| Política | Elegidos sobre 136 | Sobre los mismos 87 | Fuente en los 136 | Identidades cambiadas sobre 87 |
|---|---:|---:|---|---:|
| A original | 39 | 39 | 39 sesión | 0 |
| B sesión intacta | 107 | 65 | 107 sesión | 27 |
| C respaldo estructural directo | 81 | 47 | 70 sesión, 9 H1, 2 H4 | 9 |
| D sesión y luego estructura | 108 | 65 | 107 sesión, 1 H1 | 27 |
| E objetivo diagnóstico | 39 | 39 | 39 sesión | 0 |

Los 48 consumos de A ocurrieron antes de crear el candidato, 38 sobre velas previas a la ventana y diez durante ella. Ningún consumo nuevo entre creación y selección original. Son 34 pares fecha/precio en 30 sesiones. De los 38 previos, 26 tienen alternativa intacta de sesión en 18 fechas y 12 carecen de respaldo elegible. Los otros diez quedan vetados por contacto operativo. En total **22 de 48 sin alternativa defendible bajo el protocolo**. Las ocho alternativas estructurales de C en seis fechas son subconjunto de los 26. B/D recuperan 12 en la población primaria, 11 en arbitraje compatible y tres sin confirmación. D solo añade sobre B un H1 el 6 de agosto AH bloqueado por disponibilidad estructural. No se deduce que la ausencia de cobertura implique inexistencia económica del nivel.

El 21 de agosto AH explica el otro cambio de identidad. A toma AL 29204,8 en el ancla. Al crear a las 08:32, LL 29310,7 aún era elegible. B/C/D congelan LL, tocado a las 08:33 antes de la confirmación 08:35, sin sustitución. Las políticas nuevas cambian el instante de selección y el orden de filtrado. No se atribuye toda la diferencia a un solo factor.

| Inventario por candidato y nivel | Intacto | Consumido | Sin cobertura | Ambiguo | Pendiente |
|---|---:|---:|---:|---:|---:|
| Asia y Londres H1 | 240 | 304 | 0 | 0 | 0 |
| Pivotes H1 | 31 | 297 | 319 | 100 | 155 |
| Pivotes H4 | 8 | 43 | 3450 | 986 | 126 |

Son observaciones repetidas al corte de cada candidato. De las intactas, 183, 28 y 8 respectivamente son favorables. Los pivotes usan fuentes H1 desde el inicio del inventario intradía y H4 del paquete. El historial M1 comienza a las 02:00. Para extremos anteriores se conserva el hueco y no se certifica ausencia de contacto. Los duales se abstienen. El extremo sin flanco derecho se identifica como Pending, su última fuente visible no es confirmación. No se dispone de ventana previa certificada para PDH/PDL en el contrato. No se sustituye con el día civil ni se generan proyecciones de expansión. Sin reemplazo prospectivo por falta de respaldo para mover un objetivo activo.

### Distancia y contactos

Mediana en puntos y n entre paréntesis. Distancia absoluta al cierre de selección, al confirmar si sigue activo y al cierre de señal con geometría y objetivo. No es recompensa al TP.

| Política | Selección | Confirmación | Geometría |
|---|---:|---:|---:|
| A/E | 170,3 (39) | 150,1 (35) | 223,2 (3) |
| B | 183,7 (107) | 175,1 (57) | 223,2 (3) |
| C | 181,1 (81) | 175,1 (41) | 223,2 (3) |
| D | 185,8 (108) | 175,1 (57) | 223,2 (3) |

A conserva dos colisiones sin orden demostrable mientras espera confirmación. B/C/D añaden el contacto del 21 de agosto. Entre las ramas con seguimiento hubo cuatro candidatos alcanzados mientras esperaban FVG y uno mientras esperaba M1, iguales en los cinco brazos. El último es LL del 17 julio, FVG 09:10 y contacto 09:11. Contar por candidato evita triplicar el contacto de tres ramas. Los contactos posteriores al límite, sin rama admitida o sin confirmación se distinguen en contactByCandidate. El estado global del candidato congelado permanece unresolved. La cancelación específica del recorrido se mide en el instante del contacto.

## Progresión y protección

La comparación usa el primer límite documental de NasdaqArbitrationResolution en todos los brazos. Los 27 FVG marcados en la tabla original de Integrated V1 incluyen cuatro continuaciones en recorridos con cancelación sin avance elegible al FVG (LH 14 agosto, LL 25 agosto, AL y LH 21 octubre). Con el límite común son 23 primarios y 23 pullbacks. En las compartidas hay 17 FVG y 14 pullbacks, de 11 y 10 candidatos. Cero adiciones o retiradas de esos hitos bajo todos los brazos.

| Política | Realineaciones primarias | Compartidas por rama | Total candidatos realineados | Geometrías primarias | Geometrías compartidas |
|---|---:|---:|---:|---:|---:|
| A | 11 | 1 | 12 | 3 | 0 |
| B | 13 | 9 | 19 | 3 | 0 |
| C | 11 | 2 | 13 | 3 | 0 |
| D | 13 | 9 | 19 | 3 | 0 |
| E | 16 | 11 | 24 | 6 | 1 |

En B/D los siete SC destrabados se distribuyen entre tres stops no disponibles (27 julio AL y 19 agosto LL/AL) y cuatro TP consumidos (10 agosto LL, 21 agosto LL/AL y 27 octubre LH). Otros tres recorridos IFVG llegan a protección con TP consumido. Seis de los 13 SC siguen sin objetivo. C solo desbloquea LL del 10 agosto. E omite la presencia para 12 de 13, conserva un veto operativo y no descubre un precio objetivo adicional.

| Política | TP consumido con objetivo activo | Stop ausente con objetivo activo | Geometría con objetivo activo |
|---|---:|---:|---:|
| A/E | 6 | 3 | 3 |
| B/D | 13 | 6 | 3 |
| C | 7 | 3 | 3 |

Se cuenta el primer bloqueo por rama. No hubo StructuralTargetUnavailable como primer bloqueo. En B/D son nueve eventos distintos de TP consumido y cuatro de stop ausente. En la población primaria B/D hay cinco de cada uno y tres geometrías. Los otros ocho TP consumidos y un stop ausente pertenecen a ramas compartidas. En E, sin objetivo, se suman ocho TP consumidos, tres stops ausentes y cuatro geometrías. El veto de protección permanece.

## Competencia cronológica y resultados brutos

Se reconstruyó cada fecha completa y se ordenaron todas las decisiones originales únicas por disponibilidad, con el mismo horizonte sellado. Ninguna rama compartida reserva. La selección se congela antes del seguimiento, los resultados se calculan solo tras reservar y se rechazan identidades incompatibles. El diagnóstico de cualquier contacto futuro en el archivo no alimenta una selección anterior.

| Políticas | Reservas por sesión acumuladas | Conflictos sin entrada | Entradas resueltas | Incompletas | Salida ambigua | R bruto total |
|---|---:|---:|---:|---:|---:|---:|
| A, B, C y D por separado | 2 | 1 | 1 | 0 | 0 | +0,290248 |
| E | 4 | 2 | 2 | 0 | 0 | −0,709752 |

- 24 agosto AL/LL. Dos geometrías, una reserva y rechazo ConflictingSetupEvidence 10:10 en todos los brazos. Sin R.
- 31 julio LL/AL. E añade dos geometrías simultáneas a las 11:12. Una reserva rechazada por conflicto. Sin R.
- 14 agosto AL. Solo E añade reserva a las 11:25 y BUY 11:26 en 30015,4 con stop 29970 y TP 30026,5. Evidencia de stop 12:25, −1 R. Este candidato difiere de AH bloqueado por igualdad. Ambas reservas nuevas quedan en la extensión posterior a las 11:00. No deben extrapolarse al horario auditado.
- 13 octubre LH. E añade una geometría SC compartida a las 10:09. El empate original impide reservar.
- 2 octubre LH. Todos conservan el SELL contrafactual. LL 30642,6 es el objetivo de sesión y AL 30546,9 queda más lejos. Cruce 08:43, creación 08:44, selección A 08:45, SC 09:45, FVG 10:00, realineación 10:03 y entrada 10:04 en 30920,1 con SL 31049,3 y TP estructural 30882,6. +0,290248 R bruto. Persiste contradicción del episodio H4.

La obligatoriedad del objetivo retiene una función de coherencia con la evidencia humana y excluyó una pérdida en el experimento. Una sola operación diferencial fuera del horario auditado no prueba valor predictivo.

## Otras regresiones y alcance

- 20 julio AH SELL. Cruce 09:01, creación 09:02, LL 28640,5 y AL 28552,9 intactos. Todos toman LL. En dirección favorable H1 tiene un pivote consumido, otro ambiguo y uno sin cobertura. Los tres H4 favorables carecen de historia M1 suficiente. SC e IFVG 09:15, IFVG invalidada 09:30. SC llega a FVG 09:55, pullback 09:56 y realineación 09:57. El TP M5 28722 estaba disponible 03:00 y tocado 03:32 según [SC V1](nasdaq-sc-invalidation-v1.ndjson). StructuralTargetConsumed se mantiene aun con LL intacto.
- Se conservaron las 47 igualdades y el inventario firmado de [Integrated V1](nasdaq-integrated-development-v1-sessions.ndjson). V2 conserva un TP y un incompleto. V3 conserva dos TP, cinco SL y dos incompletos. Controles por hash, sin volver a estimar V2/V3. En A se cotejó además cada reserva, motivo y resultado con el original.
- Diciembre UTC+2 condicional, separado de las métricas. [Regresiones](nasdaq-arbitration-resolution-v1.md) del 14 sin cobertura M1 en 14290, 15 con referencias distintas en 15687, 16 orden pendiente en 17075, 17 IFVG invalidada en 18585. El 18 a las 10:00 en 19922 permanecen UnresolvedSameSideAnchorReplacement y AmbiguousFirstTrigger.

## Reproducción y límites

Con MONEYWAY_BINDING_DEVELOPMENT_ROOT en C:/MoneyWay/session y MONEYWAY_OBJECTIVE_EXPORT ausente, ejecutar `dotnet test tests/integration/MoneyWay.IntegrationTests -m:1 --filter FullyQualifiedName~NasdaqSessionObjectiveDevelopmentTests`. Una ruta nueva en la variable de exportación permite crear solo el inventario de comparación. Verifica paquetes, ambas trazas por fecha, cortes con y sin datos futuros y comparación exacta LF. Ejecutar `python -B tools/research/summarize_session_objective.py` para reproducir las métricas. Los vectores de distancia significan n, mínimo, mediana y máximo. 1h identifica extremos de sesión y H1 pivotes internos. hash y sources localizan velas por paquete, marco y apertura UTC. La primera hora de contacto es disponibilidad de evidencia cerrada. La trayectoria intrabar sigue desconocida.

Registro de corrección. Primer intento de exportación, prueba CompareTargetPolicies, duración 1 min 18 s, NullReferenceException en NasdaqIntegratedTradeOutcome.Evaluate línea 97 al evaluar el minuto de espera sin objetivo en E. Sin exportación parcial, pues el archivo solo se crea al terminar todas las sesiones. Se aisló NasdaqObjectiveOutcome, réplica de la base congelada que condiciona únicamente el acceso al objetivo existente. NasdaqObjectiveControl conserva los predicados de señal y protección sin construir un objetivo ficticio. Se cotejó paridad de resultado y motivo de la réplica en A. El contrato no cambió. Estas proyecciones dependen de la versión congelada. No reutilizarlas como evaluadores operativos.

Persisten temporalidad sin autenticar, cobertura de mitigación, independencia y vigencia de candidatos, dirección, disponibilidad, sustitución de ancla, arbitraje, persistencia SC, FVG por rama, selección estructural, cotizaciones, costes y validación independiente. Los precios estructurales son propuestas experimentales. Se desconoce qué alternativas serían aprobadas como relevantes por revisión humana. Sin cambios a estrategias activas ni acceso a holdout.

**Siguiente implementación única propuesta.** Comparador causal de selección del TP estructural M5 intacto. Reconstruir la disponibilidad y el primer contacto de cada pivote elegible antes de seleccionar por proximidad, congelar la identidad y conservar abstención ante falta de cobertura. Mantener stop, horarios y objetivo de sesión separados. Hay 13 bloqueos de TP con objetivo intacto frente a seis de stop en B/D, incluidos siete de los diez avances nuevos. No se ha demostrado que anticipar la entrada rescate esos recorridos.
