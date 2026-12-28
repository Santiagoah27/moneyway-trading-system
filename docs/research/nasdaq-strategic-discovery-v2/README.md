# Nasdaq · Strategic Discovery V2 · Calificación temporal C2–C4

**Versión 2.0.0 · 28/12/2026 · Development exploratorio.** Santiago aprobó la [propuesta C2–C4](../nasdaq-jforex-temporal-stage-a-results-v1/c2-c4-review.json) por su SHA-256 UTF-8 LF `8993d197b32cddd35f608c5335dce433d7ae0fcd616a39e6314aa7ad5976faa5`. Autorizó exclusivamente calificación temporal con un máximo de 130 consultas lógicas, aceptando la limitación estadística. [C1 queda cerrado](../nasdaq-jforex-temporal-stage-a-results-v1/README.md). Se conserva el expediente V1 y queda bloqueada su etapa B.

[Manifiesto previo](manifest.json) · [Calendario inalterado](../nasdaq-jforex-temporal-stage-a-results-v1/c2-c4-proposal.tsv) · [Plan de lecturas](qualification.tsv)

## Enmienda al protocolo

Se incorporan por referencia vinculante el [protocolo V1](../nasdaq-strategic-discovery-v1/README.md) y sus [huellas originales](../nasdaq-strategic-discovery-v1/approval.json). Esta versión sustituye únicamente población, procedencia, particiones temporales, alcance de calificación y cifras dependientes del tamaño. La autorización posterior del propietario prevalece sobre el estado preparatorio de la propuesta. No se promueve ninguna estrategia.

- Desarrollo retrospectivo separado en Dukascopy USATECH.IDX/USD. Sin unir series, precios, escalas, costes o resultados con OANDA. Sin acceso a Validation, HeldOut ni poblaciones de evaluación reservadas. El histórico del proveedor no demuestra por sí solo ejecución en Demo.
- 36 meses completos de diciembre de 2018 a noviembre de 2021. Todos los lunes a viernes de C2, C3 y C4, sin elegir por rentabilidad. Se conservan los tres ciclos por separado. La comparación entre mitades usa 18 meses antes del 01/06/2020 y 18 desde esa fecha, 390 y 392 sesiones nominales.
- Permanece EXP-NQ-STRUCTURAL-RESUMPTION-V1 en condición experimental. Rigen íntegros §§3–6 de V1, incluidos cortes, reservas, protección, máximo una entrada sin reentrada, una comparación primaria, dos controles descriptivos, cero búsquedas y una repetición idéntica de integridad. El techo derivado es 2.346 recorridos por pasada futura. No se ejecuta ninguno en esta fase.
- Conservar el modelo bruto, base y estrés, requisitos de calibración y trazabilidad de costes, inferencia por bloques, mínimos de resolución y desenlaces, estabilidad, sensibilidades y tolerancia experimental de drawdown de cierres de 10 R bajo estrés. Sin cuotas mensuales. La falta de costes acreditados sigue bloqueando cualquier conclusión neta. Los controles requieren equivalencia +3 en su prefijo efectivo o N/D.
- El propietario acepta 782 fechas, 32 por debajo del mínimo favorable de planificación de 814–4.589 para el efecto de +0,02 R por sesión y potencia del 80 %. No se reduce ningún umbral ni se recalcula el efecto para justificar la muestra. El resultado no puede constituir validación financiera independiente.

## Disponibilidad y causalidad

| Población | Fechas | Mínimo sin descuento de cierres completos | Fechas ya sondeadas | Prefijos con volumen observados antes de V2 |
|---|---:|---:|---:|---:|
| C2 | 260 | 247 | 4 | 4 |
| C3 | 261 | 248 | 4 | 4 |
| C4 | 261 | 248 | 5 | 4 |
| Conjunto | 782 | 743 | 13 | 12 |

Exigir 95 % global y por ciclo. Solo deducir cierres completos acreditados por calendario externo antes de cualquier señal y recalcular con techo entero. Conservar cierres parciales, fechas sin datos y fallos de adquisición, distinguiendo sus causas. No aceptar pérdida estacional sistemática. Informar límites sobre fechas acreditadas, incompatibles e indeterminadas. La mera presencia de filas no demuestra actividad. Cero volumen en una plana deja el minuto sin acreditar y no prueba por sí mismo una pausa o una pérdida definitiva. Una plana positiva se revisa y se informa la sensibilidad sin ella. El primer diagnóstico exige todos los minutos con volumen positivo a ambos lados. El segundo mide presencia bilateral. No seleccionar entre ellos según resultados ni inferir ejecutabilidad de un cierre.

Aperturas UTC en milisegundos, intervalos semiabiertos, disponibilidad nominal modelada al cierre. La API recibe inclusive la última apertura. Bogotá equivale a UTC−5 durante la población. No se infiere el huso a partir de la cobertura.

