# Nasdaq · Formación M5, retorno y calidad de entrada V1

EXP-NQ-M5-FORMATION-RETEST-ENTRY-QUALITY-V1 · candidate · 27/12/2026.
Base 6d9089a4941a5fcbdfe8a2774660dcbbf62e6314. Diseño previo al contraste.
No hay autorización operativa. Aplican ADR 0025, 0027–0032. Sin acceso independiente.

## Autoridad y precedentes

La [corrección del 13 de octubre](../strategies/nasdaq/strategy-specification.md#13-5m-continuation-fvg)
en 9f42fbc8431d6deb6acf528767c603c5106e471c y el ADR 0025 permiten M1 después de
NQ-M5-001 sin selección limpia de NQ-FVG-001/002. Rechazo, conflicto, evidencia
inválida y hueco mantienen su tratamiento. No hay cambio de regla.
La clase del 30/06 (SHA-256 ead8052bf8461d41cc269c9a2913ce4dcfc8f4f5a6a937e13d2cb5c0ca1b8fbb)
ilustra formación 26:54–28:06 y correcciones con y sin retorno 31:06–33:06.
En 55:44–56:16 la M1 de 09:04 no sirve para el ejemplo tras cierre M5 09:05.
El control negativo sigue sin entrada. La universalidad requiere revisión humana.

- A reproduce únicamente el par principal V5 (objetivo de sesión B, H4 contextual,
  SC B1, P1T1, SL-A y TP-A/B), sin devolver las salidas a la adquisición.
- B espera la primera zona de continuación elegible. Mantener estrictamente
  FormationSequenceAfterConfirmation y MiddleCloseConfirmation, C1 abierta
  desde el disparador, C3 cerrada y disponible, misma dirección y zona distinta
  al origen IFVG. Son convenciones congeladas del experimento. Una caja visual
  que solape la inversión puede quedar fuera. Rechazar empates y cambios de
  identidad. Conservar precedencia, posición única, control de origen, consumo
  de objetivo, toma opuesta, inversión, invalidez y cobertura. No rescatar zonas.
  Empezar PullbackRangeReclaim con aperturas M1 desde C3. Ningún contacto exigido.
  Recalcular la primera señal, la persistencia sin stop y la reserva con las
  primitivas de V5. Exigir protección y revisar la M1 de espera antes del fill.
- C describe A sin modificarla. En cada señal distinguir soporte registrado,
  selección reconstruida, ausencia bajo el perfil, inversión o incertidumbre.
  Separar zonas descartadas por origen, orientación, simultaneidad o solapamiento.
  Registrar contacto como intersección del rango M1 cerrado posterior a C3 con
  la zona hasta la señal, sin inferir orden de ticks. La primera formación
  posterior a una apertura solo se etiqueta retrospectivamente hasta el límite
  observable. No influye en señales ni rescata rutas canceladas.
- D reutiliza el [control histórico A](nasdaq-optional-continuation-causal-m1-v1-protocol.md).
  Comparte ancla C3, carece del lifecycle completo de V5. Su brazo B vetaba
  la primera oportunidad desde el trigger. Los estudios de confirmación y
  rutas opcionales anteriores tampoco sustituyen esta comparación.

## Población y decisión

Reutilizar V5Sessions y el cursor canónico. Solo 75 fechas autorizadas US100
OANDA Demo de julio–octubre de 2026, cinco paquetes con huellas verificadas,
UTC+3 nominal. Separar [08:30,11:00) y [08:30,11:30) Bogotá. Horizonte M1
congelado al primer hueco, fin o medianoche. Registrar las sesiones vacías.
Preservar claves, reserva, dirección, hora, apertura, stop y pivote para
identidad completa. Aparte, comparar sustitución o retraso por clave y trigger.
No sumar ventanas ni contar una pérdida evitada si hubo sustitución. Separar
las resueltas de las incompletas y los cambios de composición de los pares.
R bruto por riesgo inicial, expectativa sobre resueltas, PF, DD acumulado de R
cerrado, sensibilidad sin mejor ganadora, MFE/MAE garantizadas del control V5.
Sin costes acreditados, neto N/D. No probar otros umbrales, salidas ni parciales.
No seleccionar por frecuencia, una ganadora o la mera eliminación de pérdidas.

P1 ya expuesta, exclusivamente tablas publicadas E/F/G, I/J y gestión contextual.
Sin nuevos precios ni replay. Una referencia ausente sin trayectoria acreditada
no demuestra ausencia de patrón. Conservar ND y solapamientos. No modificar
Integrated V4/V5, ACTIVE, Demo, admisión o ejecución. Sin V6.
