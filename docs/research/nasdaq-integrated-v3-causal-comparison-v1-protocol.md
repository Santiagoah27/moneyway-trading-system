# EXP-NQ-INTEGRATED-V3-CAUSAL-COMPARISON-V1

Protocolo previo del 21 de diciembre de 2026. Base dev 732ace01e6c632171d7c4b2308bcaf36ea1492d4.
Candidato MoneyWay aislado bajo ADR 0027–0030. No hay promoción, señal,
órdenes, admisión canónica, uso del holdout ni ajuste con diciembre.

## Inventario fijo

Repetir sin cambios el [protocolo emparejado](nasdaq-integrated-development-v2-protocol.md)
LF SHA-256 1a38ac1c718380aba591530daffd8b47db54e9c999e5f82632e7f87ad7ade913.
Control completo [V2](nasdaq-integrated-development-v2.ndjson)
31bb3ae05e22e46854d6422c734e65d42438ac1f673ce5a7a3e9101aa9a20c79.
Población Development V1 80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38.
Conservar los paquetes autorizados y los doce pares de originales y metadatos,
64 fechas, 136 claves originales, 385 cortes H4 anteriores y la fecha sin sonda.
[Linaje](nasdaq-h4-structural-reference-lineage-v1.ndjson)
08b1b9e26b1628ad6af48b5b5c56c7fc283f77d97504e063b362fb4fb43542ff.
[Membresía](nasdaq-h4-causal-structural-turn-membership-v1.ndjson)
0375e0875ad19941265e47b711c99dfdfaa9b82bc6d04eb36b1e8b64b5cdccf5.

Conservar UTC+3 nominal al cierre, controles de cobertura +0 y +2, cursor
canónico H1/M5/M1/H4, 210 prefijos, 209 pasos, 08:00 preparación,
[08:30,11:30) Bogotá y horizonte de salida original. No autenticar tiempos
ni completar huecos. No usar desenlaces para seleccionar hipótesis.

## Dos comparaciones separadas

La A antigua es Integrated V1, conservada como regresión. Para **cada** brazo
V2 congelado (B sesión A y C sesión B, ambos TP B SL A) ejecutar tres ramas.
No sumar sus posiciones como muestras independientes.

- A conserva el resultado congelado completo, incluida toda abstención.
- B reproduce desde los paquetes la misma configuración con D/E/F adjuntos
  y exige igualdad de toda la proyección publicada de A salvo el diagnóstico.
  Cualquier diferencia invalida la comparación.
- C usa solo F de episodio extendido, una vez al primer cruce demostrado
  disponible por clave. Es la primera sonda visible en el lifecycle y una
  hipótesis de investigación. Nunca se anticipa en preparación. Sin cobertura
  bloquear. Con un lado único, abstenerse antes de valorar compatibilidad
  cuando haya una ruta contraria múltiple o sin orden, con cuerpo todavía
  no perdido, según el criterio de las cinco claves del estudio anterior.
  Conservar la clasificación bruta. Conflicto e indeterminación se abstienen,
  contradicción bloquea y solo soporte explícito sin ambigüedad supera H4.
  No resuelve dirección humana, vigencia SC u otra guarda transversal.

Congelar el conjunto permitido antes de evaluar resultados. Las rutas V2 son
independientes hasta la reserva. Reutilizar el recorrido contrafactual idéntico
de cada clave permitida, con todos los sucesos de mercado, incluidos los
opuestos. Las demás terminan en H4 para C y se conservan solo en A/B.
Recalcular la reserva con todos los competidores permitidos y el simulador
original. Mantener empates, cancelaciones, invalidaciones, política de primer
intento, rechazo sin reintento y apertura modelada al minuto siguiente. Ninguna
reactivación de un terminal. Registrar cualquier cambio de reserva inducido.
No cambiar cruces, excesos previos, anclas, confirmación, arbitraje, objetivo,
FVG, retroceso, realineación, ventana, protección, riesgo ni salida.

Preparación sin sonda y diagnósticos al cruce, confirmación, FVG, retroceso,
realineación, decisión documental, reserva, apertura observada y desenlace
según disponibilidad. Solo usar prefijos cerrados al corte. No inferir orden
intravela. Los campos de control posteriores son contrafactuales para una
ruta detenida. No consultar el desenlace para decidir el filtro.

## Medición predeclarada

Mantener por fecha, configuración y clave la clasificación, primera divergencia,
razón de parada, etapas y tiempos, decisión de sesión y resultado contrafactual.
Embudo con pérdidas absolutas y porcentaje del escalón previo. Reservas y
operaciones por sesión, sin confundirlas con geometrías. Comparar frecuencia,
desenlaces retenidos, omitidos y nuevos por fecha e identidad de señal,
R descartada y pérdida evitada. Tiempo desde disponibilidad del cruce hasta
cada hito entre quienes llegan. Cobertura H4 separada de la intradía.

Por mes y total, posiciones, resueltas y abiertas sin resolución, signos,
tasa de acierto, suma, media o esperanza empírica, mediana de R, media por
signo, factor de beneficio si hay pérdidas, drawdown máximo desde cero sobre
cierres cronológicos. R individual nula si no hay cierre. Cociente bruto
observado por fechas de la muestra solo si existen cierres, sin imputación
individual. Sin posiciones o denominador nulo dejar métricas dependientes
sin valor. Sin costes verificables no hay neto. Una muestra mínima o dominada
por un caso es insufficient_evidence. No anualizar. Exigir dos reproducciones
idénticas UTF-8 LF y regresión completa habilitada antes de publicar.
