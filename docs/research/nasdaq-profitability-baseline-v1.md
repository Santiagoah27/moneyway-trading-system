# Nasdaq Profitability Research 01

Estado: reconstrucción de los resultados archivados de Development y diagnóstico descriptivo. Baseline de código `dd2fea2c3fc98f7bff2f3734e2f7fd849c03dc50`. Durante este trabajo se regeneró el diagnóstico emparejado desde los resultados archivados y las velas selladas. Se difirió una nueva ejecución de los evaluadores mientras el proceso de caracterización temporal siguiera activo y su sello no estuviera disponible. No se habilitó admisión ni se cambió ninguna estrategia.

## Contrato y procedencia

El par congelado es `EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V2` / 2.0.0 y `EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V3` / 3.0.0. V3 permite extremos compatibles estrictos antes de Step 4 con velas M5 cerradas, manteniendo el take inicial, linaje y objetivo. V2 se abstiene cuando necesita reemplazar el ancla. Ambas ramas preservan orden material y cancelación. Ambas composiciones usan Bracket Eligibility V1, ActiveStop M5 1/1, coincidencia exacta del objetivo con el extremo auditado de sesión, y Trade Simulation V2 con una reserva al primer realineamiento elegible. La apertura M1 modelada es T+1, después de comprobar ciclo y protección hasta T+1. Se observa la entrada al cierre de esa vela, T+2, y no se usa su rango para autorizar retroactivamente la apertura. La ventana de entrada es [08:30,11:30) Bogotá. La salida usa SL/TP fijos, orden intrabar ambiguo cuando corresponda y seguimiento sólo con M1 continuo de la misma fecha. El resultado original de las 11:30 se conserva.

El origen común es US100, OANDA_Global-Demo-1, MT5 Demo. H1 se considera para Asia/Londres de 17:00 del día anterior hasta 08:00, M1/M5 para 02:00–11:30. H4 es diagnóstico. La comparación primaria usa UTC+3 exclusivamente como hipótesis modelada de cada paquete. En UTC y UTC+2 las 43 fechas por brazo se abstienen por inventario H1 incompleto. Disponibilidad nominal al cierre, con identidades nativas retenidas. Los resultados son OHLC retrospectivos condicionales. Las ramas prospectivas con evidencia causal, admisión canónica, Bid/Ask ejecutable y costos requieren sus propios contratos y evidencia.

[Especificación auditada](../strategies/nasdaq/strategy-specification.md) · [Lifecycle V2](nasdaq-conditional-h1-lifecycle-v2.md) · [Lifecycle V3](nasdaq-conditional-h1-lifecycle-v3.md) · [Bracket](nasdaq-conditional-h1-bracket-eligibility-v1.md) · [Simulación](nasdaq-conditional-h1-trade-simulation-v2.md) · [ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md) · [ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md) · [ADR 0030](../decisions/0030-authorize-retrospective-development-datasets.md) · [ADR 0032](../decisions/0032-causal-prospective-research-clock.md)

## Insumos, artefactos y reproducción

| Paquete del registro | Fechas de sesión | Filas H4 / H1 / M5 / M1 en el paquete | SHA-256 del paquete |
|---|---|---|---|
| `development-2026-07` | 3–31 jul., 21 | 135 / 518 / 6.216 / 31.079 | `1dbe9031fbb500957ed6b6e213be5f66f0f2159096ebdad81d855490a5ce9811` |
| `development-2026-08` | 3–31 ago., 21 | 144 / 552 / 6.624 / 33.120 | `f74feac2cc7e02c0d5cfd627c77dde7dab99cfc3ad54894d40e3f104d09f59c1` |
| `october-development-202610` | 1–30 oct., 22 | 162 / 621 / 7.452 / 37.260 | `6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b` |

Los intervalos nativos de paquete empiezan el 1 jul. 08:00, 29 jul. 00:00 y 24 sep. 00:00 respectivamente, y terminan con límite exclusivo al comienzo del siguiente mes. Los originales de julio tienen filas adicionales excluidas por ADR 0030. En UTC+3 se verificó que todas las sesiones seleccionadas contienen los slots previstos de H1/M5/M1, con OHLC M5 reproducible exactamente desde M1 para todo el tramo M5 previsto. En agosto se revisó cobertura solamente, sin inspeccionar resultados de Lifecycle. Esto verifica concordancia interna dentro de las ventanas y mantiene abierta la aplicabilidad temporal. H4 en los 43 pares tiene 24 casos de pivotes insuficientes y 8 de hueco H4 sin clasificar en el perfil 1/1.

