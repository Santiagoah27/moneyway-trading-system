# Nasdaq · vigencia causal de SC M5 · Development V1

**Resultado experimental.** B y D conservan cinco de las seis realineaciones documentales. D distingue seis pérdidas adicionales frente a B por recuperación del nivel roto más ruptura opuesta. A descarta dos realineaciones más que D. C carece de referencia confirmada en 18 límites, incluida la única decisión con geometría. Estos resultados permiten comparar políticas de seguridad sin establecer superioridad predictiva. No hay promoción ni autorización operativa.

[Registro de fuentes, contratos y denominadores congelados](nasdaq-sc-invalidation-v1-protocol.md) SHA-256 `4f0e3b53784c9e6ee028302334f1d81de542d17edb155c5050174d56a46b28ce`. La evidencia humana respalda el tratamiento del cierre en las estructuras revisadas. La vigencia de la SC del paso 4 sigue sin regla universal auditada. A es una prueba estricta de fracaso del nivel, B de pérdida del origen observable del barrido, C de ruptura local contraria y D de corroboración contextual. B puede tolerar una devolución extensa. C puede quedar pendiente y puede representar solo estructura interna. D acumula ambos hechos aunque estén separados en el tiempo. E conserva el tratamiento previo. Ninguna política identifica por sí sola la intención del mentor.

## Población y comparación emparejada

[Resultados por rama](nasdaq-sc-invalidation-v1.ndjson) SHA-256 `6e7e4e03e27693b4d55acbf02508521b0248637300180ed15cb902cb8146c0a2`. [Métricas](nasdaq-sc-invalidation-v1-metrics.json) por sesión, cohorte, evento, candidato e hito. Horas Bogotá, UTC+3 del proveedor condicional, cierres nominales. La población de [Integrated V1](nasdaq-integrated-development-v1.md) permanece en 64 sesiones y 136 candidatos. En 30 fechas se reconstruyeron 41 ramas SC y 33 competidores con todos los prefijos de decisión. Las otras 34 fechas no contienen una rama SC del alcance. De los 46 casos originalmente resueltos se toman 22 SC, excluyendo 24 IFVG. Del [arbitraje](nasdaq-arbitration-resolution-v1.md) se añaden 19 SC compartidas, con 24 IFVG hermanas. Los otros dos compatibles son exclusivamente IFVG. Los siete candidatos con referencias incompatibles siguen sin selección, fuera del denominador. No se elige un origen entre referencias en disputa.

25 BUY y 16 SELL. Las claves incluyen candidato, ancla, evento y referencia. Siete pares comparten ancla, referencia, evento, cronología y resultado. Hay **34 eventos**. El resumen de eventos utiliza la primera creación para duraciones desde el cruce, sin asignar prioridad. Los 41 mantienen vigencia global pendiente y autenticación requerida, 38 cruce repetido y 31 independencia pendiente. Dirección sin veto. Al confirmar, el diagnóstico H4 respalda 3, contradice 2, deja 30 indeterminados y 6 sin disponibilidad. El episodio respalda 9, contradice 7 y deja 19 y 6 respectivamente. Los demás brazos se conservan en directions y por clave y etapa en [el registro direccional](nasdaq-directional-models-v1-paired.ndjson).

Válidas / invalidadas / pendientes al límite propio de cada rama. Cero faltantes en las cinco políticas. Mediana y rango en minutos entre SC e invalidación, solo entre las invalidadas.

| Política | Originales 22 | Compartidas 19 | Total 41 | Eventos 34 | Demora |
|---|---|---|---|---|---|
| A | 8/14/0 | 9/10/0 | 17/24/0 | 12/22/0 | 10 (5–120) |
| B | 17/5/0 | 18/1/0 | 35/6/0 | 29/5/0 | 42,5 (25–60) |
| C | 4/8/10 | 9/2/8 | 13/10/18 | 12/8/14 | 50 (30–65) |
| D | 13/9/0 | 16/3/0 | 29/12/0 | 24/10/0 | 45 (25–120) |
| E | 0/0/22 | 0/0/19 | 0/0/41 | 0/0/34 | sin evento |

El horizonte común termina con el seguimiento de cada control. En 30 ramas hay penetración adversa M1 y en 24 recuperación estricta M5. En 14 de las 24 aparece después una M5 completamente favorable antes del límite o en él. Ninguna se reactiva. No se observaron cierres iguales al nivel roto después de SC. Igualdad y contacto exacto se prueban sintéticamente. Los límites están censurados por el ciclo, sin extrapolación a toda la sesión.

