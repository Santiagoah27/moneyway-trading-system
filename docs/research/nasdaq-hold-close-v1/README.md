# Economic Position Management · HOLD/CLOSE Discovery V1

**Archivar esta especificación.** La gestión mantuvo 449 de 450 compras. La única salida anticipada agravó la pérdida en 90,05 pb. Incremento por sesión conocida de cero en la muestra original y −0,086 pb en la reciente. Incertidumbre estadística en ambas. Se incumplen los criterios económicos y de estabilidad. Conservar Reduced BUY Only como referencia experimental, sin introducir gestión secuencial en Demo 1.1.

[Contrato previo](contract.md) · [Cobertura](coverage.tsv) · [Meses, semestres, años y ciclos](periods.tsv) · [Atribución](attribution.tsv) · [Ajustes](models.tsv) · [Diagnósticos](diagnostics.tsv) · [Concentración](sensitivity.tsv) · [Remuestreo](uncertainty.tsv) · [Sellos](evidence.json)

## Opinión y diseño

Una oportunidad de salida era una prueba útil de bajo coste. Mantiene fijo el selector, elimina el coste de apertura de la comparación y permite observar ambos precios de salida sobre el mismo recorrido. La diferencia se identifica bajo el supuesto de cotizaciones históricas sin impacto propio. La pregunta es cuánto queda por ganar o perder entre salidas. Las pérdidas ya sufridas no generan por sí mismas una razón para esperar.

A las 10:30 ET, tomar como objetivo Δ = 10000 × (Bid de cierre efectivo − Bid de apertura de 10:31) / medio de entrada de 10:01. El resultado de cada brazo descuenta el Ask inicial una vez. El cierre temprano se aproxima con la apertura de 10:31, dejando un minuto tras conocer el cierre de 10:29. Mantener si la estimación es mayor o igual a cero. Sin reutilizar el margen de entrada. Dos cierres anticipados del calendario, uno por muestra, acortan el HOLD a 179 minutos. Los demás duran 359. El CLOSE dura 30 minutos. Son aproximaciones bilaterales sin garantía de ejecución.

Cada diciembre, Ridge con penalización unitaria en pendientes estandarizadas aprende de todos los pares de salida admisibles de ciclos anteriores, incluidas exposiciones hipotéticas sobre fechas sin compra. Limitar el primer entrenamiento a operaciones de Reduced habría dejado cero antecedentes de decisiones fuera de ajuste. Transportar la relación a las compras elegidas requiere que siga siendo útil en esa subpoblación. El modelo conserva gap, retorno y volatilidad de apertura y añade desplazamiento logarítmico y volatilidad realizada desde la entrada hasta 10:30. Solo hay 29 cierres M1 completos desde 10:01. El saldo de liquidación a la última marca y el recorrido favorable y adverso hasta ese momento son observables, pero solapan el desplazamiento o añaden términos y dependencia de extremos. Las excursiones posteriores quedan exclusivamente como diagnóstico.

## Suficiencia previa

Se verificó la disponibilidad antes de ajustar. 710 de las 715 etiquetas de entrada originales permiten aprender gestión al inicio, sobre 756 abiertas. Durante los cinco ciclos originales y cinco recientes hay 1.236 de 1.240 y 1.040 de 1.042 etiquetas de mercado respectivamente para entrenamiento futuro. Los ajustes pasan de 710 a 2.898 ejemplos. Las 450 compras históricas tienen prefijo y ambas salidas. Las siete trayectorias incompletas recientes limitan las excursiones posteriores, sin afectar la decisión ni el par de resultados. No se exigió una trayectoria futura completa para admitir una compra.

Original de diciembre de 2016 a noviembre de 2021, 1.242/1.258 sesiones conocidas, 1.129 abstenciones y 16 N/D. Reciente parcial de diciembre de 2021 a noviembre de 2026, 1.044/1.254 conocidas, 707 abstenciones y 210 N/D. Sin nuevas compras ni pérdidas de resolución. El entrenamiento inicial y la cobertura reciente siguen por debajo del 95 %. `CoverageBlocked` vigente y Development económicamente expuesto. Sin inferencia de independencia ni rentabilidad acreditada.

