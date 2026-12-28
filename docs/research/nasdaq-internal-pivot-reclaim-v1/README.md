# Nasdaq Internal Pivot Reclaim V1 · Comparación económica

**NO GO. Se recomienda cerrar la familia experimental Structural Resumption.** La confirmación interna adelantó **0 de 73** entradas del control. Añadió dos operaciones, una por −1 R y otra por +0,985251 R. El saldo identificado empeoró en 0,014749 R. La expectativa bruta sigue siendo negativa. La reproducción exacta acredita el cálculo. La mejora económica material y robusta exigida por el propietario no se observa.

[Contrato previo](contract.md) · [Control](../nasdaq-structural-resumption-economic-v1/README.md) · [Resumen comparativo](summary.tsv) · [Pares](pairs.tsv) · [Sesiones y curva](sessions.tsv) · [Periodos](periods.tsv) · [Incertidumbre](bootstrap.tsv)

## Población y comparación

Development exploratorio, USATECH.IDX/USD de JForex Demo, diciembre de 2018 a noviembre de 2021. Referencia Bid. Conservadas las 782 fechas originales, sin selección por resultados. Los 738 prefijos principales incluyen 75 entradas y 663 abstenciones del candidato. En las 44 fechas del anexo se conserva la abstención del 02/01/2020 anterior a la interrupción y 43 decisiones N/D. El anexo no recupera elegibilidad formal. Ninguna posición censurada. Marzo de 2020 mantiene 22 fechas con 14 evaluables, ocho N/D, dos aperturas y −0,7982 R identificadas en ambos brazos.

| Emparejamiento | Fechas | R control | R candidato | Diferencia por fecha, suma R |
|---|---:|---:|---:|---:|
| Misma estructura, confirmación, apertura y salida | 73 | −6,910435 | −6,910435 | 0 |
| Adelantadas / retrasadas / sustituidas / eliminadas | 0 / 0 / 0 / 0 | N/D | N/D | Sin casos |
| Nuevas mediante SwingOnly | 2 | Sin operación | −0,014749 | −0,014749 |
| Abstenciones en ambos | 664 | Sin operación | Sin operación | 0 |
| Decisiones desconocidas en ambos | 43 | N/D | N/D | N/D |

Las 780 fechas sin señal interna conservaron el resultado y los eventos íntegros del control. En los 73 pares abiertos, la diferencia horaria, el cambio de precio de entrada y los cambios de distancia a SL y TP son cero en cada caso. Los 73 conservan la confirmación por rango, incluidas 56 aperturas con recompensa inferior al riesgo. En ambos brazos, diez reservas por rango se cancelaron por contacto con TP durante la espera. La variante no aceleró la recuperación de las operaciones que motivaron el experimento.

## Las dos diferencias causales

Horas de Bogotá. El pivote se conoce al cerrar la vecina derecha, antes de romperlo. La apertura modelada es observable un minuto después de su hora nominal.

| Hito | 03/10/2019 BUY | 13/04/2020 SELL |
|---|---:|---:|
| Primera M1 contraria conocida | 08:51 | 09:46 |
| Apertura del pivote interno | 08:54 | 09:47 |
| Pivote confirmado y rango congelado | 08:56 | 09:49 |
| Primera ruptura válida y reserva | 08:58 | 09:50 |
| Margen de ruptura interna en puntos | 0,299 | 1,870 |
| Distancia pendiente al borde del rango en puntos | 4,700 | 8,530 |
| Apertura nominal / conocida | 08:59 / 09:00 | 09:51 / 09:52 |
| Control interrumpido por nuevo cuerpo contrario | 08:59 | 09:52 |
| Distancias SL / TP al reservar | 18,889 / 9,010 | 18,460 / 21,920 |
| Distancias SL / TP al abrir | 16,700 / 11,199 | 20,340 / 20,040 |
| Recompensa/riesgo al reservar → al abrir | 0,4770 → 0,6706 | 1,1874 → 0,9853 |
| Evidencia de salida | SL 09:01 | TP 10:03 |
| R bruto | −1,0000 | +0,9853 |

