# Nasdaq · Vela de inversión como C2 de continuación M5

EXP-NQ-M5-INVERSION-CANDLE-CONTINUATION-OVERLAP-V1 · 27/12/2026 · candidate.
Diseño previo sobre 6ef55f4f88c9d27f69f0924bb69a9a8d6c65c1e4. Sin promoción.

## Alcance documental

La [corrección de octubre](../strategies/nasdaq/strategy-specification.md#13-5m-continuation-fvg)
y el [ADR 0025](../decisions/0025-define-nasdaq-demo-human-evidence-contract.md)
siguen vigentes. Rigen las restricciones de investigación de los ADR 0027–0032.
La hipótesis procede de la lectura visual de la clase del 30/06, fragmento 06
05:00–05:20, y la explicación posterior a 05:44. Falta adjudicar el pivote
roto. El caso del 29/06 conserva NO TRADE, con M1 09:04 anterior a C3 09:05.
El [estudio contextual](nasdaq-m5-contextual-sequence-v1.md) admite con
FormationAfterConfirmation un cierre posterior incluso si la inversión es C1.
No aísla C2 con gestión V5. El [estudio anterior](nasdaq-m5-formation-retest-entry-quality-v1.md)
excluye todo solapamiento, incluido C2.

## Comparación única

- Leer A opcional y B estricta desde el registro anterior sellado
  `1db06fbc4436893f35e1d247d2302d3e4d3e5f9bf28aa0d723186d01f3e0f229`.
  Preservar las 75 fechas Development US100 OANDA Demo, cinco paquetes,
  reloj UTC+3 condicional, cierre nominal y cursor StrategyReplayContext.AsOfUtc.
  Evaluar por separado [08:30,11:00) y [08:30,11:30) Bogotá.
- C mantiene B e incorpora únicamente la primera formación en dirección del
  trigger cuya C2 sea la propia vela verificada de SC o inversión IFVG.
  C1, C2 y C3 M5 consecutivas. C1 puede preceder la toma, la inversión debe
  seguir a la toma. Cierre C3 = cierre de inversión + 5 min. Mismo perfil
  MiddleCloseConfirmation. Excluir la zona de origen. Una identidad dudosa
  bloquea. Los roles C1 y C3 de la inversión son solo diagnósticos.
  Sin C2 se conserva la espera estricta. Tras elegir, sin sustitución.
- Mantener vetos de B, SC B1, H4 contextual, objetivo de sesión B, P1T1,
  reserva única y sin reentrada. Retroceso M1 con apertura desde cierre C3,
  realineación posterior sin exigir contacto. SL-A estructural y TP-A/TP-B,
  mismo horizonte y reglas de ejecución. Un cierre invalidador anterior
  o simultáneo no permite rescate. No usar sufijos para elegir.
- Comparar cierre de formación y señal, cancelaciones, protección y entradas
  por clave y trigger. Identidad de apertura exige misma reserva, claves,
  dirección, tiempo, precio, realineación y stop con su pivote. Contar pérdidas
  y ganadoras que desaparecen sin reemplazo por separado de los retrasos.
  Priorizar 02/10 y 07/10. Frecuencia por fecha. Distancias efectivas, ratio
  y excursiones garantizadas en medianas por apertura. R bruto en resueltas,
  expectativa por resuelta, PF, drawdown acumulado cerrado y sensibilidad sin
  mejor ganadora. Sin ceros imputados, costes o neto inferidos.
- Usar P1 solo como inventario publicado. Sin Validation, HeldOut, nuevas
  poblaciones ni cambios operativos. Sin mejora material reproducible de
  oportunidades y geometría, cerrar esta familia sin ensayar otros solapamientos.