## Resultados en pb de exposición unitaria

| Muestra y política | HOLD / CLOSE | G/P | Media G/P | Saldo | Por compra | Por sesión | PF | DD |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Original HOLD | 113 / 0 | 70/43 | 76,28 / −74,30 | 2.144,74 | 18,980 | 1,727 | 1,671 | 471,43 |
| Original CLOSE | 0 / 113 | 60/53 | 27,90 / −26,76 | 255,21 | 2,258 | 0,205 | 1,180 | 276,12 |
| Original Ridge | 113 / 0 | 70/43 | 76,28 / −74,30 | 2.144,74 | 18,980 | 1,727 | 1,671 | 471,43 |
| Reciente HOLD | 337 / 0 | 203/134 | 78,21 / −100,18 | 2.453,99 | 7,282 | 2,351 | 1,183 | 1.314,73 |
| Reciente CLOSE | 0 / 337 | 169/168 | 28,75 / −34,36 | −913,51 | −2,711 | −0,875 | 0,842 | 1.120,46 |
| Reciente Ridge | 336 / 1 | 203/134 | 78,21 / −100,85 | 2.363,94 | 7,015 | 2,264 | 1,175 | 1.314,73 |

Saldos aditivos y drawdown sobre cierres conocidos, sin capitalización. Por sesión incluye las abstenciones válidas. Una referencia de cierres de frecuencia equivalente pondera descriptivamente ambas salidas según la fracción de CLOSE aprendida en el ciclo. Obtuvo 1,72684/2,34852 pb por sesión. No equivale a una secuencia ejecutada con un drawdown propio.

| Muestra y política | Minutos medios | Trayectorias | MFE / MAE medias | MAE máxima | Sesión con 1 / 2 pb extra por compra |
|---|---:|---:|---:|---:|---:|
| Original HOLD y Ridge | 357,41 | 113 | 77,89 / 65,25 | 519,20 | 1,636 / 1,545 |
| Original CLOSE | 30 | 113 | 26,78 / 21,22 | 87,25 | 0,114 / 0,024 |
| Reciente HOLD | 358,47 | 330 | 76,05 / 82,10 | 708,89 | 2,028 / 1,705 |
| Reciente CLOSE | 30 | 337 | 28,07 / 29,69 | 175,88 | −1,198 / −1,521 |
| Reciente Ridge | 357,49 | 330 | 75,74 / 82,10 | 708,89 | 1,942 / 1,619 |

Excursiones entre el medio inicial y marcas medias de cierre M1, incluyendo el medio de apertura al adelantar la salida. Pueden omitir extremos intraminuto. El estrés común deja intacto el diferencial por identidad de entradas. Penalizar solo el cierre adelantado en 1 o 2 pb lleva el diferencial reciente acumulado a −91,05 o −92,05 pb.

## Atribución, estabilidad y capacidad informativa

El 5 de agosto de 2024 se estimó Δ = −2,54 pb. El cierre adelantado obtuvo −103,57 frente a −13,52 pb de mantener. La continuación realizó +90,05 pb relativos. Se agravó una pérdida sin cambiar su signo. Ninguna pérdida evitada, ganancia preservada o ganancia futura sacrificada por la política. Todo el diferencial reciente se concentra en esa única exposición. Por sesión conocida, −0,00205 pb corresponden a adelantar salidas con frecuencia equivalente por ciclo y −0,08421 a seleccionar el cierre. En la muestra original ambos términos son cero.

El control sistemático de cerrar temprano cedió frente a HOLD 16,72/9,99 pb por compra en promedio. Mantener resultó peor en 39/113 y 123/337 pares, identificables solo retrospectivamente. No se acreditó capacidad de reconocerlos a tiempo. El diferencial de Ridge frente a cerrar siempre fue +1,521/+3,139 pb por sesión, explicado por mantener casi todo.