| Hito de control | FVG 25 | Pullback 24 | Realineación 6 | Decisión 1 | Apertura 1 |
|---|---|---|---|---|---|
| A | 9/16/0 | 8/16/0 | 3/3/0 | 1/0/0 | 1/0/0 |
| B | 21/4/0 | 20/4/0 | 5/1/0 | 1/0/0 | 1/0/0 |
| C | 11/6/8 | 11/6/7 | 2/1/3 | 0/0/1 | 0/0/1 |
| D | 17/8/0 | 16/8/0 | 5/1/0 | 1/0/0 | 1/0/0 |
| E | 0/0/25 | 0/0/24 | 0/0/6 | 0/0/1 | 0/0/1 |

Todas las invalidaciones de esta tabla son estrictamente anteriores al hito correspondiente. C se mide en el corte de cada hito y nunca rehabilita uno anterior. En las otras 40 ramas no hay apertura comparable. E permite documentar todos los hitos sin certificar persistencia. Los controles terminan en 13 TargetNotEstablished, 8 esperas de FVG, 5 inversiones de continuación, 5 tomas opuestas, 4 objetivos activos alcanzados y 6 realineaciones. Las hermanas IFVG reproducen exactamente 10 invalidaciones de contexto, 5 objetivos activos alcanzados, 5 tomas opuestas, 3 objetivos sin establecer y 1 inversión de continuación. Se verifican las salidas individuales contra el arbitraje congelado. Ninguna superviviente gana el arbitraje.

El 19 de agosto, LL y AL llegan a TargetNotEstablished a las 09:54. Integrated V1 registra además OppositeTakeObserved a las 09:57, según el [índice original](nasdaq-directional-models-v1-stages.ndjson). Se conserva en stop sin extender el horizonte de control. En diez candidatos con invalidación de alguna IFVG hermana, D termina vigente en siete e invalidada en tres. La coincidencia de estados finales no implica simultaneidad.

## Tiempo y dependencia del objetivo

| Intervalo | n | Mediana en minutos | Mínimo–máximo |
|---|---|---|---|
| Apertura de cruce a SC | 41 | 32 | 4–92 |
| SC a FVG | 25 | 30 | 15–95 |
| FVG a realineación | 6 | 11,5 | 2–16 |
| Cruce a geometría | 1 | 80 | 80–80 |
| Cruce a apertura | 1 | 81 | 81–81 |
| SC a apertura | 1 | 19 | 19–19 |

El cruce se observa al minuto siguiente. Las medianas provienen de subconjuntos diferentes. En la creación, 24 objetivos de sesión ya fueron tocados, 2 están en seguimiento y 15 sin seleccionar. De los 24, 20 se tocaron en velas anteriores a la ventana, 11 corresponden a originales y 13 a compartidas contando todos los horarios. En eventos únicos son 19 de 34 y 16 antes de la ventana. Los 15 de 21 del arbitraje incluyen dos casos exclusivamente IFVG. No hubo contacto nuevo en la vela de creación ni entre creación y SC. En SC hay 17 en seguimiento. Al FVG hay 9 vigentes y 16 tocados, al pullback 8 y 16, a realineación 6 y 0. Cuatro objetivos activos se alcanzan 16, 23, 24 y 13 minutos después de SC (17 julio, 6 agosto, 19 y 21 octubre). Tres sin FVG previa y uno un minuto después de FVG. D conserva la SC en esos cuatro cortes.

El TP estructural solo se evalúa al realinear. Mirando retrospectivamente los seis pivotes finalmente seleccionados, al crear ya había cuatro tocados y dos desconocidos. En SC cuatro tocados, uno visible intacto y otro desconocido. Al FVG cuatro tocados y dos intactos. Al pullback y realineación cinco tocados y uno intacto. El 24 de julio el pivote se conoce a las 09:20, el FVG llega 09:55 y el contacto 10:00 precede al pullback 10:02. El bloqueo oficial es stop ausente en tres ramas, objetivo estructural consumido en dos y geometría documental en una. No sustituir el primer bloqueo por un diagnóstico retrospectivo. Existe exposición al consumo durante la espera posterior a SC, pero estos datos no demuestran una latencia excesiva ni una ventaja al anticipar la entrada.

## Regresiones y reservas

