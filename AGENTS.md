# Project purpose

MoneyWay Trading System es una plataforma supervisada, auditable y versionada de análisis y decisión económica. Su objetivo central es desarrollar una ventaja económica sostenible: seleccionar y gestionar oportunidades con expectativa favorable después de costes y riesgo controlado, no adivinar la siguiente vela, maximizar el acierto ni replicar al mentor como fin último.

Aplicar el [mandato estratégico aceptado ADR 0034](docs/decisions/0034-adopt-economic-decision-system-mandate.md). El conocimiento del mentor se conserva como referencia auditada; las hipótesis estadísticas y de machine learning son candidatas diferenciadas. Toda nueva investigación relevante debe justificar su aporte económico, respetar causalidad, exposición de datos, riesgo, costes y comparadores. No prometer meses positivos ni forzar operaciones. Priorizar Nasdaq y los datos ya autorizados, con USD 0 de gasto adicional salvo aprobación explícita.

Santiago decide y aprueba; ChatGPT aporta contraste estratégico y Codex evidencia del repositorio, revisión independiente e implementación. Mantener contexto compartido mediante documentación y checkpoints, cuestionar propuestas con evidencia y resolver discrepancias materiales con el propietario antes de ampliar el alcance. Este mandato no autoriza cambios operativos, datos protegidos ni nuevas reglas.

La plataforma mantiene las siguientes capacidades:

- Analizar las estrategias MoneyWay Forex y Nasdaq.
- Evaluar reglas deterministas.
- Realizar replay y backtesting sin información futura.
- Registrar todas las decisiones y sus evidencias.
- Ejecutar posteriormente únicamente en paper trading o cuenta demo.
- Evaluar operaciones y diagnosticar sus resultados.
- Proponer mejoras candidatas que requieran aprobación humana.

No implementar operación con dinero real.

# Source of truth

Aplicar este orden de autoridad:

1. Revisión humana directa del material original, con evidencia y trazabilidad.
2. Decisiones y correcciones explícitas del propietario del proyecto, incluidas sus aclaraciones posteriores.
3. Especificaciones de estrategia auditadas y el estado documentado de su evidencia.
4. Instrucciones aplicables de `AGENTS.md` y ADRs aceptados.
5. Código existente y pruebas automatizadas, como evidencia del comportamiento implementado.
6. Resúmenes e informes secundarios, incluidos los reportes de finalización de Codex.
7. Interpretaciones, inferencias y sugerencias de IA.

Registrar por separado la autoridad de la fuente y el estado de implementación.
Una decisión aprobada puede seguir pendiente de implementación. Una implementación
completa y sus pruebas demuestran comportamiento del software. La correspondencia
con la intención del mentor requiere evidencia revisada. Un informe generado por
IA requiere validación independiente antes de citarse como evidencia validada.
Un prompt redactado o un diseño terminado es preparatorio. Declarar una feature
`DONE` exige haber completado y verificado el alcance solicitado.

## Evidence conflicts

La nueva evidencia de una revisión humana directa del material original puede
sustituir una interpretación previa. Registrar las correcciones explícitas del
propietario con su referencia, alcance y la fuente o decisión que sustituyen.
Conservar la documentación anterior y el historial de auditoría relevante,
dejando constancia de qué evidencia sigue vigente. Ante una contradicción que
afecte materialmente la semántica de trading, identificarla antes de cambiar
la implementación determinista. El orden preferido de actualización es
`evidencia → especificación → metadata → implementación → integración`.

Nunca inventar reglas de trading ni completar vacíos usando conocimiento general.

Cuando una regla sea ambigua, contradictoria, visual o subjetiva:

- No seleccionar una interpretación silenciosamente.
- Mantener como `unresolved` cualquier regla operativa determinista sin definir.
  Mantener los parámetros pendientes sin reinterpretarlos hasta contar con
  evidencia suficiente. Usar `human_validation_required` cuando corresponda
  según los estados existentes.
