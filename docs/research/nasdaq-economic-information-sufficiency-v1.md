# Nasdaq · Economic Information Sufficiency & Prospective Readiness V1

30 de diciembre de 2026 · Revisión para Santiago y ChatGPT sobre `26752073e3a4ae7cbff7ace42fd29238e3de8829` · [ADR 0034](../decisions/0034-adopt-economic-decision-system-mandate.md) · USD 0.

**Recomiendo consolidar Reduced BUY Only para observar en sombra un único ajuste fijo.** El siguiente entregable es un paquete verificable de inferencia y un contrato de observación para aprobación. Hoy se puede identificar el ajuste y explicar la cobertura. La captura diaria sigue sin autorización. Permanecen `CoverageBlocked`, la separación de RidgeDec31 y las reservas de datos.

## 1. Diagnóstico independiente

Coincido en dar prioridad a la observación supervisada. Le asignaría una pregunta más estrecha. ¿Puede MoneyWay reproducir cada día una decisión con la información recibida a tiempo y medir qué se ganó o sacrificó al abstenerse? Esto vale más ahora que otro ajuste sobre las mismas fechas. La pregunta financiera de si existe ventaja sostenible sigue abierta.

El principal impedimento es distinguir una **selección transferible** de una combinación de sesgo alcista, ahorro de cruces, exposición cambiante y unos pocos movimientos grandes. Los datos permiten calcular decisiones. La asociación con el resultado es débil. Faltan precisión sobre la mejora incremental, evidencia económica independiente y costes de ejecución aplicables. El histórico discontinuo complica la generalización. El algoritmo puede limitar la representación, pero cambiar la función de pérdida, el momento o la acción disponible no produjo una mejora estable. Tampoco se demostró que el archivo haya agotado toda su información.

### Qué aprendimos

| Evidencia en Development | Qué permite concluir |
|---|---|
| [V4 frente a V5](nasdaq-entry-risk-invalidation-v1/results.md) y [geometría](nasdaq-structural-opportunity-consumption-v1/README.md) | Trece pares con cambio exclusivo de TP explican −7,6995 R, el 79,83 % de la caída en ese contraste. La salida puede destruir valor aun preservando entradas. La evidencia del mentor no identifica una selección humana representativa y rentable. No mezclar esos R con pb de JForex. |
| [Ridge V1](nasdaq-conditional-expectation-v1/README.md) y [V2](nasdaq-ridge-annual-v2/README.md) | Full original +2,421 pb/sesión conocida. En la muestra reciente el fijo dio +0,328 y el anual +0,645. El incremento +0,317 cambió de signo entre mitades. Más actualización no garantiza mejor selección. |
| [Atribución](nasdaq-selection-attribution-v1/README.md) y [participación BUY](nasdaq-buy-participation-v1/README.md) | La asociación a igual frecuencia justifica conservar la referencia. Frente a comprar siempre, el ahorro determina la ventaja reciente. La [identidad de Ridge](nasdaq-economic-participation-review-v1.md) limita lo que aporta cambiar la etiqueta de bruto a bilateral con las mismas entradas. |
| [Opening Path](nasdaq-opening-path-v2/paired.tsv) y [cierre previo](nasdaq-prior-session-closing-location-v1/README.md) | Orden de retornos de apertura, +0,190/−0,552 pb por sesión emparejada original/reciente. Ubicación del cierre muestreado, −1,007/−0,952. Existe información de trayectoria omitida, sin mejora estable en estas representaciones. |
| [Esperar](nasdaq-value-of-waiting-v1/README.md) y [detección secuencial](nasdaq-sequential-opportunity-v1/README.md) | Reevaluar abstenciones deterioró la referencia. A igual reloj secuencial, actualizar información restó 0,383/1,942 pb por sesión en la intersección triple. Más oportunidades de decisión produjeron compras adicionales de mala calidad. |
| [Horizon & Capture](nasdaq-horizon-capture-v1/README.md) y [horizonte corto](nasdaq-short-horizon-learning-v1/README.md) | Acortar a 29 minutos redujo las pérdidas tardías, con −0,765/−5,159 pb por compra resuelta. Al aprender ese horizonte, ninguna de las 19.853 revisiones cubrió siquiera el coste previsto. Son observaciones dependientes dentro de jornadas. |
| [Aprendizaje orientado a decisión](nasdaq-decision-focused-learning-v1/README.md) | +0,420/−1,971 pb por sesión. Omitir 151 compras explica casi toda la pérdida incremental reciente. Cambiar la ponderación puede aumentar el coste de abstenerse. |
| [HOLD/CLOSE](nasdaq-hold-close-v1/README.md) | El modelo mantuvo 449 de 450 compras. La única salida anticipada empeoró 90,05 pb. En 162 casos habría convenido salir antes, dato conocido después. Ni ese recuento ni la excursión máxima acreditan captura anticipable. |

