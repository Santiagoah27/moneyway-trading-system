# Nasdaq · Transferencia temporal de Ridge V1

**29/12/2026 · Development expuesto · CoverageBlocked.** Se observaron +13,840 pb bilaterales por sesión conocida en 66 de 73 aperturas. Octubre aporta el 55,49 % del saldo. Las 38 exposiciones y el carácter discontinuo de la muestra limitan la conclusión a estas fechas. Se mantiene la prueba virtual separada. Sin autorización operativa ni confirmación independiente.

## Alcance y custodia

Santiago autorizó la adquisición histórica reciente y la evaluación descriptiva del último ajuste en «Ridge V1 Recent Historical Acquisition & Evaluation». Base `e5538b40c722fd055f65a0ecc9b92e4a9651e1c4`. El [contrato](../nasdaq-conditional-expectation-v1/contract.md) y el [ajuste Full 2020](../nasdaq-conditional-expectation-v1/models.tsv), entrenado con 1.703 filas hasta noviembre de 2020, siguen congelados. Se conservaron los nueve decimales publicados y se comprobó la incertidumbre de redondeo en el umbral. Ninguna decisión quedó ambigua por precisión.

El censo comprende 1.301 fechas de lunes a viernes entre el 01/01/2022 y el 28/12/2026. Se cotejaron fechas y pertenencia de los dos cortes del [inventario publicado](../nasdaq-historical-clock-resolution-v1/membership.tsv). Se preserva la [exclusión de años completos](../nasdaq-strategic-discovery-v1/README.md). Una fecha fuera de P1 no adquiere permiso por descarte.

| Año | P1 | Otras excluidas | Resultado |
|---|---:|---:|---|
| 2022 | 154 | 106 | N/D |
| 2023 | 115 | 145 | N/D |
| 2024 | 164 | 98 | N/D |
| 2025 | 150 | 111 | N/D |

Las 460 restantes incluyen los prefijos del 24–26 y 29–30 de septiembre de 2025. Se mantuvieron cerradas las [cohortes controladas](../nasdaq-controlled-retrospective-adapter-v1.md) del 05/01–24/04, 04/05–29/05 y 03/11–05/11 de 2026. Usarlas requeriría una decisión de alcance específica. El 23/06 documental necesita el 22/06 de revisión. Se excluyeron también fechas sin permiso explícito, observaciones y reservas.