- No usarla para autorizar automáticamente una operación.

## Confirmed concepts and deterministic algorithms

`Strategy concept confirmed` registra la confirmación humana del concepto.
`Deterministic algorithm defined` requiere una especificación que permita
reproducir su selección y evaluación. Por ejemplo, el concepto confirmado de
SL estructural Nasdaq usa BUY → M5 HL y SELL → M5 LH. La selección concreta
del pivote HL/LH requiere su propia definición y aprobación. Un candidato de
investigación puede probar una hipótesis determinista de selección y conservar
su condición experimental. Estas distinciones documentan el alcance de la
evidencia y se aplican con el vocabulario de estados existente.

## Experimental research exception (human-approved 2026-11-19)

La autorización expresa del usuario permite desarrollar hipótesis algorítmicas
experimentales, deterministas e identificadas como propuestas de MoneyWay.
No son reglas confirmadas del mentor ni hechos estratégicos validados. Deben
permanecer aisladas de evaluadores, observaciones canónicas de confianza,
versiones activas y autorización operativa. Comparar hipótesis no las promueve.
Esta excepción no autoriza inventar reglas operativas, atribuir hipótesis al
mentor, usar datos futuros ni eludir admisión temporal. La promoción requiere
validación independiente y aprobación humana conforme a ADR 0027.
Documentar los supuestos y parámetros de cada hipótesis, junto con las entradas
y cortes necesarios para reproducir sus comparaciones. Las versiones `ACTIVE`
son inmutables. Se prohíbe eludir la admisión canónica, crear órdenes autónomas
y usar resultados preliminares para autorizar operaciones.

# Development behavior

## Git and release governance

- Trabajar en `dev` por defecto, incluidas las tareas rutinarias de Codex.
  Antes de implementar, comprobar la rama, su relación con el remoto y que
  el árbol esté limpio. Si hay cambios ajenos, preservarlos y resolver el
  punto de partida antes de editar.
- Reservar `main` para releases estables, validadas y aprobadas por una
  persona. Usar `feature/*` cuando convenga aislar trabajo que se integrará
  en `dev`. Usar `hotfix/*` para defectos críticos de una release desplegada,
  desde su base estable verificada, y reconciliar el arreglo con `main` y
  `dev`.
- Aplicar una funcionalidad lógica, un commit y un push. Revisar el diff
  completo y pasar las validaciones aplicables antes de confirmar y publicar.
  Requerir aprobación humana explícita antes de promover cambios a `main`.
- Usar tags de release anotados e inmutables, vinculados al commit exacto
  de la release. Un push o merge por sí solo nunca autoriza ni dispara un
  despliegue ni activa una estrategia candidata. Las versiones `ACTIVE`
  son inmutables.
- Desplegar de forma controlada fuera de la ventana estratégica aplicable.
  Si quedan posiciones simuladas abiertas, aplazar el despliegue salvo que
  exista un procedimiento seguro aprobado explícitamente.

