# Nasdaq US100 · Barrido de Londres y rechazo M5 · Baseline económica V1

**B incrementa la frecuencia a 14,4 aperturas por 20 sesiones y pierde 16,0782 R brutos conocidos.** La expectativa de las 46 operaciones resueltas es −0,3495 R. Las ocho abiertas al final de su horizonte carecen de resultado. Ninguno de los cuatro meses aporta un saldo conocido positivo. La evidencia de Development desaconseja promover esta vía a Integrated V6 o Demo 1.1.

## Pregunta y alcance

¿Es suficiente el retorno al interior de la liquidez barrida para originar una entrada protegida con ventaja? Se fijó el [protocolo](protocol.md) en el checkpoint `83f46bb6a6d8d91a7e48766e6ec15ae8cc832202` antes de observar los resultados de B. Su SHA-256 UTF-8 LF es `2d68fa832bb25600caac7a931f951485227cb2f136eb8bebd0d928ef4a52a2b2`. Experimento aislado de MoneyWay bajo ADR 0027–0029, con estado candidate. [ADR 0026](../../decisions/0026-define-nasdaq-wickfill-scenario-2-applicability.md) conserva el contrato contextual y humano de Scenario 2 SELL.

La [investigación direccional C](../nasdaq-directional-models-v1.md) buscó el retorno al interior en el cierre de un trigger ya establecido. Los inventarios [de cruce](../nasdaq-observable-liquidity-crossing-v1.md) y [WF2](../nasdaq-wickfill-scenario-2-sell-v1/README.md) describen disponibilidad. La auditoría mensual `nasdaq-v1-1-monthly-economic-viability-v1/informe.md` situó el control A en nueve aperturas de Development y encontró 58 fechas con cruce de Londres sin apertura A. Se conserva la población completa, sin seleccionar las 58. El benchmark nuevo cambia el disparador, la entrada y la geometría como un recorrido completo. La comparación A/B por sí sola no identifica un efecto causal de retirar confirmaciones.

**Población.** Las mismas 75 sesiones Development (64 originales y 11 adicionales) y cinco paquetes con huella fijada. Apertura desde 08:30, fin de admisión exclusivo 11:00 Bogotá, reloj UTC+3 condicional, disponibilidad modelada al cierre. El horizonte de salida de cada fecha coincide con V5. Son 73 hasta las 21:00 UTC y dos hasta las 16:59 UTC. El 03/07 es una de estas dos y conserva una posición incompleta en B. No hay cierre forzado a las 11:00. Ningún acceso a nuevas fuentes, P1, Validation, HeldOut o holdout independiente.

### Qué quedó fijado

- **A** conserva [Integrated V5](../nasdaq-integrated-v5-causal-lifecycle-v1.md), ventana auditada, Session-B, SC-B1, P1T1, TP-B. Se leen resultados publicados.
- **B** identifica el primer cruce M1 estricto demostrado de Londres. LH origina SELL y LL BUY. Mantiene la misma identidad hasta el primer cierre M5 estrictamente posterior de vuelta al interior. El nivel opuesto puede invalidar la espera. Una toma simultánea no recibe precedencia artificial. El objetivo de sesión B se elige una vez en el cruce con su historial de consumo. Esta política de objetivo de sesión es distinta de la salida local TP-B de A.
- La protección de B se fija en el propio extremo de las M1 cerradas del barrido hasta el rechazo. Es una barrera experimental de contacto simétrica sin buffer, con identidades y disponibilidad explícitas. No se generaliza el SL de WF2, ni se exige un pivote M5 de Standard. Se mantiene la entrada diferida un minuto y la ejecución por OHLC del motor histórico. La observabilidad del precio de apertura llega al cierre de su M1. Los contactos de SL o TP en la espera cancelan. Sin re-entry ni rescate de operaciones invalidadas.
- **C** anota la evidencia publicada de Standard para el mismo cruce solo si estaba disponible al rechazo, incluido ese cierre. Se enlaza una vez congelado B. No modifica decisiones. Las marcas reflejan la ruta documentada y su cobertura, sin inferir que una estructura ausente del registro no haya sucedido en el mercado.

## 1. De la oportunidad a la apertura

