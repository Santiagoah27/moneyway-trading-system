# Nasdaq · Arbitraje causal SC/IFVG V1

**21 de 28 candidatos admiten seguimiento documental independiente. Ningún empate demuestra qué disparador ocurrió primero.** Seis de esos 21 tenían objetivo en seguimiento. La única realineación documental adicional no presenta geometría utilizable. No hay nuevos intentos ni resultados económicos.

[Protocolo y registro de fuentes](nasdaq-arbitration-resolution-v1-protocol.md), SHA-256 UTF-8 LF `e89a279518a1170f98887346792db63674e002591ec8bc3ab426f5449c2dbb74`. Congelado antes de la ejecución. El primer build del lector detectó una referencia posiblemente nula tras buscar el primer grupo compatible. Se explicitó el acceso después de comprobar que existe el paso. No se generaron resultados en ese intento. No se ajustaron contratos ni se descartaron corridas comparativas.

## Evidencia emparejada

- [Reconstrucción de los 28 casos y 25 competidores](nasdaq-arbitration-resolution-v1.ndjson), SHA-256 UTF-8 LF `4cdb4ed18fe27903aa9cc2f1a3693a564d32a89d76e3f4b4fe3771fb5f2d6cc2`. Cada día preserva hash de paquete y traza original. Cada affected.key enlaza con [Integrated V1](nasdaq-integrated-development-v1-sessions.ndjson), [los hitos](nasdaq-directional-models-v1-stages.ndjson) y [la evidencia direccional](nasdaq-directional-models-v1-paired.ndjson). Los peers explican los competidores sin reescribir sus resultados. AH/AL son altos/bajos de Asia y LH/LL los de Londres.
- Cada fila contiene crossing, originalAnchor, anchor activo, freezeUtc, precio, dirección, objetivo, vigencia, bloqueos, evaluatedM5 y asOfUtc. En paths se preservan MarketEventId, ReferenceKey, origen IFVG o estructura SC y sus fuentes, detector, soporte, cambios de estado y primer límite terminal. Las velas están en UTC. Los sufijos numéricos conservan aperturas nativas UTC+3 condicional. Los cortes del texto están en Bogotá.
- [Métricas por sesión y globales](nasdaq-arbitration-resolution-v1-metrics.json). Cada diagnóstico direccional corresponde al primer corte M5 de ese candidato. Se mantiene E sin veto direccional. Las claves de resultado económico se conservan nulas. El escenario adicional de sensibilidad de las siete referencias incompatibles figura exclusivamente en excluded y en el total de inspección allDiagnostics.

## Qué produjo los empates

En las 64 sesiones originales había 136 candidatos, 74 confirmaciones compatibles y 46 arbitrajes únicos. Los 28 restantes se reparten entre 15 BUY (9 AL, 6 LL) y 13 SELL (6 AH, 7 LH). En 14 se conservó el ancla original y en 14 se utilizó una revisión. Se verificaron las 89 afirmaciones originales contra los hitos sellados. Las 55 SC describen 36 eventos por candidato y referencia. Las 34 IFVG conservan 34 orígenes por candidato. Diecinueve afirmaciones SC adicionales no representan votos independientes. La unidad de conteo tampoco presupone independencia económica entre candidatos.

| Eventos en el primer cierre | Candidatos | C común | D documental |
|---|---:|---:|---:|
| Una referencia SC y una inversión | 14 | 14 | 14 |
| Una referencia SC y dos inversiones | 5 | 5 | 5 |
| Varias referencias SC más inversiones | 5 | 0 | 0 |
| Solo SC con dos referencias | 2 | 0 | 0 |
| Solo IFVG con dos orígenes | 2 | 0 | 2 |
| Total | 28 | 19 | 21 |