| Artefacto archivado | SHA-256 verificado |
|---|---|
| Julio `nasdaq-historical-lifecycle-comparison-v1.json` | `2fa2e64d9635d8e0c796fe32063ceefe5d4dbe9568bf8207821ae703f310a004` |
| Octubre V2 `nasdaq-conditional-h1-trade-simulation-v2.json` | `68fec9d4a79de7f427d6d5cc14e450feff8af47d8aecd3e4971bfabf95e0070d` |
| Octubre V3 `report.json` | `eeb0efe3824414bef9266889fb7951170afe8f9178e45663d80e48dd8fac3dc7` |
| Octubre V3 `follow-up.json` | `2495a6777bd31bd1e60efc40e6e99385a59b7b3a3d2dce78178f3248ce371f0b` |
| Diagnóstico previo `diagnostics.json` | `4f33db6b92e2dda24c102e8c855e049b45bd8f4dae0646b020b121e155bf3d53` |
| Reconstrucción `paired-results.json` | `d112b53a1310feab4849f791efd9436861fb87ade269b0d3f72a76d30ef87263` |

Resolver los paquetes desde la raíz externa de evidencia. Julio y agosto usan `nasdaq-retrospective-development-202607-202608-v1/<mes>/authorized-retrospective-packet-v1.json`. Octubre usa `nasdaq-retrospective-development-202610-v1/retrospective-packet-v1.json`. Verificar el hash antes de cada reproducción. Los informes de escenarios H4 proceden de `2026-07/scenario-v1/nasdaq-retrospective-development.json` y `h4-scenario-context-v1/nasdaq-retrospective-development.json` bajo los respectivos paquetes. Las comparaciones existentes de timing, FVG, SC/IFVG y reejecución de geometría se documentan en [Timing](nasdaq-causal-entry-timing-v1.md), [FVG](nasdaq-fvg-confirmation-comparison-v1.md), [SC/IFVG](nasdaq-m5-fvg-ifvg-candidate-v1.md), [M1](nasdaq-m1-realignment-candidate-v1.md), [SL](nasdaq-active-structural-stop-v1.md), [TP](nasdaq-active-structural-target-v2.md), [H4](nasdaq-h4-scenario-context-v1.md) y [Strategy Lab](contextual-sc-validation-v1.md).

Usar carpetas de salida nuevas y no operativas. Las variables `$july`, `$october`, `$out` y `$archive` deben ser rutas absolutas a los paquetes verificados, un destino nuevo y la raíz de los artefactos archivados, respectivamente. Ejecutar la reproducción integral sólo tras verificar el sello de caracterización y con recursos disponibles.

```powershell
$worker = 'src/backend/MoneyWay.Worker'
dotnet run --project $worker -- nasdaq-retrospective-development --packet $july --sha256 1dbe9031fbb500957ed6b6e213be5f66f0f2159096ebdad81d855490a5ce9811 --output "$out/july" --compare-conditional-h1-lifecycles --dataset development-2026-07 --hypotheses 0,2,3 --temporal-provenance ADR0030
dotnet run --project $worker -- nasdaq-retrospective-development --packet $october --sha256 6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b --output "$out/october" --simulate-conditional-h1-trades-v2
# El Audit.csproj existente de octubre usa referencias a Application/Domain del checkout.
dotnet run --project "$archive/october-lifecycle-v3/Audit.csproj" -- $october "$out/october-v3.json" "$out/october/nasdaq-conditional-h1-trade-simulation-v2.json"
dotnet run --project "$archive/october-v3-follow-up/Audit.csproj" -- $october "$out/october-v3.json" "$out/october-follow-up.json"
python -B "$archive/october-v3-follow-up/verify-raw.py" $october "$out/october-v3.json" "$out/october-follow-up.json"
# El script original resuelve los informes archivados mediante sus nombres y valida sus hashes.
python -B "$archive/paired-anchor-diagnostics/pair.py" $out
```

