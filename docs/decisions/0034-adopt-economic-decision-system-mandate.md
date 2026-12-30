# ADR 0034 · Adopt the MoneyWay Economic Decision System mandate

- ID: 0034
- Title: Adopt the MoneyWay Economic Decision System mandate
- Status: Accepted — strategic direction only; no operational or data-access authorization
- Date: 2026-12-30
- Authority: explicit owner decision (Santiago), joint strategic discussion of 2026-12-30

## Context

MoneyWay nació del estudio de la metodología de un mentor. Formalizarla
permitió construir infraestructura determinista, trazabilidad, replay,
backtesting y evaluación económica, pero la reproducción de su criterio
discrecional no ha acreditado por sí sola una ventaja económica sostenible.

La investigación estadística y los primeros candidatos de machine learning
(Ridge, Reduced y BUY Only) aportaron evidencia experimental útil, con
resultados variables según el periodo y el modelo. No constituyen
validación financiera independiente ni autorizan una promoción operativa.

El propietario aclara que reproducir al mentor o predecir la siguiente
vela nunca fue el fin económico del proyecto.

## Decision

**MoneyWay es un sistema de análisis y decisión económica cuyo objetivo
central es desarrollar una capacidad sostenible de identificar, seleccionar
y gestionar oportunidades de mercado con expectativa económica favorable
después de costes y riesgo controlado.**

- La estimación probabilística de dirección, magnitud o contexto es un
  instrumento de decisión, no el objetivo del sistema. Los datos no eliminan
  la incertidumbre ni garantizan rentabilidad.
- No se busca adivinar movimientos exactos, acertar todas las operaciones,
  operar por obligación ni maximizar el volumen de operaciones.
- Una capacidad futura deseada consiste en evaluar causalmente cuándo
  participar, esperar y reevaluar, abstenerse, mantener o cerrar una
  exposición y proteger el capital conforme a reglas de riesgo aprobadas.
  Estas acciones describen una visión funcional, no un algoritmo autorizado.
- La meta económica incluye resultados acumulados positivos y estabilidad
  mensual y entre regímenes, considerando costes, incertidumbre, drawdown
  y pérdidas. No se exige ni se garantiza que cada mes sea positivo; nunca
  forzar operaciones, aumentar riesgo para recuperar pérdidas ni mantener
  indefinidamente posiciones perdedoras para evitar reconocer una pérdida.
- La metodología del mentor conserva su valor como conocimiento y fuente
  de hipótesis auditadas. No es una restricción que impida investigar otras
  estrategias. Sus reglas confirmadas, sus ambigüedades y su procedencia
  deben preservarse; no atribuirle candidatos de investigación de MoneyWay.
- Machine learning y estadística son vías prioritarias de investigación,
  junto con modelos deterministas y comparadores simples cuando sean
  pertinentes. No se prescribe Ridge, un tipo de red neuronal, aprendizaje
  por refuerzo, un horizonte, un umbral ni una política de riesgo concreta.
- Nasdaq es el foco inmediato. Priorizar la evidencia y los históricos
  existentes que estén expresamente admitidos. No ampliar el presupuesto
  actual de USD 0, adquirir datos, contratar servicios ni acceder a
  poblaciones adicionales sin autorización específica. Forex continúa
  separado y no sustituye el objetivo pendiente de Nasdaq.
- La investigación histórica, el desarrollo y la observación prospectiva
  virtual pueden avanzar de manera coordinada bajo contratos separados.
  La disponibilidad de históricos permite investigar ahora; no sustituye
  la acumulación de evidencia genuinamente independiente ni autoriza
  reentrenar sobre poblaciones protegidas.

## Research and team governance

Para cada nueva investigación relevante, identificar antes de observar
resultados: pregunta económica, hipótesis, acciones y datos admisibles,
información disponible al instante de decisión, comparador, costes,
criterios de éxito y parada, incertidumbre, reproducibilidad y alcance
autorizado. Evaluar el valor incremental y la expectativa por sesión y
exposición; informar resultados mensuales, temporales y de riesgo cuando
proceda. Distinguir métricas descriptivas, Development económicamente
expuesto, validación independiente y resultados prospectivos. Los
desconocidos y censurados no equivalen a pérdidas cero; las abstenciones
válidas se registran según su contrato.

No iniciar búsquedas sucesivas de variables, horarios o modelos por el
mero hecho de que el candidato anterior fue desfavorable. No elegir
retroactivamente la mejor acción que habría tomado un sistema omnisciente.
Cambiar objetivos, reglas o modelos requiere una hipótesis justificada,
versionado, evaluación causal y aprobación en el alcance correspondiente.
Una pérdida individual no implica un error ni autoriza cambiar una regla.
El rechazo de una hipótesis no equivale al abandono del proyecto.

Santiago es el propietario y responsable de las decisiones y aprobaciones.
ChatGPT aporta dirección de investigación, contraste metodológico y
propuestas; Codex aporta evidencia directa del repositorio, revisión
independiente, investigación cuantitativa, implementación y validación.
Ambos deben exponer sus posiciones con fundamento, cuestionar las del
otro cuando corresponda y distinguir hechos de propuestas. Si existe una
discrepancia material sobre el rumbo o el alcance, documentarla y solicitar
la decisión de Santiago antes de ejecutar cambios no autorizados.

El repositorio, las decisiones explícitas del propietario y los resultados
verificados constituyen el contexto compartido. No suponer que una
conversación o un informe de un agente llega automáticamente al otro;
intercambiar referencias, checkpoints, blockers y alcance. Este mandato
rige las nuevas propuestas, pero no convierte aceptaciones estratégicas
en implementaciones terminadas.

## Alternatives considered

1. Replicar exactamente la estrategia discrecional del mentor como fin
   último: conservada como referencia auditada, no como restricción de
   todo el proyecto.
2. Optimizar exclusivamente la predicción direccional o la tasa de acierto:
   rechazado como objetivo económico suficiente. Puede ser una variable o
   métrica auxiliar.
3. Agregar variables, modelos o fuentes sucesivas sin hipótesis económica
   coherente: rechazado como rumbo de investigación.
4. Investigar decisiones económicas con evidencia causal y riesgo
   controlado: aceptado como mandato general; los candidatos concretos
   requieren sus propios contratos y autorizaciones.

## Consequences and boundaries

- Este ADR aclara y amplía el propósito estratégico; no sustituye
  especificaciones confirmadas del mentor, la precedencia de evidencia,
  [ADR 0027](0027-permit-isolated-experimental-strategy-hypotheses.md),
  [ADR 0029](0029-permit-modeled-nasdaq-retrospective-development.md),
  [ADR 0030](0030-authorize-retrospective-development-datasets.md) ni la
  gobernanza de admisión, seguridad y versionado definida en AGENTS.md.
- Se mantienen Validation, HeldOut, embargo, exclusiones, autorizaciones
  limitadas y blockers previos. La propuesta ADR 0033 no se acepta ni concede
  acceso mediante este mandato.
- No se alteran estrategias `ACTIVE`, la Demo, el colector, MT5, Ridge V1,
  la prueba prospectiva vigente ni el pipeline canónico. No se modifica la
  arquitectura ni se autorizan órdenes, credenciales live, dinero real,
  despliegues o promociones. El LLM no cursa órdenes.
- La colaboración estratégica y la visión deseada se documentan ahora.
  El roadmap económico detallado, los experimentos concretos, sus
  parámetros y su implementación siguen pendientes de sus decisiones y
  validaciones correspondientes.
