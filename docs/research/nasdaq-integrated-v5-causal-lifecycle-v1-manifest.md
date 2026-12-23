# Nasdaq Integrated V5 · manifiesto previo de integración V1

`EXP-NQ-INTEGRATED-V5-CAUSAL-LIFECYCLE` · `candidate` · 2026-12-23.
Base `197bb10f5dc949bf4ca183e12a40ca4bdd42b505`. Congelar el texto UTF-8 LF antes de ejecutar
V5. Los resultados esperados son conocidos. Development ya se utilizó
para seleccionar hipótesis. No seleccionar un ganador tras la réplica.

## Autoridad y alcance

[Especificación Nasdaq](../strategies/nasdaq/strategy-specification.md)
§§6–17 y 18–25. El concepto BUY HL / SELL LH es confirmado, su selección
es experimental. §16 conserva el BE de sesión y los límites abiertos de
aplicabilidad. Decisión del propietario de este cambio, excluir BE de V5.
ADRs 0003–0005 y 0025–0032, especialmente aislamiento 0027 y alcance
retrospectivo 0029–0030. La matriz identifica implementaciones candidatas
y sus pruebas, sin atribuir los algoritmos al mentor. Los enlaces de estudio
incluyen controles, resultados y limitaciones de procedencia.

| Estudio y contrato | Commit | Implementación Nasdaq | Prueba Nasdaq…Tests | Decisión y evidencia |
|---|---|---|---|---|
| [integrated-development-v2](nasdaq-integrated-development-v2.md) | `2301abe` | IntegratedExperimentV2 | IntegratedPairedDevelopment | Objetivos de sesión separados. No heredar TP por letra. |
| [integrated-v3-causal-comparison-v1](nasdaq-integrated-v3-causal-comparison-v1.md) | `9fd0670` | IntegratedComparisonV3 | IntegratedComparisonV3 | Gates y economía. F obligatorio excluía operaciones. |
| [integrated-v4-causal-lifecycle-v1](nasdaq-integrated-v4-causal-lifecycle-v1.md) | `c14992d` | IntegratedV4 | IntegratedV4Development | Replay base intacto, A 4 y B 5 posiciones. |
| [directional-models-v1](nasdaq-directional-models-v1.md) | `20e5021` | DirectionalModels | DirectionalComparison | Antecedente de horizontes. Sin seleccionar dirección por resultado. |
| [h4-scenario-structural-validity-v1](nasdaq-h4-scenario-structural-validity-v1.md) | `d020e6a` | H4ScenarioValidity | H4ScenarioValidityDevelopment | Separar ruptura de vigencia, retirar solo contribución invalidada. |
| [h4-structural-reference-lineage-v1](nasdaq-h4-structural-reference-lineage-v1.md) | `4948908` | H4StructuralReferenceLineage | H4LineageDevelopment | Referencias y linaje, conservar ambigüedad. |
| [h4-causal-structural-turn-membership-v1](nasdaq-h4-causal-structural-turn-membership-v1.md) | `732ace0` | H4CausalStructuralTurnMembership | H4TurnMembershipDevelopment | Perfiles y oposición visibles. |
| [h4-contextual-vs-mandatory-filter-v1](nasdaq-h4-contextual-vs-mandatory-filter-v1.md) | `30cd7d3` | H4PolicyComparison | H4PolicyComparison | F retuvo 1 de 3 en 64 fechas. Contexto, sin veto automático. |
| [extended-development-h4-policy-replication-v1](nasdaq-extended-development-h4-policy-replication-v1.md) | `d1c1f48` | H4PolicyComparison | SeptemberH4Replication | Incluir las 11 fechas disjuntas, sin reclasificar septiembre. |
| [m5-causal-structural-memory-independent-trigger-v1](nasdaq-m5-causal-structural-memory-independent-trigger-v1.md) | `96824da` | M5CausalMemory | M5CausalMemoryDevelopment | IFVG independiente documental. 47 igualdades sin relajar anterioridad. |
| [optional-continuation-causal-m1-v1](nasdaq-optional-continuation-causal-m1-v1.md) | `5f1f274` | OptionalContinuation | OptionalContinuationDevelopment | Ruta C desde trigger. Inversión de soporte cancela. |
| [causal-sc-origin-structural-invalidation-v1](nasdaq-causal-sc-origin-structural-invalidation-v1.md) | `8302c31` | ScOrigin | ScOriginDevelopment | B1 principal, B2 y Control diferenciados. Sin promover origen universal. |
| [m5-contextual-structural-stop-loss-resolution-v1](nasdaq-m5-contextual-structural-stop-loss-resolution-v1.md) | `07d35e7` | ContextualStopComparison | ContextualStopDevelopment | Alternativas excluidas, cero altas. Mantener SL-A. |
| [causal-setup-persistence-first-executable-realignment-v1](nasdaq-causal-setup-persistence-first-executable-realignment-v1.md) | `fb9e199` | SetupPersistence | SetupPersistenceDevelopment | Traza C por política SC, sin recuperar cancelaciones. |
| [causal-m1-m5-protection-timing-same-close-v1](nasdaq-causal-m1-m5-protection-timing-same-close-v1.md) | `7e17cfe` | ProtectionTiming | ProtectionTimingDevelopment | P1T1 admite disponibilidad conjunta sin inventar orden. |
| [structural-target-quality-entry-economics-v1](nasdaq-structural-target-quality-entry-economics-v1.md) | `8636485` | TargetLifecycle | TargetQualityDevelopment | TP-A y B estáticos. Ocho pares comunes. |
| [structural-break-even-multi-objective-trade-management-v1](nasdaq-structural-break-even-multi-objective-trade-management-v1.md) | `197bb10` | StructuralBreakEven | StructuralBreakEvenDevelopment | Excluido, C2 no evita pérdidas originales. |
| [integrated-v4-independent-economics-v1](nasdaq-integrated-v4-independent-economics-v1.md) | `f55c9bd` | V4Economics | V4EconomicRunner | Solo referencia metodológica. ADR 0033 propuesto. |

