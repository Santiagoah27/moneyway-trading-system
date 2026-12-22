# EXP-NQ-CAUSAL-CONVERGENT-SETUP-IDENTITY-RESERVATION-V1

Preinscripción del 21 de diciembre de 2026 sobre dev 9fd0670333c489562cc8e634fe4d42770876810f.
Hipótesis de investigación MoneyWay bajo ADR 0027–0030. Sin señales, admisión,
revisión de H4, órdenes, despliegue ni acceso al holdout. Se conocen las tres
reservas rechazadas y las trazas previas. Sus desenlaces potenciales no se
consultan para definir identidad.

## Población y contraste

Los [protocolos V2](nasdaq-integrated-development-v2-protocol.md) y
[V3](nasdaq-integrated-v3-causal-comparison-v1-protocol.md) fijan población,
cortes, temporalidad, estrategias, riesgos y simulación. 64 sesiones, 136
claves, UTC+3 nominal al cierre, ventana experimental [08:30,11:30) Bogotá.
Mantener frontera humana 11:00 separada. Reproducir las dos configuraciones
sesión A y sesión B con TP B, SL A, por separado para V2 y V3. No contar
varias veces un mismo desenlace físico. Controles SHA-256 UTF-8 LF
`31bb3ae05e22e46854d6422c734e65d42438ac1f673ce5a7a3e9101aa9a20c79` y
`b59e5a8c904cad97a1223e979405882f262e36ae5571b62530124e10743bc267`.

A es el control completo intacto. B adjunta diagnóstico sin cambiar rutas,
reservas ni resultados. C solo cambia la representación de los competidores
de la primera reserva cuando se demuestre equivalencia. No cambiar la toma,
anclas, confirmación, arbitraje, zonas, retroceso, realineación, objetivos,
invalidaciones, SL, TP, ejecución o política de primer intento. V2 conserva
H4 diagnóstico y V3 exige el paso individual original al cruce. Ningún miembro
excluido se incorpora por parecido. Mantener todos los bloqueos estratégicos
transversales en las tres ramas, incluida la validación humana de dirección.

## Hipótesis de identidad

La [especificación §6.2](../strategies/nasdaq/strategy-specification.md)
describe extensión del mismo lado antes de confirmar como continuidad del
setup pendiente. Toda prueba de equivalencia aquí es documental condicional.
La equivalencia operativa sigue sin establecerse.

1. Congelar el primer instante de reserva del simulador V2 con las decisiones
   visibles hasta entonces. Comparar todos los competidores distintos en ese
   instante. Una reserva solitaria conserva el control. No separar subconjuntos
   favorables ni aprovechar candidatos tardíos. La decisión no lee desenlaces.
2. Cada miembro necesita su propia geometría documental elegible a tiempo,
   suficiente cobertura, cruce demostrado, ancla y confirmación causal únicas,
   dirección coherente, orden resuelto, objetivo vigente, evidencia de origen,
   FVG y realineación completas, SL y TP vigentes. Vetar una toma de orden
   previo irresuelto, colisión relevante, carencia de cobertura H4, invalidación
   o disparador sin criterio de vigencia (SC). No transferir elegibilidad.
   Validar la ruta congelada incluso cuando otra procedencia sea idéntica.
   Las etiquetas de independencia, repeticiones y validez genérica de la
   investigación no dan permiso de entrada. Se exige prueba positiva de
   continuidad y ausencia de toda cancelación modelada hasta la señal.
3. Las referencias deben ser distintas, del mismo lado, con tomas ordenables
   por velas distintas y extensión estricta hacia un nivel más lejano antes de
   la confirmación común. No inferir orden en una sola M1. Mantener cada
   primera disponibilidad, ancla original y sustitución. Para esta hipótesis
   exigir la misma cadena de anclas M5, última ancla, congelación y dependencias
   estructurales. Los recuentos de intervalos por nivel no son nuevos setups.
4. Igualdad de fuente, sesión, perfil, sentido, evento de mercado y zona IFVG
   invertida, fecha de confirmación, FVG de continuación, retroceso que produjo
   la señal, realineación, disponibilidad, señal, pivote de SL, referencias
   TP y geometría completa. Exigir la misma historia downstream de estados,
   cancelaciones y velas, sin huecos. No igualar solo por precios.
5. El objetivo debe tener mismo nivel y conjunto exacto de identidades fuente.
   Admitir distintos instantes de selección solo si ambos lo fijaron antes de
   confirmar, ya estaba disponible en cada selección, y hay prueba continua M1
   sin contacto desde la selección más temprana hasta la señal. Exigir también
   ausencia de toma opuesta desde la primera toma. Se preservan todas las fechas.
6. Distinguir contradicción material, evidencia insuficiente y equivalencia.
   Ante cualquier duda conservar el resultado original. Una equivalencia
   demostrada consume exactamente una reserva con el conjunto ordenado de
   procedencias, una identidad causal común y una sola proyección técnica
   determinista al simulador intacto. No elegir por resultado. Verificar
   invariancia por permutación. Nunca habilitar reentrada tras rechazo.
   El contacto, protección y ejecución posteriores se resuelven exclusivamente
   mediante el mismo modelo de resultado, una vez congelada la identidad.

## Medición

Por sesión y configuración conservar traza, bloqueos, divergencia al primer
instante, miembros y contrafactual. Embudo original hasta geometría. Contar
grupos potenciales, equivalentes, materiales e irresueltos, reservas, rechazos,
aperturas retenidas y nuevas, duplicaciones reales y resultados incompletos.
Aplicar IntegratedEconomics por mes y total. Solo cierres resueltos aportan R,
medias, acierto, factor y drawdown. Sin posiciones no imputar R, sin pérdidas
no estimar factor, sin costes demostrables no estimar neto. Informar pérdidas
recuperadas. Ninguna inferencia de rentabilidad sobre muestras mínimas.
Exigir dos ejecuciones deterministas, controles congelados y regresión completa.