El rótulo heredado SingleBranch en cuatro casos distingue familias, aunque no identifica un evento único. En los 28 se confirma al mismo cierre M5 con soporte nominal coincidente. El cierre de formación de una zona, la selección de un pivote y la confirmación del disparador son tiempos distintos. Las afirmaciones son compatibles en dirección dentro de cada candidato. Ninguna permite ordenar los disparadores intrabar. La rama B queda sin nuevos casos. A conserva 46 arbitrajes únicos y 28 sin ganador. C añade una lectura común en 15 fechas y D permite observar 47 ramas en 16 fechas. La equivalencia de contextos estratégicos continúa sin demostrar.

## Progresión y límites

| Corte de D | Ramas | Candidatos distintos | Fechas |
|---|---:|---:|---:|
| Seguimiento posible | 47 | 21 | 16 |
| Continuación FVG | 17 | 11 | 10 |
| Retroceso M1 | 14 | 10 | 9 |
| Realineación documental con objetivo | 1 | 1 | 1 |
| Geometría | 0 | 0 | 0 |
| Cancelación o invalidación terminal observada | 29 | 16 | 14 |

| Mes | Empates | Compartidos | D | FVG | Retroceso | Realineación |
|---|---:|---:|---:|---:|---:|---:|
| Julio | 8 | 6 | 6 | 3 | 2 | 1 |
| Agosto | 9 | 8 | 8 | 4 | 4 | 0 |
| Octubre | 11 | 5 | 7 | 4 | 4 | 0 |

En las 47 ramas, diez orígenes IFVG se invalidan, ocho recorridos terminan por objetivo alcanzado, ocho por toma opuesta y tres por inversión de la continuación. Diez llegan a TargetNotEstablished, siete esperan continuación al corte y uno alcanza realineación. Los hitos previos a cancelación conservan valor descriptivo. No se reutiliza la otra rama como disparador ganador.

**Filtro de objetivo.** Quince de los 21 ya tenían TargetReachedBeforeSelection. En 14 el contacto fue previo a las 08:30. No se cambia el objetivo ni se recupera vigencia. Nueve de los once candidatos con FVG y nueve de los diez con retroceso provienen de ese grupo y son solo diagnósticos. Entre los seis con objetivo en seguimiento, dos muestran FVG y uno retroceso y realineación. Ni siquiera esos seis tienen vigencia estratégica demostrada.

**20 de julio, AH SELL.** Cruce de 28805,5 en la M1 de 09:01, ancla de 09:00. A las 09:15 coinciden una SC con dos afirmaciones sobre 28823 y una IFVG. El origen IFVG se invalida a las 09:30. El recorrido SC conserva invalidación desconocida. Observa FVG a las 09:55, retroceso 09:56 y realineación 09:57. La protección devuelve StructuralTargetConsumed. El SL estructural identificado no basta para obtener geometría.

**Sensibilidad excluida.** Las siete incompatibilidades estructurales tienen 23 ramas inspeccionadas fuera del avance de D. Ocho recorridos de tres candidatos muestran realineación, todos sin stop estructural activo. Tampoco producen geometría. Se mantienen separados del avance principal.

**Reservas.** Cuatro pares de candidatos comparten hora de confirmación el 21 y 28 de agosto, 13 y 26 de octubre. No se combinan por precio, dirección o coincidencia temporal. Se reconstruyeron también los 25 competidores de las 20 sesiones. Ninguno presentó geometría y se comprobó que el reservador original no había recibido intento alguno en esas fechas. El diagnóstico no crea objetos de entrada ni llama al reservador con ramas empatadas. No hubo decisiones geométricas para reconciliar en la muestra. La equivalencia, el conflicto y la deduplicación se verifican con casos sintéticos. Las dos reservas originales permanecen fuera de las fechas afectadas. No se volvió a simular rentabilidad.

## Regresiones

