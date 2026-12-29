# Nasdaq · Economic Participation Learning · Revisión de consenso

29 de diciembre de 2026 · Base `8c9b47f506a8794e2b944fce8bdf2605edf39a40` · Development expuesto · CoverageBlocked.

**Decisión propuesta a Santiago y ChatGPT.** Aislar primero la participación alcista con las compras ya decididas por Reduced. Discrepo de entrenar de inmediato un Ridge bilateral. Suprimir SELL y cambiar la previsión de costes a la vez impediría medir por separado el valor de cada cambio sin un control adicional. La información disponible tampoco justifica esperar que ese segundo cambio genere una mejora detectable. Revisión documental, sin ejecutar ninguna de las dos políticas, sin contrato de ejecución nuevo ni autorización operativa.

## Qué puede identificar el diseño

Con una unidad de exposición, horizonte fijo y recompensa media aditiva, las dos acciones son suficientes. Al abstenerse se obtiene cero si la decisión se pudo tomar. Al participar se observa el retorno BUY bilateral B = Y − K definido en [Ridge V1](nasdaq-conditional-expectation-v1/contract.md). Si falta una marca necesaria, la etiqueta es desconocida. Fijar BUY elimina la elección diaria entre lados. Aún se selecciona la dirección alcista frente a efectivo. Esto no identifica un buen momento para entrar en cualquier dirección ni controla por riesgo.

Para la variable de actividad a y su frecuencia p en un ciclo, la selección vale media((a − p) B). Comparar con p por el saldo de AlwaysBuy mantiene la misma exposición en número de sesiones. La frecuencia realizada se conoce al final y solo sirve para atribución. Comparar con AlwaysBuy mide otra cantidad, −media((1 − a) B), el efecto de renunciar a comprar en las sesiones omitidas. Separar movimiento omitido y cruces evitados. Informar también el nivel absoluto respecto de cero. Una política que solo disminuye gastos puede superar AlwaysBuy y carecer de información sobre los días favorables.

## Qué cambiaría realmente al entrenar

Reduced ya utiliza todas las etiquetas admisibles del entrenamiento, incluso si se habría abstenido. Conserva gap nocturno, retorno inicial y volatilidad realizada de apertura, observables al cierre de 09:59 ET. Son una base austera para aislar la pregunta. Su elección está informada por Development y no acredita suficiencia predictiva.

Sea R la predicción Ridge con matriz, fechas de entrenamiento, normalización, penalización e intercepto idénticos. Es lineal en las etiquetas. Por tanto, R(Y − K) = R(Y) − R(K). La puntuación BUY actual de Reduced antes del margen es R(Y) − K̂, donde K̂ combina spread observable a las 10:00 y media de spreads finales del entrenamiento. Con las mismas tres variables, la propuesta cambia la puntuación en K̂ − R(K). Dejaría de usar directamente la observación de spread a las 10:00. Si se añadiera al modelo, también cambiaría la matriz y se perdería esta equivalencia.

El aprendizaje directo podría capturar variaciones predecibles del cruce. Su beneficio depende de cambiar decisiones cerca de la barrera y acertar precisamente en esas sesiones. En los agregados de AlwaysBuy la desviación diaria de K fue 0,482 y 0,255 pb, frente a 91,38 y 108,41 pb de Y. Esas escalas no acotan la ganancia de cambiar decisiones. El margen de 2 pb decide una vez. Un pronóstico bilateral se compararía directamente con 2 pb y el retorno realizado sería B, sin volver a descontar el margen ni otro cruce.

## Evidencia disponible antes de ajustar

Solo aritmética de [conciliación](nasdaq-selection-attribution-v1/reconciliation.tsv) y [componentes](nasdaq-selection-attribution-v1/components.tsv) conforme al [contrato de atribución](nasdaq-selection-attribution-v1/contract.md). Se preservan la intersección de etiquetas conocidas y las dos muestras. Las compras de Reduced excluyen sus ventas. Convertir las ventas en compras respondería otra pregunta.

En pb acumulados, el término sideSwitch agrega −2Y en ventas y cero en el resto. La aportación bruta de las ventas es la mitad de ese término. Así, el bruto ya atribuible a compras es grossNano / 10⁹ − sideSwitch / 2. Los cruces son no negativos y su reparto por lado no aparece en esos dos agregados. Acotar el saldo de compras entre su bruto menos todos los cruces de Reduced y su bruto. Son cotas contables conservadoras redondeadas, sin inferir que el coste de un lado fuera cero. No son intervalos estadísticos.

