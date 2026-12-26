# Development · verificación previa a P1

**Resultado**. En las 75 sesiones de julio a octubre de 2026 se reproduce
el comportamiento previo. F2 y G1 no se activan en las nueve posiciones
por ventana. La diferencia observada de 0 R en las parejas resueltas
describe la coincidencia de las salidas. El efecto de activar las hipótesis
sigue sin estimar. Se mantiene todo el protocolo, incluidos los resultados
negativos y la incertidumbre de ejecución.

## Dos pasadas y controles

La reproducción independiente de los cálculos sobre los mismos datos
generó dos archivos de 668.229 bytes cada uno, ambos con SHA-256
`2fe346c8fa0ca5a8ff24b23819a5aba687ffeb00f73871400f172dcaf6b2a15e`.
Los 75 registros de control de gestión reproducen el resumen de bytes
`d64d7fb2a310865c66225f17b9da297a6734d33fb3bc36e1a4827545a844c85d`.
Se contrastan además clave y slot de las 450 filas originales de V4 y V5.

Cada ventana contiene 152 candidatos. Se conservan los 75 días y todos
los estados de espera y bloqueo. Las fechas de apertura y sus resultados
coinciden entre ventanas. Se cuentan una sola vez en este resumen.

| Variante | Posiciones | G / P / BE / incompleta | R conocido | R medio resuelto | Puntos | R sin la mejor |
|---|---:|---|---:|---:|---:|---:|
| V4 | 5 | 4 / 1 / 0 / 0 | +0,979031 | +0,195806 | +48,70 | +0,21143 |
| A1 · TP-A | 9 | 7 / 2 / 0 / 0 | +3,003433 | +0,333715 | +63,10 | +0,86298 |
| A2 · TP-B | 9 | 6 / 2 / 0 / 1 | +6,698221 | +0,837278 | +216,10 | +3,00159 |
| B1 y B2, cada uno | 9 | 6 / 2 / 1 / 0 | +6,698221 | +0,744247 | +216,10 | +3,00159 |
| D50 | 9 | 6 / 2 / 0 / 1 | +4,617692 | +0,577211 | +127,85 | +1,69915 |
| D+B1 y D+B2, cada uno | 9 | 7 / 2 / 0 / 0 | +4,850827 | +0,538981 | +139,60 | +1,93229 |

Las nueve reservas corresponden a 12 % por sesión y 5,92 % por candidato.
El drawdown conocido máximo es 1 R en cada fila. El 25 de agosto se
resuelve A, sigue incompleta B y los dos BE cierran planos. Las ocho
parejas A/B resueltas aportan +4,161058 R de diferencia de B sobre A.
La suma aritmética de registros incompletos por brazo no estima ese delta.

## Mecanismos observados

- El paso V4 → persistencia con SC-B1/P0T0 añade cuatro aperturas con
  +0,970524 R y conserva las cinco anteriores. El inicio temprano cambia
  dos entradas con −0,466281 R. La igualdad temporal cambia una, con
  +1,520160 R. A reloj final fijo el veto de origen retira una ganadora
  de +0,650442 R. Esta última comparación es paralela y no se suma a las
  anteriores. Ver [pasos](development-steps.tsv) y [reservas](development-ablation.tsv).
- E1 no encuentra una recuperación correctiva estricta anterior en las
  47 rutas con escaneo a las 11:00 y 51 a las 11:30. No hay precio
  adelantado comparable ni estimación de una entrada alternativa. La
  prueba sintética simétrica sí produce una señal previa cuando existe
  el pivote. [Trazas](development-candidates.tsv).
- E2 registra cuatro contactos interiores y dos aperturas sobre el borde
  o más allá. El 11 y 31 de agosto y el 2 de octubre TP-B se alcanza sin
  retorno. Esas tres ganadoras quedarían fuera de una espera obligatoria.
  No hay fill acreditado en los otros seis casos. El 22 de julio y el 18
  de septiembre, ambas pérdidas completas, también muestran contacto.
- F1 identifica un SL anterior a la toma y al ancla el 21 de octubre,
  una ganadora. Siete aperturas tienen una referencia vigente y dos tienen
  varias. Ninguna ofrece la alternativa independiente de F2. Las nueve
  protecciones originales permanecen intactas. [Inventario](development-stops.tsv).
- G1 observa ocho disparadores SC y un IFVG. Ninguno pierde el origen
  por cierre durante la exposición. G2 observa dos pérdidas de nueva
  protección, el 25 de agosto y el 18 de septiembre. La primera corresponde
  a una posición censurada y la segunda a un SL. No se imputa una salida.
  [Posiciones](development-positions.tsv) y [cierres](development-exits.tsv).
- F2, G1 y las dos interacciones con BE preservan todas las entradas de
  su control, sin ganadoras eliminadas ni nuevas operaciones. La censura de
  B persiste en F2-B y G1-B. [Pares](development-pairs.tsv),
  [resumen](development-paired.tsv), [métricas](development-metrics.tsv)
  y [criterios de lectura](interpretation.md).

## Reproducción

Con el entorno local de Development autorizado, usar
`MONEYWAY_BINDING_DEVELOPMENT_ROOT` para el directorio de sesión.
Ejecutar la prueba de integración `EntryRiskDevelopment` dos veces con
`MONEYWAY_ER_DEV_EXPORT` igual a 1 y luego 2. Las escrituras son exclusivas
y los archivos preexistentes deben ser idénticos. Desde la raíz del repo
usar los módulos siguientes en secuencia.

```text
python -B -m tools.research.audit_nasdaq_entry_mechanisms
python -B -m tools.research.seal_nasdaq_entry_risk
python -B -m tools.research.compare_nasdaq_entry_risk development
```

Los dos primeros verifican los artefactos existentes. El tercero
reconstruye las tablas en memoria y exige igualdad. Se necesita el archivo
de resultados B/C/D liberado. El proceso no solicita históricos nuevos.
La exposición de estos datos y el tamaño de la muestra impiden inferir
rentabilidad o independencia estadística.
