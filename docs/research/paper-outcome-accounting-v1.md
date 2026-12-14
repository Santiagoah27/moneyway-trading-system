# Contabilización idempotente de resultados simulados V1

`PaperOutcomeAccounting.PostAsync` acepta la entrada simulada original, la evidencia de su resultado y un corte UTC. Comprueba la cuenta persistida, su moneda y su alcance, y reutiliza [la valoración monetaria](paper-monetary-valuation-v1.md) para validar la asignación previa a la entrada, clasificación y disponibilidad del resultado. Los casos sin valoración conservan el motivo de abstención.

El flujo invocante debe suministrar un `IPaperOutcomePostingAuthorizer` de confianza que verifique la procedencia original y una aprobación explícita. Recibe el SHA-256 de la valoración, que vincula la cuenta, candidato, versión, clase, entrada, asignación, resultado y movimiento. Debe devolver una aprobación verificada para ese digest, con procedencia y disponibilidad UTC entre la evidencia del resultado y el corte. Una referencia o un hash aportado por sí solo no autentica una aprobación. V1 carece de verificador por defecto y no reutiliza firmas cuyo alcance sea la lectura de cohortes retrospectivas. El adaptador queda disponible por composición interna con un verificador adecuado. La política operativa y su integración de sesión siguen pendientes.

## Identidades y persistencia

La clave primaria existente usa la cuenta y un identificador de movimiento derivado del SHA-256 de la identidad estable de posición en el espacio `moneyway.paper-outcome.v1`. Otro identificador de resultado para la misma posición no crea un segundo movimiento. El índice filtrado de cuenta y referencia rechaza la reutilización de un resultado para otra posición. Las colisiones se resuelven comparando la valoración original del movimiento ya guardado. Los reintentos válidos preservan la primera aprobación y la primera fecha de contabilización.

Cada movimiento `GrossHypotheticalOutcome` almacena el importe, el digest y una traza JSON inmutable en una sola escritura. La traza conserva el vínculo con la entrada y su riesgo original, incluido el origen del R y la aprobación. El valor cero registra que la posición ya fue contabilizada, con efecto cero sobre el saldo. Los importes fuera de `numeric(19,4)` se rechazan y la valoración completa queda disponible como diagnóstico. Las correcciones económicas usan una reversión vinculada y conservan la identidad original. La reversión no vuelve a habilitar la posición para contabilizarla.

## Saldo de investigación

El saldo con resultados de este adaptador se identifica como `GrossHypotheticalResearch` o `ExplicitAndGrossHypotheticalResearchMovements` si la cuenta también tiene valoraciones explícitas previas. Las cuentas de evidencia OHLC condicional y de simulación calificada permanecen separadas. El importe es bruto hipotético y la disponibilidad de costes se conserva. No hay cálculo neto, importación histórica, publicación automática de sesión ni ejecución de broker.

La migración `GrossPaperOutcomePosting` agrega la traza y el índice filtrado al esquema existente, y conserva los movimientos previos. Usa el [procedimiento de migración local de DEV](paper-trading-ledger-v1.md#preparación-local-y-apertura). Una base con movimientos nuevos no admite volver a la forma anterior sin perder su representación. La restricción anterior impide ese rollback.