| Etapa de B | Fechas | Por 20 sesiones |
|---|---:|---:|
| Inventario | 75 | 20,00 |
| Cruce demostrado de Londres | 67 | 17,87 |
| Retorno M5 sin colisión, con extremo de protección | 59 | 15,73 |
| Objetivo y geometría válidos, reserva | 58 | 15,47 |
| Apertura modelada | 54 | 14,40 |
| Resultado resuelto | 46 | 12,27 |

Ocho fechas carecen de cruce demostrado, siete de retorno posterior y una presenta colisión al retorno. El 06/07 el primer cruce LL se conoce a las 08:31 y el cruce opuesto coincide con el retorno a las 08:35. Se abstiene. El 14/08 existe retorno a las 08:40, pero el inventario de las 08:38 no ofrece objetivo. En 15/07, 29/07, 02/10 y 09/10 el precio alcanza el stop durante el minuto de espera. Estas cuatro reservas no son pérdidas. El 21/07, 23/07, 12/08, 13/08 y 13/10 hubo incertidumbre de orden antes del primer cruce demostrado. Se conserva la marca de incertidumbre y solo el cruce demostrado puede originar el escenario. Ninguna salida modelada presenta doble contacto irresoluble.

En las 58 fechas con cruce sin apertura A, B reserva 50 y abre 47. Las otras once quedan como seis sin retorno, una colisión, una sin objetivo y tres cancelaciones en espera. El incremento **neto** al sustituir A por B es de 45 aperturas. En 19 fechas ninguna vía abre.

## 2. Economía bruta comparada

| Medida | A · V5 TP-B | B · Rechazo |
|---|---:|---:|
| Aperturas / sesiones | 9 / 75 | 54 / 75 |
| Porcentaje de fechas | 12 % | 72 % |
| Aperturas por 20 sesiones | 2,40 | 14,40 |
| Media por mes representado | 2,25 | 13,50 |
| Ganadoras / perdedoras / incompletas | 6 / 2 / 1 | 12 / 34 / 8 |
| R bruto conocido | +6,6982 | −16,0782 |
| R conocido / fechas del inventario | +0,0893 | −0,2144 |
| Expectativa por resuelta | +0,8373 | −0,3495 |
| Ganancia / pérdida media | +1,4497 / −1 | +1,4935 / −1 |
| Profit Factor | 4,3491 | 0,5271 |
| Drawdown máximo en R | 1,0000 | 17,0597 |
| R sin la mejor ganadora | +3,0016 | −18,5392 |
| Mejor ganadora sobre ganancias | 42,50 % | 13,73 % |
| MFE media en R, límites | 1,1975–1,3693 | 1,3020–1,3481 |
| MAE media en R, límites | 0,4730–0,4844 | 0,7669–1,1205 |
| Expectativa neta | N/D | N/D |

**Lectura.** Las 12 ganancias de B suman +17,9218 R y sus 34 pérdidas −34 R. En las resueltas, el acierto es 26,09 %. Con esas medias realizadas, el punto de equilibrio bruto descriptivo sería 40,10 %. Las operaciones BUY aportan −12,6197 R en 33 aperturas (seis incompletas) y las SELL −3,4585 R en 21 (dos incompletas). Se conservan ambos lados. El drawdown corresponde a cierres conocidos ordenados por fecha. No mide la exposición intraposición ni completa el saldo de las fechas inconclusas. El coste histórico de ejecución no está acreditado y los precios son referencias modeladas.

Las excursiones incluyen todas las aperturas hasta el primer desenlace o último corte disponible. El límite inferior incorpora el precio de salida conocido y el superior incluye el rango de la vela terminal. Se evita asignar orden intrabar. En las 34 pérdidas de B la mediana de MFE incluso usando el límite superior es 0,4580 R. La mediana de tiempo desde apertura hasta evidencia del stop es 16,5 minutos. Las ocho incompletas presentan mediana de MFE observada 1,8005 R. Un recorrido favorable no es beneficio realizado. El riesgo inicial de B oscila entre 3,9 y 289,2 puntos. Sin una política de tamaño y costes demostrados, esa dispersión impide traducir R a rentabilidad monetaria.

