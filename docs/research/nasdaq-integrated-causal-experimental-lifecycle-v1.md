# Nasdaq · Ciclo causal experimental integrado V1

`EXP-NQ-INTEGRATED-CAUSAL-LIFECYCLE-V1` es una hipótesis de investigación de MoneyWay. Su implementación es reproducible en memoria y queda aislada de ACTIVE, admisión, ejecución y publicaciones V2/V3. No constituye validación del mentor. No produce StrategyVerdict.

## Contrato de reproducción

Invocar `NasdaqIntegratedCausalLifecycle.Run` con fecha, configuración inmutable, límite UTC y prefijos ordenados por disponibilidad y secuencia. El identificador incorpora cobertura y ejes fijos `Crossing-B/Structural-B/Validity-ABC/SessionTarget-V3/Arbitration-ABC/1130`. Los identificadores de cada componente quedan en la configuración. La selección de hipótesis precede a la lectura de los prefijos.

- StrictDevelopment usa el cursor canónico, ExecuteCanonical y AvailableCandles en el corte solicitado. Exige las 15 H1. UTC+3 y disponibilidad nominal al cierre son una proyección histórica. No se añade una demora estimada.
- ConditionalReceipt reutiliza la verificación del lote, diario, manifiesto de prefijo, registros y sondas. Conserva la primera disponibilidad observada y el inventario de 14 H1 con un cierre documentado. La interpretación UTC+2 es condicional. No se rellena la hora ni se admite el lote como canónico.
- H4 conserva preparación a las 08:00, ventana nativa y episodio continuo, con sus fuentes y estados independientes. El soporte experimental tampoco sustituye la validación humana. Una contradicción no invalida por sí sola.
- Ventana experimental [08:30, 11:30) America/Bogota por [instrucción del propietario del 20 de noviembre](nasdaq-trading-window-1130-alignment-v1.md), cambio 3018564. La definición auditada NQ-TIME-002 [08:30, 11:00) y ACTIVE siguen intactas. Queda pendiente la corrección versionada de la especificación. Sin cambios de horario desplegado.

## Transiciones y límites

Cada paso contiene corte, secuencia, procedencia, H4 y referencias AH, AL, LH y LL cuando hay cobertura. Cada referencia conserva eventos nuevos, primer cruce demostrado B y número de intervalos. La identidad combina fecha, categoría y evidencia inicial. Una penetración continua o de orden desconocido no basta. Otro nivel puede investigarse sin reactivar el estado terminal desplegado. La independencia de categorías concurrentes o intervalos repetidos queda abierta.

La referencia estructural B debe estar disponible estrictamente antes de empezar el intervalo M1 del cruce. Se conserva la igualdad como bloqueo. Se comparan persistencia A, sustitución estricta B con reevaluación del contexto y cancelación C según evidencia. La traza distingue ancla original, M5 evaluada, ancla activa, evidencias SC e IFVG y arbitraje compartido y dependiente del disparador. El primer bloqueo es el primero en el orden diagnóstico del corte. Los restantes se conservan por separado.

Al recibir la primera ancla cerrada se aplica la política de sesión del proyector condicional V3. Su selector privado se reproduce localmente sobre las referencias del seguimiento existente para preservar el código congelado. Se agrupan precios iguales del lado opuesto y se toma el favorable más próximo al cierre original. Se registran fuentes H1 y corte de selección. Un objetivo consumido o inexistente queda sin selección y sin inferir ausencia de invalidación. No hay sustitución por otro nivel ni definición nueva de extremos importantes.

El contacto M1 incluye igualdad. Un intervalo que solapa la selección o un contacto al mismo cierre que la extensión o confirmación conserva la incertidumbre de orden. Un contacto posterior demostrado invalida. La rama termina sin reinicio. El seguimiento cubre los prefijos suministrados hasta el terminal documental, sin inferir lo ocurrido después.

`DocumentaryReady` identifica la rama B compatible con una única confirmación sin arbitraje pendiente. No elige una regla operativa entre A, B y C. La preparación documental permite examinar la siguiente etapa en diagnóstico. La elegibilidad permanece en human_validation_required o failed. La autorización de entrada y la admisión canónica son siempre falsas.

## 17 de diciembre de 2026 · Bogotá

Los 16 cortes de LondonHighFollowUp usan los manifiestos fijados en NasdaqConditionalH1CoverageTests. En 18455, 08:35:07, AH 26606.6 presenta penetración continuada sin cruce demostrado. No nace identidad. Se conserva la abstención UnresolvedTakeTriggerOrder. La referencia M5 previa a LH ya estaba disponible en 18510 a las 09:30:09.263867. El cruce de LH 26785.6 entre 09:31 y 09:32 se observa en 18512 a las 09:32:07.108952. Dirección experimental SELL, a la espera de ancla cerrada.