- 8 julio, 14 agosto y 6 octubre. El [contraste de cierres compartidos](nasdaq-simultaneous-sc-ifvg-arbitration-v1.md) sigue siendo documental. La disponibilidad B del ciclo integrado impide reclasificar los tres casos de igualdad. Se conservan las 47 igualdades. El 21 julio AH mantiene dos referencias SC (28998,8 y 29024,3), seis afirmaciones y dos zonas IFVG a las 08:35. La referencia más repetida no gana.
- 2 octubre. El SELL con TP y +0,290248 R bruto original sigue siendo contrafactual por contradicción del episodio H4 e invalidación SC indefinida. No forma parte de las 20 sesiones repetidas.
- 14 diciembre, 14290. RequiredM1CoverageUnavailable. El 15, 15687, DistinctStructuralReferences. El 16, 17075, OrderingUnresolved. El 17, IFVG SELL de 18580 invalidada en 18585 por cierre 27075 sobre 27069,7. Se conservan las [regresiones causales](nasdaq-integrated-causal-downstream-fvg-m1-v1.md).
- 18 diciembre, publicación de 19922. El hash del manifiesto b2888527a5351afac7a9d689311a18a5e3ce16e67ee641019a827299a26f22f9 y el prefijo del diario d4b85c0e2f4a2a5f01e7b7b4b53da9aa854128f40241fa56041fd27fa756a5ec coinciden con la publicación. Se comprobaron el registro f6dca876bdb1bb821756b33ca9bb6106b8fc4e1a31aa0f83a0d1587b1c4b054d y el hash de su sonda. UTC+2 condicional. V2 permanece en UnresolvedSameSideAnchorReplacement. Tras diez revisiones, V3 muestra AH 27247,7 y LH 27333,3 en el grupo de ancla 09:50–09:55, máximo 27485,9. La M5 09:55–10:00 cierra en 27369,8. En ambas referencias hay SC bajista bajo 27394 e inversión de la zona alcista 27388,5–27394 formada a las 09:50. Cuatro afirmaciones, dos eventos. Disponibilidad del prefijo según host 10:00:07,251112, sin autenticar. Hay grupo común E2 y ramas compatibles descriptivas con obligaciones distintas. La publicación no establece identidad única de cruce B ni orden intrabar. V3 retiene AmbiguousFirstTrigger. Estos diagnósticos de diciembre no entran en las métricas.

## Reproducción y decisión

Con MONEYWAY_BINDING_DEVELOPMENT_ROOT apuntando a C:/MoneyWay/session, ejecutar `dotnet test tests/integration/MoneyWay.IntegrationTests -m:1 --filter FullyQualifiedName~NasdaqArbitrationResolutionDevelopmentTests`. Sin MONEYWAY_ARBITRATION_EXPORT compara bytes normalizados LF. Una ruta nueva permite exportar. `python -B tools/research/summarize_arbitration_resolution.py` comprueba métricas y uniones, con salida opcional a un archivo nuevo. El comparador exige los paquetes y ambas copias de las trazas de cada día afectado. No se generan trazas completas nuevas.

La primera evaluación usa el prefijo cerrado completo del ciclo. First presupone esa garantía del llamador y no autentica adquisiciones. El análisis se corta en la primera realineación evaluable o el primer estado terminal. La protección documental aplica los predicados de Integrated V1 mediante una proyección separada con los mismos calculadores. Mantenerla sincronizada si se versiona la entrada. No se establece precedencia por supervivencia. En los 28 se conserva CandidateValidityUnresolved, en 23 independencia entre candidatos pendiente y en 22 cruces repetidos. Persisten dirección, disponibilidad, ancla, invalidación SC, autenticación, cotizaciones, costes, selección SL/TP y validación independiente.

**Siguiente implementación única propuesta.** Investigar y contrastar causalmente la invalidación SC. Afecta las 22 SC únicas originales y 19 contextos compartidos de D. Es una dependencia de seguridad, sin promesa de más entradas. El siguiente contraste integrado direccional podrá aislar mejor los efectos de los filtros al disponer de vigencia comparable por rama y suficientes decisiones independientes con geometría y resultados, conservando las abstenciones cuando no haya evidencia.