## 2. Matriz de suficiencia informativa

| Clasificación | Información y cobertura acreditadas | Utilidad y límite |
|---|---|---|
| Utilizada y evaluada | USATECH.IDX/USD JForex M1 Bid/Ask. [Dic. 2013–nov. 2018](nasdaq-historical-coverage-recovery-v3/results.md), 102 bloques y 2.631.270 pares. [Dic. 2018–nov. 2021](nasdaq-raw-archive-v1/execution.md), 61 bloques y 1.577.340 pares. | OHLC y actividad por lado, calendario, estados de amplitud, retorno, volatilidad y coste. Incluyen contexto y periodos inactivos. La presencia de una marca temporal no garantiza negociación. Uso privado acotado, sin redistribución. |
| Utilizada y evaluada | [2022–25](nasdaq-ridge-p1-transfer-v1/README.md), 383.726 pares, 988 sesiones y 26 minutos de contexto. [2026 parcial](nasdaq-ridge-recent-2026/README.md), 28.488 pares, 73 aperturas de julio a octubre y 18 minutos de contexto. | Se conservan los perímetros de uso. Diciembre de 2021 ausente. Diciembre de 2026 fuera de evaluación. Un minuto de contexto no autoriza puntuar una jornada. |
| Utilizada parcialmente | Trayectoria M1, rango, estructura M5/H1/H4, brechas, relación entre sesiones, volatilidad a varias escalas, costes y [presión temporal](nasdaq-temporary-pressure-v1/README.md). | Reduced comprime 30 cierres en retorno y volatilidad más el gap. Pierde orden, extremos, asimetría y evolución de la horquilla. El spread del CFD mide una fricción del proveedor. En presión temporal, +1,515 pb brutos frente a 2,162 de cruce. Sin prueba de flujo institucional. |
| Disponible sin estudio específico acreditado | Marcas de spread antes de decidir y, cuando hay etiqueta, en ambos extremos. Existen cifras de coste previsto y de cruce bilateral modelado. | Queda sin acreditar la distribución prospectiva del error de coste en relación con el margen de decisión, especialmente en abstenciones. Distinguir fragilidad de ejecución de error direccional aportaría control económico sin seleccionar otra señal. |
| Parcial o insuficiente | [Intermercado](nasdaq-intermarket-context-v1/README.md), 101 prefijos sincronizados, 98 activos completos. [Piloto IEX](nasdaq-free-market-breadth-qualification-v1/README.md), seis fechas, cinco cortes por fecha, 613/613 referencias diarias y 2.220/3.065 M1 válidas. | La participación transversal distingue un índice impulsado por pocas acciones de un movimiento extendido. El contraste S&P no fue estable y faltan 845 M1 de componentes en la prueba IEX. Uso privado limitado a esa verificación. Ninguna serie completa de participación interna está admitida en Reduced. |
| Potencialmente útil sin acreditar | Volatilidad implícita de opciones (VXN) y sorpresas macroeconómicas con su publicación original. | Podrían distinguir incertidumbre anticipada de variabilidad realizada. No consta un archivo admisible con cobertura, hora de disponibilidad, revisiones y derechos de uso suficientes. Sin base para recomendar otra fuente gratuita o imputar valores. |
| No disponible con suficiencia | Secuencia de ticks simultáneos, profundidad, cola, fills y [fricciones completas](nasdaq-economic-feasibility-v1/README.md) para el reloj y tamaño objetivo. | M1 no identifica orden intraminuto, ejecución garantizada ni impacto. La cotización de OANDA US100, el collector y la Demo no sustituyen a JForex ni prueban cobertura hasta el cierre estadounidense. |
| Restringida | [P1 reclasificada con alcance limitado](nasdaq-ridge-p1-transfer-v1/amendment.md), prefijos denegados, otras reservas, Validation, embargo y HeldOut. | Solo resultados y soportes Development previamente admitidos. Ni existencia física ni cambio de proveedor amplían permisos. [Participación comercial](nasdaq-market-breadth-feasibility-v1/README.md) sin acceso y licencia acreditados para este alcance a USD 0. |

La evidencia de permisos es la de los expedientes originales. Falta acreditar el alcance de uso diario. La [API de JForex](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/IStrategy.html) ofrece ambas caras en `onBar` para instrumentos suscritos. [IBar](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/IBar.html) agrega volumen de los mejores precios de los ticks. Un cero se mantiene indeterminado. Ninguna de esas interfaces garantiza puntualidad ni capacidad de ejecución.

