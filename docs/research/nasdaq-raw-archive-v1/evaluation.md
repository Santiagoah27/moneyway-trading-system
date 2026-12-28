# Propuesta de evaluación interrumpida · Development exploratorio C2–C4

**Pendiente de aprobación.** La aprobación del contrato de custodia permite separar decisiones. No aprueba una semántica nueva de evaluación, adquisición ni simulación. Se conservan las 782 fechas de [V2](../nasdaq-strategic-discovery-v2/README.md), marzo de 2020 incluido, los costes, límites económicos y presupuesto de [Discovery V1](../nasdaq-strategic-discovery-v1/README.md). La población es retrospectiva y estadísticamente limitada. No puede convertirse en validación independiente.

## Antes de observar señales

Congelar para cada fecha y estrategia la identidad del paquete, referencia al tramo y hash, zona y reloj autenticados, instantánea de calendario con fuente y vigencia, corte de disponibilidad, estado y causa por lado. Registrar por separado hora del hecho, hora de disponibilidad y fecha de la evidencia documental. Una corrección histórica sirve para auditar el expediente. No entra en un prefijo anterior a su disponibilidad. Conservar la primera versión y registrar revisiones.

Usar los [seis estados documentados](../nasdaq-historical-data-semantic-contract-v1/README.md) sin imputar velas. La pausa programada requiere instrumento, fecha y tramo específicos. Distinguir una interrupción confirmada de falta de actividad de cotización con canal íntegro y de pérdida demostrada de datos. Un cero, un aviso general de estrés o una apertura sin precio ejecutable dejan la causa sin resolver. Una plana positiva se conserva y se revisa. Ningún estado de indisponibilidad permite inventar precio, prioridad intrabar o fill.

**Puerta de cobertura.** Mantener 95 % global y por ciclo con redondeo hacia arriba, sin pérdida estacional sistemática. Con denominador íntegro, mínimos de 743/782, 247/260, 248/261 y 248/261. Una jornada enteramente cerrada solo se descuenta según la regla preexistente, con prueba externa fechada, antes de resultados, conservando su fila y mostrando ambos denominadores. Pausas parciales, estrés, suspensiones y fallos no se descuentan. La [decisión anterior](../nasdaq-strategic-discovery-v2-results/decision.json) continúa bloqueando la evaluación. No se repitió la calificación.

- Candidato EXP-NQ-STRUCTURAL-RESUMPTION-V1. Formación M5 desde 02:00 Bogotá, M1 para contactos y realineación, ventana [08:30,11:00). Conservar la máscara de 539 M1 y 107 M5. Ninguna pausa concede crédito por una barra requerida. H1 y H4 son diagnósticos.
- Controles V4 y V5. Mantener 15 H1, alcance autorizado de 40 horas, contexto H4 y prefijos originales. Acreditar equivalencia de proveedor y reloj +3 sin cambiar identidades. Si falta, comparación N/D. Las pausas fuera de las barras exigidas no crean requisitos nuevos de continuidad del reloj.
- Mantener una máscara fija para cobertura y una traza causal distinta para el desenlace. No usar disponibilidad futura de gestión para elegir fechas, entradas o financiación. Si falla un requisito de población, solo se admite diagnóstico de datos hasta nueva decisión expresa.

## Dos ejes de clasificación propuestos

| Estado de sesión | Condición observable | Tratamiento |
|---|---|---|
| Eligible | Todas las dependencias de señal exigidas están acreditadas | Permite evaluación únicamente si se superan las demás puertas. Registrar abstención demostrada o entrada efectivamente modelada. |
| NotEvaluable | Falta evidencia necesaria para decidir o ejecutar, hay reloj ambiguo, cierre total o pérdida de continuidad requerida antes de entrar | Motivo y primer corte. N/D sin imputación. Si una decisión anterior ya era observable, se conserva en anexo sin reclasificar la máscara. |
| Censored | Entrada ya observada y falta evidencia para resolverla hasta el horizonte, doble contacto de orden incierto o posición abierta al límite | Mantener su entrada, reserva y denominador original. Resultado N/D. La censura es una etiqueta del desenlace, no una exclusión retrospectiva de cobertura. |

Registrar por separado `prefixEligible` y `outcomeStatus`. El estado mostrado es Censored si hay posición inconclusa, y en otro caso el de la máscara. Una operación conocida en un día de prefijo parcial permanece en el anexo de incidencias. Una abstención probada en una fecha elegible aporta cero solo al estimando por sesión. Si hay intención o reserva pero falta la apertura ejecutable requerida, no crear una posición ni contabilizar una abstención resuelta.

1. Antes de la entrada, ante interrupción que afecte una dependencia, conservar el último prefijo y su bloqueo. No unir pivotes a través del hueco, saltar a otra apertura, reiniciar el escenario ni permitir reentrada.
2. Tras una entrada, seguir M1 hasta resolución causal, primer hueco o medianoche local, lo que ocurra antes. Una pausa posterior a la salida no modifica el resultado. Si la posición seguía abierta al perder continuidad, conservar la censura incluso si se conoce la reapertura. No llenar SL/TP durante el tramo sin cotizaciones ni deducir la secuencia a partir de la vela siguiente.
3. Mantener SL, TP, reserva única y cancelaciones congeladas. Registrar incertidumbre en costes aparte del estado del precio. No inferir netos si falta calibración, ni una trayectoria continua de cuenta tras una exposición irresuelta.

Publicar por ciclo, mes y régimen las 782 identidades, elegibilidad técnica, incidencias, abstenciones, entradas, censuras y resoluciones, con desglose de marzo. Preservar la exposición a estrés. Informar estimaciones y límites solo cuando sean identificables. Separar resultados propios por estrategia y diferencias emparejadas sobre cada intersección con horizonte idéntico, mostrando censuras de ambos lados y sesgo de estación. Sin sustitución de controles, búsquedas de parámetros, relajación del 95 % o promoción de la hipótesis.
