# Protocolo · Break Even estructural y objetivos sucesivos V1

`EXP-NQ-STRUCTURAL-BREAK-EVEN-MULTI-OBJECTIVE-V1` · MoneyWay Nasdaq ·
`candidate`. Congelar en UTF-8 LF antes de los resultados de gestión.
Commit 8636485d3690c716160abc4702e48795073266e2. Los controles y sus
recorridos agregados ya se conocen. Esta comparación no es ciega.

## Alcance y autoridad

- [Especificación íntegra, §§1–25](../strategies/nasdaq/strategy-specification.md)
  `4198ec4487136fa78859d4dcf78b7b56f2793b2312c895e09bbfb2a2f51df80a`.
  §§7–8 y 16 confirman el concepto de mover SL a entrada al tocar el primer
  extremo favorable de sesión, sin buffer. §14 mantiene sin resolver el
  papel de un swing posterior. §§15 y ADR 0026 separan asegurar 1:1.
  §§16–17 reservan el nivel coincidente como TP final. No adjudican una
  continuación universal al segundo nivel ni la ejecución en OHLC.
- [Protocolo de selección](nasdaq-structural-target-quality-entry-economics-v1-protocol.md)
  `1bde4b8f4274f208e3d2241d2c03f1e585c7666ca0ab0f2a964fc0e3ef8401ef`.
- [Inventario](nasdaq-structural-target-quality-entry-economics-v1.ndjson)
  `e52c8a5fbeb9b658f23cff673eafb3c3ddb95275662f6d260f6e7f2b02a83a0c`.
- [Métricas base](nasdaq-structural-target-quality-entry-economics-v1-metrics.json)
  `560fa1408314ad26146508a699853b80080146a265d83664ca6a7c0b0e37832b`.

Reproducir primero los controles. Cinco paquetes Population Development,
US100 OANDA Demo, 75 fechas julio–octubre, 152 claves. Reloj nominal UTC+3,
horas Bogotá [08:30,11:00) y [08:30,11:30). Ambas ventanas por separado.
Objetivos A y B con V4 original y P0-T0, P1-T0, P1-T1 en SC original, B1
y B2, principal P1-T1 objetivo B B1/B2 diferenciados. P0-T1 equivalente a
P0-T0. Conservar fechas sin entrada, no sumar repeticiones. Sin Validation,
HeldOut, H-RETRO-04, nuevas adquisiciones ni sesiones prospectivas.

## Intervenciones emparejadas

1. A1/A2/A3 son los TP-A, B y C estáticos. Congelar toda la adquisición,
   intentos, reserva, disparador, identidad, apertura diferida, SL HL/LH,
   evidencia de entrada y horizonte original. Ninguna salida libera cupo.
   Para el contraste aislado reabrir solo la representación del fill sin
   desenlace, recalcular y cotejar el resultado estático. Para el lifecycle
   reproducir V4 y NasdaqTargetLifecycle con los prefijos autorizados,
   aplicar gestión tras la entrada y exigir igualdad con el par aislado.
2. B usa ambos extremos de sesión del lado correspondiente. Exigir dos
   precios distintos y favorables, disponibles e intactos al corte y al
   abrir. El primero debe ser el objetivo contextual identificado por
   TP-C. El segundo, más lejano, es el TP experimental tanto en B0 estático
   como en B con BE al cierre observable. Sin par válido, conservar A3
   en ambos brazos, explicar el motivo y separar cohorte aplicable. Igualdad
   resuelve en TP único. Sin sustitución de niveles consumidos.
3. C1/C2 requieren el TP-A intacto estrictamente entre apertura y TP-B.
   Mantener TP-B y el riesgo inicial en las dos ramas. Igualdad o geometría
   no aplicable conserva A2. C es una hipótesis experimental derivada de
   investigación, nunca una regla humana sobre liquidez. Sin umbral de R.
4. D documental sobre el recorrido estático A2 tras TP-A distinto, hasta
   su propio fin. Contar nuevos extremos favorables M1, cuerpos opuestos,
   primer retorno a entrada y HH/LL M5 confirmados después del contacto.
   Registrar cambios del pivote protector activo sin moverlo. M5 solo
   cerrado dentro del inventario de adquisición de la ventana. M1 conserva
   el horizonte íntegro de gestión. Sin filtro, parciales ni trailing.

## Resolución y tiempo

- Un minuto debe estar cerrado, disponible y ser continuo. AsOfUtc incluye
  solo evidencia visible. Primer hueco, duplicado o publicación tardía en
  la malla nominal interrumpe la trayectoria sin reconstrucción. Conservar
  exposición hasta la última evidencia continua. M1 de entrada incluye
  apertura y extremos posteriores. Nunca usar el desenlace para decidir.
- El contacto es inclusivo. Registrar intervalo de contacto y disponibilidad
  por separado. Los paquetes no contienen secuencia de ticks. Una apertura
  fuera del bracket activo tiene precedencia (SL al precio adverso de
  apertura, TP al nivel). Ambos límites intraminuto sin orden son
  irresueltos. Sin modificar retrospectivamente una posición terminada.
- B y C2 deciden al primer cierre M1 que acredita contacto, siempre que la
  posición sobreviva con el bracket vigente. El SL a entrada rige desde
  la apertura del intervalo siguiente bajo el orden nominal de simulación
  cierre → apertura. No esperar otro cierre. Una vuelta dentro del minuto
  de activación no dispara este SL. Si el cierre ya está en el lado adverso,
  conservar el modelo de primera apertura siguiente, sin garantizar precio.
- C1 contrasta la hipótesis de contacto ordenado. Solo conservar resoluciones
  compatibles con los órdenes demostrables. Si el minuto de primer contacto
  permite también volver a entrada y afectar el resultado antes de contar
  con la evidencia, declarar orden o ejecución insuficientes. Registrar
  los límites observados y distinguir conflicto de orden de falta de
  recepción intrabar. Si no hay retorno posible, el primer efecto acreditable
  coincide con C2. Un TP ya acreditado en apertura no se altera. Sin simular
  ticks ni ejecutar un BE antes de la disponibilidad. C1 es diagnóstico.
- Riesgo inmutable = distancia absoluta de apertura al SL original. Salida
  al precio de entrada produce cero bruto. Un gap puede producir pérdida.
  Incompletas e irresueltas carecen de R. Comparar la trayectoria estática
  después de una salida protegida solo como contrafactual.

## Medición y decisión

Por celda publicar candidatos, reservas, entradas preservadas, nuevas,
perdidas y reentradas, activaciones, no aplicables, conflictos, frecuencia,
cierres positivos, negativos y cero, R bruto, media y mediana por resuelta,
R realizado por fecha, media ganadora y perdedora, PF y drawdown cerrado,
ratio inicial, exposición y latencias. Medir pérdida evitada, ganadora
sacrificada y TP conservado, cambio de completitud y delta solo en parejas
resueltas. Desglosar mes, dirección y trigger, exclusión de cada fecha y
conjunta de 2 y 7 de octubre, concentración y costes hipotéticos únicos
0,05/0,10 R por resuelta. NetR N/D sin evidencias contemporáneas.

Priorizar evidencia causal, beneficio emparejado distribuido y reducción
real de pérdidas sin interrumpir ganadoras ni reducir frecuencia. Sin
ventaja suficientemente justificada, conservar estáticos. Clasificar
por separado hipótesis inaplicables, diagnósticas, insuficientes o
rechazadas. No reoptimizar sobre estas fechas, integrar V5 ni promover.