## 3. Valor económico y detectabilidad

Recuento contable de [periodos publicados](nasdaq-buy-participation-v1/periods.tsv). Puntos básicos por unidad de exposición, sin capitalizar. Cada población conserva su estimación. Los totales descriptivos sirven para conciliar el historial solicitado.

| Reduced BUY Only | Original | Reciente parcial |
|---|---:|---:|
| Compras resueltas, ganadas / perdidas | 113, 70 / 43 | 337, 203 / 134 |
| Abstenciones conocidas, incluidas SELL convertidas en efectivo | 1.129, incluidas 30 | 707, incluidas 67 |
| Participación entre jornadas comparables | 9,11 % | 32,34 % |
| Saldo bilateral en pb | +2.144,74 | +2.453,99 |
| Por compra / por sesión conocida | +18,980 / +1,727 | +7,282 / +2,351 |
| Por sesión conocida añadiendo 2 pb por compra | +1,545 | +1,705 |
| PF / drawdown aditivo en pb | 1,671 / 471,43 | 1,183 / 1.314,73 |
| MAE media / máxima sobre cierres M1 completos | 65,25 / 519,20 | 82,10 / 708,89 |
| Meses positivos / negativos / sin compra conocida / sin decisiones | 24 / 10 / 26 / 0 | 33 / 19 / 0 / 8 |

Coinciden 450 compras, 273 ganancias, 177 pérdidas, 60,67 % de acierto, +4.598,73 pb y +10,22 pb por compra. **57 meses positivos de 86 con exposición observada.** De los 120 meses, 15 con compras tienen cobertura parcial. Entre los 26 sin compras observadas, uno tiene ausencias. Los ocho sin decisiones son diciembre de 2021, enero a junio y noviembre de 2026. No se acredita rendimiento en meses sin evidencia. Las siete compras sin trayectoria completa sí tienen ambos extremos. La MAE usa 443 trayectorias.

**El riesgo cambia aunque se parezcan las tasas de acierto.** La mayor participación reciente elevó la media por sesión con mucha menos compensación por compra. El [año civil 2022](nasdaq-buy-participation-v1/periods.tsv) perdió 696,90 pb en 110 compras. El [diagnóstico de calibración](nasdaq-prior-session-closing-location-v1/calibration.tsv) da correlaciones lineales de la estimación bilateral con el BUY observado de 0,022 y 0,036 en las sesiones comparables. En compras recientes, previsión media +5,058 frente a +7,282 observados, raíz del error cuadrático medio 126,01 pb y correlación −0,006. La baja correlación dentro de la selección tampoco descarta por sí sola capacidad de separar comprar de abstenerse.

En el periodo reciente se conservó el 93,36 % del movimiento bruto de comprar siempre, con el 32,34 % de las compras. Se dejaron pasar 194,02 pb brutos y se ahorraron 556,71 pb en cruces. La diferencia bilateral fue +362,70 pb, calculada antes de redondear sus componentes. [Sin el mejor mes diferencial](nasdaq-buy-participation-v1/README.md) pasa a −439,74 pb. Frente a distribuir la misma cantidad de compras uniformemente en cada ciclo, la diferencia fue +1.897,26 pb, de los cuales −0,60 pb corresponden al coste diferencial. Son dos preguntas contables distintas. La segunda referencia usa proporciones retrospectivas, no iguala riesgo ni puede operarse tal cual.

| Contraste por sesión común, pb | Media original / reciente | Inferior unilateral 95 % reciente, bloques 5 / 10 | Efecto detectable al 80 % reciente, 5 / 10 |
|---|---:|---:|---:|
| Absoluto frente a efectivo | +1,730 / +2,355 | −1,065 / −0,877 | 5,07 / 4,80 |
| Selección a frecuencia equivalente | +1,808 / +1,821 | −0,975 / −1,064 | 3,97 / 3,79 |
| Frente a AlwaysBuy | +1,454 / +0,348 | −3,957 / −4,210 | 5,86 / 5,75 |

[Incertidumbre publicada](nasdaq-buy-participation-v1/uncertainty.tsv), 4.999 réplicas por longitud y muestra. En la muestra original los límites inferiores de selección son +0,560/+0,539. El intervalo del incremento sobre AlwaysBuy incluye cero. En la muestra reciente ambos límites inferiores del resultado absoluto bajo 2 pb extra son negativos. El remuestreo conserva las decisiones y la dependencia local. Omite incertidumbre de volver a ajustar, selección histórica del candidato, faltantes no aleatorios y regímenes nuevos. Las observaciones efectivas dependen del contraste. Los miles de barras o reevaluaciones no multiplican las sesiones independientes.

