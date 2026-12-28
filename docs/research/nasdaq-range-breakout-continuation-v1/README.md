# Nasdaq · Continuación de ruptura de Londres V1

**Decisión del 28/12/2026. Archivar C.** La ruptura resulta frecuente, pero solo 24 de las 66 fechas confirmadas permiten una apertura. Sus 23 operaciones resueltas pierden en conjunto 2,2515 R brutos. Las 18 fechas con apertura en C y sin apertura en Standard también tienen saldo conocido negativo. La vía no respalda Integrated V6 ni Demo 1.1.

## 1. Qué se evaluó

El [protocolo 1.0.0](protocol.md) de `EXP-NQ-RANGE-BREAKOUT-CONTINUATION-V1` se fijó antes de observar la economía de C sobre `04a9c0da92f013cd1236bdfab07af52828a259f1`. SHA-256 UTF-8 LF `6ad18983c0a77122fbb7446faf2df1947c7a02327fcc23449cfc62bd39481221`. Es una hipótesis MoneyWay candidate aislada según ADR 0027–0030. Las fuentes académicas y la distinción respecto al ORB de apertura se documentan en el protocolo. La investigación no asigna validación humana ni modifica la interpretación de Wickfill.

Se comparan los mismos cinco paquetes de US100 de OANDA Demo, 75 sesiones Development con la extensión parcial de septiembre. Reloj UTC+3 condicional, disponibilidad modelada al cierre, horas operativas en Bogotá. Los datos de preparación y admisión se separan del horizonte de gestión, idéntico por fecha en A, B y C. Los cortes de salida finalizan a las 21:00 UTC salvo el 03/07 y 07/09 a las 16:59 UTC. Las tablas y trazas conservan horas UTC.

- **A** conserva [Standard V5 TP-B](../nasdaq-integrated-v5-causal-lifecycle-v1.md). Se toma FirstRealignment de su línea de tiempo en la ventana auditada como hito documental. Un hito puede carecer de geometría o reserva.
- **B** queda archivado como [control negativo de alta frecuencia](../nasdaq-liquidity-sweep-rejection-baseline-v1/README.md). Su hito es el retorno M5 no ambiguo. A y B se leen de registros publicados y sellados, sin recalcular sus estrategias.
- **C** observa el primer cierre M5 exterior de [08:30,11:00) con nuevo cruce estricto M1 de ese lado dentro de la propia vela. Arriba propone BUY y abajo SELL. Un cruce previo sin cierre exterior no reserva. El primer cierre válido agota la búsqueda. No se requiere retest. Se comprueba el prefijo al minuto anterior y al cierre. El cálculo de C nunca recibe operaciones ni resultados de A o B.
- Fijar al confirmar la mecha del último HL/LH M5 activo y el objetivo D de sesión con respaldo H1/H4. Esta aplicación de un objetivo contextual como salida es experimental. Se preservan la espera de un minuto, el precio de apertura observado al cierre de su M1, la reserva única y el veto de reentrada. La protección es geométrica y carece de verificación de ejecución por broker.

## 2. Disponibilidad y bloqueos

| Etapa C | Fechas | Por 20 sesiones |
|---|---:|---:|
| Población | 75 | 20,00 |
| Cruce M1 demostrado de Londres | 67 | 17,87 |
| Cierre de ruptura M5 | 66 | 17,60 |
| Con SL estructural válido | 61 | 16,27 |
| Con SL y TP, reservadas | 25 | 6,67 |
| Apertura modelada | 24 | 6,40 |
| Resultado resuelto | 23 | 6,13 |

Ocho fechas no tienen cruce demostrado. El 15/09 hubo cruce sin cierre M5 exterior admisible. De las 66 confirmaciones, 31 fueron por el alto y 35 por el bajo. En 18 hubo exceso preoperativo por el mismo lado y el nuevo cruce quedó demostrado dentro de la ventana. En seis la última M1 demostró el cruce al mismo cierre que la M5. No hubo conflicto bilateral terminal.

