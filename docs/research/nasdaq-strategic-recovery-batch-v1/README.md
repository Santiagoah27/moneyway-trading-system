# Nasdaq Strategic Recovery Batch V1

28/12/2026 · Development expuesto · `USATECH.IDX/USD` · Base `69a0140b9fdb8bbd9584aa422cea8e441e0b9de1`

**Decisión única. Cerrar el batch sin seleccionar ninguna hipótesis.** La reversión del gap pierde incluso antes del spread. La expansión supera apenas el spread agregado, pero pierde en dos de los tres ciclos. Una sola fecha aporta más que su suma total. Ninguna cumple el criterio de incertidumbre previamente fijado.

[Contrato y bibliografía](protocol.md) · [Estados por fecha](availability.tsv) · [Periodos y métricas](periods.tsv) · [Sensibilidad](sensitivity.tsv) · [Incertidumbre](uncertainty.tsv) · [Sellos](evidence.json)

## Qué se midió

Dos adaptaciones de resultados académicos sobre otros activos. A invierte el signo del gap logarítmico de al menos 20 pb entre el cierre regular anterior y la apertura. B sigue el primer contacto con una banda logarítmica de ±50 pb desde la apertura. No usa niveles de Londres, Asia ni protección estructural. Ambos observan al cierre M1, esperan un minuto completo, modelan apertura diferida y terminan a las 11:00 Bogotá. El contrato fija una especificación por familia, sin elegir un retardo por su resultado.

La referencia es el horario de contado estadounidense aplicado a cotizaciones CFD. Hubo 498 aperturas a las 08:30 Bogotá y 256 a las 09:30. Se cotejaron las 754 conversiones con Eastern Standard Time y SA Pacific Standard Time de Windows. Se respetan los cierres anticipados para el gap posterior. Se mantienen las 782 fechas del calendario, incluidas las 28 sin sesión de contado. El primer día de A carece de cierre previo en la población.

| Inventario | A · Gap Reversal | B · Price Expansion |
|---|---:|---:|
| Sesiones de contado | 754 | 754 |
| Sin evento a tiempo | 205 | 220 |
| Indeterminadas antes de abrir | 3 | 5 |
| Señales observadas | 546 | 530 |
| Aperturas modeladas | 546 | 529 |
| Censuradas tras apertura | 4 | 2 |
| Resueltas BUY / SELL | 211 / 331 | 264 / 263 |
| Resueltas totales | 542 | 527 |

En B, el 12/03/2020 se detectó el contacto antes de la suspensión. La interrupción impidió acreditar la apertura. En A la misma interrupción censuró una apertura anterior. En marzo de 2020 se conservaron 22 fechas, 18 resueltas por brazo. Las medias tras spread fueron +51,15 pb en A y −0,21 pb en B. No se omiten las cuatro incógnitas ni se les atribuye retorno. Los minutos de señal, entrada y conocimiento de estado en `availability.tsv` son desplazamientos desde la apertura estadounidense de cada fecha. `ND` indica ausencia de ese dato. El primer motivo terminal prevalece.

## Resultados observados

En puntos básicos sobre Bid inicial. La suma no supone capitalización. El drawdown mide el descenso máximo desde un máximo previo en la suma de cierres resueltos, con inicio cero. No mide pérdidas dentro de la posición ni el riesgo de una cuenta. PF divide ganancias por pérdidas absolutas.

| Familia | Modelo | Positivos / negativos | Media pb | Suma pb | PF | Drawdown pb |
|---|---|---:|---:|---:|---:|---:|
| A | Bid bruto | 269 / 273 | −3,295 | −1785,75 | 0,890 | 2336,13 |
| A | Bid/Ask | 264 / 278 | −4,555 | −2468,54 | 0,851 | 2835,89 |
| B | Bid bruto | 284 / 243 | +1,668 | +878,96 | 1,072 | 671,26 |
| B | Bid/Ask | 275 / 252 | +0,414 | +218,16 | 1,017 | 681,20 |

El spread reduce la media 1,260 pb en A y 1,254 pb en B. Las excursiones medias Bid favorable y adversa son 56,67 y 56,52 pb en A, 48,45 y 48,66 pb en B. No se modela salida por extremos ni orden intraminuto. Bid/Ask M1 aproxima un cruce de spread con entrada Ask en BUY o salida Ask en SELL. No acredita sincronía de ticks, latencia, profundidad, comisiones, impuestos o deslizamiento. No se definieron SL, TP ni tamaño, por lo que no se atribuye rentabilidad neta ni se usa R.