Para dimensionar el uso de una reserva, aun con 260 observaciones comparables hipotéticas y varianza de largo plazo reciente constante, multiplicar el efecto detectable por `√(1042/260)` da aproximadamente **7,59–7,96 pb por sesión** para selección y **11,50–11,73** frente a AlwaysBuy. Solo escala ilustrativa, con potencia del 80 % y alfa unilateral del 5 %. Las 260 fechas nominales incluirían cierres y ausencias. Una campaña corta puede revelar fallos de datos, coste o transferencia. Difícilmente confirmará por sí sola los incrementos observados.

## 4. Conciliación de cobertura

[Contrato de Ridge](nasdaq-conditional-expectation-v1/contract.md) y [extensión anual](nasdaq-ridge-annual-v2/contract.md). Cada sesión abierta entra en el denominador formal. La decisión requiere el contexto completo. Una etiqueta de mercado requiere además entrada y salida. El resultado de política se conoce si se acreditó una abstención o si la compra se resolvió. Cada mínimo es el techo del 95 % de las abiertas.

| Periodo diciembre–noviembre | Nominales | Abiertas | Contexto | Etiquetas | Resultado de política | Cobertura relevante |
|---|---:|---:|---:|---:|---:|---:|
| Entrenamiento inicial 2013–16 | 783 | 756 | 718 | 715 | No procede | 94,58 % |
| Evaluación original 2016–21 | 1.304 | 1.258 | 1.242 | 1.240 | 1.242 | 98,73 % |
| Evaluación reciente 2021–26 | 1.304 | 1.254 | 1.044 | 1.042 | 1.044 | 83,25 % |

3.391 fechas y 3.268 abiertas, con 123 cierres. El [registro de evaluación original](nasdaq-conditional-expectation-v1/README.md) informa 1.241 conocidas para Full porque su BUY de 03/07/2017 quedó censurado. Reduced se abstuvo en esa fecha y el 02/02/2018. También el 24/11/2023 y el 03/07/2025. En esas cuatro fechas falta el cierre, se conoce la abstención y no existe comparación con BUY. De ahí 2.286 decisiones, 2.282 etiquetas comparables y 226 decisiones ausentes. Las [710 etiquetas iniciales de gestión](nasdaq-hold-close-v1/coverage.tsv) añaden requisitos de 10:30 y 10:31. El anterior 1.233/1.260 de réplica direccional y el 738/782 de prefijos C2–C4 respondían a otras ventanas y denominadores.

### Primer entrenamiento

[Máscara histórica](nasdaq-conditional-expectation-v1/coverage.tsv) comprobada contra timestamps y actividad de los bloques sellados. Se conservan 228 + 238 + 249 etiquetas. Faltan **4** para 719. La exigencia de entrenamiento es acumulada. Los nueve entrenamientos siguientes superan el 95 %, desde 964/1.008 hasta 2.909/3.017.

- De 41 faltantes, cinco son las primeras aperturas sin cinco antecedentes dentro del perímetro. Las dependencias originales excluyen extender la serie hacia atrás.
- Otras 33 pierden contexto. Tres adicionales con contexto válido carecen de cierre el 31/12/2014, 02/11/2015 y 31/12/2015. Hay solapamientos entre marcas de entrada, salida y contexto. Un cierre ausente puede afectar a la misma sesión y a dos posteriores.
- De los 27.951 pares M1 únicos examinados, 159 registraron volumen cero en ambos lados en 18 sesiones de origen. Las dependencias propagan esas marcas hasta las 36 filas mencionadas. La máscara coincide con el registro original. De las 36, dieciséis dependen de una única marca fallida y veinte de varias. No hay evidencia de un error de extracción que devuelva cuatro etiquetas.
- De los 38 contextos ausentes, 21 conservan las tres columnas de Reduced, el spread y la etiqueta. El contrato común exige también las otras tres entradas. Retirarlas de la admisión cambiaría la población de ajuste y la política. **Cero recuperaciones demostradas bajo el contrato vigente.**

### Evaluaciones y alcance reciente

La evaluación original supera el mínimo en sus cinco ciclos. [Disponibilidad reciente](nasdaq-ridge-annual-v2/availability.tsv) y [cierres de ciclo](nasdaq-ridge-annual-v2/training.tsv) concilian 178 aperturas sin adquirir, cinco prefijos protegidos, 17 contextos denegados y diez jornadas sin actividad suficiente en marcas necesarias.