En ambas fechas el control seguía esperando el rango cuando la variante confirmó. El cuerpo contrario posterior interrumpió solo el intento todavía pendiente. Una reserva ya emitida sigue el contrato de apertura del control, incluida la comprobación de contactos. Ambas conservaron los cuatro pivotes originales y la disponibilidad previa de protección y objetivo. No hay apertura comparable del control para asignarles minutos ganados o diferencia de precio. Las dos abrieron con menos de 1 R disponible. No se aplicó filtro por relación beneficio/riesgo.

## Economía y estabilidad

| Métrica | Control | Candidato |
|---|---:|---:|
| Aperturas / resueltas | 73 / 73 | 75 / 75 |
| Ganadoras / perdedoras | 42 / 31 | 43 / 32 |
| Acierto | 57,53 % | 57,33 % |
| Ganancia / pérdida media R | +0,5736 / −1 | +0,5831 / −1 |
| Ratio mediano reserva / apertura | 0,6106 / 0,5339 | 0,6106 / 0,5518 |
| SL / TP medios desde apertura en puntos | 22,2761 / 12,7813 | 22,1759 / 12,8570 |
| R identificado | −6,910435 | −6,925185 |
| R por cierre | −0,09466 | −0,09234 |
| R por fecha principal | −0,009364 | −0,009384 |
| Profit Factor | 0,7771 | 0,7836 |
| Drawdown de cierres conocidos R | 7,3402 | 7,3550 |
| Racha de pérdidas | 5 | 5 |
| Aperturas por mes / por 20 fechas principales | 2,03 / 1,98 | 2,08 / 2,03 |
| Sin mejor ganadora, R | −9,7113 | −9,7261 |
| Sin mejor mes observado, R | −9,4793 | −9,4941 |

La media por cierre mejoró en 0,00233 R al distribuir un saldo algo más negativo entre dos operaciones adicionales. La mediana geométrica cambió por composición. Los pares originales no aportaron ninguna mejora. La ganancia media del candidato quedó debajo de los 32/43 = 0,7442 R necesarios para compensar las pérdidas observadas. La mejor ganadora del 27/02/2019 aportó el 11,17 % de las ganancias, las tres mayores el 27,41 %. Febrero de 2020 sigue siendo el mejor mes observado, con cobertura parcial.

| Ciclo | Principales | Aperturas control → variante | R control | R variante | Diferencia R |
|---|---:|---:|---:|---:|---:|
| C2 dic 2018–nov 2019 | 247/260 | 24 → 25 | −5,3565 | −6,3565 | −1 |
| C3 dic 2019–nov 2020 | 237/261 | 29 → 30 | −0,0630 | +0,9222 | +0,9853 |
| C4 dic 2020–nov 2021 | 254/261 | 20 → 20 | −1,4909 | −1,4909 | 0 |

Cinco semestres negativos de seis en ambos brazos. La variante acumuló −2,6726, −3,6839, −0,7308, +1,6530, −0,8949 y −0,5961 R en orden desde diciembre de 2018. Mitades cronológicas de 18 meses con −7,0872 y +0,1620 R.

Solo dos de los 36 meses cambiaron. Octubre de 2019 cayó de −0,6362 a −1,6362 R y abril de 2020 pasó de −0,8571 a +0,1282 R. Ambos tienen una fecha desconocida. De 14 meses positivos y 18 negativos se pasa a 15 y 17. Cuatro meses sin operaciones observadas, dos de ellos parciales. Veinte meses con alguna incógnita. La mediana de sumas conocidas de los 36 meses pasa de −0,0964 a 0 R. En los 32 con actividad llega a −0,1959 R. Los 14 meses completos con exposición conservan cinco positivos, nueve negativos y mediana −0,6180 R. Ver el [detalle del control](../nasdaq-structural-resumption-economic-v1/periods.tsv) y el [de la variante](periods.tsv).

## Incertidumbre, cobertura y costes

Indicadores condicionales al subconjunto principal. Bootstrap básico con 49.999 réplicas por longitud, PCG64 20261203 reiniciado, bloques móviles no circulares en el calendario completo. Se mantuvieron los huecos, las máscaras y los mismos inicios del control. Cero réplicas indefinidas de los estimadores publicados.