| Magnitud | Original 2016–21 | Reciente 2021–26 parcial |
|---|---:|---:|
| Compras resueltas / sesiones comunes | 113 / 1.240 | 337 / 1.042 |
| Frecuencia común | 9,11 % | 32,34 % |
| Bruto de compras, pb | 2.281,54 | 2.727,82 |
| Bruto de ventas, pb | −599,17 | +110,23 |
| Bruto de compras / bruto AlwaysBuy | 109,75 % | 93,36 % |
| Costes de ambos lados de Reduced, pb | 174,23 | 337,43 |
| Referencia BUY de igual frecuencia por ciclo, pb | −97,77 | +556,73 |
| Saldo de compras por sesión común, pb | 1,699 a 1,840 | 2,294 a 2,618 |
| Diferencia frente a igual frecuencia, pb/sesión | 1,778 a 1,919 | 1,760 a 2,084 |
| Diferencia frente a AlwaysBuy, pb/sesión | 1,424 a 1,564 | 0,287 a 0,611 |

La proporción de 97,13 % publicada anteriormente incluye ambas direcciones. La referencia de esta revisión suma por ciclo el saldo bilateral de AlwaysBuy multiplicado por buyEquivalent de Reduced dividido por common. La comparación reciente es particularmente sensible al referente. En el ciclo iniciado en diciembre de 2021 las compras ya aportaron −204,43 pb brutos. No se extrapolan datos parciales ni se presupone estabilidad. Los agregados no determinan el drawdown, las excursiones o la concentración diaria específicos de esas compras.

## Detectabilidad antes de cualquier ajuste

Aplicar la aproximación unilateral de [planificación al 80 %](nasdaq-economic-feasibility-v1/README.md) para una pregunta, con alfa del 5 %. Como referencia de escala, suponer asignación uniforme sin reemplazo dentro de cada ciclo con el número de compras ya observado. Con n sesiones comunes, p fracción de compras y s desviación muestral diaria de AlwaysBuy bilateral en cada ciclo, la varianza de la suma seleccionada bajo esa asignación es n p (1 − p) s². Para N sesiones comunes en la muestra, el efecto orientativo es 2,486475 × raíz(D × suma de esas varianzas) / N. La corrección por disponibilidad ya está en N. D = 1 es el escenario de asignación uniforme y D = 1,25 una sensibilidad heredada por dependencia, sin estimarla.

| Incremento frente a igual frecuencia, pb por sesión | Original | Reciente |
|---|---:|---:|
| Escala detectable con D = 1 | 1,743 | 3,967 |
| Escala detectable con D = 1,25 | 1,949 | 4,435 |

La original roza la detectabilidad según el supuesto. La reciente queda por debajo incluso en la cota contable superior. La aproximación no mide la potencia exacta de un selector entrenado. Heterocedasticidad en las fechas elegidas, dependencia, reestimación y selección previa pueden cambiarla. El [remuestreo publicado](nasdaq-selection-attribution-v1/uncertainty.tsv) mide una selección con mezcla de lados distinta y no se traslada a BUY fijo.

Para comparar dos políticas BUY, su diferencia diaria es (a nueva − a anterior) B. Solo aportan sesiones discordantes. Si difirieran en el 5 % de las sesiones, una ilustración sin fijar cuotas, con D = 1,25 y dispersión bilateral en discrepancias igual a la general, el efecto detectable aproximado sería 2,486475 × s × raíz(1,25 × 0,05 / N). Equivale a 1,61 y 2,09 pb por sesión, o 32,26 y 41,75 pb por discrepancia. La frecuencia real y la dispersión en discrepancias son desconocidas. Falta fundamento para anticipar ese efecto por sustituir solo la estimación del coste.

## Única decisión pendiente

Proponer una atribución emparejada exacta del componente BUY registrado de Reduced, sin recalcular pronósticos ni convertir SELL en BUY. Medir como pregunta primaria su incremento sobre igual frecuencia por ciclo. Conservar AlwaysBuy, abstención, Reduced completo, Ridge V1 y V2 donde existan e InterceptOnly compatible como controles descriptivos. Mantener la abstención conocida, los desconocidos y los denominadores originales, los cruces por lado, estrés adicional de 1 y 2 pb por exposición, concentración, estabilidad, drawdown y MAE con trayectorias completas. Exigir incertidumbre temporal pareada y separar decisiones históricas fijas de la incertidumbre del entrenamiento. Ninguna comparación secundaria rescataría la primaria.

Esta propuesta queda pendiente de consenso. Las autorizaciones [P1](nasdaq-ridge-p1-transfer-v1/amendment.md) y [V2](nasdaq-ridge-annual-v2/contract.md) tienen alcance específico. No se presupone extensión a otro ajuste. Sin registros privados, nuevas adquisiciones, cambios a RidgeDec30, acceso a reservas o modificaciones de servicios.