**El principal límite de frecuencia es el objetivo.** Cinco rupturas perdieron todas las referencias de protección previas. Entre las 61 con SL, 34 carecían de nivel favorable elegible y dos quedaron vetadas por contacto operativo. Las otras 25 reservaron. El 13/07 se consumió el objetivo antes de la apertura y se canceló sin pérdida imputada. Las 24 aperturas usaron el alto de Asia en diez BUY y el bajo de Asia en catorce SELL. El respaldo H1/H4 no produjo ninguna selección. Su ausencia no acredita que jamás hubiera otra referencia visual.

Se observaron 29 rupturas con TP al comprobar este requisito por separado. Cuatro carecían de SL. En cinco reservas el pivote de protección fue extremo simultáneo alto y bajo. SL-A clasifica la relación por el lado protector y su predecesor y conserva la marca dual. No se asignó orden entre los extremos de esa vela.

## 3. Economía bruta y riesgo

| Métrica | A · Standard | B · Rechazo | C · Continuación |
|---|---:|---:|---:|
| Fechas con hito documental | 22 | 59 | 66 |
| Aperturas | 9 | 54 | 24 |
| Aperturas por 20 sesiones | 2,40 | 14,40 | 6,40 |
| Media por mes representado | 2,25 | 13,50 | 6,00 |
| Ganadas / perdidas / incompletas | 6/2/1 | 12/34/8 | 14/9/1 |
| Acierto entre resueltas | 75,00 % | 26,09 % | 60,87 % |
| R conocido | +6,6982 | −16,0782 | −2,2515 |
| Expectativa por resuelta en R | +0,8373 | −0,3495 | −0,0979 |
| Ganancia / pérdida media en R | +1,4497 / −1 | +1,4935 / −1 | +0,4820 / −1 |
| Profit Factor | 4,3491 | 0,5271 | 0,7498 |
| Drawdown máximo en R | 1,0000 | 17,0597 | 4,7396 |
| R sin mejor ganadora | +3,0016 | −18,5392 | −3,1732 |
| MFE media en R, límites | 1,1975–1,3693 | 1,3020–1,3481 | 0,4287–0,4693 |
| MAE media en R, límites | 0,4730–0,4844 | 0,7669–1,1205 | 0,5462–0,5971 |
| Meses positivos / negativos por saldo conocido | 2/2 | 0/4 | 1/3 |
| Expectativa neta | N/D | N/D | N/D |

C obtuvo +6,7485 R en 14 ganadoras y −9 R en nueve pérdidas. Con esas medias necesitaría un acierto bruto de 67,47 % para equilibrar ganancias y pérdidas. La mejor ganadora fue +0,9217 R el 28/10. La geometría efectiva de las 24 aperturas presenta una mediana de 0,6560 R hasta TP, con 20 objetivos por debajo de 1 R. La distancia al SL oscila entre 61,6 y 234,3 puntos y su mediana es 113,75. Son mediciones descriptivas, sin filtro de ratio.

El 09/10 C seguía abierta al corte. Su objetivo original estaba a 130,5 puntos frente a 131,1 de riesgo. La magnitud de esa recompensa nominal (0,9954 R) es inferior al déficit conocido. El resultado sigue N/D. No se extendió el horizonte. Los incompletos se excluyen de la expectativa, del PF y de los cierres del drawdown. La caída mide la curva de cierres conocidos, sin valorar riesgo intraposición. MFE y MAE incluyen las aperturas incompletas observadas al corte. El límite inferior incorpora cualquier precio de salida conocido y el superior contempla todo el rango terminal, sin resolver el orden intrabar. Costes, spread y deslizamiento históricos no están acreditados.

| Mes 2026 | Fechas | A aperturas / R | B aperturas / R | C aperturas / R | C G/P/ND |
|---|---:|---:|---:|---:|---:|
| Julio | 21 | 1 / −1,0000 | 14 / −2,6417 | 7 / −0,1314 | 5/2/0 |
| Agosto | 21 | 4 / +1,9008 | 16 / −5,3768 | 7 / −2,3021 | 3/4/0 |
| Septiembre parcial | 11 | 1 / −1,0000 | 6 / −4,0000 | 3 / −0,2462 | 2/1/0 |
| Octubre | 22 | 3 / +6,7974 | 18 / −4,0597 | 7 / +0,4282 | 4/2/1 |