| Inicio del ciclo | Conocidas / abiertas | Mínimo | Brecha | Desglose de desconocidas |
|---|---:|---:|---:|---|
| Dic. 2021 | 223/252 | 240 | 17 | 22 sin adquirir en diciembre, 5 dependientes en enero, 2 por actividad |
| Dic. 2022 | 248/251 | 239 | 0 | 3 por actividad |
| Dic. 2023 | 249/251 | 239 | 0 | 2 por actividad |
| Dic. 2024 | 236/249 | 237 | 1 | 5 protegidas, 5 dependientes en octubre, 3 por actividad |
| Dic. 2025 | 88/251 | 239 | 151 | 156 sin adquirir en 2026 y 7 dependientes |
| Global reciente | 1.044/1.254 | 1.192 | 148 | 210 en total |

**Cumplir globalmente y por ciclo requiere al menos 169 resultados adicionales** (17 + 1 + 151). Es aritmética de cobertura, sin garantía de existencia ni permiso para elegir fechas. Las 1.044 conocidas sobre 1.071 autorizadas dan 97,48 %. Dentro de [2022–25](nasdaq-ridge-p1-transfer-v1/README.md) son 978/998 autorizadas o 978/1.003 abiertas, con 976 etiquetas. En 2026 son 66/73 autorizadas o 66/229 abiertas hasta noviembre. Las 75 fechas nominales autorizadas incluyen dos cierres completos. Aun cubriendo las 95 aperturas autorizadas del último ciclo, faltarían 144. Las autorizaciones de P1 y los contextos puntuales no conceden acceso general.

### Plan de resolución por bloqueo

Estimaciones de trabajo técnico. Toda intervención de datos queda pendiente. Cada fila se cierra al documentar la causa o recibir evidencia suficiente, sin perseguir indefinidamente el 95 %.

| Bloqueo | Resolución y condición de parada | Esfuerzo y coste |
|---|---|---|
| Etiquetas iniciales, 16 contextos originales ausentes y siete trayectorias recientes parciales | Conservar la máscara y los resultados conocidos. Las trayectorias afectan a excursiones. Reabrir solo ante una corrección verificable de la misma fuente y autorización para una versión separada. Un contexto anterior nuevo cambiaría el perímetro. | Diagnóstico cubierto. Si surge evidencia, 0,5–1 jornada para verificarla. USD 0 internos. |
| Diciembre de 2021 y 3–7 de enero de 2022 | La [selección anterior](nasdaq-ridge-p1-transfer-v1/eligibility.tsv) no incluye el mes ni todos los minutos de sus sucesoras. Una ampliación exigiría permisos y plan completo de prefijos, incluidas las cinco sesiones anteriores al inicio. | 2–4 h de delimitación si se autoriza. No comprar datos. |
| Ciclo 2024 | Preservar 24–26 y 29–30 de septiembre de 2025 y sus dependientes de octubre. Los otros fallos son 7–8 de julio y 27 de agosto de 2025. Los dos primeros dependen del cierre breve del 3 de julio. Solo una mejora acreditada en las marcas admisibles podría cerrar la brecha sin tocar reservas. | 1–2 h si llega una rectificación documentada, USD 0 internos. |
| Ciclo 2025 | El permiso de 2026 es insuficiente incluso con actividad perfecta. Las dependencias de los días 6–8 de julio y 3, 11, 15 y 16 de septiembre están detalladas en el [inventario](nasdaq-ridge-recent-2026/README.md). Primero demostrar por metadatos un perímetro lícito que alcance 239. Si no existe, detener la recuperación. | 2–4 h ante una ampliación legítima. Disponibilidad y coste externo sin acreditar, techo USD 0. |

Una intervención en las etiquetas históricas podría afectar a todos los ajustes posteriores. Cualquier resultado corregido requeriría su propio contrato. Se conserva el histórico publicado. **No recomiendo iniciar ahora una campaña de recuperación.**

## 5. Qué candidato se podría observar

Las 450 compras proceden de **diez ajustes**. Las pendientes del retorno y de la volatilidad de apertura cambiaron de signo entre ajustes. El último, ciclo iniciado en diciembre de 2025, se entrenó con 2.909 etiquetas anteriores al 01/12/2025. Le corresponden solo **31 compras en 88 sesiones conocidas**. Tampoco hay un ajuste anual de diciembre de 2026 identificado en esta serie.

Propongo observar el último ajuste publicado a precisión fija, sin actualizarlo. Esto mediría transferencia de una política estática fuera de su ciclo. Para evaluar el procedimiento anual haría falta una autorización distinta con corte, soporte y regla de actualización predefinidos. La cobertura incompleta de 2026 hace especialmente importante esa distinción.