| Longitud | IC 95 % Δ R/fecha principal | IC 95 % R/cierre variante | IC 95 % PF variante | Límite inferior unilateral 95 % R/fecha variante |
|---|---:|---:|---:|---:|
| 5 | [−0,004036, +0,004014] | [−0,2857, +0,0861] | [0,2627, 1,0919] | −0,02572 |
| 10 | [−0,004030, +0,004014] | [−0,2882, +0,0773] | [0,2533, 1,0805] | −0,02612 |

La diferencia media emparejada es −0,000020 R por fecha principal. Solo dos fechas cambiaron y los intervalos incluyen cero. Esta evidencia es insuficiente para sostener una mejora o demostrar equivalencia. Los intervalos de DD en el TSV conservan el método básico sin truncar, cuyos límites negativos quedan fuera del soporte físico.

Se alcanzaron 75 cierres, resolución del 100 % y 64 bloques informativos de cinco fechas. Se mantienen 738/782 prefijos (94,37 %) y 237/261 en C3 (90,80 %). **Falla el 95 % global y por ciclo.** Las 782 fechas tampoco alcanzan el mínimo de planificación de 814. En el calendario K=739 y U=43. S/K = −0,009371 R y −S/U = +0,161051 R es la media de equilibrio de lo desconocido, sin imputación. Solo la abstención demostrada aporta cero al estimando por fecha. La media poblacional y el DD de la trayectoria completa permanecen N/D.

La diferencia media de aperturas Ask−Bid fue 1,6567 puntos. No hay simultaneidad intraminuto ni trazas de ejecución, cargos y calibración histórica suficientes para base P50, estrés P90 o neto conciliado. Todos quedan N/D. Sensibilidades independientes de −0,05 y −0,10 R por cierre dan −10,6752 y −14,4252 R para la variante, frente a −10,5604 y −14,2104 R del control. No son costes acreditados. El DD bruto observado no acredita el límite de 10 R bajo estrés.

## Reproducción y alcance

- Base y autoridad en el [contrato](contract.md), SHA-256 UTF-8 LF `53371f23114db0661e5127509042115c7e40b802f881a0c3c36155933ba916dc`. [Candidato aislado](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqInternalPivotReclaim.cs) y [ejecutor](../../../tools/research/InternalPivotReclaim/run.py). Control y primitivas intactos. Se preservó la identidad original al recuperar el rango y se separó la evidencia interna del evento de reserva. No se añadió clasificación LH/HL.
- Custodia de 61 bloques y 3.154.680 barras M1 Bid/Ask, índice `0d32328020ffd2aa9c04fdcbbc6993f6ef70b392e354b47fff64082fb3fc928b`. Paquete previo a resultados `6075fda62cf66724d547f3d9e28490b8b5c97413a190cb135c1b63e3e6f9498f`. Directorio privado `C:/MoneyWay/session/nq-internal-pivot-reclaim-v1-c067a9cd`.
- Dos reproducciones secuenciales de 8,130 y 7,894 segundos hasta conciliación. SHA-256 común `0ab07fa9e0baae699f08b3f19cae66e816fefd59b3af02a27cb251f6a9bf2ef6`. Presupuesto ejecutado. El [comparador](../../../tools/research/InternalPivotReclaim/compare.py) permite verificar solo las tablas con ambas trazas selladas y NumPy 2.5.5 del entorno local anterior. Sin descargas. En pares, ND significa ausencia de cierre en la columna R o evidencia insuficiente en el diferencial. Las horas del pivote aplican solo a SwingOnly.
- Compilación secuencial con .NET 10.0.302. Se corrigió antes del sello la referencia ambigua a Version. Regresión focalizada de 145 pruebas .NET, incluidas las [11 nuevas](../../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqInternalPivotReclaimTests.cs), y 17 Python, incluidas las [tres de comparación](../../../tests/tools/test_nasdaq_internal_pivot_reclaim.py). Mínimos muestreados en evaluación histórica de 16,279 GiB de disco, 4,305 GiB de RAM y 10,157 GiB de margen de compromiso.
- Sin acceso a Validation o HeldOut, sin cambios de ACTIVE, V4/V5, servicios o broker. Sin autorización para V6, Demo o nuevas variantes. El cierre es una recomendación de investigación sobre esta familia congelada.