Todas las sumas son brutas conocidas. Octubre, el único mes favorable de C, sigue incompleto. A concentra más que todo su saldo positivo en octubre. Su muestra de ocho resultados conocidos no acredita viabilidad independiente.

## 4. Uniones por fecha y aportación marginal

| Conjunto exacto | Hitos documentales | Fechas con apertura |
|---|---:|---:|
| Solo A | 0 | 1 |
| Solo B | 1 | 36 |
| Solo C | 5 | 7 |
| A y B | 0 | 2 |
| A y C | 3 | 1 |
| B y C | 39 | 11 |
| A, B y C | 19 | 5 |
| Ninguno | 8 | 12 |

C registra 44 fechas con hito fuera de las 22 de A. A y C comparten seis fechas de apertura. C abre antes en cinco y en esas cinco el sentido es opuesto. Sumar ambas trayectorias incumpliría la reserva única. El saldo C en las seis es −1,0941 R. En las **18 aperturas de C fuera de A** hay 11 ganadoras, seis pérdidas y una incompleta, con −1,1574 R conocidos. Al sustituir A por C se ganan 15 aperturas netas sobre 75 fechas, +4 por cada 20 y +3,75 por mes representado.

Las siete aperturas exclusivas de C frente a ambos controles suman +1,9979 R conocidos en seis resueltas y una incompleta. La ausencia de aperturas posteriores de los otros brazos solo se sabe al final de la fecha. Usar esa exclusividad al decidir introduciría información futura.

A y C cubren 27 fechas con al menos una apertura, equivalentes a 7,20 por 20. Los tres brazos cubren 67 fechas con algún hito y 63 con alguna apertura, equivalentes a 17,87 y 16,80 por 20. Son uniones de inventarios. Incluso contando el control negativo, la cobertura de aperturas queda por debajo de la referencia de 20. No se simuló un selector conjunto ni se atribuyó R a estas uniones.

## 5. Contexto disponible al cierre

| Observación | 66 rupturas | 24 aperturas |
|---|---:|---:|
| H4 favorable / contrario | 16 / 9 | 2 / 6 |
| H4 indeterminado / conflicto / alternativa opuesta | 17 / 7 / 3 | 7 / 3 / 2 |
| H4 sin cobertura | 14 | 4 |
| Última relación del lado protector M5 HL / LH | 13 / 16 | 5 / 8 |
| Última relación del lado protector M5 LL / HH | 18 / 19 | 5 / 6 |
| FVG direccional formado al cierre | 25 | 11 |
| Algún cuerpo contrario M1 posterior al cruce | 43 | 19 |
| Mediana de amplitud de Londres en puntos | 193,15 | 168,45 |
| Mediana de amplitud de la M5 de ruptura en puntos | 93,25 | 67,20 |

Las últimas relaciones M5 describen el pivote más reciente por el lado analizado. Un HL/LH anterior puede conservar vigencia aunque el último pivote tenga otra relación. Los cuerpos contrarios solo describen el retroceso observable entre cruce y cierre. Las amplitudes aproximan variación disponible, sin estimar volatilidad futura. El diagnóstico H4 se calculó en dirección de continuación incluso si la hipótesis de reversión apuntaba al sentido opuesto. Ninguno de estos atributos se utilizó como filtro.

## 6. Viabilidad y cierre

- **Standard** conserva un resultado Development favorable sobre muy pocas operaciones y una frecuencia de 2,4 por 20. Sigue como comparador congelado.
- **Rechazo** permanece archivado como control negativo. Aporta cobertura, con pérdidas conocidas en los cuatro meses.
- **Continuación** queda archivada con este contrato. El volumen de rupturas no se convierte en suficiente frecuencia protegida y las ganadoras realizadas no compensan las pérdidas. Queda cerrada la optimización de las tres familias sobre estas 75 fechas.

