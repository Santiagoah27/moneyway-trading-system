# Protocolo · Calidad del objetivo y economía de entrada Nasdaq V1

`EXP-NQ-STRUCTURAL-TARGET-QUALITY-ENTRY-ECONOMICS-V1`. Hipótesis MoneyWay
`candidate`, exclusivamente Development. Congelar UTF-8 LF antes de observar
resultados alternativos. Base 7e17cfe478102bc3fc670019ec389e688226119b.
Las nueve entradas y los resultados publicados son conocidos.

## Sellos y población

- [V4](nasdaq-integrated-v4-causal-lifecycle-v1.ndjson)
  `4382b622288a20f8ba59ab307a25898796ed929aaa56953d055b3e6619546eac`.
- [Persistencia](nasdaq-causal-setup-persistence-first-executable-realignment-v1.ndjson)
  `208f2aa1a5067b6beb525ae09193af6ef824477fda56d005a5e0d791c9af2acf`.
- [Sincronización](nasdaq-causal-m1-m5-protection-timing-same-close-v1.ndjson)
  `cbae864dc65c023f87ebf584f018ca530d31f45656aa16646fc877ddb7d1ab34`.
- [Protocolo temporal](nasdaq-causal-m1-m5-protection-timing-same-close-v1-protocol.md)
  `69af76b062db84a8dabf76bdaf4a65483df13f36614617adb9e2e93d98298d89`.
- [Aprobación económica V4](nasdaq-integrated-v4-independent-economics-v1-approval.json)
  `00dc149aac2dc5f30a2c9dae4f5a1a3ab6ae8b84ec89a27d1f22f130120f63dd`.
  Solo se verifica su sello. No ejecutar la evaluación independiente.

Reutilizar Population con sus cinco paquetes, 75 fechas julio–octubre,
152 claves US100 OANDA. Hora nativa UTC+3 nominal, UTC en trazas. Bogotá
[08:30,11:00) auditada y [08:30,11:30) experimental por separado. Horizonte
de gestión diario V4 sin extensiones. Objetivos A/B independientes. V4
original intacto y tres tiempos P1-T1 principal, P0-T0 (= P0-T1) y P1-T0,
cada uno con SC original, B1 y B2. Sin sumar muestras compartidas.
Sin Validation, HeldOut, H-RETRO-04, datos prospectivos ni nuevas descargas.

## Contrato común

[Especificación §17](../strategies/nasdaq/strategy-specification.md#17-take-profit)
y ADR 0003, 0004, 0025, 0027–0032. Importancia, gestión, mitigación y
coordenadas no adjudicadas siguen pendientes. El objetivo contextual gobierna
el setup y sus vetos. La referencia local original durante la espera sigue
siendo un veto de persistencia independiente, incluso al cambiar el TP final.
No modificar detección, timing, SL-A, soporte, H4, arbitraje, SC, reserva
única sin reentrada ni fill diferido. Sin filtros de ratio. Una observación
posterior no corrige un prefijo. Las señales sin SL carecen de geometría.
Un fallo de cobertura o identidad no autoriza completar la evidencia.

Al corte de señal elegir entre referencias disponibles entonces. Precio
exacto, dirección favorable, contacto inclusivo y sin buffers. Volver a
comprobar el intervalo de espera y la apertura. Conservar empates compatibles
con todos sus identificadores. No desempatar por recompensa.

| Brazo | Selección fijada |
|---|---|
| TP-A | B de NasdaqStructuralExit, M5 intacto más próximo |
| TP-B | C de NasdaqStructuralExit, HH para BUY o LL para SELL con relación estricta, sin extremo simultáneo, más próximo intacto. Respaldo local original si falta extensión |
| TP-BOnly | Mismo B sin respaldo, contraste para aislar su contribución |
| TP-C | E del estudio anterior, objetivo exacto de sesión vigente y seleccionado con su conjunto íntegro de identidades, sin sustitución |
| TP-D | Prioridad de sesión según §17, requiere la misma identidad contextual y vigencia. Si no existe referencia de sesión, inventariar H1/H4 sin elegir una coordenada o prioridad sin validación. Nunca revivir una ruta bloqueada ni sustituir un objetivo consumido. Sin PDH/PDL |
| TP-E | Documentar contacto M5 intermedio y trayectoria posterior de B/C, sin otra orden ni P&L propio |
| TP-F | F anterior, simetría respecto al riesgo de señal, sin recalcular al abrir. Solo diagnóstico |

En D separar ausencia, consumo, cobertura, conflicto, indeterminación y
coordenada no acreditada. No se propone otro rango ordinal de pivotes.
Registrar procedencia, extremos, vecinos, relación, confirmación, contacto,
distancias e intermedios. Los pivotes horarios de inventario son diagnósticos.

## Dos comparaciones

I. Por cada apertura TP-A congelar identidad, dirección, disparador, señal,
reserva, fill y SL. Variar solo salida. Rechazar alternativa tardía, consumida,
ambigua, desfavorable o sin cobertura con motivo explícito. Simular hasta
el horizonte común. Distinguir comparabilidad de resolución.

II. Reutilizar el prefijo verificado anterior al TP de todas las rutas.
Recalcular la geometría para cada política antes de reservar, incluso en
conflictos. Reaplicar reserva, convergencia, espera, protección, SC y salida
con los contratos originales. Comprobar contra los slots TP-A completos y
comparar preservación, pérdida, nuevas entradas y bloqueos. Las rutas sin
señal protegida se conservan con su causa. No saltar a un intento posterior
para mejorar el resultado.

## Medidas fijadas

- Registrar tiempos de cruce, trigger, inicio y observación del pullback,
  realineación inicial, confirmación SL, señal, apertura y salida. Separar
  desplazamiento firmado adverso, riesgo, recompensa y ratio en ambos cortes.
- Excursiones sobre minutos cerrados desde apertura hasta resolución o primer
  hueco. Reportar cotas con extremos de minutos anteriores y precio acreditado
  de salida, separadas de la envolvente de la última vela, cuyo orden se
  desconoce. Captura favorable = ganancia en puntos / MFE, solo si hay
  ganancia y MFE positiva. Duración hasta evidencia de salida o censura.
  Tras contacto intermedio medir avance y retroceso frente al nivel desde
  la vela siguiente hasta el fin de la alternativa. No seguir tras SL.
- IntegratedEconomics por celda, resueltas, ambiguas e incompletas separadas.
  Frecuencia por fecha, expectativa, mediana, win rate, PF, drawdown realizado,
  R/sesión, delta en parejas resueltas, contribuciones por mes, dirección,
  origen SC/IFVG y persistencia. Excluir una fecha a la vez, mejor ganadora
  (primera fecha en empate) y 7 de octubre sin retocar reglas. Sin R imputado.
- NasdaqDemoExecutionCosts sin evidencia monetaria correlacionada. Neto N/D.
  Reutilizar sensibilidad documental 0,05 y 0,10 R por resuelta y umbral de
  coste medio que agotaría una expectativa positiva, sin duplicar cargos.
- Comparar cobertura, frecuencia, retorno, duración y riesgo sin ponderaciones.
  Mantener TP-A si no hay dominancia defendible. Repetir en proceso nuevo,
  verificar hashes y regresión. Sin V5, promoción, admisión ni ejecución.
