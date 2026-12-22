# EXP-NQ-INTEGRATED-V4-CAUSAL-LIFECYCLE-V1

Protocolo previo a la ejecución del candidato, 22 de diciembre de 2026.
Base `5f1f2743e31dfab28f121fe9a4dc240fbb8b9f5f`. Autorización expresa del
propietario. ADR 0027, 0029 y 0030. Solo Development US100 OANDA Demo
bajo hipótesis UTC+3 y disponibilidad nominal al cierre, sin acceso a
Validation ni HeldOut. No hay aprobación de estrategia ni señal operativa.

## Fuentes y separación

Usar los mismos inventarios de 64 fechas y 11 de septiembre del
[protocolo M5](nasdaq-m5-causal-structural-memory-independent-trigger-v1-protocol.md),
los permisos y paquetes originales con sus hashes. Conservar las fechas
sin decisión. Usar como controles externos el [inventario M5](nasdaq-m5-causal-structural-memory-independent-trigger-v1.ndjson)
`b7f8d736517dd4a82b5d0a2c66fea7da559275dcd17df005bfadff0dea483373`
y [control y C](nasdaq-optional-continuation-causal-m1-v1.ndjson)
`5ee8f96169dc87ae7323a0bbfdc58e7cda45b04e86d305184295b42b43a4c7d7`
(SHA-256 UTF-8 LF). Reproducir C antes de comparar. Ningún artefacto
de resultados puede alimentar transiciones de V4. Congelar el horizonte
de gestión de cada fecha, independiente de la ventana de adquisición.

## Contrato

1. Cursor multitemporal, contexto canónico de replay y prefijos autorizados
   con hora de Bogotá. Mantener las coberturas y el calentamiento previos.
   Para estos datos solo se admite StrictDevelopment. Conservar intacta
   la vía condicional de recibos. Nunca elevar la autenticidad del reloj.
2. Conservar las referencias H1, los cruces demostrados M1, la vigencia y
   sustitución de anclas, el arbitraje por identidad y el primer evento
   único SC o IFVG. H4 contextual conserva perfiles, referencias, rupturas,
   linaje, oposición e indeterminación. Registrar memoria M5 e inversiones
   independientes sin convertirlas en sustitutos del orden causal. Auditar
   las 152 claves, 51 disparadores únicos, 36 arbitrajes pendientes y 42
   inversiones sin precedencia del horizonte largo.
3. Reutilizar la ruta C de la [comparación previa](nasdaq-optional-continuation-causal-m1-v1-protocol.md).
   La [corrección humana](../strategies/nasdaq/strategy-specification.md)
   admite ausencia limpia de continuación. Mantener la primera realineación
   PullbackRangeReclaim desde la disponibilidad del disparador, SL A, TP B,
   objetivos de sesión A y B separados, veto de cancelaciones y colisiones,
   reserva única e identidad convergente conservadora. Mantener
   ScInvalidationUndefined. Ninguna equivalencia estratégica se infiere
   del resultado.
4. V4-Research admite nuevas decisiones en [08:30,11:30).
   V4-Audited-Window las admite en [08:30,11:00). Aplicar el corte a los
   prefijos de adquisición antes de ejecutar el lifecycle, a la reserva y
   a la apertura diferida. Una reserva anterior no permite abrir en el
   límite. Las posiciones abiertas conservan la gestión y la censura
   originales. No cambiar otra variable ni elegir por R.

## Verificación y publicación

Para cada objetivo y fecha contrastar control integrado contextual, C,
V4-Research y V4-Audited-Window. Emparejar operaciones por identidad,
apertura y protección. Publicar embudo, eventos únicos, cambios de estado,
conflictos, tiempo, mes, sentido y referencia. Distinguir operaciones de
asociaciones. Usar IntegratedEconomics, sin neto y sin imputar retornos
faltantes. Investigar divergencias por evidencia sin calibrar.
Exigir prefijos invariantes ante sufijos, límites exclusivos, comprobación
de apertura y gestión, dos ejecuciones idénticas y regresión secuencial.
La coincidencia del horario no valida por sí sola el resto de la estrategia.
