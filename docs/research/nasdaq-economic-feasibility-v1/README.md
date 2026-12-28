# Nasdaq · Economic Feasibility & Research Mandate V1

28/12/2026 · `NQ-ECONOMIC-FEASIBILITY-V1` · 1.0.0 · Base `2062c992c512e0b05e02b24b7faf0764720da809`.

**Decisión recomendada.** Someter a aprobación una única medición de estado de mercado sobre Development expuesto. El archivo permite investigar si puede anticiparse la magnitud del movimiento que queda en la sesión. La evidencia actual no identifica expectativa neta de US100 ni permite seleccionar una estrategia para Demo. El nuevo contraste está **pendiente de revisión y sin ejecutar**.

| Decisión inmediata | Evidencia determinante |
|---|---|
| Explorar magnitud bajo revisión de Santiago | Hasta 745 pares con los metadatos públicos. C3 alcanza como máximo 246/261, dos menos que el mínimo formal. |
| Mantener cerradas las familias medidas | El mejor saldo medio bilateral de los tres estudios comparados en pb deja solo +0,414 pb por recorrido antes de fricciones adicionales. |
| Mantener pendiente la evaluación financiera | Faltan calibración aplicable y evidencia de ejecución. Más observaciones del otro CFD no resuelven esa carencia. |

## 1. Autoridad y alcance

La instrucción de Santiago «Nasdaq Economic Feasibility & Research Mandate V1», posterior a Independent Strategic & Quantitative Review V1, autoriza este mandato. Sustituye la opción de abandonar MoneyWay planteada en aquella revisión y cualquier interpretación de un presupuesto como terminación automática. Al agotarse recursos se revisan la hipótesis, el método, las dependencias o el instrumento. El proyecto y su visión de automatización continúan. Un negativo tampoco reduce el estándar de promoción.