## Configuraciones fijas

Cada fila V5 se emite en ambos horarios y las dos políticas estáticas.
Identidad por versión, ventana, objetivo de sesión, SC, timing y TP.
AuditedWindow [08:30,11:00) Bogotá principal por protocolo económico,
Research [08:30,11:30) contraste. La discrepancia de horarios sigue
abierta. No sumar réplicas. Dos controles V4 por ventana con su propia
identidad, objetivo A o B y salida V4 original. 28 series en total.

| Finalidad | Sesión | SC | Timing | Salidas |
|---|---|---|---|---|
| Par principal | B | B1 | P1T1 | A y B |
| Objetivo | A | B1 | P1T1 | A y B |
| Origen | B | Control | P1T1 | A y B |
| Origen | B | B2 | P1T1 | A y B |
| Persistencia | B | B1 | P0T0 | A y B |
| Cierre | B | B1 | P1T0 | A y B |

P0T1 equivalente a P0T0 según el control congelado. La población se limita
a los cinco paquetes Development de V4, 75 fechas, 152 claves originales,
incluidas abstenciones. US100 OANDA Demo, UTC+3 histórico nominal,
disponible al cierre. Preparación 08:00, H1 desde 17:00 anterior, M5/M1
desde 02:00, H4 desde el inicio autorizado del paquete, sin interpolar.
Malla de adquisición estricta. Gestión M1 al horizonte original desde
11:30 hasta primer hueco, fin de paquete o medianoche, lo primero.
Las fechas con cobertura inválida no se puntúan. Sin Validation, HeldOut,
H-RETRO-04, adquisiciones, evidencia prospectiva como insumo ni lector nuevo.

## Contrato integrado

1. Reproducir V4 desde mercado y cursor canónico. Contexto H4 visible con
   vigencia, oposición, vacíos y linaje. Registrar niveles Asia/Londres,
   penetraciones, cruce M1, ancla y reemplazos. Memoria M5 estricta.
   Un primer evento único SC o IFVG requiere precedencia demostrada.
   Conservar empates, conflictos de identidad y orden pendiente.
2. Objetivo contextual A o B gobierna consumo y vetos. FVG de continuación
   opcional desde el trigger, conservar inversión, pérdida de soporte y
   cancelaciones. Origen SC activo reconstituido por candidato y paquete.
   Sin protección, evaluar persistencia desde el primer intento y exigir
   nueva realineación admisible. P1 permite pullback ya iniciado desde la
   primera realineación. T1 permite disponibilidad conjunta al cierre si no
   se requiere precedencia ni existe colisión. Sin retrospectividad.
3. Reutilizar NasdaqActiveStructuralStop.Select y NasdaqPersistenceGeometry.
   Valorar objetivos al corte de señal mediante NasdaqTargetQuality, A cercano
   y B extensión HH/LL con fallback congelado. Conservar veto de espera,
   reserva única, convergencia y apertura diferida. Comparar identidad,
   instante, dirección, riesgo y SL en cada par. Si cambia la entrada
   registrar divergencia y bloquear atribución. No reentrada, BE, parciales,
   trailing, TP dinámico ni umbrales de ratio. Los comparadores internos de
   los estudios no alimentan la selección V5.
4. Resolver solo con M1 visible. Preservar censura, orden intraminuto
   irresuelto y riesgo inicial. R realizado por resuelta y saldo por 75 fechas,
   excursiones según el contrato previo, desglose, concentración, exclusión
   por fecha y conjunta de 2 y 7 de octubre. Diferencia B menos A solo en
   pares resueltos. Sensibilidad fija 0,05 y 0,10 R por resuelta. NetR N/D.
5. Exigir igualdad completa de V4 y de las decisiones, reservas y salidas
   contra las trazas congeladas aplicables, dos réplicas idénticas y
   regresión. Las trazas son oráculos externos de pruebas. El motor solo
   recibe mercado, proyección de prefijos y corte. Sin admisión canónica,
   broker, señales, promoción, despliegue ni permiso de evaluación independiente.
