# Nasdaq Integrated V5 · protocolo de evaluación económica independiente V1

Diseño técnico fijado el 23 de diciembre de 2026 antes de la nueva reproducción.
Propuesta pendiente de ratificación. Ningún criterio de promoción aprobado.
Es una replicación retrospectiva anterior a Development. No sustituye a
Validation ni a HeldOut cronológicos, no se consume ninguno de ellos.
Aplican el [ADR 0033 propuesto](../decisions/0033-propose-isolated-nasdaq-independent-evaluation.md),
el [contrato V4](nasdaq-integrated-v4-independent-economics-v1-protocol.md),
el [freeze V5](nasdaq-integrated-v5-causal-lifecycle-v1-freeze.json)
y su [handoff](nasdaq-integrated-v5-causal-lifecycle-v1.md).
Toda modificación tras exposición requiere otra población intacta.
El candidato sigue en `candidate / human_validation_required`.

## Matriz cerrada y unidades

Un registro por fecha y configuración, reserva única y como máximo una posición.
Las 24 identidades V5 y cuatro controles V4 son exactamente los del freeze.
Estimación por separado para cada uno. En cada ventana, X es V4 objetivo B,
A y B son V5 objetivo de sesión B, SC B1, P1-T1, SL-A, TP-A y TP-B estáticos
respectivamente. La etiqueta interna QualityPolicy.A del adaptador V4 conserva
el TP-B original de V4. No reinterpreta su salida.
Ventana principal [08:30,11:00), secundaria [08:30,11:30) en America/Bogota.
Atribución descriptiva por sustitución individual de objetivo A, SC B2 u
original, P0-T0 o P1-T0, siempre con ambos TP. Entregar todos los brazos
a la vez, incluidos los negativos. No combinar capitales ni elegir ganador.

Predeclarar una familia unilateral de cinco preguntas en la ventana principal.
La métrica primaria es el R bruto medio por sesión observable. Contrastar
A−X, B−X y B−A sobre las mismas fechas observables, además de A y B frente
a cero. H0 en cada caso es media ≤ 0. Ningún margen de superioridad clínica
o promoción implícito. Comparar también las tres parejas en la ventana secundaria,
y cada principal frente a su homólogo de la otra ventana. Todo ello, frecuencia,
costes, robustez y atribución son diagnósticos. No rescatan una prueba fallida.

## Población, disponibilidad y censura

El [alcance nominal](nasdaq-integrated-v5-independent-economics-v1-inventory.json)
no es un sello de datos. Admitir solo tras el procedimiento de custodia,
autorización y calendario fechado. Contabilizar cada fecha una vez aun ausente.
Independencia desconocida, conflicto de identidad, sustitución, duplicado
contradictorio, exposición o hash incorrecto bloquean el expediente hasta
revisión independiente. Exclusiones por calendario, cobertura o exposición
documentadas y fijadas antes de resultados, sin reemplazo ni selección económica.
Cierre completo acreditado sale del calendario de mercado. Sesión especial sin
ventana, hueco requerido, origen, offset, alineación o disponibilidad insuficientes
quedan identificados sin retorno. Registrar la causa incluso en una abstención.

Solo Development usa la proyección nominal +3 una vez. En custodia preservar
enteros de servidor, apertura y cierre, offset fechado y UTC, Bogotá, instante
modelado y observación real separadamente. Exigir la historia H4 desde inicio
del alcance y piso de prefijo de 40 h. Mantener diagnósticos H4 contextuales.
H1 completo desde 17:00 de la víspera hasta 08:00, M5 y M1 desde 02:00
hasta el último cierre estrictamente anterior al corte respectivo. Exigir
continuidad hasta 11:30 para gestión o censurar al primer hueco. A partir de
11:30 continuar hasta primer hueco M1, límite de inventario o medianoche local.
Sin rellenar, resolver con cierres futuros, atribuir recibos reales ni reiniciar
contexto por año. Una réplica requiere contrato temporal acreditado, o hipótesis
condicional fechada separadamente aprobada antes de lectura por el motor.