| Diagnóstico de Δ en las compras | Original | Reciente |
|---|---:|---:|
| Predicción media | 5,675 | 5,614 |
| Media observada | 16,721 | 9,993 |
| Error cuadrático medio en raíz | 94,47 | 119,41 |
| Pearson / Spearman | 0,152 / 0,230 | −0,023 / −0,040 |
| Aciertos de signo Ridge / siempre HOLD | 74 / 74 | 213 / 214 |

Los diez interceptos de entrenamiento fueron positivos. El coeficiente del desplazamiento pasó de negativo a positivo, mientras el de volatilidad de la exposición fue positivo en los diez ajustes. Son asociaciones condicionadas y los ajustes comparten datos. La ordenación original no se sostuvo en la muestra reciente. No se puede aislar la contribución individual de cada columna sin otra hipótesis.

Las compras se repartieron entre 34 meses originales y 52 recientes, con ocho meses recientes sin decisiones conocidas. El diferencial fue cero en nueve ciclos y −90,05 pb en diciembre de 2023 a noviembre de 2024. Por mitades de 30 meses fue cero en las dos originales y 0/−0,201 pb por sesión en las recientes. Retirar ese ciclo lleva la diferencia a cero. No hubo contribuciones diferenciales positivas. El saldo absoluto de gestión sin las cinco mejores compras queda en +955,09/+395,45 pb. Los [periodos civiles](periods.tsv) incluyen los meses, semestres y años parciales. Ningún resultado anualizado.

## Incertidumbre y decisión

| Muestra | Bloque | Incremento por sesión | Inferior 95 % | Superior 95 % | Detectable 80 % |
|---|---:|---:|---:|---:|---:|
| Original | 5 | 0 | −0,212 | 1,135 | 1,072 |
| Original | 10 | 0 | −0,178 | 1,019 | 0,971 |
| Reciente | 5 | −0,086 | −0,856 | 3,040 | 3,072 |
| Reciente | 10 | −0,086 | −0,856 | 2,740 | 2,832 |

Límites básicos unilaterales separados. 4.999 réplicas por longitud y muestra, ninguna indefinida. La referencia previa de 90,4/269,6 compras efectivas suponía una inflación temporal de 1,25. La frecuencia real de cambio queda muy por debajo de la mitad ilustrativa. El remuestreo permite distintos cierres al reajustar la gestión. No convierte una sola diferencia observada en una muestra representativa de cierres ni incorpora incertidumbre del selector congelado. La intervención se rechaza por falta de mejora y estabilidad. Queda indeterminada la capacidad general de gestionar una posición.

## Validación y trazabilidad

[Evaluador](../../../tools/research/nasdaq_hold_close.py) y [pruebas](../../../tests/tools/test_nasdaq_hold_close.py). Ejecución privada con NumPy 2.5.5, un hilo, `python -B -u tools/research/nasdaq_hold_close.py` y destino nuevo. Registro privado en `%LOCALAPPDATA%\MoneyWay-Hold-Close-ffd9cc7e`. No repetir sobre custodia existente. Contrato LF SHA-256 `bb855b8472719471c62279b02e38022882f77e5b5e18a132a3df343080b365fe`. Batch y reproducción idéntica en 71,77 s, mínimos libres de disco/RAM/margen de compromiso 27,263/4,698/6,482 GiB. Paquete RidgeDec31 verificado. Sin nuevas adquisiciones, cambios operativos, reservas protegidas ni órdenes. USD 0.

Tras las dos pasadas se corrigió exclusivamente la concentración del incremento. Restar Y menos coste y la forma bilateral directa de un HOLD idéntico producía residuos numéricos que se clasificaban como aportes positivos. Para HOLD se usa la misma expresión exacta en ambos términos. Los campos de mejor mes y proporción de cinco aportes positivos quedan N/D si no hay positivos. Se cotejó el diagnóstico corregido con ambas copias privadas sin repetir ajustes ni cambiar decisiones, saldos, límites o contrato. [Evidencia](evidence.json) conserva los hashes originales y los de publicación. 63 pruebas superadas tras añadir la regresión para este caso. Verificación adicional de las 3.391 filas, coeficientes aplicados, costes, salidas y agregados desde los registros privados.