Los nombres `october-lifecycle-v3`, `october-v3-follow-up` y `paired-anchor-diagnostics` representan los directorios externos archivados `moneyway-lifecycle-v3-*`, `moneyway-v3-follow-up-*` y `moneyway-paired-anchor-diagnostics-*`. Vincular explícitamente cada uno al artefacto sellado correspondiente, preservando los originales y verificando sus referencias al checkout. El comparador publicado para julio y agosto usa el registro ADR 0030. Octubre mantiene su admisión histórica y su arnés de auditoría anterior.

## Métricas verificadas

| UTC+3 modelado, 43 fechas comunes | V2 | V3 |
|---|---:|---:|
| Sesiones evaluadas / cobertura faltante en el corte de entrada | 43 / 0 | 43 / 0 |
| Tomas aceptadas / M5 / M1 | 41 / 2 / 2 | 41 / 13 / 11 |
| Brackets elegibles / reservas / entradas | 2 / 2 / 2 | 6 / 6 / 6 |
| Abstenciones antes de entrada | 41 | 37 |
| Resueltas en el corte original de 11:30 | 1 | 3 |
| Resueltas con seguimiento continuo | 1 | 5 |
| TP / SL / ambiguas / incompletas tras seguimiento | 1 / 0 / 0 / 1 | 1 / 4 / 0 / 1 |
| R bruto acumulado de las resueltas | +0,4726 | −3,5274 |
| Expectativa R por resuelta | +0,4726 | −0,7055 |
| Tasa de acierto sobre resueltas | 1/1 (100%) | 1/5 (20%) |
| Profit Factor bruto | NotAvailable | 0,1182 |
| Drawdown máximo de la curva al cierre de resueltas, R | 0 | 3,5274 |
| Frecuencia sobre fechas evaluadas | 2/43 (4,65%) | 6/43 (13,95%) |
| MFE máximo observado, R | 0,9799 | 1,3678 |
| MAE máximo observado, límites en R | 0,4799 | [1,0000; 1,0952] |
| Realineamiento a apertura modelada | 1 min (2/2) | 1 min (6/6) |
| Desde apertura hasta contacto, intervalo en min de posiciones resueltas | [4;5], n=1 | [2;3], [4;5], [15;16], [180;181], [218;219], n=5 |
| R neto | NotAvailable | NotAvailable |

Brackets son sesiones operativamente elegibles dentro de la simulación, y frecuencia usa todas las fechas registradas. Julio 3 es compartida y sigue incompleta al primer M1 faltante de las 11:59, con 156 minutos de observación antes del hueco. Sale de todos los denominadores de retorno y del drawdown cerrado. Para excursiones se incluyen sus observaciones hasta el hueco y se distinguen los límites soportados del posible rango terminal. El contacto confirmado aporta al límite inferior de la excursión correspondiente. El límite superior usa el rango de la vela terminal, sin inferir cuándo ocurrió el extremo. El drawdown no es una curva marcada a mercado. El Profit Factor de V2 carece de denominador de pérdidas y el R neto carece de costos aplicables. Octubre 12 y 29 siguen `Incomplete` en el corte original de 11:30.

Los primeros bloqueos antes de entrada se reparten así.

| Bloqueo | V2 | V3 |
|---|---:|---:|
| Reemplazo compatible sin definición en el brazo | 17 | 0 |
| Objetivo alcanzado antes de selección | 10 | 10 |
| Orden toma/trigger sin resolver | 8 | 8 |
| Primera toma opuesta | 2 | 2 |
| Primer trigger ambiguo | 3 | 6 |
| Eventos materiales al mismo corte | 1 | 3 |
| Pivote congelado atravesado sin reemplazo elegible | 0 | 5 |
| Contexto de trigger invalidado | 0 | 2 |
| Orden reemplazo/trigger sin resolver | 0 | 1 |

## Atribución de las pérdidas incrementales