| Mes 2026 | Fechas | A aperturas | A R conocido | B aperturas | B G/P/ND | B R conocido |
|---|---:|---:|---:|---:|---:|---:|
| Julio | 21 | 1 | −1,0000 | 14 | 5/8/1 | −2,6417 |
| Agosto | 21 | 4 | +1,9008 | 16 | 3/9/4 | −5,3768 |
| Septiembre parcial | 11 | 1 | −1,0000 | 6 | 0/4/2 | −4,0000 |
| Octubre | 22 | 3 | +6,7974 | 18 | 4/13/1 | −4,0597 |

Los cuatro saldos B son parciales. A mantiene una incompleta en agosto. Octubre por sí solo supera el bruto conocido conjunto de A. La muestra está expuesta y los meses tienen distinta cobertura. No extrapolar estas medias como rentabilidad futura.

## 3. Exclusividad y solapamiento

| Aperturas por fecha | Fechas | A R conocido | B R conocido |
|---|---:|---:|---:|
| Solo A | 2 | +1,6610 | N/D |
| Solo B | 47 | N/D | −10,0782 |
| Ambas | 7 | +5,0372 | −6,0000 |

Las 47 exclusivas B contienen 12 ganadoras, 28 pérdidas y siete incompletas. En las siete comunes hay una incompleta por brazo, en días distintos. Cinco comparten identidad de cruce y seis dirección. En cinco el stop B ya era observable antes de abrir A. Cuatro de estas cinco comparten cruce. El 21/10 los sentidos difieren. Se preservan las trayectorias completas y no se construye un resultado combinado. Restar los brutos conocidos da −22,7764 R, una diferencia descriptiva entre controles con distinta cobertura de resultados.

En cinco de las siete fechas se conocen las dos salidas. Para esas cinco A suma +1,3405 R y B −5 R. Solo tres de las cinco tienen además el mismo cruce, con +0,2453 R en A y −3 R en B. Se conservan el 25/08 y el 07/10 como comparaciones económicas N/D. La coincidencia de fecha o de cruce no iguala la decisión de entrada, protección y salida.

## 4. Qué muestran las confirmaciones adicionales

Anotaciones a la hora del rechazo, limitadas a las 54 aperturas. Columnas G/P/ND y E por operación resuelta. Cada agrupación se lee por separado. Los seis casos con SC e IFVG documentados al corte están incluidos en ambas filas y se cuentan una sola vez en la unión.

| Evidencia disponible al corte B | Aperturas | G/P/ND | R conocido | E bruta |
|---|---:|---:|---:|---:|
| H4 favorable en el cruce | 7 | 1/6/0 | −5,3469 | −0,7638 |
| SC documentado | 8 | 1/4/3 | −2,9529 | −0,5906 |
| IFVG documentado | 9 | 2/5/2 | −3,2238 | −0,4605 |
| SC o IFVG | 11 | 2/5/4 | −3,2238 | −0,4605 |
| Sin constancia de SC ni de IFVG | 43 | 10/29/4 | −12,8544 | −0,3296 |
| FVG de continuación documentado | 0 | — | N/D | N/D |
| Primera realineación M1 documentada | 3 | 1/0/2 | +0,7291 | +0,7291 |

Tanto el grupo con H4 favorable como el grupo con SC o IFVG pierden en las operaciones resueltas. H4 carece de cobertura en 11 aperturas. El grupo H4 OppositeAlternative tiene solo una ganadora y una incompleta. La fila de realineación depende de un único desenlace conocido. La continuación carece de contraste. Esas asociaciones no demuestran que las confirmaciones perjudiquen, ni que añadirlas hubiera salvado las entradas. A opera más tarde en seis de las siete fechas compartidas y cambia geometría. Se mantiene cerrada la optimización de Standard.

## 5. Decisión

B aporta frecuencia demostrada, con una brecha de 5,60 aperturas por 20 sesiones frente a la referencia de negocio. Incluso la disponibilidad de cruces en esta muestra se limita a 67/75. El aumento de actividad deteriora el saldo conocido, la expectativa y el drawdown. No se acredita ventaja bruta del retorno mínimo, rentabilidad independiente ni expectativa neta positiva.

**Única acción recomendada.** Archivar B como control negativo de alta frecuencia y excluirlo de la ruta de integración de Demo 1.1. Conservar la traza para exigir a cualquier propuesta futura una mejora conjunta de cobertura, economía y riesgo. Sin nueva búsqueda de parámetros.

