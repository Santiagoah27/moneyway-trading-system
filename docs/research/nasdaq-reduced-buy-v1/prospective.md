# Etapa B · Contrato propuesto de observación virtual supervisada

**Pendiente de autorización.** Aquí se especifican las condiciones de arranque
y revisión. Ninguna fecha ha sido asignada, consultada ni reservada para este
candidato. No se incluye un lector de mercado, programador, integración con
Demo ni interfaz de órdenes.

## Decisiones previas indispensables

1. **Finalidad y perímetro.** Aprobar expresamente observar solo
   `EXP-NQ-REDUCED-BUY-ONLY-202512-V1` estático y las huellas del paquete.
   El procedimiento de reajuste anual queda fuera. Si se propone P-VAL-01
   (04/01–31/12/2027), enmendar antes su [uso previsto de cribado para otra
   familia](../nasdaq-quantitative-validation-protocol-v2.md), registrar conflictos,
   exposición humana y técnica, propósito que se sacrifica y alcance de cualquier
   pretensión de independencia. Sin esa resolución la reserva sigue cerrada.
2. **Censo sellado antes de empezar.** Enumerar fechas, cierres, proveedor,
   calendario ET, suspensiones, contingencias y los cinco ordinales de contexto
   por fecha, incluidos los prefijos de 2026. Acreditar permisos de consulta,
   almacenamiento privado y reutilización. Prohibidas sustituciones, relleno de
   huecos o acceso por arrastre al embargo del 01–09/01/2028 y P-HO-01 del
   10/01/2028 al 04/01/2030. No incorporar al entrenamiento las fechas observadas.
3. **Custodia.** Designar custodio independiente, segundo verificador, responsables
   y accesos. Si se aprueba solo separación funcional, documentar la independencia
   que se pierde. La excepción de otra réplica no se hereda. Definir almacenamiento
   privado, evidencia externa de tiempo, acuse verificable, continuidad de sellos,
   copias, retención y tratamiento de fallos o exposición accidental.
4. **Liberación.** Autorizar supervisión diaria limitada a integridad, cobertura y
   salud técnica. Mantener precios, puntuaciones, decisiones y balances bajo
   custodia. Sellar informes mensuales sin entregarlos al equipo de selección
   hasta el corte económico preinscrito. Registrar toda revelación y el efecto
   sobre la independencia de trabajos posteriores.
5. **Diseño y detención.** Aprobar duración, presupuesto de datos, supuestos de
   costes, potencia, efecto económicamente relevante, límites de riesgo y regla
   de cierre antes de recibir datos. Conservar el 95 % global y por ciclo sobre
   abiertas y los requisitos históricos de resolución, muestra y robustez.
   Una campaña corta puede detectar problemas de transferencia. Incluso con
   260 sesiones comparables, el efecto detectable estimado frente a AlwaysBuy
   fue de unos 11,50–11,73 pb por sesión, condicionado
   a la dispersión reciente. [Base y límites](../nasdaq-economic-information-sufficiency-v1.md).
   Una campaña de estimación insuficiente no acredita ventaja ni levanta
   `CoverageBlocked`. Sin recalibración por resultados intermedios.

## Secuencia diaria propuesta

- Antes de admitir una fecha, comprobar permisos y firmas, instrumento, versión
  y suscripción JForex Demo, disponibilidad bilateral, calendario y corte real
  del proveedor, UTC sincronizado con evidencia externa de desfase, zona ET,
  carpeta exclusiva y ausencia de otro proceso. Verificar al menos 10 GiB de
  disco, 3 GiB de RAM y 6 GiB de margen de compromiso al inicio y durante el
  proceso. Detener la captura ante incumplimiento y conservar lo ya verificado.
  Guardas y monitor separados de RidgeDec31. USD 0. Sin órdenes de ningún tipo.
- Autorizar y validar por separado el mecanismo de recepción y sellado real.
  Capturar `USATECH.IDX/USD` por lado con sello del proveedor, recepción efectiva
  y estado de actividad. Presupuestar 42 pares por sesión o 39 si la anterior fue
  abreviada, incluso al abstenerse. No se autoriza trayectoria para MAE completa.
- Usar el [contrato fijo](contract.md). Conservar datos brutos privados, manifiesto
  y calendario, huellas, identidad de fuente, trace ID y eventos de cada guarda.
  Verificar y anclar externamente el prefijo, predicción y recibo **antes de
  las 10:01 ET**. Si se pierde el plazo, N/D definitivo. No reconstruir el día.
  Conservar las incidencias aunque el proceso se detenga.
- Para BUY observar el Ask Open de las 10:01, verificable desde las
  10:02 al completar la barra, y el Bid Close del último minuto de contado.
  Exposición exclusivamente virtual, máxima una por sesión. Sin capital,
  dimensionamiento, SL, TP, reentrada ni ajuste dinámico. Registrar esos
  extremos también para AlwaysBuy en las abstenciones válidas. Las llegadas
  posteriores no alteran el sello previo.
- Sellar extremos, resultado e incidencias por separado, enlazados a la decisión
  y al cierre de custodia precedente. Reproducir desde las entradas preservadas
  por el segundo verificador. Ante desajuste, aislar, suspender liberación e
  investigar. Sin nueva predicción ni repetición automática.

## Conciliación y revisión

Con E = medio de entrada, F = medio de salida, Y = `10000 (F−E)/E`,
K = `10000 [(Ask−Bid)entrada + (Ask−Bid)salida] / (2E)`, verificar
`BUY = Y−K = 10000 (Bid final − Ask inicial)/E` en pb. Comparar K con el coste
previsto a las 10:00. El margen de 2 pb solo interviene en la decisión.
Restar 1 y 2 pb adicionales por exposición en sensibilidades separadas,
sin reseleccionar. Diferenciar estos cruces modelados de costes completos,
latencia, deslizamiento y ejecución realmente obtenida.

- Denominador formal de cobertura = todas las sesiones abiertas del censo.
  Conciliar nominales, cierres, abreviadas, decisiones válidas, abstenciones,
  N/D, BUY, entradas desconocidas, censuras, resolución y controles conocidos.
  Cobertura de política = (abstenciones válidas + BUY resueltas) / abiertas.
  Resolución = BUY resueltas / BUY. Sin denominador, N/D.
- Por mes, ciclo y acumulado publicar suma en pb, operaciones con ganancia, pérdida
  o empate, media por compra resuelta y por sesión de política conocida, PF,
  frecuencia, tiempo expuesto, coste previsto y observado, sensibilidad y fallos.
  Una abstención válida aporta cero. Nunca imputar cero a desenlaces ausentes.
  Mantener el drawdown aditivo desde el máximo previo incluyendo el origen,
  sin reinicio mensual. Con lagunas, marcar trayectoria parcial y riesgo
  intradía desconocido.
- Contraste principal propuesto por sesión sobre la intersección conocida con
  AlwaysBuy, además de exigir expectativa absoluta positiva. Exposición equivalente
  retrospectiva solo descriptiva. Mantener los intervalos por bloques y la
  incertidumbre preinscritos antes de la liberación. Sin modificar el candidato,
  consumir otras reservas ni promover a Demo por resultado favorable.