Abstención y rechazo observado sin posición valen 0 por sesión, sin inventar
un trade. Falta de cobertura, entrada indeterminable, colisión ambigua e
incompleta no tienen retorno. Informar cobertura entre días de mercado,
frecuencia entre días cubiertos y resolución entre aperturas. Media de sesión
sobre retornos disponibles y esperanza de trade solo sobre cierres. PF sin
pérdida queda indefinido. Drawdown en R realizado desde cero por cierres,
sin valoración flotante. MAE/MFE en R y minutos observados según trayectoria
congelada, también en posiciones censuradas como exposición parcial. Publicar
serie fechada, pérdidas, periodos, signos, grupos, mayor y dos mayores
ganadoras sobre suma firmada si positiva, suma sin la mejor y cada omisión.
No interpretar una cuota superior al 100 % como participación sobre ganancias.

Comparar por fecha, paquete, horizonte y configuración. Separar aperturas
exclusivas, sustituciones, coincidencia de clave, dirección, realineación,
entrada, pivote y riesgo previo al TP. Una posición idéntica no puede resolver
de dos maneras. Diferencia estricta de TP solo en aperturas coincidentes
resueltas en ambas. Descomponer el total observable en diferencias por
apertura exclusiva, ganancias y pérdidas en días con ambas abiertas.
Informar aparte completitud y exposición observada. Las omisiones de pares
son explícitas. No restar acumulados con distinta censura.

## Incertidumbre y suficiencia

Conservar calendario ordenado común y máscara de faltantes en cada réplica.
[Remuestreo por bloques de series](https://stat.ethz.ch/R-manual/R-devel/library/boot/html/tsboot.html)
móviles contiguos no circulares de 5 y 10 sesiones, 49.999 réplicas por tamaño,
semilla 20261203, ResearchBlockPlan compartido. Intervalos básicos por cuantiles
empíricos de rango superior, bilateral 99 % descriptivo y límite inferior
unilateral 99 % por hipótesis, [Bonferroni](https://www.itl.nist.gov/div898/handbook/toolaids/pff/E-Handbook.pdf#page=2122)
0,05/5. Exigir concordancia de ambos tamaños. No reducir la familia por
datos faltantes. Mantener denominadores pareados en cada remuestreo.
Una observación por fecha, sin asumir independencia entre configuraciones.
Diagnóstico inconcluso si hay réplicas indefinidas, degeneración, censura o
cobertura que impidan identificación, dependencia de régimen no controlada,
o si el signo depende de la mejor fecha. Incertidumbre de cola especialmente
alta con pocas posiciones. La dependencia entre bloques sigue siendo un riesgo.

Pisos de planificación V4 por brazo de cada contraste de 95 % de cobertura,
90 % de resolución, 60 cierres y 30 bloques completos disjuntos de cinco
sesiones con cierre. Comprobar también denominadores comunes. Para un efecto
de diseño de 0,02 R por sesión, potencia objetivo 80 %, factor 1,25, fracción
útil 0,95, planificar con desviaciones 0,20 y 0,475 y volver a calcular con
la dispersión Development de cada serie y diferencia. Para suficiencia usar
el máximo de 0,20 y la dispersión de la serie Development correspondiente,
más los pisos. Mostrar siempre estrés 0,475. No es un umbral de promoción.
Solo antes de revelar resultados, si el inventario ciego no alcanza el tamaño
o la resolución prevista, considerar años completos anteriores desde 2021
hacia atrás, sin solapar prefijos, con nuevo alcance firmado antes de adquirir.
Sin ampliación automática, sondeo de resultados ni parada anticipada.
Si los pisos fallan al final, declarar insuficiencia sin añadir fechas.

## Costes y decisión

Aplican [NasdaqDemoExecutionCosts](nasdaq-demo-execution-costs-v1.md) y la
[calificación](nasdaq-integrated-v5-independent-economics-v1-qualification.md).
Riesgo precio absoluto entre apertura y SL, riesgo en dinero solo con contrato,
tamaño y conversión aplicable. No hay fuente de costes aprobada en este lector.
Sin toda la evidencia, NetR permanece nulo. Sensibilidad hipotética de 0,05
y 0,10 R por cierre una sola vez, sin alterar trayectorias ni confundir con fills.
Ningún resultado autoriza señales, admisión, broker o despliegue.