- Calentamiento desde las 20:00 UTC de D−2 hasta las 12:00 de D para diez H4 completas de cuatro horas. Informar último cierre y continuidad. Asia H1 desde las 22:00 D−1 hasta 07:00 D y Londres H1 desde las 07:00 hasta 13:00 D. Contexto y controles por separado. Las agrupaciones UTC son diagnósticas y no acreditan equivalencia con velas nativas.
- Formación desde 07:00 UTC. 390 M1 y 78 M5 por aperturas anteriores a 13:30. Decisión con 149 M1 y 29 M5 que abren desde 13:30 y cierran antes de 16:00. Se exigen 539 M1 y 107 M5 completas para el prefijo del candidato. Cada grupo de 5, 60 o 240 minutos requiere todos sus componentes contiguos. No se interpola ni se reajustan ventanas.
- Gestión diagnóstica desde 15:59 hasta primera ausencia de actividad conjunta o 05:00 UTC D+1. Separar ausencias de filas y ceros de volumen. En una futura evaluación regirán el instante efectivo de entrada y la censura al primer hueco, sin exclusión retrospectiva.
- [Horario de referencia](https://www.dukascopy.com/europe/english/cfd/range-of-markets/) para contrastar 20:15–22:00 o 21:15–23:00 UTC según régimen estadounidense. [Invierno de 2020](https://www.dukascopy.com/europe/deutsch/about/ournews/daylight-savings-time-ends-in-the-us/) y [verano de 2021](https://www.dukascopy.com/swiss/english/about/ournews/change-to-daylight-saving-time-2021-in-us/) identifican cambios de régimen de USATECH. El [aviso de Thanksgiving 2020](https://www.dukascopy.com/europe/deutsch/about/ournews/thanksgiving-day-in-the-us-dbl201978/) remite al calendario especial. No se acredita un cierre completo por extrapolación. El régimen por fecha se proyecta para diagnóstico desde el segundo domingo de marzo al primero de noviembre.

## Plan y custodia

Se reutilizan los lectores y el monitor de la [calificación temporal](../nasdaq-jforex-temporal-qualification-v1/README.md). JForex Desktop Demo Local, IHistory.getBars ONE_MIN NO_FILTER, 61 tramos secuenciales por dos lados. Las 122 lecturas agotan el plan. Ocho llamadas de margen sin asignar y cero reintentos automáticos. Sin ticks, suscripciones, órdenes ni historial económico. El cliente puede usar su caché normal. El lector solo conserva máscaras, contadores, SHA-256 y trazas.

El rango UTC [01/12/2018 20:00,01/12/2021 05:00) es continuo para incluir contexto y colas, con fines de semana internos. Solo se puntúa disponibilidad en las 782 fechas y sus ventanas. Cada fecha civil de transporte pertenece a la población o a su contexto. Se separan los 13 días UTC ya medidos. El remanente se divide en tramos contiguos de tamaño equilibrado bajo el máximo verificado de 30.780 minutos. Máximo efectivo 27.936 por llamada. No se vuelve a consultar ningún día reutilizado.

Se reutilizan 12 pares de máscaras NO_FILTER del [lector R2](../nasdaq-jforex-qualification-results-v1/README.md) y la [muestra CSV del 14/01/2020](../nasdaq-jforex-20200114-qualification-v1/sample.json), distinguiendo su filtro y su pausa ausente. Se exige que los recuentos anteriores se reproduzcan. La comparabilidad de canales y la autenticación completa del reloj y calendario quedan como controles separados. No se incluyen precios en Git.

La [revisión del canal](../nasdaq-jforex-api-qualification-v1/README.md) se limita a la calificación técnica privada por API oficial. No implica una licencia de conservación masiva. Se sellan código, clase de referencia, bibliotecas, calendario, máscaras y consultas antes de liberar. El lanzador comprueba el manifiesto, la compilación local vinculada al propietario y la declaración de exposición. La huella del JFX local no equivale a una atestación en memoria. Ante una exposición externa adicional, detener y conciliar antes de consultar.

Reservas iniciales de disco, RAM y margen de compromiso de 16/3,5/6,5 GiB y continuas de 10/3/6 GiB. Incremento privado máximo de 512 MiB. Permiso individual fresco por envío, 20 minutos para iniciar y máximo 600 segundos para enviar. Detener ante deriva, duplicados, asimetrías o fallos. Cada marca sent consume el intento. Preservar trazas y reconciliar el último envío antes de cualquier reanudación. Nunca repetir el plan completo tras un intento.

El corte previo solo acredita preparación. La ejecución exige informe posterior independiente del manifiesto congelado. El plan de adquisición de originales requiere superar ambos niveles del 95 %, resolver discontinuidades sistemáticas, acreditar derechos de conservación, calendario, escala, agregación y custodia. La adquisición requiere otra autorización explícita.
