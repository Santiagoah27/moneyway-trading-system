# Enero de 2027 · Propuesta de desarrollo económico

**Para deliberación entre Santiago, ChatGPT y Codex. Pendiente de consenso.**
Base de revisión del 30 de diciembre de 2026 en `dev`,
`20ca4ebdd6366b40178ea1e02001c52c01a854ee`. Rige el
[ADR 0034](../decisions/0034-adopt-economic-decision-system-mandate.md).
Este documento no autoriza desarrollo, accesos, experimentos ni promoción.
La [campaña aprobada](../research/nasdaq-reduced-shadow-v1/conditional-approval.md)
conserva su propio contrato. Presupuesto adicional de USD 0.

## Decisión propuesta

Priorizar dos entregables que se puedan comprobar por separado. El primero es
la conciliación íntegra de las 19 fechas con todas las incidencias. El segundo
es decidir si hay información suficiente para aprender **cuánto se puede perder
al participar**, además de estimar el retorno medio. Reservar un espacio pequeño
para delimitar Forex, sin abrir un segundo programa experimental.

Coincido con ChatGPT en estabilizar primero la observación, estudiar el riesgo y
cerrar enero con una decisión explícita. Cambiaría tres prioridades.

- El seguimiento requiere atención diaria hasta el cierre del 29. Ya existen
  [asientos, métricas y acumulados](../../tools/research/reduced_shadow_v1/ledger.py).
  Basta una vista de lectura sobre el parte liberado si ayuda a detectar errores.
  Evitar un segundo cálculo, un panel en vivo o automatizar el permiso humano.
- Antes de dimensionar, distinguir la pérdida al cierre, el recorrido adverso y
  el riesgo monetario de una orden. La campaña solo permite medir la primera y
  el drawdown de resultados diarios. El [dimensionador existente](../research/nasdaq-demo-risk-sizing-v1.md)
  presupone protección estructural, presupuesto, contrato y restricciones de
  cuenta. Reduced carece de esas definiciones operativas.
- Mantener selección como referencia, riesgo como única pregunta nueva de
  aprendizaje y adaptación como vigilancia descriptiva. Aplazar cambios de
  frecuencia de entrenamiento, filtros, SL, TP y reglas de salida. Limitar
  Forex a las lagunas que puedan cambiar una decisión futura.

## Evidencia que cambia la prioridad

| Hecho publicado | Consecuencia para enero |
|---|---|
| [Consolidación](../research/nasdaq-reduced-buy-v1/README.md) · 450 compras pertenecen a diez ajustes. El congelado de diciembre de 2025 tuvo 31 BUY y 57 ABSTAIN conocidos en el ciclo asignado. | No atribuir los diez ajustes al candidato fijo ni fijar una cuota mensual. |
| [Atribución BUY](../research/nasdaq-buy-participation-v1/README.md) · del periodo original al reciente parcial, participación comparable 9,11 % a 32,34 %, resultado bilateral por compra +18,980 a +7,282 pb, drawdown aditivo 471,43 a 1.314,73 pb. | Una media positiva por sesión puede convivir con mucha más exposición y deterioro del riesgo. Medirlos juntos. |
| [Suficiencia](../research/nasdaq-economic-information-sufficiency-v1.md) · el diferencial reciente de +362,70 pb frente a AlwaysBuy incluye 556,71 pb ahorrados en cruces. Al retirar el mejor mes diferencial queda −439,74 pb. | Separar selección, ahorro y concentración. Comparar también con el mismo número de compras repartidas por ciclo, referencia contable retrospectiva. |
| [Incertidumbre](../research/nasdaq-buy-participation-v1/uncertainty.tsv) · en 1.042 sesiones recientes emparejadas, +0,348 pb/sesión frente a AlwaysBuy y +1,821 a frecuencia equivalente. Efectos detectables al 80 % de 5,75–5,86 y 3,79–3,97 pb respectivamente. | Evidencia insuficiente de superioridad. Estas escalas históricas no son objetivos de rentabilidad ni potencia del nuevo problema. |
| [Decisión ponderada](../research/nasdaq-decision-focused-learning-v1/README.md) · las compras omitidas explican casi todo el deterioro reciente. [HOLD/CLOSE](../research/nasdaq-hold-close-v1/README.md) cambió una de 450 salidas. | Un recorte de pérdidas que también recorta las mejores compras puede empeorar el saldo. Exigir siempre la contrapartida económica. |

El primer entrenamiento tuvo 715 etiquetas de 756 abiertas frente a 719
exigidas. En el periodo reciente parcial se conoció la política en 1.044 de
1.254 abiertas. Cuatro abstenciones entre ambos periodos carecen de extremo
comparativo. Conservar `CoverageBlocked`, denominadores y censuras. Cualquier
reutilización de Development requiere comprobar que el permiso abarca el nuevo
uso. La reclasificación anterior de fechas P1 no constituye permiso general.