- 2 octubre SELL LH. Cruce 08:43, SC 09:45 bajo 31020,2, protección experimental 31058,2. FVG 10:00, pullback 10:02 y realineación 10:03. A, B y D válidas, C sin pivote y E pendiente. La apertura 10:04 usa el mismo prefijo M5 cerrado, con evidencia M1 disponible a las 10:05. La reserva, identidad y geometría se conservan en A/B/D/E. Se referencia la salida congelada de 30920,1 a 30882,6 con SL 31049,3 y +0,290248 R bruto. C retira una reserva al exigir vigencia demostrada, sin invalidación ni resultado alternativo. Persiste la contradicción del episodio H4.
- 20 julio SELL AH. Cruce 09:01, SC bajo 28823 e IFVG 09:15. Primera penetración M1 observable 09:16. A y la IFVG se invalidan por sus contratos separados a las 09:30. B y D siguen vigentes con extremo 28890,2. C pendiente hasta confirmar el máximo 28892,1 a las 09:40. B/C/D válidas al FVG 09:55, pullback 09:56 y realineación 09:57. E pendiente. TP 28722 visible 03:00 y tocado a las 03:32. Persiste StructuralTargetConsumed.
- Se conservan 47 casos de igualdad, incluidos AL del 8 julio, AH del 14 agosto y LH del 6 octubre. El AL del 14 agosto aquí es otro candidato. El 21 julio AH mantiene las referencias 28998,8 y 29024,3 incompatibles.
- [Diciembre separado](nasdaq-arbitration-resolution-v1.md), UTC+2 condicional. El 14 falta M1 en 14290, el 15 hay referencias distintas en 15687, el 16 orden pendiente en 17075 y el 17 invalidación IFVG en 18585. El 18 a las 10:00, recibo 19922, dos referencias AH/LH, cuatro afirmaciones y dos eventos bajistas simultáneos SC/IFVG. Persisten UnresolvedSameSideAnchorReplacement y AmbiguousFirstTrigger. Sin extrapolar la vigencia de Development.

El reservador recibe decisiones originales en orden antes de consultar resultados. Las ramas compartidas son documentales. No hubo colisiones nuevas ni intentos duplicados. C deja sin geometría reservada las fechas afectadas. Las demás políticas mantienen una cada una. El caso IFVG del 24 agosto queda fuera de las fechas afectadas. Cero resultados añadidos. Sin recálculo de rentabilidad, costes ni cotizaciones ejecutables.

## Reproducción, alcance y trazabilidad

Con MONEYWAY_BINDING_DEVELOPMENT_ROOT en C:/MoneyWay/session y MONEYWAY_SC_EXPORT ausente, ejecutar `dotnet test tests/integration/MoneyWay.IntegrationTests -m:1 --filter FullyQualifiedName~NasdaqScInvalidationDevelopmentTests`. Verifica hashes de protocolo, inventario, paquetes y ambas copias de las trazas afectadas. Compara los prefijos minuto a minuto con la colección que incluye el sufijo futuro y exige reproducción exacta LF. MONEYWAY_SC_EXPORT permite solo una ruta nueva. `python -B tools/research/summarize_sc_invalidation.py` emite el JSON de métricas y verifica uniones, reservas y resultados del arbitraje. Tiempos UTC, políticas a–e en orden, estadísticas [n, mínimo, mediana, máximo]. En entry se informa el estado conocido al decidir. Fuentes de velas y evidencia M1/M5 ampliada por hash y secuencia en los paquetes originales. El evaluador presupone el enlace contextual y la integridad de origen del llamador. No autentica el reloj. La prueba de duplicados motivó endurecer el rechazo de un intervalo M5 duplicado antes de procesar cualquiera de sus cierres. Se conserva la primera exportación para comprobar la igualdad exacta sin alterar contratos.

Persisten disponibilidad estricta, autenticación temporal, dirección, independencia de cruces, validez de candidato, reemplazo del ancla, FVG por rama, selección y consumo de objetivos, SL/TP, restricciones de entrada, cotizaciones, costes y validación independiente. Sin cambios en ACTIVE, Integrated V1, V2/V3, admisión o ejecución.

**Siguiente implementación única recomendada.** Comparador causal de selección y disponibilidad del objetivo de sesión. Congelar el inventario visible y el primer contacto de cada nivel al crear el candidato, contrastar con la selección actual y exigir abstención sin objetivo elegible. Mantener consumos, SL/TP y tiempos de entrada. Los 24 contactos anteriores a la creación y los 13 bloqueos explícitos justifican priorizar esta dependencia accionable. La comparación no presupone que exista una alternativa válida.
