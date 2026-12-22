# EXP-NQ-OPTIONAL-CONTINUATION-CAUSAL-M1-V1

Congelado antes de evaluar B y C el 22 de diciembre de 2026. Base
`96824daf8188e78ad608388f9bfb96b60db9e505`. El [inventario M5](nasdaq-m5-causal-structural-memory-independent-trigger-v1.ndjson)
tiene SHA-256 UTF-8 LF `b7f8d736517dd4a82b5d0a2c66fea7da559275dcd17df005bfadff0dea483373`.
Se reutilizan sus paquetes, controles, huellas de fuente y metadatos.
75 fechas US100 Development OANDA Demo con disponibilidad declarada al
cierre nominal bajo UTC+3. Sin recepción histórica acreditada. Sin acceso
a datos independientes. ADR 0027 a 0030. Solo diagnóstico.

## Autoridad y pregunta

La corrección humana de 2026-10-13 de la [sección 13](../strategies/nasdaq/strategy-specification.md)
y el [catálogo](../strategies/nasdaq/rule-catalog.md) permiten ausencia limpia
en NQ-FVG-001/002. NQ-M1-001 depende de Step 4. Una IFVG es un disparador
y su origen no sirve de continuación. Rechazo, conflicto, selección inválida
y falta de cobertura bloquean. No predecir aprobación humana de calidad.
Conservar los predicados geométricos y de orden experimentales, incluidas
las restricciones de formación posteriores del perfil congelado.

## Contraste emparejado

- Mantener las 152 claves y 51 decisiones únicas (24 SC y 27 IFVG).
  Sin rescatar los 36 arbitrajes pendientes ni las 42 inversiones sin orden.
  Reproducir exactamente las rutas contextuales por sesión, los objetivos
  A/B (brazos integrados B/C), SL A, TP B, reservas y resultados del control.
- A usa el recorrido congelado de Integrated V2 con H4 contextual y reserva
  convergente. `Assess` espera continuación y `Scan` empieza al cierre C3.
- B y C usan el mismo primer disparador demostrado. En cada prefijo nominal
  consecutivo verificar disponibilidad, cruce y ancla activos. Escanear
  PullbackRangeReclaim con M1 que abre desde ese disparador y cierra después.
  El primer cierre de realineación consume la oportunidad, incluso sin
  protección válida. Sin segunda realineación. Mantener los estados del
  objetivo y la vigencia del origen IFVG. SC sin regla de invalidación definida.
- B exige soporte elegible estrictamente anterior a esa primera realineación.
  Puede aparecer durante el pullback. Siguiendo el [contraste de confirmación](nasdaq-fvg-confirmation-comparison-v1.md)
  se conserva la primera reserva geométrica para medir el veto, incluso si
  se rechaza. No atribuir al veto una segunda oportunidad.
- C permite ausencia limpia al mismo corte. En ambas rutas congelar la
  primera continuación elegible y conservar su estado e identidad. Sin
  reasignar a otra zona tras inversión. Un empate de orígenes materiales,
  o una primera formación simultánea con la decisión, queda irresuelto.
  No usar la zona futura como soporte. Sin síntesis de hechos de calidad.
- Reutilizar las evidencias de cada corte del control, nunca su desenlace
  posterior. Detener en contacto de objetivo, toma opuesta, invalidación,
  inversión del soporte, insuficiencia o colisión. No decidir en igualdad
  de cancelación y realineación. Registrar por separado la primera
  cancelación visible en el control completo para atribución posterior.
- Reutilizar la reserva y simulación de apertura diferida. Para consolidar
  orígenes exigir la identidad completa existente. Sin soporte que permita
  probarla conservar el conflicto. Mantener comprobaciones hasta apertura
  (incluidos SL y origen IFVG), sin exigir una zona jamás seleccionada.
  No reabrir el cupo rechazado. Censura de salida del control, sin cierre
  forzado. Ventana Bogotá [08:30,11:30), marcar [11:00,11:30) por separado.

## Verificación

Comparar claves y eventos únicos, latencias, geometría y posiciones por
objetivo, mes, dirección, procedencia, presencia de soporte y franja tardía.
Atribuir individualmente las 21 ausencias. Emparejar por fecha, señal,
apertura y geometría. Medir R bruto con IntegratedEconomics, sin asignar
cero a posiciones sin resolución ni calcular neto. Exigir invariancia al
truncar sufijos, dos ejecuciones idénticas, control del 4 de septiembre y
regresión secuencial. No elegir por rentabilidad ni cambiar versiones activas.
