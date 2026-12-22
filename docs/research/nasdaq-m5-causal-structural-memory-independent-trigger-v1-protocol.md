# EXP-NQ-M5-CAUSAL-STRUCTURAL-MEMORY-INDEPENDENT-TRIGGER-V1

Protocolo anterior a la comparación · 22 diciembre 2026 · base
`d1c1f4839f450041956e1f3b4277d1112de13961`. Investigación aislada por
autorización del propietario y ADR 0027, 0029 y 0030. Sin acceso a reserva
independiente ni cambios de reglas. La [especificación](../strategies/nasdaq/strategy-specification.md)
pide SC o IFVG, el primero después de la toma válida. El cruce documental
de esta población no autentica una toma ni su dirección.

## Control y atribución previa

Población completa Development nominal +3. Los inventarios, paquetes y
metadatos conservan los sellos de [64 fechas](nasdaq-integrated-development-v1.json)
y [11 de septiembre](nasdaq-extended-development-h4-policy-replication-v1-protocol.json).
Conservar las fechas sin operaciones. H4 contextual y objetivos de sesión
A/B por separado, TP B, SL A. El control es el brazo Contextual de cada
[comparación original](nasdaq-h4-contextual-vs-mandatory-filter-v1.ndjson)
y su [extensión](nasdaq-extended-development-h4-policy-replication-v1.ndjson).
SHA-256 UTF-8 LF respectivos
`9f73865ef3b936c623de8f6d207417dc462f406a53d5a7d613a05ea0af57b6f2` y
`a78793fce4ec5ccfb42d760fedab3601c2566d4ab3cef8e4bf5516c55bd0ee43`.

De 152 claves, 48 no pasan la puerta estructural (47 igualdades ya
[auditadas](nasdaq-structural-equality-audit-v1.md) y AH del 3 de septiembre)
y dos AH tienen orden cruce/confirmación irresuelto (14 julio y 7 agosto).
Entre 102 con transición estructural, ocho colisiones de eventos materiales,
cuatro tomas opuestas, dos conflictos de orden de objetivo y una espera
dejan 87 confirmaciones compatibles. De ellas 36 carecen de disparador
único y 51 quedan resueltas. Verificar esos conjuntos por identidad.

En `NasdaqCausalCrossingM5Binding.EvaluatePrepared.Context`, la disponibilidad
de cualquier M5 previa mayor o igual al inicio de M1 impide construir la
secuencia completa. `NasdaqCrossingConfirmationFollowUp` queda sin tracking
ni comparaciones y `NasdaqIntegratedCausalLifecycle` fija un estado terminal.
El detector de zonas en `EvaluateM5ContextualSequenceUseCase` calcula
inversiones a partir de M5 sin leer las comparaciones SC. El filtro
compartido antecede a ese cálculo. Una dependencia ausente de cobertura,
sesiones H1, agregación M1/M5, cruce, ancla, procedencia, dirección o ventana
sigue bloqueando ambas ramas.

## Intervenciones factoriales congeladas

1. A conserva el motor sin cambios. Ventana Bogotá [08:30,11:30),
   marcando cruces y eventos desde las 11:00 por separado. Usar solo cierres
   visibles al corte nominal y el horizonte M1 continuo de cada control.
2. B reconstruye por prefijo Previous, Range y los cuatro detectores
   inclusivos con ancla 08:00. Guardar fuentes, formación, confirmación,
   soporte y última comprobación estricta. Un pivote ya confirmado puede
   mantenerse solo con identidad estable y sin rotura previa por cierre.
   Si falta la última M5 para verificar vigencia o sustitución, abstenerse
   incluso con precio coincidente a posteriori. Nunca sustituir por una
   referencia antigua. Distinguir caducidad observada de estado desconocido.
3. D aísla la inversión con las selecciones de barrido y cero comparaciones
   SC, mismo perfil de zona y predicados de secuencia. En rutas admitidas
   contrastar contra el primer corte compatible de la trayectoria original.
   En ausencia de contexto SC seguir solo documentalmente al primer cierre
   IFVG compatible o límite terminal. Mantener el cruce original, revisiones
   por exceso estricto, oposición, contacto del objetivo inicial, colisiones
   y corte exclusivo. Sin reinicio después de un terminal. Conservar todas
   las zonas del cierre, incluso cuando falte orden o haya colisión.
4. BD aplica ambas comprobaciones. Una historia SC incompleta desde la toma
   mantiene el primer disparador irresuelto, incluso después de una revisión.
   Agrupar las afirmaciones por evento y referencia con el arbitraje
   [existente](nasdaq-arbitration-resolution-v1.md). No seleccionar por
   supervivencia, resultado, número de detectores o dirección H4.

Conservar reserva, consolidación, FVG obligatorio, M1, geometría y simulación
de Integrated V2/V3 en rutas idénticas. Compartir el cálculo solo tras
verificar las mismas claves y decisiones. Cualquier cambio material de
elegibilidad exige reevaluar la ruta y reserva completas antes de medir R.
Prohibido imputar entradas a diagnósticos. Medir por clave, mes, dirección
y sesión de liquidez, y por fecha desde reserva. Contar SC e IFVG compatibles
por presencia en el primer cierre, sin sumar los solapamientos. Separar
inversiones documentales adicionales, cancelaciones y abstenciones.
Economía por objetivo con IntegratedEconomics, sin neto ni costes supuestos.
Exigir dos reproducciones idénticas, invariancia de prefijo y regresión
secuencial antes de publicar.