## Distribución y calendario

Presupuesto orientativo de **40 horas técnicas activas**, con revisión si
surgen incidencias. 26 h para Nasdaq y aprendizaje (65 %, unas 16 h para
seguimiento y 10 h para la propuesta estadística), 12 h para riesgo y requisitos
de Demo 1.1 (30 %) y hasta 2 h para Forex (5 %). Se cuenta el trabajo humano y
técnico activo. La disponibilidad supervisada de la estación durante las 19
jornadas es adicional. El 18 de enero queda fuera del censo.

| Semana Bogotá | Nasdaq / riesgo / Forex | Entrega comprobable y decisión |
|---|---:|---|
| 4–8 | 9 / 2 / 0 h | Preflight inicial a las 08:45 del 4. Conciliar las cinco fechas, tiempos, pares, sellos, permisos, incidencias, custodia y AlwaysBuy. Medir minutos de intervención. Fijar la pregunta de aprendizaje antes del primer parte económico si hay consenso. |
| 11–15 | 5 / 5 / 0 h | Diez fechas contabilizadas. Especificar medición de pérdidas y costes, cobertura del recorrido, supuestos y decisiones pendientes del propietario. Entregar un ejemplo sintético conciliable si se autoriza desarrollo. |
| 19–22 | 4 / 2 / 2 h | Catorce fechas contabilizadas. Presentar una sola ficha de aprendizaje con detectabilidad y dictamen de viabilidad. Inventario Forex condicionado. Si falta estabilidad, devolver esas horas a Nasdaq. |
| 25–29 | 8 / 3 / 0 h | Conciliar las 19 fechas tras el cierre efectivo del 29. Informe técnico, económico y de exposición humana, matriz de requisitos para Demo 1.1 y decisión solicitada para febrero. |

**Protección diaria.** Antes de las 09:00 comprobar ambas sesiones de mercado,
permisos, reloj, restauración, índice, lector fechado y recursos. Mantener 10 GiB
de disco, 3 GiB de RAM y 6 GiB de margen de compromiso. Reservar la estación
desde el preflight hasta la conciliación. Posponer cargas intensivas y reducir
primero el trabajo paralelo. Ante conflicto se suspende según el contrato.
Si falta preparación al primer preflight, detener el piloto para decisión de
Santiago. No reponer días, repetir Start, reparar decisiones ni prolongar el mes.

**Separación.** Conservar candidato, lector, censo, margen y política congelados.
Solo parte posterior al cierre y verificación. Registrar quién vio qué, cuándo y
qué decisiones de investigación pudo influir. Separar ese registro del diseño
histórico. Si ya se conocieron resultados, declarar exposición y posponer
cualquier decisión que dependa de ellos. Nunca usar enero como entrenamiento,
selector ni desempate. No consultar febrero, incluidos sus cinco primeros días
de contexto potencialmente dependiente. Mantener el resto de P-VAL-01,
embargo, HeldOut, RidgeDec31 y servicios operativos intactos.

## Única propuesta de aprendizaje para revisión posterior

**Pregunta.** A las 10:00 ET, ¿aportan el gap y el retorno de apertura información
sobre la pérdida bilateral esperada de una compra hasta el cierre, adicional a
la volatilidad de apertura y el coste previsto? Esto separa una posible mejora
de riesgo de una simple predicción de días más volátiles.

1. **Magnitud.** Para cada sesión con ambos extremos autorizados, sea
   `Y = 10.000 × (Bid de cierre − Ask de entrada a las 10:01) / medio de entrada`
   en pb. Proponer `L = max(−Y, 0)`. Incluye la frecuencia y gravedad de la
   pérdida. Una ganancia observada tiene L cero. Un extremo ausente implica N/D.
   Medir también sesiones con abstención válida y control completo para evitar
   entrenar solo sobre una selección del modelo. El cruce ya está en Y. Los
   2 pb de margen de Reduced no se descuentan.
2. **Contraste único.** Proponer un estimador lineal regularizado de L con
   información ya observable frente al mismo estimador con solo volatilidad de
   apertura y coste previsto. Mismas filas, horizonte, normalización de entrenamiento
   y cortes cronológicos anuales expansivos. Ningún cambio de decisión. Como
   control descriptivo, pérdida media del entrenamiento. No ensayar variantes.
3. **Detectabilidad antes de ajustar.** Proponer como métrica primaria la
   reducción media emparejada del error cuadrático de L por sesión (pb²).
   Usar bloques temporales y reajuste dentro de cada réplica. Antes de evaluar,
   acordar una mejora mínima útil, estimar la dispersión del contraste con
   información previa admisible y documentar escenarios si falta esa dispersión.
   Como aproximación de planificación, MDE al 80 % y alfa unilateral del 5 %
   ≈ 2,486 × error estándar por bloques. No trasladar el MDE de retornos a
   errores cuadrados. Sin precisión justificable, aplazar o solicitar únicamente
   estimación exploratoria.