## 6. Reproducción y validación

- [Motor aislado](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqSweepRejection.cs), [pruebas unitarias](../../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqSweepRejectionTests.cs) y [replay de integración](../../../tests/integration/MoneyWay.IntegrationTests/NasdaqSweepRejectionDevelopmentTests.cs). El cursor construye StrategyReplayContext con marcos cerrados. Las decisiones se reconstruyen también al cierre de retorno y un minuto antes. La gestión usa solo M1 cerradas al horizonte y se detiene en el primer evento.
- Con la solución restaurada y compilada, ejecutar en secuencia los filtros `FullyQualifiedName~NasdaqSweepRejectionTests` en MoneyWay.Application.UnitTests y `FullyQualifiedName~SweepRejectionDevelopment` en MoneyWay.IntegrationTests. Solo el segundo requiere MONEYWAY_BINDING_DEVELOPMENT_ROOT apuntando a la raíz de los paquetes ya autorizados. La exportación inicial usa MONEYWAY_SWEEP_EXPORT=1 solo cuando falta el registro. Las ejecuciones normales verifican la igualdad del registro publicado.
- [75 trazas](development.ndjson) con horas UTC, identidad de paquete, corte, referencia, precio, SL, TP y resultado. SHA-256 UTF-8 LF `73f345c3b77c5d31d5d777186a6b170cf6128f7e947cb935c5329da0d1098188`. El nombre heredado realignmentId del motor de simulación contiene la clave del barrido B. No implica realineación M1.
- `python -B tools/research/summarize_sweep_rejection.py` verifica contra los registros congelados [fechas](daily.tsv), [operaciones](trades.tsv), [métricas](metrics.tsv), [atributos](context.tsv) y [solapamientos](overlap.tsv). El argumento opcional `--export` crea tablas ausentes sin sobrescribir. En context, dates cuenta retornos del grupo y per20 normaliza dentro de ese subconjunto, sin constituir una tasa poblacional. ND conserva ausencia de resultado o evidencia.

- Validación del 27/12/2026 en serie. Restauración y compilación de la solución sin errores. Seis pruebas unitarias focalizadas aprobadas. Dos ejecuciones de la prueba histórica de Development, exportación y reproducción idéntica. El contraste adicional con las velas originales verificó los precios, horas, extremos, objetivos y primeros contactos de salida. No se suman estas ejecuciones a la regresión.
- Regresión de `MoneyWay.sln` sin variables de exportación ni de acceso histórico optativo, con un único nodo y una colección a la vez. Al perderse la salida final de la primera ejecución se repitió en serie con `DOTNET_GCConserveMemory=6`. Resultado verificable de la repetición, 5.188 aprobadas (228 Domain, 3.667 Application, 1.248 Integration y 45 Backtesting), 61 omitidas en Integration y cero fallos. Se muestrearon mínimos de 18,308 GiB de disco libre, 4,679 GiB de RAM disponible y 10,992 GiB de margen de compromiso.
- [Huellas](SHA256SUMS) sobre bytes UTF-8 con finales de línea LF para los documentos, las cinco tablas y el registro. El control publicado y las referencias de Londres se verifican por separado en el [resumen reproducible](../../../tools/research/summarize_sweep_rejection.py).

## 7. Estado del experimento

| Indicador | Resultado |
|---|---|
| BaselineContractDefined | true · protocolo 1.0.0 |
| IndependentOpportunityPathImplemented | true · investigación aislada |
| ObservedOpportunityFrequency | 59/75 · 78,67 % · 15,73 por 20 |
| ExecutableOperationFrequency | 54/75 · 72 % · 14,40 por 20, modeladas |
| MonthlyFrequencyImpact | de 2,25 a 13,50 por mes representado (+11,25) · +12 por 20 sesiones |
| GrossEconomicExpectation | −0,34952615 R por resuelta |
| NetEconomicExpectation | N/D · costes sin acreditar |
| StructuralProtectionPreserved | true · extremo del barrido experimental en 54/54 |
| IntegratedV6CandidateSupported | false |
| IndependentHoldoutPreserved | true |
| DemoPromotionAuthorized | false |