Se conserva [la secuencia de anclas y referencias](nasdaq-causal-candidate-validity-anchor-replacement-v1.md). “Ambos” indica superación del máximo original y del activo anterior. El objetivo LL 26527.3 se selecciona en 18515 y sigue sin contacto demostrado hasta 18580 inclusive.

| Cierre | Recibo | Disponible | Máximo | Supera | Máximo activo B | Referencia M5 previa B | Resultado |
| --- | ---: | --- | ---: | --- | ---: | ---: | --- |
| 09:35 | 18515 | 09:35:07.591692 | 26828.1 | Inicial | 26828.1 | 26675.8 | IFVG alcista excluida |
| 09:40 | 18520 | 09:40:08.209880 | 26881.6 | Ambos | 26881.6 | 26710.1 | En espera |
| 09:45 | 18525 | 09:45:08.029877 | 26908.7 | Ambos | 26908.7 | 26799.2 | En espera |
| 09:50 | 18530 | 09:50:06.271183 | 26998.9 | Ambos | 26998.9 | 26849.2 | En espera |
| 09:55 | 18535 | 09:55:09.100777 | 27003.1 | Ambos | 27003.1 | 26888.7 | En espera |
| 10:00 | 18540 | 10:00:08.610655 | 27033.0 | Ambos | 27033.0 | 26956.0 | En espera |
| 10:05 | 18545 | 10:05:08.684262 | 27049.6 | Ambos | 27049.6 | 26983.9 | En espera |
| 10:10 | 18550 | 10:10:07.052477 | 27092.7 | Ambos | 27092.7 | 26967.2 | En espera |
| 10:15 | 18555 | 10:15:07.208751 | 27117.9 | Ambos | 27117.9 | 27025.2 | En espera |
| 10:20 | 18560 | 10:20:07.789690 | 27114.5 | Solo original | 27117.9 | 27025.2 | En espera |
| 10:25 | 18565 | 10:25:06.435110 | 27095.5 | Solo original | 27117.9 | 27025.2 | En espera |
| 10:30 | 18570 | 10:30:08.042632 | 27093.7 | Solo original | 27117.9 | 27025.2 | En espera |
| 10:35 | 18575 | 10:35:07.756274 | 27072.0 | Solo original | 27117.9 | 27025.2 | En espera |
| 10:40 | 18580 | 10:40:07.881610 | 27065.4 | Solo original | 27117.9 | 27025.2 | IFVG bajista |

Las ocho sustituciones mantienen una identidad. Los dos intervalos de cruce no prueban independencia. El ancla final ocupa 10:10–10:15. En 18580 el cierre 27040.7 confirma una IFVG bajista de la zona 27049.6–27069.7 formada a las 10:15. Sin SC compatible. SingleBranch y DownstreamDocumentaryReady.

Primer bloqueo en LH al cierre, H4/Preparation/DirectionIndeterminate. Ventana y episodio también indeterminados. Persisten H4/HumanDirectionRequired, RepeatedCrossingNotIndependent, CandidateValidityUnresolved, TemporalAuthenticationRequired y ConditionalClosureOnly. Ninguna invalidación por objetivo confirmada dentro de este tramo. No se evalúa FVG posterior, M1 de entrada ni resultado económico.

## Regresiones y alcance

- 14, 14290. RequiredM1CoverageUnavailable.
- 15, 15686 y 15687. AH 26191.7, cruce 08:33–08:34 y objetivo LL 26057.7 al recibir el cierre de 08:35. Dos SC con referencias distintas y una IFVG bajista. DistinctStructuralReferences impide resolver la rama. Orden previo incierto, preparación H4 contradictoria y cobertura posterior insuficiente. No hay seguimiento posterior a la selección en esta muestra. V2/V3 conservan la abstención.
- 16, 17075. OrderingUnresolved sin candidato y evidencia H4 en conflicto en el episodio.
- Development. Se mantiene el control estricto de las 64 sesiones expuestas. Se integra el corte de confirmación de cinco casos, sin generar una serie de adquisiciones ficticia. El 3 de julio (AH), 8 de julio (AL), 14 de agosto (AH) y 6 de octubre (LH) quedan bloqueados por igualdad. El 21 de julio (AH) admite contexto, con objetivo en seguimiento y referencias estructurales distintas. H4 de ventana contradice el 14 de agosto y es indeterminado en los otros cuatro. V2/V3 conservan ExclusiveWindowEnd el 3 de julio y UnresolvedTakeTriggerOrder en los demás.

Para reproducir, usar MONEYWAY_BINDING_DEVELOPMENT_ROOT con la raíz autorizada de sesiones en las pruebas NasdaqConditionalH1CoverageTests y NasdaqCrossingBindingDevelopmentTests. NasdaqIntegratedCausalLifecycleTests cubre además cortes sintéticos, contacto, orden ambiguo, huecos, repetición e invariancia frente al futuro. Los cortes históricos no incorporan ticks retrospectivos. Sin acceso a la reserva independiente.