Las horas son Bogotá. Los takes, anclas, SC/IFVG y M1 están fechados al cierre observable bajo el modelo. La apertura de cada ancla/trigger M5 está cinco minutos antes, y la del realineamiento M1 un minuto antes. El evaluador registra realineamiento y reserva en el mismo corte. La entrada posterior es modelada en la apertura, y se publica al cierre de su M1. Las horas de salida indican cierre de la vela de evidencia. Los informes no contienen relojes de descubrimiento real ni fills Bid/Ask. Las cuatro operaciones son BUY, con TP London High previamente fijado y sin FVG de continuación elegible antes del realineamiento. La clasificación `valid_strategy_loss` se aplica dentro del contrato OHLC a cada caso.

| Fecha | Contexto y secuencia hasta entrada | Entrada, bracket y salida |
|---|---|---|
| **29 jul.** | H4 1/1 alcista sin escenario calificado. London Low a las 08:50. Mínimos de ancla 27697,4 → 27602,3 → 27548,4 → 27516,7 → 27487,1 → 27419,6 → 27391,6 a las 09:45. Asia Low se añade a las 09:15. SC 10:05, pullback 27446,8–27485,3, realineamiento/reserva 10:17. | 10:18 a 27485,0, observable 10:19. SL 27432,5, pivote 09:55 abierto y confirmado 10:05; TP 27940,4, recompensa/riesgo 8,67. La M1 que termina 10:21 toca sólo SL, sin invalidación previa registrada después de entrada. MFE 19,1 puntos y MAE [52,5;57,5]. Pérdida −1 R. |
| **12 oct.** | Hueco H4 sin clasificar. Asia/London Low a las 08:35. Anclas 30735,1 → 30679,2 → 30667,7 → 30656,2 a las 09:30. SC 10:45, pullback 30739,7–30748,4, realineamiento/reserva 10:49. | 10:50 a 30748,5, observable 10:51. SL 30671,8, pivote 09:35 confirmado 09:45; TP 31012,7, recompensa/riesgo 3,44. M5 vuelve por debajo del nivel SC a las 11:25. Continuidad M1 hasta el primer SL, vela 13:50–13:51, después del corte de entradas. MFE 29,7 y MAE [76,7;81,9]. Pérdida −1 R. |
| **16 oct.** | H4 con pivotes insuficientes. London Low a las 08:35, Asia Low se añade a las 08:40. Anclas 29789,4 → 29698,8 → 29680,7 → 29631,3 → 29629,2 → 29614,3 a las 09:15. SC 09:35, pullback 29736,9–29748,7, realineamiento/reserva 09:48. | 09:49 a 29763,8, observable 09:50. SL 29623,3, pivote 09:25 confirmado 09:35; TP 30027,0, recompensa/riesgo 1,87. M5 vuelve por debajo del nivel SC a las 09:55. La M1 10:04–10:05 toca sólo SL. MFE 7,1 y MAE [140,5;143,4]. Pérdida −1 R. |
| **29 oct.** | H4 con pivotes insuficientes. Asia/London Low a las 08:35. Ancla 29300,7 → 29275,4 a las 08:40. IFVG 09:05, zona de origen 29346,2–29478,6. Pullback 29378,8–29406,7, realineamiento/reserva 09:15. | 09:16 a 29408,9, observable 09:17. SL 29310,2, pivote 08:50 confirmado 09:00; TP 29602,4, recompensa/riesgo 1,96. Invalidación de contexto a las 09:50 después de entrada, que no cambia el contrato de salida. M1 12:54–12:55 toca sólo SL. MFE 135,0 y MAE [98,7;99,9]. Pérdida −1 R. |

El arnés existente verificó anclas y primeros contactos de octubre directamente contra velas fuente. La reconstrucción emparejada comprobó aperturas M1, disponibilidad modelada y excursiones contra las velas de julio y octubre. No se observó una violación de bracket en los cuatro casos. La hipótesis de ejecución real sigue abierta sin ticks ejecutables y costos.

## Comparación y siguiente investigación

