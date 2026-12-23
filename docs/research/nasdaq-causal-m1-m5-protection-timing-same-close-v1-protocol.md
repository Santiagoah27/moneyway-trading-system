# Protocolo · Sincronización M1/M5 y cierre conjunto V1

`EXP-NQ-M1-M5-PROTECTION-TIMING-SAME-CLOSE-V1` · hipótesis MoneyWay
`candidate`. Base dev fb9e199a74fcdc7ac9627101b6ec873f695bf5c5.
Congelar en UTF-8 LF antes de la comparación. No adjudica semántica canónica.

## Población y controles fijados

Usar únicamente Population de Development, 75 fechas y 152 claves US100 OANDA
en cinco paquetes, proyección UTC+3 nominal. No adquirir datos. Los controles
ya son conocidos, incluido el 7 de octubre. La pregunta es de atribución.
Los siguientes SHA-256 vinculan población, identidad y decisiones.

- [V4](nasdaq-integrated-v4-causal-lifecycle-v1.ndjson)
  `4382b622288a20f8ba59ab307a25898796ed929aaa56953d055b3e6619546eac`.
- [Persistencia](nasdaq-causal-setup-persistence-first-executable-realignment-v1.ndjson)
  `208f2aa1a5067b6beb525ae09193af6ef824477fda56d005a5e0d791c9af2acf`.
- [Protocolo de persistencia](nasdaq-causal-setup-persistence-first-executable-realignment-v1-protocol.md)
  `4e81ca593b5620edfe2c8b82c78cbdbea4aeeaa6e0cc472ff004cf7cb2974087`.

## Autoridad y límites

La [especificación §§14 y 15](../strategies/nasdaq/strategy-specification.md)
documenta NQ-M1-001/002/003 y la protección HL/LH M5. La elegibilidad para
considerar entrada deriva del cierre de realineación. No exige otra vela de
señal. Una igualdad entre hechos humanos ordenados requiere evidencia del
orden. Ni esa igualdad ni la de entrada histórica prueban una ejecución con
OHLC. No consta obligación humana de tener el HL/LH confirmado antes de iniciar
el pullback. No está adjudicado el algoritmo de SL ni su precedencia respecto
al cierre M1. ADR 0003/0004/0025 mantienen prerrequisitos y límites de
resolución. ADR 0027–0030 acotan este experimento. ADR 0031/0032 no convierten
cierre nominal en disponibilidad autenticada.

## Regla factorial

En cada prefijo posterior a la primera señal fallida exigir otro intento
PullbackRangeReclaim del mismo escenario. Inicio = apertura del primer cuerpo
opuesto. Confirmación de pullback experimental = cierre de ese primer cuerpo.
El detector exige inicio desde la señal fallida, observación anterior al
cierre de recuperación y ruptura estricta. Conservar intento, tiempo efectivo
y disponibilidad del cierre M1. Formación M5 = cierre de la vela extrema.
Confirmación del pivote 1/1 = cierre del vecino derecho. Registrar por separado
disponibilidad del pivote y de la primera protección. Para la comparación
usar como umbral el máximo de ambas. Incorporar cualquier publicación tardía
en la disponibilidad. No rescatar una señal anterior al umbral. Decidir solo
al disponer del evento M1 y antes del límite. No volver a usar una señal
caducada en otro corte.

- P0 exige inicio mayor o igual al umbral. P1 permite inicio previo.
- T0 exige umbral estrictamente anterior al cierre efectivo de realineación.
  T1 permite igualdad si ambas evidencias están disponibles, no hay exigencia
  independiente de precedencia estricta ni colisión irresuelta. Igualdad solo
  significa evaluación conjunta después de ambos cierres. Nunca inventar ticks.
- P0 implica T0 por duración positiva del intento. P0-T1 y P0-T0 deben
  reproducir C. P1-T1 debe reproducir B. P1-T0 se calcula independientemente.
  Esperar solo si falta un nuevo intento compatible. No desplazar un cierre.

## Composición

Mantener las ventanas [08:30,11:00) y [08:30,11:30) Bogotá, objetivos A y B,
SC original con ScInvalidationUndefined, B1 y B2 separados. Todas las celdas
usan la misma evidencia de persistencia C, cuyo primer intento admisible
también satisface las otras tres reglas. Por tanto sus prefijos cubren hasta
la primera decisión de cualquier brazo. Usar únicamente observaciones, vetos
y pivotes hasta el corte, sin consultar geometría final ni resultado para
elegir. Verificar cobertura y abstenerse ante conflicto. Conservar disparador,
cruce, ancla, H4, IFVG, selección y pérdida del FVG opcional, objetivo de
sesión, veto por toque del TP original, oposición, protección activa y cortes
exclusivos. No resucitar rutas. No omitir un primer intento elegible fallido.

Reproducir V4 y persistencia antes de editar. Para la comparación reutilizar
las rutas intactas en fechas sin esperas. En fechas afectadas vincular el
prefijo original y recalcular geometría SL-A/TP-B al corte elegido. Reutilizar
reserva conjunta y simulación V4 incluida la apertura diferida. Aplicar
PairedSlot SC sin reasignación. Una sola reserva, incluso rechazada. Cotejar
los slots completos con B y C donde corresponda. Conservar cobertura de los
casos de julio, agosto, septiembre y octubre sin excepciones en el selector.

## Medición predeclarada

48 configuraciones. Separar asociaciones y eventos por disparador, cierres M1
por instante y dirección, fechas y posiciones. Registrar esperas, protección,
inicio anticipado entre intentos realineados con protección, cierres posteriores
y conjuntos, vetos y colisiones, geometrías, reservas, latencia primera señal
a apertura y contribuciones por operación frente a V4. Medir efecto P en T0,
T en P0 y P1 e interacción por diferencia de diferencias en R y frecuencia.
No interpretar T en P0 como efecto estimable independiente.

Usar IntegratedEconomics, sin ceros imputados ni costes inferidos. Recalcular
por mes y por tipo de disparador sobre su calendario, y sensibilidades sin
7 de octubre y sin mejor operación resuelta (mayor R y primera fecha en empate).
Excluir la sesión completa en cada sensibilidad y declarar denominador. No
alterar decisiones por estas exclusiones. No seleccionar política por retornos.
Exigir segunda reproducción, hashes y regresión. No integrar V5 ni activar.