| Columna de Reduced | Media | Escala poblacional | Pendiente estandarizada |
|---|---:|---:|---:|
| gap | 4,841934529 | 77,755275624 | 1,427343655 |
| opening | 1,113383212 | 41,853929852 | 2,415188465 |
| openingRV | 37,230521760 | 19,319930226 | 2,339814287 |

Intercepto 2,157575713 pb, spread final medio de entrenamiento 1,717674129 pb, λ = 1. En [models.tsv de V2](nasdaq-ridge-annual-v2/models.tsv) corresponden las columnas `reduced_*` junto a `center_*`, `scale_*`, `intercept` y `spreadExit`. SHA-256 `39291998d968890c822bb98852a8ea9382ced79652176fc5c392ee7b2213c181`. Los [ajustes originales](nasdaq-conditional-expectation-v1/models.tsv) y los cinco recientes coinciden con los diez controles [Reduced](nasdaq-decision-focused-learning-v1/models.tsv).

A nueve decimales, la identidad lineal frente a las puntuaciones históricas tiene residuo absoluto máximo inferior a 0,000000006 pb y la de coste inferior a 0,000000001 pb. La distancia mínima observada a la frontera BUY es 0,003388112 pb. El residuo es insuficiente para cambiar cualquiera de las 2.286 decisiones conocidas. En una jornada nueva próxima a la frontera, el paquete debe fijar de antemano cuál es la precisión de referencia. Esto verifica la exportación frente a registros existentes. Quedan pendientes el sello de esa convención y la prueba de recepción en plazo. No se ha certificado equivalencia binaria con coeficientes sin redondear.

### Contrato de observación propuesto, pendiente de Santiago

1. **Admisión previa.** Identificador independiente, hash de política, coeficientes, código, calendario de contado y proveedor, fechas y dependencias permitidas, guardas de recursos, UTC sincronizado y zona `America/New_York`. Verificar instrumento, sesión Demo local y suscripción de datos. Las guardas del monitor fechado exigen como mínimo 10 GiB de disco libre, 3 GiB de RAM disponible y 6 GiB de margen de compromiso. Sin conectores de órdenes. Sin reutilizar permisos, proceso, rutas de escritura ni registros de RidgeDec31, que usa Full 2020 con seis predictores. La autorización de una sesión no se hereda.
2. **Información antes de decidir.** M es el promedio de Bid y Ask del mismo extremo. O representa la apertura de las 09:30 y C el cierre efectivo de contado. Usar las cinco aperturas de mercado precedentes, sin saltar faltantes. Exigir O de t−5, C de t−2, O y cierres a cada hora entera desde 10:00 hasta C de t−1, y las 30 M1 actuales de 09:30 a 09:59 inclusive. La marca M1 se identifica por apertura UTC y su cierre se admite al completar el minuto y recibir ambos lados. Conservar el filtro de disponibilidad de las seis variables, aunque solo tres puntúen. Son 40 pares disponibles al decidir, 37 si la sesión anterior cerró a las 13:00. Verificar bilateralidad, identidad temporal, actividad, suspensiones y coherencia OHLC.
3. **Decisión y sello.** T es el cierre de 09:59 recibido desde las 10:00 ET. Con `R(a,b) = 10000 ln(b/a)`, usar gap = R(C anterior,O), opening = R(O,T) y openingRV = raíz de la suma de cuadrados de R sucesivos desde O por los 30 cierres. Pronóstico bruto = intercepto + suma de pendientes por variables estandarizadas. Coste previsto = (spread de T en pb + 1,717674129)/2, con spread = 10000(Ask−Bid)/M. BUY solo si el pronóstico supera estrictamente coste previsto + 2 pb. En otro caso válido, ABSTAIN. Antes de las 10:01 ET deben quedar verificados el sello y su recibo, vinculados a las entradas y sus horas reales de recepción. Una llegada tardía produce N/D. Prohibido reconstruir una predicción prospectiva.
4. **Medición.** Entrada virtual al Ask Open de 10:01, acreditable al completarse esa M1. Salida Bid Close de 15:59 o 12:59 al cierre efectivo. Resultado en pb = `10000 × (Bid final − Ask inicial) / M inicial`. El resultado ya incorpora el cruce una vez. El margen solo afecta a la decisión. Sensibilidades separadas de 1 y 2 pb. Sin tamaño, SL, TP ni órdenes. En una abstención válida registrar cero de política. Ante BUY sin entrada verificable o salida ausente, distinguir entrada desconocida y censura, conservando la decisión.
5. **Control indispensable.** Presupuestar también los dos pares finales en las abstenciones para medir AlwaysBuy y oportunidad sacrificada, con permiso expreso para los datos y sin comprar. El monitor fechado de Ridge termina al abstenerse. Copiar ese comportamiento impediría identificar selección. El diseño comparativo requiere 42 o 39 pares por día. Solo reutilizar prefijos cuya autorización lo permita. Un control sin extremos queda N/D. No exigir trayectoria futura para validar una decisión previa. MAE completa requiere permiso adicional para el camino M1.
6. **Custodia y revisión.** Separar entradas, sello, recibo de aceptación, extremos, resultado e incidentes en registros privados inmutables encadenados por hash. Verificar timestamps del proveedor, recepción, desfase, duplicados, integridad, jornadas incompletas y reproducción por un segundo verificador. El hash local por sí solo no prueba anterioridad. Cada mes conciliar abiertas, cobertura, resolución, BUY, abstenciones, N/D, ganadoras, perdedoras, ganancias y pérdidas en pb, media por sesión y compra, PF, drawdown acumulado sin reiniciar, tiempo expuesto, estrés y fallos. Marcar saldos parciales y riesgo intradía desconocido. Priorizar el diferencial emparejado frente a AlwaysBuy con expectativa absoluta positiva. Igual frecuencia queda descriptiva. Sin ajustes por resultados mensuales.

