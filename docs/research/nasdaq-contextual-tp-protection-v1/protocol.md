# US100 · Objetivos contextuales y protección del beneficio V1

25 de diciembre de 2026 · EXP-NQ-CONTEXTUAL-TP-STRUCTURAL-PROTECTION-V1
· base 77de25a534465952b42849e1ccb4da240635e2d7.
Propuestas experimentales MoneyWay. Estado candidate / human_validation_required.
Las cifras de los controles, siete conversiones, cinco extensiones y ocho
entradas divergentes ya son conocidas. No es un estudio ciego ni independiente.

## Autoridad y poblaciones

[Especificación Nasdaq, §§7, 8, 14, 16 y 17](../../strategies/nasdaq/strategy-specification.md),
[ADR 0027](../../decisions/) y [estudio de BE](../nasdaq-structural-break-even-multi-objective-trade-management-v1-protocol.md).
La evidencia humana refiere el primer extremo favorable de sesión.
El TP-A local, la protección posterior por swing, las fracciones y el selector
de este estudio son hipótesis del propietario y del proyecto. No se atribuyen
al mentor. Sin cambios de entrada, SL inicial, H4, SC, M5/M1, ACTIVE ni Demo.

1. Development 75 fechas de los paquetes originales autorizados de julio
   a octubre de 2026. Comprobar comportamiento con los controles de V5.
2. P1 de 583 fechas por corte según [sello](../nasdaq-historical-clock-resolution-v1/freeze.json)
   492b001deec5bc5597dfa7251fc2c776f77bcfb77cb7ccd5130d0ac6a797b466.
   Población histórica expuesta condicional 2022–2025, solo fechas P1.
   No ampliar a P2, P3, P4, Validation, HeldOut, H-RETRO-04 ni 2017–2020.
   Los 16 paquetes sellados son unidades físicas indivisibles del contrato.
   Acceso solo tras firma específica, pin de cada fichero y validación
   del manifiesto. Conservar los prefijos originales autorizados. No puntuar
   ni gestionar sesiones fuera de P1. Ninguna adquisición nueva.
3. Mantener la coordenada nominal +3 de R2, preparación Bogotá 08:00 y
   ventanas exclusivas [08:30,11:00) y [08:30,11:30). Nunca sumarlas.
   M1 hasta el primer hueco, fin de alcance o medianoche. Sin reapertura
   tras el primer hueco. M5 cerrado de la sesión desde 02:00, incluido
   tras la ventana únicamente para gestión hasta el horizonte M1.
   Cortar la confirmación estructural al primer hueco de M5.
   La apertura y cierre son nominales. No se acredita recepción histórica.

## Reglas fijas previas a la gestión

Reproducir V4 objetivo B y el par V5 principal SC B1, P1T1, SL-A, sesión B,
A1 TP-A y A2 TP-B. En P1 verificar las seis filas por día contra R2.
Cada posición de gestión deriva de la única reserva de A2. Reproducir los
dos brackets estáticos desde apertura y exigir idéntico resultado. A1 solo
se utiliza para gestión cuando existe la misma apertura con el mismo riesgo
y stop, identidad, dirección y reserva. Nunca sustituirla por otra operación.
Preservar el veto de A en la espera, registrar B individual cuando proceda
y dejar N/D la atribución emparejada en esas fechas. Si falta A elegible
o coinciden los objetivos, conservar B íntegro en las alternativas.
Una salida no abre otro cupo. No ajustar reglas tras observar P1.

- B1 aplica la primitiva C2 previa usando el TP-A distinto y favorable como
  contacto para mover el SL a entrada sin buffer. La barra debe sobrevivir
  al bracket anterior. Primer efecto en la apertura M1 siguiente al cierre
  disponible, incluida la igualdad de frontera cierre → apertura.
- B2 espera además la primera confirmación M5 estrictamente posterior
  a la disponibilidad del contacto de un HL (BUY) o LH (SELL) distinto
  del stop inicial, activo y no simultáneo según NasdaqPersistenceGeometry
  y NasdaqActiveStructuralStop. Para que el BE quede respaldado por el
  pivote, exigir precio del HL igual o superior a entrada, o LH igual o
  inferior. La confirmación y el cierre de evaluación coinciden. Sin pivot
  elegible no hay cambio. Nunca usar una invalidación futura, adelantar
  confirmaciones, seguir el precio ni revisar el BE activado.
- C usa una sola hipótesis de obstáculo, motivada por el inventario de
  liquidez del [estudio de calidad](../nasdaq-structural-target-quality-entry-economics-v1-protocol.md).
  En la señal sellar la decisión tentativa de A cuando entre A y B,
  incluyendo A y excluyendo B, exista una referencia H1 o de sesión
  favorable, conocida, intacta y sin contacto. B en todo otro caso.
  Aplicar solo a objetivos elegibles. Si A pierde elegibilidad en la espera
  o apertura conservar el B ya preparado, sin inventar un nivel ni usar
  extremos posteriores para decidir. Los demás atributos son descriptivos.
- D preasigna una sola posición con dos fracciones de riesgo inicial,
  principal 50/50, sensibilidades 25/75 y 75/25 en ese orden A/B.
  Sin ajuste del SL. D+B1 y D+B2 solo 50/50. Las órdenes límite modeladas
  de ambos tramos están previstas al abrir. Una vez alcanzado A no se
  altera su resultado. La posición total solo se cierra al resolver el
  volumen completo. Sin aproximar lote mínimo ni ejecutar órdenes.
  Una salida simultánea por el SL inicial conserva la pérdida completa.

## Eventos, contabilidad e incertidumbre

M1 contigua y disponible. La apertura tiene precedencia, con TP al objetivo
y gap adverso al precio de apertura. Dentro de la M1 un SL y objetivo que
compiten sin orden demostrable quedan irresueltos. Un BE nunca actúa en la
barra que lo decide. Si ambos objetivos preasignados del mismo lado son
alcanzados sin SL competitivo, las dos fracciones tienen un resultado
nominal determinado independientemente de su orden. Etiquetar el orden
intravela como no observado. No inferir tiempo para intervenir. Dar límites
cuando se conozcan los fills alternativos, sin completar un horizonte truncado.
Usar siempre riesgo absoluto entrada menos stop inicial. R total de la
posición parcial igual a f por R de A más (1−f) por R del resto. Un tramo
abierto conserva estado incompleto y no contribuye un cero al total.
Distinguir MFE/MAE observables y envolvente terminal. Los extremos posteriores
al fill no son información para el selector. No se atribuyen operaciones
reales, ticks, costes ni ejecución. NetR N/D.

## Comparación

Dos pasadas deterministas. Conservar las fechas sin posición, vetos, censuras,
realización parcial, primera evidencia, contactos, protección y activación.
Comparar por separado el lifecycle por brazo y las entradas idénticas
resueltas. Desglosar las diferencias entre entradas compartidas y exclusivas.
Frecuencia por sesión, R por cierre y por sesión observable, PF en presencia de
pérdidas, DD desde cero y racha cronológica. Ausencia de resultado corta la
racha. Informar sensibilidad sin la mejor operación, contribución anual,
coste bruto máximo medio por posición resuelta cuando la media sea positiva
y diferencias por fecha. No seleccionar una política por rendimiento.
Se informará la escasez de extensiones y conversiones y la dependencia entre
ventanas. Ninguna promoción, señal, admisión canónica ni ejecución en broker.