Nasdaq tiene prioridad hasta acreditar viabilidad. Forex queda pendiente. La mentoría es referencia y la frecuencia es descriptiva. Se permite investigar la sesión regular estadounidense completa. Esto amplía el ámbito experimental frente a la autorización puntual de [Full Session](../nasdaq-full-session-discovery-v1/protocol.md), sin alterar la [ventana operativa](../../strategies/nasdaq/strategy-specification.md#11-operating-schedule). Se mantienen [ADR 0027](../../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md), la separación de poblaciones y las restricciones de [ADR 0033](../../decisions/0033-propose-isolated-nasdaq-independent-evaluation.md), que sigue propuesto. Ninguna orden, promoción, admisión canónica ni acceso a Validation o HeldOut.

El informe conversacional anterior orienta las preguntas. La evidencia numérica procede de los artefactos enlazados en el commit base. Este documento contiene cálculos aritméticos sobre agregados y recuentos de disponibilidad, sin leer precios privados, reproducir estrategias ni estimar la nueva hipótesis. Las decisiones D1–D5 al final son recomendaciones de investigación de MoneyWay.

## 2. Evidencia de costes y datos imprescindibles

**D1.** Conservar como referencia de producto OANDA Global Markets, servidor `OANDA_Global-Demo-1`, CFD `US100`. Limitar Dukascopy JForex Demo `USATECH.IDX/USD` al descubrimiento independiente del producto. No mezclar series, márgenes, fills ni tarifas. El traslado de una señal requiere volver a demostrarla sobre el instrumento de destino.

| Evidencia disponible | Utilidad verificable | Pendiente y mecanismo de obtención |
|---|---|---|
| [Calificación OANDA](../nasdaq-strategic-discovery-v1-qualification/README.md#L57) | El 04/12/2026 se documentaron 2,1 puntos de spread, tick y punto de 0,1, valor de tick 0,1 USD, contrato 1 y paso 0,01. En las sondas históricas solo 5.447 de 19.026 M1 tenían spread positivo. | Una instantánea no calibra una distribución. Un cero histórico carece de interpretación acreditada. Falta vigencia por fecha, grupo tarifario, límites, moneda, conversión, margen y condiciones por tamaño. Reutilizar evidencia correlacionada MT5 y fichas de cuenta fechadas, sin credenciales. |
| [P1 expuesta](../nasdaq-historical-clock-resolution-v1/README.md#L212) | 583 fechas condicionales. Los cierres conocidos proporcionan R brutos y distancias modeladas. | Sin reloj autenticado para toda la historia ni secuencia bilateral ejecutable por evento. El Bid/Ask de otra fuente o época no subsana esa carencia. |
| [Archivo JForex](../nasdaq-raw-archive-v1/execution.md) y [distribuciones](../nasdaq-market-opportunity-v1/distribution.tsv) | 61 pares de bloques, 3.154.680 M1 entre ambas caras. En 765 pares del estudio matinal, spread mediano inicial 1,4201 pb y final 1,2976 pb en la base de ese estudio. | Dos referencias de cierre. No sumarlas como tarifa de ida y vuelta. No acreditan simultaneidad de ticks, profundidad, ejecución ni costes OANDA. Uso privado conforme a la custodia existente. |
| [Costes Demo](../nasdaq-demo-execution-costs-v1.md) y [riesgo](../nasdaq-demo-risk-sizing-v1.md) | Hay cálculo para contrato lineal, moneda, lotes, riesgo al stop, cotizaciones correlacionadas, fills y flujos documentados. | Faltan ejecuciones vinculadas a ambos extremos, reloj de envío y ejecución, latencia, deslizamiento, comisión, otros cargos, financiación, ajustes y conversión aplicables. Cada cero requiere prueba. Ningún registro sintético los sustituye. |

[OANDA](https://help.oanda.com/bvi/en/faqs/index-cfds.htm) documenta spreads variables. Verificar el [grupo tarifario MT5](https://help.oanda.com/bvi/en/faqs/spreads-commission.htm) y la aplicabilidad exacta al símbolo y cuenta antes de asignar comisiones. No usar precios comerciales genéricos para reconstruir un histórico.

**Tres niveles de evidencia.**

1. Para la medición propuesta bastan el archivo, las máscaras, el calendario y los hashes existentes. Cero datos externos adicionales.
2. Para una simulación económica transferible se requieren contrato efectivo, calendario y reloj verificados, cotizaciones ordenadas por lado, tamaño y disponibilidad, tarifas y calibración aplicable. El colector de velas no prueba el precio ejecutable al abrir una M1. [CopyTicksRange](https://www.mql5.com/en/docs/series/copyticksrange) es una posibilidad de lectura posterior sujeta a autorización y retención. Reutilizar [Mt5CorrelatedExecutionEvidence](../../../src/backend/MoneyWay.Application/Research/Nasdaq/Mt5CorrelatedExecutionEvidence.cs) para identidad y vigencia. Sincronización y cobertura se verifican antes de simular.
3. Para NetR acreditado se requieren fills y flujos conciliados del evento exacto. [NasdaqDemoExecutionCosts](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqDemoExecutionCosts.cs#L101) distingue proxy de cotización y resultado monetario. Reutilizar únicamente registros autorizados existentes. Si no existen fills para una hipótesis contrafactual, el histórico puede quedar definitivamente limitado a simulación. No emitir órdenes para producir evidencia. Un cierre sin insumos deja el neto agregado N/D.

**D2.** Conservar [el estándar de calibración](../nasdaq-strategic-discovery-v1/README.md#L89) y extenderlo a cada franja de uso propuesta, incluidas salidas. Por componente, régimen contractual, tamaño, lado y franja de 30 minutos, exigir al menos 15 fechas completas y 100 observaciones válidas. Para 13 franjas ordinarias y dos lados son 26 celdas y al menos 2.600 observaciones por componente si se usaran todas. Las fechas pueden coincidir. No exigir celdas ajenas al contrato. Etiquetar ET, UTC y Bogotá, DST y cierres breves. Última cotización válida de cada minuto completo para spread. Calibración ajena a resultados y poblaciones reservadas, sin completar huecos ni proyectar datos futuros al pasado.

- Base calibrada con spread observado, tarifa vigente y P50 de latencia y residuo adverso respecto de la cotización tras esa latencia.
- Estrés con P90 de ambos y spread igual al mayor entre observado y P90 de la franja. Cuantil por rango superior. Son escenarios, no garantías de cola conjunta. Si falta un componente necesario, escenario N/D.
- BUY cruza Ask al abrir y Bid al salir. SELL cruza Bid y luego Ask. Revalidar contactos, orden y cancelaciones por lado. Los precios de fills ya reflejan fricción. Añadir una sola vez los flujos firmados en moneda de cuenta y dividir por riesgo monetario inicial para NetR.

## 3. Umbrales de equilibrio

Un pb equivale a 0,01 %. En comparaciones con extremos fijos sobre Bid inicial, sea G la media bruta, S la diferencia entre esa media y la media bilateral del mismo conjunto y c la fricción adicional hipotética por recorrido completo. Para saldo positivo se requiere **G > S + c**. Para superar un piso neto m por recorrido, **G > S + c + m**. La igualdad solo empata. La resta no modela cambios de trayectoria, órdenes ni liquidez.

| Referencia archivada | N resueltas | G en pb | Bruto de equilibrio con solo S / S+1 / S+2 pb | Saldo ilustrativo con solo S / S+1 / S+2 pb |
|---|---:|---:|---:|---:|
| Gap Reversal | 542 | −3,295 | 1,260 / 2,260 / 3,260 | −4,555 / −5,555 / −6,555 |
| Price Expansion | 527 | +1,668 | 1,254 / 2,254 / 3,254 | +0,414 / −0,586 / −1,586 |
| Full Session | 753 | +0,732 | 1,211 / 2,211 / 3,211 | −0,479 / −1,479 / −2,479 |

Fuentes de las medias y sensibilidades ya fijadas en [Recovery](../nasdaq-strategic-recovery-batch-v1/periods.tsv), [Recovery +1/+2](../nasdaq-strategic-recovery-batch-v1/sensitivity.tsv), [Full Session](../nasdaq-full-session-discovery-v1/directions.tsv) y [Full Session +1/+2](../nasdaq-full-session-discovery-v1/sensitivity.tsv). Cálculo sobre filas All antes de redondear. Las tres S dependen de horas, lados y composición. No son un suelo universal del Nasdaq. El único margen positivo de la tabla se agota con 0,414 pb adicionales y ya cambia de signo sin la mejor fecha. Ningún brazo se reabre.

En R por cierre bruto, las [sensibilidades previas](../nasdaq-strategic-discovery-v1/README.md#L92) de coste total hipotético de 0,05 y 0,10 R exigen superar 0,05 y 0,10 R respectivamente. Se aplican una vez al bruto, nunca encima de los escenarios en pb.

| Control P1 a las 11:00 | N resueltas | Bruto R | Con 0,05 R | Con 0,10 R |
|---|---:|---:|---:|---:|
| V4 | 38 | +0,03545 | −0,01455 | −0,06455 |
| V5 TP-A | 53 | −0,10686 | −0,15686 | −0,20686 |
| V5 TP-B | 61 | −0,13603 | −0,18603 | −0,23603 |

[Resultados P1](../nasdaq-historical-clock-resolution-v1/README.md#L228). No se asigna cero a los dos incompletos por brazo. Para convertir pb a R se necesita en cada evento la distancia de riesgo inicial en la misma base y su valoración monetaria. No dividir medias de poblaciones distintas.

**D3.** Recomiendo aprobar positividad neta bajo estrés como condición necesaria. La materialidad para negocio requiere que Santiago defina el excedente mínimo por sesión elegible y el presupuesto de riesgo compatible con el horizonte del producto antes de cualquier confirmación. No se fija una rentabilidad mensual. Si la incidencia por sesión es f > 0, el bruto medio por operación debe superar el coste medio por operación más el excedente por sesión dividido por f, en unidades compatibles, sin gastos fijos adicionales y con abstenciones acreditadas. La frecuencia importa en esa conversión sin convertirse en cuota.

Como comprobación de materialidad, con la incidencia y los extremos fijos de Full Session, un coste adicional de 1 pb exigiría elevar el bruto desde 0,732 hasta más de 2,211 pb por recorrido. La brecha sería de 1,479 pb antes de exigir un excedente de negocio. La incertidumbre también importa. El [intervalo bilateral de su media tras spread](../nasdaq-full-session-discovery-v1/uncertainty.tsv) va de −3,934 a +3,582 pb con bloques de cinco fechas. Ni cruzar el equilibrio muestral ni obtener desplazamientos absolutos grandes demuestra capacidad de capturarlos.

## 4. Qué demostraría una ventaja

Separar tres decisiones. Una asociación en Development merece a lo sumo formular otra pregunta. Una estrategia simulada requiere evidencia causal de protección y costes. Una afirmación de viabilidad exige confirmación independiente y netos conciliados del instrumento objetivo.

**Planificación financiera.** Para un único contraste unilateral al 5 % y potencia del 80 %, presupuestar fechas con `ceil(2,486475² × (σ/δ)² × D/q)`, aproximación [normal de NIST](https://www.itl.nist.gov/div898/handbook/prc/section2/prc222.htm) con ajuste de [QVP V1](../nasdaq-quantitative-validation-protocol-v1.md#L50). σ es dispersión neta por sesión con abstenciones observadas, D inflación por dependencia, q fracción utilizable y δ la separación entre el nulo y la alternativa de diseño. Si se exige superar un piso positivo, δ se mide por encima de ese piso. No estimar δ con el ganador.

| σ hipotética en R/sesión | Fechas para δ de 0,02 R | δ detectable con 782 fechas, R/sesión |
|---:|---:|---:|
| 0,200 | 814 | 0,0204 |
| 0,350 | 2.492 | 0,0357 |
| 0,475 | 4.589 | 0,0484 |

Se ilustran D = 1,25 y q = 0,95 del [diseño previo](../nasdaq-strategic-discovery-v2/README.md). La tercera columna invierte la fórmula sin redondear N. Ni el efecto ilustrativo ni esas dispersiones son objetivos de negocio. Las 782 fechas están expuestas aunque alcanzasen potencia. Reestimar dispersión y dependencia con evidencia admisible del contrato elegido, planificar multiplicidad antes de seleccionar y conservar las pruebas anteriores en el registro.

**Para una futura estrategia** propongo conservar los [controles de selección](../nasdaq-strategic-discovery-v1/README.md#L104) y [confirmación](../nasdaq-quantitative-validation-protocol-v2.md#L149). Antes de acceder a datos independientes exigir aprobación, custodia, ausencia de solapes, prerregistro, potencia ≥80 % y un único candidato final. Mantener Holm en la familia de selección. Una abstención observable aporta cero por sesión. Desconocidos y censuras siguen N/D, con límites adversos solo si son acreditables.

- Cobertura ≥95 % global y por ciclo, resolución ≥90 %, ≥60 desenlaces y ≥30 bloques disjuntos informativos de cinco sesiones. Los mínimos no garantizan potencia.
- Para avanzar, expectativa por cierre positiva, PF > 1, límites inferiores unilaterales del 95 % por sesión por encima del piso ratificado en base y estrés con ambos tamaños de bloque, incluso ante faltantes materialmente adversos. Exigir ambas mitades positivas, mediana positiva de meses completos con exposición y saldo positivo sin mejor operación y sin mejor mes, por separado.
- Informar pérdida intraposición, drawdown de cierres, recuperación, peores meses y concentración. Los 10 R históricos son una tolerancia experimental del contrato anterior. No se heredan como riesgo de cuenta ni como límite del próximo candidato. Sin límites de riesgo ratificados, ninguna promoción.
- Fallo de integridad invalida la medición. Con evidencia suficiente, dos límites superiores por debajo o en el piso, o un veto de estabilidad o riesgo, cierran la candidatura. Incertidumbre, falta de potencia o costes no identificados dejan la afirmación inconclusa. Ningún resultado de Development abre por sí solo una población independiente.

## 5. D4 · Única medición propuesta para revisión

`EXP-NQ-OPENING-RANGE-STATE-DISPLACEMENT-V1` · estado `candidate` · sin implementar. Pregunta nueva de magnitud, sin predecir lado, reabrir momentum, ruptura o reversión ni simular una operación.

**¿Una primera media hora de mayor amplitud relativa que la de la sesión anterior anticipa más desplazamiento absoluto posterior, una vez descontada una referencia bilateral de spread?** Usar una comparación observable sin elegir cuantiles históricos. Un desplazamiento grande también puede implicar mayor riesgo. El contraste no estima dirección, captura, SL, TP ni P&L.

1. Mantener las 782 fechas C2–C4, marzo de 2020 y los [horarios, festivos y cierres breves](../nasdaq-strategic-recovery-batch-v1/protocol.md#L7). Solo el archivo JForex sellado, índice SHA-256 `0d32328020ffd2aa9c04fdcbbc6993f6ef70b392e354b47fff64082fb3fc928b`. Reutilizar [calendario y máscara](../../../tools/research/nasdaq_full_session.py#L18). Fechas en ET con UTC y Bogotá por fecha. Sin descargas ni combinación con OANDA.
2. Al cierre observable de la M1 de 09:59 ET, calcular X = (máximo High Bid − mínimo Low Bid) / primer Open Bid de 09:30–10:00 ET, con 30 M1 bilaterales válidas. Estado alto si X supera estrictamente el X de la sesión de contado inmediatamente anterior. Resto, incluida igualdad, como referencia. Exigir ambas aperturas completas. Sin precedente válido, N/D, sin saltar a una fecha más antigua. No usar datos posteriores para modificar el estado.
3. Usar cierres M1 de las 10:00 y del fin regular 16:00 ET o abreviado 13:00 ET. Sean B0, B1 los Bid y A0, A1 los Ask respectivos. Resultado descriptivo Y en pb = `10000 × (abs(B1 − B0) − max(A0 − B0, A1 − B1)) / B0`. El máximo resta una sola referencia conservadora entre extremos sin escoger un lado ganador. Es una medida de magnitud con penalización, imposible de interpretar como retorno ejecutado. Conservar valores negativos. Falta de extremo válido deja Y desconocido. Un hueco intermedio se registra y bloquea conclusiones de trayectoria. No imputar. Comprobar hashes, pares, precios positivos, OHLC y spreads no negativos antes de informar.
4. Único primario Δ = media(Y alto) − media(Y referencia), H0 ≤ 0. Desglosar por separado desplazamiento absoluto y penalización para identificar si la diferencia solo procede del spread. Informar tamaños, faltantes, mediana, mes, semestre, ciclo y cierre abreviado. Ningún desglose selecciona una variante. Comparar solo estados conocidos con etiqueta observable.
5. Remuestrear filas con sus estados ya calculados, sin reconstruir precedentes entre bloques. Usar [método básico previo](../nasdaq-strategic-discovery-v1/README.md#L102) sobre las 782 fechas con máscaras, bloques móviles no circulares 5 y 10, 49.999 réplicas por longitud, PCG64 reiniciado en 20261203, límites unilaterales 95 %. Una réplica indefinida bloquea inferencia. Reportar sensibilidad sin el día y sin el mes de mayor contribución favorable a Δ, cada retirada por separado con estados originales. Definir contribución por fila como Y/n alto o −Y/n referencia según grupo, sumar por mes y desempatar por primera fecha. Recalcular medias sobre los restantes.

### Factibilidad antes de leer precios

Recuento de columnas de [disponibilidad pública](../nasdaq-full-session-discovery-v1/availability.tsv). Conservar orden, omitir solo Closed al identificar la sesión previa. Requerir gapsFirst = 0 en ambas, firstEndOK = closeOK = 1 hoy. Sin consultar lados ni resultados. Es un máximo documental sujeto a validar los precios, no una ejecución del contraste.

| Ciclo | Calendario | Con sesión | Pares posibles | Sobre calendario | Sobre abiertas |
|---|---:|---:|---:|---:|---:|
| C2 | 260 | 250 | 247 | 95,00 % | 98,80 % |
| C3 | 261 | 252 | 246 | 94,25 % | 97,62 % |
| C4 | 261 | 252 | 252 | 96,55 % | 100,00 % |
| Total | 782 | 754 | 745 | 95,27 % | 98,81 % |

C3 queda dos fechas por debajo de 248. La segunda tasa solo describe observabilidad. La elegibilidad formal continúa bloqueada. Además de 28 cierres hay nueve N/D previsibles, el 03/12/2018, el 25 y 28/01/2019 y el 9, 10, 12, 13, 16 y 17/03/2020. La pérdida de días de estrés puede sesgar el contraste. No excluirlos del inventario ni extrapolar a esas jornadas. Sin modificar la cobertura histórica de Structural Resumption.

Como referencia de precisión, si las varianzas de los grupos fueran iguales, `δ/σ ≈ 2,486475 × sqrt(1,25 / (745 × p × (1−p)))`, donde p es la proporción del estado alto. Para repartos hipotéticos 50/50, 25/75 y 10/90 se detectarían aproximadamente 0,204, 0,235 y 0,339 desviaciones con el diseño indicado. Los 745 ya descuentan faltantes. No es potencia acreditada ni una magnitud mínima en pb.

### Decisión del contraste exploratorio

Aplicar primero integridad y suficiencia para el estimando condicional. Publicar por ciclo la máscara y el estado de las etiquetas faltantes. Mantener como N/D la extrapolación a fechas sin estado, incluso con Δ favorable. Exigir ambos grupos observables en cada ciclo y estimaciones definidas en las dos retiradas y el remuestreo. Si falla esta suficiencia, declarar inconcluso. Con datos suficientes, los vetos de estabilidad prevalecen y ningún diagnóstico secundario rescata el primario.

- **Apoyo restringido a casos observables.** Ambos límites inferiores de Δ positivos, diferencia positiva también en magnitud antes del spread, Δ positiva en cada ciclo y tras ambas retiradas. Solo justificaría solicitar una prueba separada de información direccional incremental. La limitación de C3 impide cualquier declaración formal.
- **Rechazar la hipótesis para este ciclo.** Ambos límites superiores ≤0 con evidencia suficiente. Si hay inversión de signo por ciclo o dependencia del mejor día o mes, descartar la estabilidad requerida aunque la media sea positiva.
- **Reformular la pregunta o la evidencia.** Si hay solapamiento con cero, potencia insuficiente, falta de grupo, sesgo material de faltantes o solo reducción de spread, identificar la limitación y revisar con Santiago. Sin búsqueda de otro horario, corte, umbral o regla. Un defecto técnico obliga a detener, documentar y preservar.

## 6. D5 · Presupuesto y decisión del propietario

Propongo **un ciclo de hasta cinco jornadas de ingeniería**, con revisión al completar dos y al entregar o agotar el presupuesto. Una jornada para confirmar contrato, custodia y disponibilidad, una para cálculo y pruebas causales sintéticas, dos para medición secuencial y reproducción, una para reconciliar y decidir. Una hipótesis, un contraste, cero optimizaciones, cero órdenes, cero consultas a proveedores, cero simulaciones estratégicas. Máximo una pasada de medición y una repetición idéntica de integridad. Guardas mínimas de 10 GiB de disco libre, 3 GiB de RAM disponible y 6 GiB de margen de compromiso antes y durante cada etapa intensiva. Preservar progreso ante incumplimiento.

Tras revisión, fijar mediante el hash LF de este documento el contrato aprobado antes de leer precios. La entrega siguiente incluiría identificación de fuente, versión, hashes, corte, estado y motivo por fecha sin publicar precios, tablas agregadas, incertidumbre, validación causal y una decisión. Sin otro ciclo documental previo si se aprueba el texto íntegro.

| Decisión solicitada | Recomendación independiente |
|---|---|
| D1 · Instrumento | Mantener US100 OANDA Demo como destino y JForex como exploración separada. |
| D2 · Costes | Ratificar evidencia por lado y franja. Mantener +1/+2 pb y 0,05/0,10 R solo como sensibilidades históricas. No solicitar datos ahora. |
| D3 · Materialidad y riesgo | Exigir positividad neta bajo estrés. Diferir la cifra comercial y los límites de cuenta hasta disponer de unidad de riesgo, horizonte y condiciones de producto, siempre antes de congelar una prueba financiera. |
| D4 · Alcance | Autorizar únicamente la medición de magnitud descrita, aceptando explícitamente la limitación C3 y la falta de independencia. |
| D5 · Recursos | Aprobar las cinco jornadas y dos revisiones. En cada revisión elegir continuar, cerrar la hipótesis o reformular el método con justificación. |

La autorización de redactar este mandato no inicia D4. No hay cambios en Demo, MT5, colector, ACTIVE, motores congelados ni controles de broker.