### Límite de gobernanza

La [propuesta de validación](nasdaq-quantitative-validation-protocol-v2.md) contempló P-VAL-01 del 04/01 al 31/12 de 2027 para cribado de otra familia. El [prerregistro pendiente](nasdaq-profitability-baseline-v1.md) y la [separación de poblaciones](nasdaq-strategic-discovery-v1/README.md) exigen resolver finalidad, custodia y exposición. No hay una ventana diaria independiente habilitada aquí. Siguen cerrados el embargo del 01 al 09/01/2028 y P-HO-01 del 10/01/2028 al 04/01/2030. [ADR 0033](../decisions/0033-propose-isolated-nasdaq-independent-evaluation.md) sigue propuesto.

Si Santiago quisiera utilizar parte de P-VAL-01, exigiría antes una enmienda expresa con censo futuro sin sustituciones, prefijos incluidos los de 2026, conflictos con su propósito original, candidato único, coste, potencia, criterios de cierre, custodio y política de liberación. Sigue pendiente acreditar un custodio independiente o aprobar una alternativa que delimite la independencia perdida. La [separación funcional admitida en otra réplica](nasdaq-opening-range-directional-replication-v1-execution/clearance.md) no se transfiere. Recomiendo supervisión técnica diaria con indicadores de integridad y disponibilidad, resultados económicos mensuales sellados bajo custodia y lectura económica solo en el corte aprobado. Si el equipo de desarrollo conoce decisiones o saldos, registrar la exposición y retirar cualquier pretensión de independencia para desarrollos influidos. No incorporar esas fechas a entrenamiento. Sin aprobación, limitarse a preparación fuera de la reserva.

## 6. Camino a Demo 1.1

Estimaciones de ingeniería en jornadas de una persona, sujetas a revisión. No incluyen espera de mercado, aprobaciones, datos nuevos ni compromisos de fecha. USD 0 adicionales con la infraestructura disponible. Un requisito de pago detendría ese alcance.

| Etapa y objetivo | Entregable, dependencia y esfuerzo | Criterio de cierre e incertidumbre resuelta |
|---|---|---|
| **A · Consolidar la referencia** | Tras aprobación, un paquete aislado de inferencia fija, manifiesto de permisos y faltantes, pruebas sintéticas de calendario, reloj, redondeo, cierres breves e interrupciones. Reutilizar los registros congelados y el diseño del monitor. 2–3 jornadas. | Verificar paridad de cada ajuste con sus registros y del último con sus 88 casos, incluidos los límites de redondeo. Ante datos ausentes debe registrar N/D. Probar sello previo, horario de verano e idempotencia. Inventario de cobertura cerrado con bloqueos explícitos. Resuelve identidad y reproducibilidad. |
| **B · Observar en sombra** | Requiere A, autorización fechada, admisión jurídica y temporal, separación de custodia y excepción técnica explícita si persiste el bloqueo histórico. Lector independiente, registro comparativo y conciliador. 2–4 jornadas de preparación y 1–2 h por cierre mensual, además de supervisión diaria y tiempo real de observación. | Cerrar con todas las jornadas contabilizadas, incidencias y controles reproducibles. Un fallo de causalidad detiene la admisión afectada. Contraste y precisión solo al corte. Distingue viabilidad diaria y transferencia del ajuste fijo. Un resultado insuficiente permanece inconcluso. |
| **C · Evolucionar ML solo con fundamento** | Ficha de una única carencia observable en Development, mecanismo económico, permiso, comparador, tamaño de efecto plausible tras costes, potencia, multiplicidad y descarte. 0,5–1 jornada de decisión. | Sin información incremental acreditada o magnitud útil para la muestra, cerrar la propuesta sin entrenar. Si pasa, pedir aprobación para un solo estudio separado. No consumir resultados reservados para diseñarlo. No es obligatorio construir otro modelo. |
| **D · Resolver admisión a Demo 1.1** | Expediente de versión, aprobación de riesgo, equivalencia de instrumento y ejecución, costes verificables, validación independiente y plan de aislamiento, parada y reversión. 2–3 jornadas para revisar admisión con evidencias completas. Integración posterior por estimar. | Exigir expectativa económicamente material tras costes y estrés, mejora frente al control, estabilidad temporal y robustez a concentración, potencia suficiente y límites de pérdidas aprobados. Sin evidencia de transferencia, riesgo o validación, la integración sigue bloqueada. |