4. **Interpretación.** Exigir mejora frente al control, calibración en pb,
   consistencia entre periodos, estabilidad ante extremos y dependencia
   temporal. Cerrar la especificación si falla de forma consistente, declarar
   inconclusa si domina la incertidumbre. Corregir solo defectos reproducibles.
   Una mejora estadística permitiría proponer otra evaluación económica
   previamente aprobada. No convertir la predicción en veto, tamaño o salida.
   Cualquier futura política deberá superar a Reduced en sesiones comunes
   después de costes, contando ganancias omitidas y riesgo asumido.

La pérdida esperada puede crecer solo porque crece la amplitud del mercado.
Para una misma compra, `L = (|Y| − Y) / 2`. Una predicción acertada de L puede
coexistir con un rendimiento esperado favorable. Esta es la razón para
comparar contra volatilidad y para mantener separada la decisión de exposición.
No se afirma información nueva ni se solicita entrenar en esta revisión.

## Riesgo, Forex y salida hacia Demo 1.1

**Medición inmediata propuesta.** Reutilizar los asientos de política y
AlwaysBuy. Separar coste previsto, cruce modelado observable y costes de
ejecución desconocidos. Comprobar el error de estimación del cruce frente al
margen de decisión, incluyendo abstenciones con extremos completos. Desglosar
resultado y distribución de pérdidas, concentración, drawdown aditivo al
cierre y sensibilidad de 1 y 2 pb adicionales por operación. Las 443 trayectorias
históricas completas de 450 compras permiten describir excursiones en su propio
perímetro. El muestreo de enero no admite inferir la excursión adversa
intradía, un stop ejecutable o una pérdida máxima garantizada.

**Forex condicionado.** Tras los diez primeros días contabilizados, exigir
reproducción de cada decisión liberada, incidencias clasificadas, ausencia de
bloqueos técnicos o de custodia abiertos y tiempo sobrante. Reutilizar la
[especificación](../strategies/forex/strategy-specification.md), el
[catálogo](../strategies/forex/rule-catalog.md), las
[21 preguntas abiertas](../strategies/forex/open-questions.md), los
[seis casos](../strategies/forex/reference-cases.md) y la
[definición declarativa](../../src/backend/MoneyWay.Application/StrategyDefinitions/Forex/MoneyWayForexStrategyDefinition.cs).
El catálogo contiene 38 identificadores y el código declara 17 reglas sin
evaluarlas. No inferir 21 defectos por diferencia de recuentos.
Preservar dirección y zona semanales, interacción, alineación diaria, patrón
H4, ruptura, retest, confirmación inferior, entrada y protección. Entregar una
página sobre evidencia faltante, inventarios autorizados, costes, reloj y
posible etiqueta económica. Si faltan geometrías o datos acreditados, dejar
pendiente. Sin adquisición, nuevo motor ni segunda línea de aprendizaje.

**Cierre del 29.** Informar aperturas, sellos puntuales, decisiones, abstenciones,
N/D, censuras, compras resueltas, ganancias, pérdidas, expectativa por operación
y sesión, PF, drawdown, costes y diferencial emparejado con AlwaysBuy. Separar
pérdidas evitadas y ganancias sacrificadas. Comparación desconocida si falta un
extremo, incluso con ABSTAIN válido. Registrar métricas indefinidas como N/D.
Los USD 10.000 constantes son ilustrativos. Para un 95 % de cobertura sobre 19
se necesitan 19 resultados de política conocidos. Aun con 19, no se alcanzan
60 resoluciones ni 30 bloques informativos. No decidir continuidad por el signo
del saldo. Una nueva observación requeriría autorización y perímetro propios.

**Camino a Demo 1.1.** Primero comprobar fiabilidad de la observación y
resolver o mantener explícitos los bloqueos de datos. Después exigir evidencia
independiente suficiente, con mínimo económico y límites de incertidumbre
predefinidos, costes y estrés, mejora incremental, PF superior a uno, mitades y
mediana mensual favorables y resistencia a concentración. Conservar los
[requisitos de cobertura y resolución](../research/nasdaq-conditional-expectation-v1/contract.md).
Antes de cualquier ejecución supervisada se necesitan equivalencia del instrumento,
costes, moneda, margen, política de exposición y riesgo aprobada por Santiago,
SL obligatorio para órdenes, parada segura, recuperación, reversión y aprobación
humana de versión según [ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md).
Enero puede dejar una decisión de preparación técnica. No se fija fecha de
promoción, integración ni ejecución.