Consultar el [flujo de desarrollo y releases](README.md#flujo-de-desarrollo-y-releases)
para los controles operativos y la evidencia de la Demo 1.0.

## Implementation

Antes de modificar código:

- Inspeccionar los archivos relevantes.
- Leer la documentación relacionada.
- Comprender las convenciones existentes.
- Identificar riesgos de regresión.
- Realizar el cambio mínimo necesario.

Después de modificar código:

- Ejecutar las pruebas relacionadas.
- Informar cuáles pruebas realmente se ejecutaron.
- No afirmar que algo funciona sin evidencia.
- Resumir archivos y comportamiento modificados.
- Señalar riesgos o pendientes reales.

No realizar refactors no relacionados.

No cambiar arquitectura, framework o dependencias principales sin justificación y aprobación.

No crear toda la aplicación en una sola tarea.

# Work modes

Cuando el usuario escriba "ajuste rápido":

- Revisar únicamente los archivos necesarios.
- Hacer el cambio mínimo.
- Evitar refactors amplios.
- Ejecutar pruebas relacionadas.
- Responder brevemente.

Cuando el usuario escriba "analiza primero":

- No modificar archivos.
- Inspeccionar el repositorio.
- Explicar el problema.
- Identificar archivos afectados.
- Proponer un plan.
- Señalar decisiones abiertas.
- Esperar aprobación.

En modo normal:

- Analizar lo necesario.
- Implementar directamente cuando el alcance sea claro.
- Preguntar únicamente si la decisión afecta materialmente la arquitectura, las estrategias o la seguridad.

# Architecture principles

Mantener separados:

- Market data.
- Strategy definitions.
- Deterministic strategy engine.
- Backtesting and replay.
- Analysis and explanations.
- Demo execution.
- Risk management.
- Learning and evaluation.
- API.
- User interface.

El LLM puede explicar, diagnosticar y proponer hipótesis.

El LLM no puede:

- Crear órdenes directamente.
- Modificar estrategias activas.
- Promover automáticamente versiones candidatas.
- Inventar reglas.
- Decidir usando información futura.

# Strategy rules

Toda regla deberá tener uno de estos estados:

- confirmed
- candidate
- context_specific
- visual_only
- human_validation_required
- unresolved
- rejected_ai_inference

Toda evaluación deberá devolver:

- passed
- failed
- waiting
- not_applicable
- human_validation_required
- data_unavailable

El análisis general deberá devolver:

- ready
- wait
- no_trade
- human_validation_required
- data_unavailable

No devolver ready cuando falte una condición obligatoria, los datos estén incompletos o exista una regla crítica unresolved.

Mantener completamente separadas las reglas Forex y Nasdaq.

# Learning principles

Una operación perdedora no significa automáticamente que la estrategia esté equivocada.

Clasificar los resultados como:

- valid_strategy_loss
- rule_violation
- execution_error
- market_data_error
- interpretation_error
- risk_management_error
- market_regime_mismatch
- inconclusive

Las estrategias activas serán inmutables y versionadas.

Las mejoras deberán crearse como versiones candidate, probarse por separado y requerir aprobación humana.

No modificar reglas como reacción a una única operación.

No optimizar usando datos futuros.

No ocultar resultados negativos.

# Safety and execution

Durante las primeras etapas solo permitir:

- Análisis asistido.
- Backtesting.
- Replay histórico.
- Shadow mode.
- Paper trading.
- Cuenta demo supervisada.

No permitir:

- Credenciales live.
- Endpoints live.
- Operación con dinero real.
- Órdenes sin Stop Loss.
- Órdenes basadas en reglas unresolved.
- Exposición de secretos en código o logs.

Ante cualquier duda, no ejecutar y devolver human_validation_required o data_unavailable.

# Testing

Toda regla determinista debe tener pruebas.

Incluir según corresponda:

- Unit tests.
- Integration tests.
- Replay tests.
- Backtesting tests.
- Timezone tests.
- Boundary tests.
- Failure-path tests.
- Idempotency tests.

Nunca eliminar pruebas para hacer pasar una implementación.

Nunca afirmar que una prueba fue ejecutada si no se ejecutó.

# Traceability

Toda decisión deberá registrar como mínimo:

- Strategy.
- Strategy version.
- Instrument.
- Data source.
- Timestamp.
- Timezone.
- Market snapshot.
- Rules evaluated.
- Rule statuses.
- Evaluation results.
- Evidence.
- Final verdict.
- Human validations.
- Entry, Stop Loss y Take Profit cuando existan.
- Result.
- Failure classification.
- Trace identifier.

# Communication

- Comunicarse con el usuario en español.
- Usar inglés para código, nombres técnicos, clases y propiedades.
- Ser directo y evitar explicaciones innecesariamente largas.
- No presentar suposiciones como hechos.
- Señalar claramente lo que no pudo verificarse.