**Única acción recomendada.** Someter a aprobación un protocolo de descubrimiento sobre una población Development nueva y separada, con hipótesis, costes, límite de comparaciones y criterios conjuntos de frecuencia, riesgo y expectativa fijados antes de ver resultados. Conservar intacta la reserva independiente. No se adquieren datos ni se ejecuta otra búsqueda.

| Indicador | Resultado |
|---|---|
| ContinuationContractDefined | true · experimental 1.0.0 |
| IndependentOpportunityPathImplemented | true · investigación aislada |
| MonthlyFrequencyImpact | de 2,25 a 6,00 aperturas por mes representado, +4 por 20 frente a A |
| GrossEconomicExpectation | −0,09789125 R por resuelta |
| NetEconomicExpectation | N/D |
| StructuralProtectionPreserved | true · 24/24 aperturas con HL/LH identificado |
| IntegratedV6CandidateSupported | false |
| IndependentHoldoutPreserved | true |
| DemoPromotionAuthorized | false |

## 7. Reproducción y trazabilidad

- [Motor de investigación](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqRangeBreakout.cs), [pruebas unitarias](../../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqRangeBreakoutTests.cs) y [prueba histórica](../../../tests/integration/MoneyWay.IntegrationTests/NasdaqRangeBreakoutDevelopmentTests.cs). Con la solución restaurada y compilada en serie, ejecutar el filtro `FullyQualifiedName~NasdaqRangeBreakoutTests` en MoneyWay.Application.UnitTests y después `FullyQualifiedName~RangeBreakoutDevelopment` en MoneyWay.IntegrationTests con `MONEYWAY_BINDING_DEVELOPMENT_ROOT` apuntando a la raíz de los paquetes autorizados. Usar `MONEYWAY_BREAKOUT_EXPORT=1` solo para la creación inicial del registro si falta. En reproducción normal se compara contra el archivo publicado.
- [Registro C](development.ndjson) SHA-256 UTF-8 LF `193a959065690d9de8823584f6e84e5d6be3394abc9dc11588855b2537a89bd2`. Incluye fecha, corte, fuente, huella, identidad de rango, cruce, contexto, protección, objetivo, reserva y resultado. El campo heredado realignmentId contiene la identidad de la ruptura. No presupone realineación M1.
- [Resumen reproducible](../../../tools/research/summarize_range_breakout.py) mediante `python -B tools/research/summarize_range_breakout.py`. El modo `--export` solo crea archivos ausentes. Verifica controles, coincidencia de fecha, huellas de paquetes, horizonte y trazas, además de reconstruir [75 fechas](daily.tsv), [87 registros de apertura entre los tres brazos](trades.tsv) y [métricas](metrics.tsv). Las 87 filas representan recorridos separados sobre fechas compartidas. Los códigos de opportunities y opens representan pertenencia exacta a los brazos. Un guion indica ausencia y ND conserva los datos sin resultado. [Huellas de documentos y registros](SHA256SUMS) normalizadas a LF.
- Restauración en serie y compilación sin errores ni advertencias. Siete pruebas unitarias focalizadas aprobadas. Dos ejecuciones de la prueba histórica, exportación y reproducción idéntica. Un segundo cálculo sobre las velas fuente verificó las 75 fechas, incluyendo el primer cierre elegible, tiempos y precios, predecesores, vigencia de protección, disponibilidad de objetivos, cancelación y primeros contactos de salida.
- Regresión de `MoneyWay.sln` en serie, sin exportación ni raíz optativa de históricos. 5.195 aprobadas (228 Domain, 3.674 Application, 1.248 Integration y 45 Backtesting), 62 omitidas en Integration y cero fallos. El replay optativo se comprobó por separado. Mínimos muestreados en 52 lecturas intermedias y al inicio de la regresión, 18,701 GiB de disco libre, 4,479 GiB de RAM disponible y 10,925 GiB de margen de compromiso.