| Media Bid/Ask en pb | C2 dic 2018–nov 2019 | C3 dic 2019–nov 2020 | C4 dic 2020–nov 2021 | Meses positivos | Semestres positivos |
|---|---:|---:|---:|---:|---:|
| A | −7,262 (179) | −3,461 (192) | −2,949 (171) | 14/36 | 1/6 |
| B | −0,328 (155) | +1,491 (197) | −0,141 (175) | 21/36 | 3/6 |

Entre paréntesis se indica el número de resultados conocidos. Los semestres corresponden a diciembre–mayo y junio–noviembre. Cada familia emplea sus propios eventos, sin sumar resultados entre brazos ni interpretar diferencias como emparejamiento de entradas.

## Robustez y presupuesto de comparación

Cada sensibilidad modifica únicamente el resumen de resultados originales. Los costes son escenarios adicionales por recorrido completo. Las eliminaciones son diagnósticos de concentración.

| Media en pb | Spread + 1 pb | Spread + 2 pb | Sin mejor fecha | Sin tres mejores |
|---|---:|---:|---:|---:|
| A | −5,555 | −6,555 | −5,321 | −6,273 |
| B | −0,586 | −1,586 | −0,062 | −0,864 |

En B, quitar el 10/03/2020 reduce la suma de +218,16 a −32,64 pb. En A, incluso las tres mayores observaciones favorables, todas en marzo de 2020, no compensan el resto. No se usaron estos resultados para ajustar condiciones.

| Intervalo de media tras spread, pb | Bloques de 5 fechas | Bloques de 10 fechas |
|---|---:|---:|
| A | [−11,65, +3,14] | [−11,70, +3,72] |
| B | [−5,44, +6,64] | [−4,29, +6,50] |

Se usaron 49.999 réplicas definidas por estimación y ventanas móviles sobre el calendario íntegro compartido. Intervalos centrales del 97,5 % por brazo para los dos contrastes, con ambos tamaños exigidos. Todas las bandas globales incluyen cero. Los intervalos son exploratorios y no corrigen reutilización previa de la población, interrupciones informativas ni decisiones de investigación de otras familias. No hay candidato para preparar una evaluación independiente. No se inicia una tercera hipótesis.

## Reproducción e integridad

- SHA-256 del contrato LF anterior a la primera medición económica, `8cb806a869e785993f31781969e12cd94a90d2b2f49cd38e61c881f86dfd3e4e`. Se mantuvo tras corregir una guarda que exigía erróneamente el cierre de invierno del día en el mismo bloque de archivo que su apertura. La primera lectura se detuvo antes de emitir resultados. El cierre previo se localiza por su propio timestamp en el bloque actual o anterior.
- Se reutilizaron el verificador de los 428 archivos, 61 pares, 3.154.680 M1, las guardas y los agrupadores de calendario. Solo se leyó el archivo privado asignado. La matriz individual se conserva en `C:\MoneyWay\session\nq-strategic-recovery-batch-v1-69a0140b\private.tsv`. No se publican cotizaciones.
- Dos pasadas completas reprodujeron el sello `ee91c67af64d37114460fc61ce758c19d55e5e85301924fff5bada474f130c4f` (SHA-256 LF de evidence.json). Un cálculo decimal separado comprobó los 1.076 eventos detectados entre ambos brazos, sus referencias y los resultados conocidos. Se reconciliaron las 184 filas de periodos, incluyendo drawdowns. Las señales compartidas entre modelos no son observaciones independientes.
- [Evaluador aislado](../../../tools/research/nasdaq_recovery_batch.py) y [pruebas sintéticas](../../../tests/tools/test_nasdaq_recovery_batch.py). Desde la raíz en la estación original con NumPy 2.5.5, sin adquisición:

```powershell
$env:OPENBLAS_NUM_THREADS="1"
python -B -m unittest discover -s tests/tools -p test_nasdaq_recovery_batch.py
python -B tools/research/nasdaq_recovery_batch.py
```

Este trabajo no cambia la elegibilidad formal anterior, la Demo, las reglas activas ni el estado de las poblaciones protegidas.