Para una eventual evaluación financiera, mantener los [pisos de suficiencia](nasdaq-conditional-expectation-v1/contract.md) de 95 % por ajuste acumulado y cobertura global y por ciclo, 90 % de resolución, 60 desenlaces y 30 bloques informativos disjuntos. Preservar PF superior a uno, expectativa por exposición y mitades positivas, mediana positiva de meses completos con exposición y resistencia al retirar mejor compra y mejor mes. Fijar antes de abrir datos el mínimo de negocio, el contraste incremental, los límites inferiores exigibles bajo dependencia y estrés, y el presupuesto de riesgo, incluidos dimensionamiento, Stop Loss obligatorio para órdenes, límites de pérdida y drawdown. Separar integración observacional de cualquier permiso de ejecución supervisada. Exigir pruebas de desconexión, duplicados, recuperación y reversión, además de autorización humana de versión conforme a [ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md). Ningún umbral monetario está aprobado aquí. Una observación técnica satisfactoria no levanta los bloqueos históricos ni autoriza órdenes.

**Decisión solicitada a Santiago y ChatGPT.** Priorizar únicamente A. La delimitación de permisos y la paridad de inferencia pueden hacerse juntas porque determinan si tiene sentido solicitar el uso de una reserva prospectiva. A se considera terminada aun cuando el dictamen de admisión sea negativo. No iniciar B, nuevas fuentes, entrenamiento ni integración por continuidad automática.

## 7. Trazabilidad de la revisión

- Verificación de SHA-256 de 93 tablas en los doce expedientes vinculados de Ridge V1, anual V2, atribución de selección, participación BUY, Opening Path, espera, secuencial, horizonte, horizonte corto, cierre previo, decisión y HOLD/CLOSE. Los pares privados de V1, V2, decisión y gestión coinciden con sus manifiestos. Cotejo de coeficientes, costes, márgenes y recuentos sobre resultados existentes. Sin reentrenar, simular nuevas decisiones económicas ni recalcular retornos.
- El código de V2 incorporó una [corrección documentada del agrupamiento mensual](nasdaq-ridge-annual-v2/README.md) tras el sellado. Se verificó la fuente LF publicada `0f16b88f…` y se reprodujo la huella ejecutada `7ef700f0…` revirtiendo solo esa expresión en memoria. No se ejecutó el programa ni se alteró el archivo.
- [Lectura de origen](../../tools/research/nasdaq_closing_pressure.py), [máscara temporal](../../tools/research/nasdaq_conditional_expectation.py) y [extensión](../../tools/research/nasdaq_ridge_annual.py). Se verificó la cadena de metadatos de los 102 bloques iniciales y las huellas de los 122 CSV que cubren el primer entrenamiento. En su rejilla de M1 se contrastaron solo tiempo y actividad. Para cada apertura se comprobaron los minutos 0–29, 31, el final y los cierres horarios previos requeridos, trasladando las dependencias por ordinal de apertura. Sin leer precios de reservas ni publicar series.
- Referencia técnica local de solo lectura del 31 de diciembre, SHA-256 del manifiesto `ec470e3b5e70f0d2c3e39aed749373d2262c5ab348396ae9b0653f52b9e9662f`. Cotejo de sus cinco componentes. Sin iniciar el monitor ni efectuar preflight operativo. Se revisó la interfaz pública de JForex, sin consultas de mercado. Este informe es una recomendación técnica pendiente de contraste humano.