Las dos entradas compartidas son julio 3 y octubre 21, con idénticos tiempos, dirección, SL y TP. No hubo entradas exclusivas de V2. V3 revisó 55 veces el ancla en 17 sesiones anteriormente bloqueadas. De esas 17, 11 confirmaron en M5, 9 realinearon en M1 y 4 entraron. Los cuatro SL incrementales se asocian a esta diferencia de elegibilidad, en una muestra de cuatro operaciones. Los tiempos de toma a entrada de las cuatro fueron 41–135 min y del ancla final a M5 fueron 20–75 min. Octubre 21 llega en 13 min desde toma y 5 min desde ancla. Julio 3, compartida e incompleta, tarda 48 y 40 min. Las distribuciones se solapan y las 17 sesiones que necesitaron reemplazo incluyen 13 sin entrada. El desplazamiento también se solapa con el de sesiones sin entrada.

El retardo de ejecución tras realineamiento es idéntico en 6/6. Tres pérdidas avanzaron sólo 2,7–11,2% hasta TP, pero octubre 29 avanzó 69,8% y 1,37 R antes de perder. H4 era alcista el 29 de julio e insuficiente en las otras tres, por lo que el desacuerdo direccional sistemático carece de respaldo. El TP ganador también carecía de continuación FVG y tuvo menor recompensa/riesgo que las cuatro pérdidas. La evidencia contradice las explicaciones únicas basadas en retardo posterior a realineamiento, FVG ausente, recompensa inicial baja o ausencia total de avance. Tampoco demuestra ventaja de V2.

Orden para investigar según respaldo, aislamiento, tamaño y costo de implementación. Primero, el tiempo desde el ancla final hasta M5 se mide en las 11 confirmaciones de los 17 casos, incluidas fechas sin entrada, y se puede analizar sin añadir una regla. El contexto H4 ofrece poco respaldo en 32/43 por huecos o pivotes insuficientes. Una nueva compuerta FVG puede afectar tanto pérdidas como el control ganador y ya tiene un comparador independiente. Alterar SL/TP o break-even introduce geometría o gestión y confunde el contraste. Modelar ejecución y costos es imprescindible para NetR, sujeto a evidencia adicional y no atribuye por sí solo el deterioro incremental OHLC.

**Próxima feature única**. Diagnóstico emparejado, predeclarado y sin umbrales del tiempo entre ancla final y confirmación M5 para todos los casos de extensión en agosto, reutilizando la comparación V2/V3, los mismos evaluadores y salida y el formato de cohortes emparejadas. Congelar la metodología antes de ver resultados de Lifecycle, contar bloqueos y casos sin entrada, y conservar el resultado si contradice julio/octubre. Agosto es Development expuesto, de modo que el experimento sólo permite comprobar sensibilidad descriptiva.

## Expansión y validación independiente

Julio y octubre son baseline y evidencia exploratoria. Agosto, ya expuesto en otros estudios, es el siguiente lote de Development para diagnóstico o diseño candidato posterior. Junio es documental, con fechas expuestas y protegidas. Los registros de noviembre/diciembre incluyen prefijos técnicos y particiones protegidas. Los rangos de 2025, mayo y noviembre propuestos en el inventario carecen de verificación de profundidad, continuidad, exposición o autorización para este uso. Mantener fuera los rangos protegidos y sus cruces de calentamiento. No hay un paquete histórico sellado, autorizado y demostrablemente no expuesto para holdout de este par.

Reutilizar el colector de solo lectura y el preregistro P-VAL-01 pendiente, del 4 de enero al 31 de diciembre de 2027, 260 fechas nominales, SHA-256 `5ecc81b8f9ea7637452e64088a6124381e2b9632bce7819e00dacbea57c5934c`. Separar cronológicamente explicaciones exploratorias, congelación de candidatos y acceso al holdout. Requiere aprobación explícita, custodio independiente, integridad y trazabilidad de fuente, cuadrícula y cobertura temporal, censo de fechas sin sustitución y vinculación revisada al consumidor de validación existente. La reproducción independiente recibe los mismos prefijos y política congelada. Mantener la separación entre evaluación as-of y diagnósticos de resultados. El flujo canónico conserva CandleSeries, replay sincronizado, StrategyReplayContext.AsOfUtc, IReplayRuleEvaluator, observaciones, resultados y diagnósticos canónicos. [Inventario histórico](nasdaq-independent-historical-dataset-qualification-v1.md) · [Protocolo V2](nasdaq-quantitative-validation-protocol-v2.md)