Solo se usaron las 75 fechas de los [cinco bloques Development](../../../src/backend/MoneyWay.Worker/NasdaqRetrospectiveAuthorizations.json) y sus prefijos permitidos. El calendario de [Nasdaq](https://www.nasdaq.com/market-activity/stock-market-holiday-schedule) excluye del contado el 03/07 y el 07/09. Los permisos históricos para US100 delimitan las fechas de referencia. La serie nueva proviene enteramente de USATECH.IDX/USD, JForex4 Demo local, M1 Bid y Ask, NO_FILTER. Sin mezclar precios de OANDA. Se reutilizó el [procedimiento de custodia](../nasdaq-raw-archive-v1/execution.md) para uso privado, sin redistribución ni órdenes.

Se pidieron 390 minutos por sesión regular, de 13:30 a 20:00 UTC con fin excluido, y 18 pares adicionales de contexto para 01–02/07, 02, 10, 24, 25 y 28–30/09. Se comprobaron las fechas bajo las tres proyecciones históricas de exclusión. Para el cálculo se utilizó únicamente UTC con calendario de Nueva York. Los ordinales corresponden a aperturas de mercado aunque falte una cotización.

| Sesión N/D | Dependencia ausente, hora ET | Motivo |
|---|---|---|
| 06, 07 y 08/07 | Aperturas del 26, 29 y 30/06 respectivamente | Revisión, mentoría y HeldOut |
| 03/09 | Cierre del 01/09 | Fuera del prefijo admitido |
| 11/09 | Cierre del 09/09 | Fuera del prefijo admitido |
| 15/09 | Apertura del 08/09 | Mentoría |
| 16/09 | Apertura del 09/09 | Fuera del prefijo admitido |

Incluso con las tres marcas adicionales de septiembre el techo sería 69/73, inferior a 70/73. No se solicitaron. Tampoco se sustituyeron sesiones ni se usaron precios de las reservas.

## Resultados

Entrada virtual al Open de 10:01 ET tras el cierre de 09:59 y salida al Close de 15:59. El margen de 2 pb solo interviene en la decisión. Las sensibilidades añaden coste por exposición sin volver a decidir. La abstención válida aporta cero. Se mantienen los siete desconocidos fuera del promedio económico y dentro del denominador de cobertura. El drawdown es aditivo en los cierres conocidos de cada fila. La MAE es la magnitud adversa desde la entrada media hasta el peor cierre medio M1, con cero incluido.

| Periodo 2026 | Conocidas/abiertas | Abst. | Aciertos/exp. | pb/exp. | pb/sesión | PF | DD pb | MAE media/máx. pb | pb/sesión +1 / +2 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Julio | 17/20 | 7 | 6/10 | 10,239 | 6,023 | 1,793 | 62,12 | 56,90 / 144,81 | 5,435 / 4,847 |
| Agosto | 21/21 | 8 | 7/13 | 18,757 | 11,611 | 2,688 | 111,61 | 33,48 / 73,53 | 10,992 / 10,373 |
| Septiembre | 6/10 | 2 | 2/4 | 15,081 | 10,054 | 1,755 | 44,30 | 38,69 / 96,51 | 9,387 / 8,721 |
| Octubre | 22/22 | 11 | 8/11 | 46,078 | 23,039 | 6,228 | 63,11 | 26,28 / 59,48 | 22,539 / 22,039 |
| Segundo semestre y año parciales | 66/73 | 28 | 23/38 | 24,037 | 13,840 | 3,028 | 111,61 | 38,11 / 144,81 | 13,264 / 12,688 |

Primer semestre, noviembre y diciembre N/D. Resolución 38/38. Acierto 60,53 % y abstención 42,42 %. Mediana por exposición +13,246 pb. Media bruta +24,364 pb y cruce medio 0,327 pb. Con +1 y +2 pb quedan +23,037 y +22,037 pb por exposición. El saldo de +913,408 pb suma +204,692 pb de 19 compras y +708,716 pb de 19 ventas. Las tres mejores exposiciones aportan el 46,15 % del saldo. Sin la mejor quedan +764,562 pb. Al retirar un mes cada vez la media oscila entre +9,240 y +16,551 pb por sesión. Septiembre cambia de signo al retirar su mejor exposición.

En la [medición original](../nasdaq-conditional-expectation-v1/economics.tsv), el mismo ajuste en 2020–21 dio +4,666 pb por exposición y +2,555 por sesión, PF 1,164 y 74/138 aciertos. Los cinco ajustes cronológicos juntos dieron +7,969 y +2,421, PF 1,235 y 208/377. No se suman periodos. El cruce menor explica aproximadamente 0,59 pb de los 19,37 pb de diferencia por exposición frente a 2020–21. La composición temporal y la concentración impiden atribuir el resto a una mejora persistente del modelo. No hay evidencia de fills, deslizamiento o rentabilidad neta ejecutable.

El 90,41 % de cobertura queda bajo el 95 %. Tampoco se llega a 60 exposiciones ni a 30 bloques informativos disjuntos. Se conserva el fallo original de entrenamiento 715/756. No procede promover, seleccionar lados ni adaptar el candidato a estos resultados.

## Reproducción privada

Directorio local `%LOCALAPPDATA%/MoneyWay-Ridge-Recent-e5538b40`. El ensayo prospectivo usa otra carpeta, buzón y binario. Se registraron 182 consultas secuenciales sin reintentos en 77,235 s, 91 pares de bloques y 56.976 barras. Los 28.488 minutos están emparejados. Un minuto con volumen cero en ambos lados, 20/10 a las 15:13 UTC, queda indeterminado. Ese día ya había abstención y el minuto no forma parte de las marcas necesarias de la sesión siguiente.

Se conservaron los dos pases originales. La primera presentación invirtió dos veces el signo de la MAE de las 19 compras. Usar exclusivamente `corrected-summary.json` para los agregados. El cotejo separado de las seis variables y la aritmética bilateral verificó las 66 decisiones y las 38 trayectorias sobre las barras selladas. La corrección de MAE coincide en ambos registros y no cambió exposición, saldo ni costes. La reproducción la efectuó el mismo agente.

Verificar los hashes locales antes de ejecutar `python -B reconcile.py` desde esa carpeta para reproducir el control sin JForex. No lanzar la adquisición. El programa comprueba el archivo, el paquete, los registros de ambos pases y la separación respecto a la preparación prospectiva del día 29.

| Artefacto privado | SHA-256 |
|---|---|
| manifest.json | `60e8efc9deec038a96696355383780e66a11d7d2ea6ccdc3285f64ffc8e1cd8a` |
| plan.json | `6d4d747db49f51a0b13fec283bddb912811273c4fdbf38e0583af7f874633359` |
| archive/complete.json | `7b5cd77e9f985292fc04514809b129605c0b2ba62027e42b9e8ed94bd33b9c3f` |
| reconcile.py | `e635a5f9e8317f6a43dbc421e27dbc13ae4ca051d99e2a7d0ea8fb9aae17396a` |
| corrected-ledger.json | `644ef7aabed2c26c77dbe25d8e48e761db02cbd91bc932860ddd365d2cfcd032` |
| corrected-summary.json | `9c7195b1663ae7b9084459f7f99533df6cc0b5e12b1533109a07da20b3249e6b` |
