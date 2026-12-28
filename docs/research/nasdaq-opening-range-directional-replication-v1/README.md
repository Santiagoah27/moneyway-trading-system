# Nasdaq · Réplica histórica del contraste direccional V1

**Para aprobación de Santiago.** Base `fdd9df948c296323af8ab9d702c28d3c3343d072`. Propuesta de una estimación retrospectiva fuera de la muestra de descubrimiento, sujeta a acreditar independencia económica. No hay autorización de ejecución. La magnitud sigue cerrada. No es Validation, HeldOut ni validación de una estrategia.

**Recomendación.** Aprobar una sola medición si se acepta que puede quedar inconclusa incluso con archivo íntegro. Con el presupuesto histórico disponible no recomendaría prometer una réplica con potencia del 80 % para 10 pb. Si el requisito para gastar la muestra es alcanzar esa potencia, conservarla cerrada. El [plan de población y consultas](plan.json) queda ligado a este documento mediante el sello de aprobación. No hay consultas, precios ni resultados nuevos en la propuesta.

## 1. Potencia antes de elegir fechas

Único efecto primario en pb, diferencia de medias del retorno firmado Bid entre estado alto y referencia. Dirección positiva fijada por el indicio previo. H0 Δ ≤ 0 frente a Δ > 0. Los escenarios de 5, 7,5 y 10 pb representan atenuación plausible tras selección retrospectiva. Propongo presupuestar con 10 pb y mostrar la sensibilidad a efectos menores. Son separaciones frente a cero, sin convertir la media observada de +14,697 pb en piso, objetivo de negocio o supuesto de rentabilidad. No se recalculó la muestra expuesta.

Para un contraste unilateral al 5 %, planificar sesiones de contado con [aproximación normal](https://www.itl.nist.gov/div898/handbook/prc/section2/prc222.htm) de dos grupos y el [ajuste de diseño previo](../nasdaq-economic-feasibility-v1/README.md#L110).

`N = ceil((z0,95 + zpotencia)² × σ² × D / (q × p × (1−p) × δ²))`.

p es fracción alta, q disponibilidad entre sesiones abiertas (0,95), D inflación de varianza por dependencia y σ dispersión común de planificación en pb. Central 100 pb, D 1,25 y p 0,40. Prudente 120 pb, D 1,50 y p 0,35. Las dispersiones publicadas en la revisión retrospectiva fueron aproximadamente 92 y 101 pb. Los supuestos D y mezcla son escenarios, sin garantía de transferencia.

| Diseño | Potencia | 5 pb | 7,5 pb | 10 pb |
|---|---:|---:|---:|---:|
| Central | 80 % | 13.559 | 6.026 | 3.390 |
| Central | 90 % | 18.781 | 8.347 | 4.696 |
| Prudente | 80 % | 24.716 | 10.985 | 6.179 |
| Prudente | 90 % | 34.236 | 15.216 | 8.559 |

Para 1.762 sesiones posibles, la potencia aproximada central es 22,7 %, 38,2 % y 55,9 % respectivamente. Bajo el diseño prudente es 16,3 %, 25,8 % y 37,6 %. Efecto mínimo detectable al 80 % de 13,87 y 18,73 pb, al 90 % de 16,32 y 22,04 pb. C1 aislado necesitaría 36,68 pb al 80 % central. No aumentar δ para hacer encajar el archivo. Estos cálculos son de precisión para el contraste primario. Los vetos adicionales podrían reducir aún más la probabilidad de avance. No calcular potencia posterior con el efecto observado.

## 2. Población única y cobertura

Proponer los siete ciclos completos diciembre–noviembre anteriores a C2, desde el 01/12/2011 hasta el 30/11/2018. El 30/11/2011 aporta solo la apertura previa, sin etiqueta. El [catálogo externo de USATECH](https://www.dukascopy-node.app/instrument/usatechidxusd) indica M1 desde el 18/09/2011 y ticks desde 2013. Es un límite candidato. La API JForex Demo no acredita aún retención continua, ambos lados, formación, procedencia ni comparabilidad en esos años. No reconstruir minutos a partir de otras fuentes. El tramo parcial anterior se excluye por calendario, antes de ver resultados.

| Ciclo | Lunes–viernes | De contado | Breves incluidas | Pares mínimos | Holgura en abiertas |
|---|---:|---:|---:|---:|---:|
| 2011–12 | 262 | 251 | 2 | 249 | 2 |
| 2012–13 | 260 | 251 | 3 | 247 | 4 |
| 2013–14 | 260 | 251 | 3 | 247 | 4 |
| 2014–15 | 261 | 252 | 2 | 248 | 4 |
| 2015–16 | 262 | 253 | 2 | 249 | 4 |
| 2016–17 | 261 | 252 | 2 | 248 | 4 |
| 2017–18 (C1) | 261 | 252 | 2 | 248 | 4 |
| **Total** | **1.827** | **1.762** | **16** | **1.736** | **26** |

Se mantiene el 95 % de todas las fechas nominales global y por ciclo. q de planificación no cambia el denominador de admisión. En la práctica se necesitan al menos 1.736/1.762 = 98,52 % de las sesiones abiertas, y cumplir cada fila. Un hueco de apertura puede inutilizar dos fechas. Los 65 cierres y 16 jornadas breves se enumeran en el plan según [calendario histórico Nasdaq](https://marketcalendars.com/markets/nasdaq?year=2012) consultado para cada año. Contrastar con los avisos de [Sandy del 29](https://www.nasdaqtrader.com/TraderNews.aspx?id=ETA2012-44) y [30 de octubre](https://www.nasdaqtrader.com/TraderNews.aspx?id=ETA2012-45), [julio de 2013](https://nasdaqtrader.com/TraderNews.aspx?id=ETA2013-63), [2014–15](https://ir.theice.com/press/news-details/2013/NYSE-Euronext-Announces-2015-Holiday-Calendar-and-Early-Closings/default.aspx), [2016](https://www.nasdaqtrader.com/TraderNews.aspx?id=dn2015-08) y [2017–18](https://ir.theice.com/press/news-details/2016/NYSE-Group-announces-2018-and-2019-holiday-and-early-closings-calendar/default.aspx). Validar el calendario y las suspensiones antes de liberar el lector. Ante conflicto material detener y someter corrección antes de consultar precios.

### C1 y exposición previa

**Incluir C1 condicionalmente.** El fallo de formación de las 02:00 Bogotá en [Etapa A](../nasdaq-jforex-temporal-stage-a-results-v1/README.md#L19) es ajeno a 09:30–10:00 ET y al cierre de contado. Sin dependencias de Asia, Londres, H1, H4 o SL. Esto no reabre el contrato anterior.

| Registro técnico cotejado | Evidencia y límite |
|---|---|
| [Sondeo MT5](../nasdaq-strategic-discovery-v1-qualification/README.md#L55) | Cinco fechas C1, 20 consultas de disponibilidad de cuatro marcos. Las fechas coinciden con el primer sondeo JForex. Fuente distinta, sin efecto económico publicado. |
| [JForex R2](../nasdaq-jforex-qualification-results-v1/coverage.tsv) | Cinco fechas, diez consultas M1. El 01/12/2017 y el 09/01, 10/04, 10/07 y 09/10 de 2018 tienen los 30 minutos iniciales y el último minuto de contado con actividad bilateral según máscaras. |
| [Recibos A](../nasdaq-jforex-temporal-stage-a-results-v1/receipts.tsv) y [sello](../nasdaq-jforex-temporal-stage-a-results-v1/result.json) | Los primeros cuatro recibos NO_FILTER permiten cotejar las máscaras binarias de presencia, planos sin volumen y cruces. Se verificaron las huellas de las marcas y los 31 minutos en el 30/11/2017 y las 13 jornadas del 04 al 20/12/2017, sin extraer precios. El contexto solicitado comienza el 29/11/2017 20:00 UTC y también cuenta para exposición. Los filtros solapados no añaden fechas independientes. |
| [Archivo C2–C4](../nasdaq-raw-archive-v1/execution.md) y [contrato anterior](../nasdaq-opening-range-state-v1/contract.md) | Empieza el 01/12/2018 20:00 UTC. El 30/11/2018 no sirvió de precedente para la primera sesión de C2. Sin reutilizar precios, etiquetas ni precedentes del descubrimiento. |

Balance en C1 de 18 fechas con extremos y apertura compatibles, 14 con precedente también comprobable, cuatro sin máscara previa suficiente y 243 sin ese sondeo. El inventario no equivale a 18 pares listos. La comparación definitiva requiere la nueva custodia.

**Independencia pendiente de acreditación.** C1 figuraba en [Development propuesto](../nasdaq-strategic-discovery-v1/README.md#L13), con conocimiento de disponibilidad. No se encontró una evaluación de retorno firmado del intervalo en los registros revisados. Para los seis ciclos anteriores tampoco se identifica una evaluación económica en el inventario consultado, que no es exhaustivo. La declaración previa de Santiago sobre accesos tiene alcance personal. No certificar independencia por ausencia de un fichero. Las consultas técnicas no son por sí solas exposición de resultados.

Antes de adquirir, el propietario y un custodio separado de la selección deben registrar y cotejar accesos, gráficos, exportaciones, informes, notebooks y resultados previos internos o externos de Nasdaq y proxies sobre el intervalo completo con su contexto. Comprobar solapes UTC, ET, Bogotá y reloj de origen usando metadatos autorizados. Mantener cerradas las reservas y no abrir datos protegidos. Sellar declaración y matriz de solapes. Si hubo selección por resultados, inspección económica relevante o independencia imposible de esclarecer, bloquear todo el plan. No sustituir fechas, recortar ciclos ni declarar independencia. Incluso si se acredita, es réplica temporal retrospectiva del mismo CFD, no independencia entre proveedores ni validación prospectiva.

## 3. Un solo contraste económico

Se conserva el [estado original](../nasdaq-opening-range-state-v1/contract.md) sin modificar el estudio anterior. La media firmada se conoció en revisión retrospectiva. Esta es su primera especificación como primario prospectivamente fijado para una población histórica diferente. No repetir el contraste de magnitud ni elevar la frecuencia alcista a segundo objetivo.

1. ET por fecha, DST y conversiones UTC/Bogotá verificadas. Con 30 M1 bilaterales válidas de [09:30,10:00), X = (máximo High Bid − mínimo Low Bid) / primer Open Bid. High si X supera estrictamente el X de la sesión de contado anterior, Reference en otro caso, incluida igualdad. Solo saltar cierres de calendario. Estado al cierre de 09:59 sin información futura. Ante apertura ausente no retroceder a otra. Arrastrar la apertura actual válida aunque falte su etiqueta.
2. B0 y A0 al cierre de 09:59 ET. B1 y A1 al cierre de 15:59 ET o 12:59 ET en jornadas breves. Conservar máscara original de actividad positiva en ambos lados, planos con actividad válidos, suspensiones marcadas. Sin extremo válido, etiqueta N/D. Huecos interiores posteriores no eliminan estados conocidos ni acreditan trayectoria. Fechas cerradas o N/D nunca valen cero.
3. R = 10.000 × (B1 − B0) / B0 en pb, sin valor absoluto ni orientación elegida por fecha. Primario Δ = media(R High) − media(R Reference) sobre todos los pares elegibles. Cada fecha pesa igual dentro de su grupo. Pooled por fechas, sin promediar ciclos. R aquí designa retorno firmado en pb, no unidades de riesgo.
4. Referencia incondicional en la misma intersección: media de R ignorando estado. Informar High menos incondicional = (1 − proporción High) × Δ. Es identidad contable, sin prueba adicional. Impedir atribuir a High una ventaja debida solo a que Reference cae. Informar tamaños, medias, medianas y tasas descriptivas por estado, ciclo, semestre y mes sin elegir periodos.
5. Separar S = 10.000 × max(A0 − B0, A1 − B1) / B0 y la sensibilidad descriptiva R − S. Para una exposición positiva constante como referencia de cotización en ambos estados, proxy = 10.000 × (B1 − A0) / B0. Publicar también su media incondicional sobre las mismas filas. El proxy ya incluye el cruce, no restar S otra vez. Sin selección de posición, simulación de órdenes ni cartera. La instantánea de cierre no acredita precio disponible tras conocer el estado. Sin fills, latencia, cargos y conversión reconciliados, rentabilidad neta ejecutable N/D. No transferir importes a OANDA.
6. Único contraste unilateral al 5 %. [Método básico de bloques](../nasdaq-strategic-discovery-v1/README.md#L102), 5 y 10 fechas nominales consecutivas, 49.999 réplicas cada uno, PCG64 reiniciado en 20261203, inicios uniformes int32 con reemplazo de 0 a N−L inclusive, sin circularidad. Concatenar y truncar a N con estados y máscaras originales, sin recalcular precedentes en uniones. Recalcular medias en cada réplica. Límites unilaterales inferior y superior 2Δ menos cuantiles 95 % y 5 % por rango superior. Exigir ambos tamaños, nunca elegir el favorable. Una réplica indefinida impide concluir.
7. Estabilidad predefinida: Δ > 0 en cada ciclo y en ambas mitades de 42 meses (corte 01/06/2015), y al retirar por separado día y mes de mayor contribución positiva. Contribución R/n alto o −R/n referencia con denominadores originales, sumar por mes, primer empate cronológico. Recalcular medias sobre restantes sin alterar estados. Exigir media High de R − S y del proxy > 0 globalmente y en ambas mitades, y proxy High superior a su incondicional global. Son vetos descriptivos, sin contrastes adicionales.

**Lectura congelada.** Integridad o independencia fallidas invalidan la réplica. Máscaras insuficientes, grupos vacíos por ciclo o retirada, faltantes materialmente sesgados o inferencia indefinida implican inconcluso. Con evidencia suficiente, dos superiores ≤ 0 contradicen la asociación positiva. Un veto económico o de estabilidad descarta el avance aunque Δ sea positiva. Solo dos inferiores > 0 y todos los controles superados permiten informar compatibilidad favorable en esta muestra independiente si se acredita la separación. En otro caso, inconcluso. Informar además si ambos superiores quedan bajo 10 pb como límite del escenario de planificación. No confundir falta de precisión con ausencia de efecto. Sin potencia de diseño suficiente, no hay confirmación financiera, promoción, autorización de ejecución ni nueva variante automática.

## 4. Ejecución conjunta propuesta

**Un único GO futuro** sobre el sello del paquete y el alcance de estimación. Tras la acreditación de exposición, reutilizar [lector, monitor y custodia](../nasdaq-raw-archive-v1/README.md#L9) con estación, identificador, intervalos, versión y liberación nuevos. Las constantes y el JFX anteriores no habilitan estos intervalos. Mantener el uso privado de investigación de [la ejecución anterior](../nasdaq-raw-archive-v1/execution.md#L5). Revalidar solo continuidad de términos aplicables, identidad y límites. Sin scraping, redistribución ni publicación de precios.

- **Antes del primer envío.** Congelar evaluador, pruebas sintéticas de causalidad, igualdad, calendario, censura, control incondicional y bloques. Sellar hashes de código, calendario expandido, tabla de peticiones, plan, guardas y JFX compilado sin ofuscar. Custodio con control efectivo de ficheros, claves y liberación de agregados. Solo JForex4 Demo Local Run, sin Full Access ni acciones de broker. Una compilación y un inicio manual controlado si la interfaz lo requiere.
- **Una descarga secuencial.** USATECH.IDX/USD M1 NO_FILTER. En [30/11/2011 14:30, 30/11/2018 21:00) UTC, bloque i desde inicio + (i−1) × 25.920 minutos hasta el menor de su extremo siguiente y el fin exclusivo. Última apertura inclusiva un minuto antes. Solicitudes 2i−1 BID y 2i ASK. 142 bloques completos y uno de 1.830 minutos, máximo 286 consultas y 7.364.940 filas. Contexto sin puntuación. No pedir sondeos adicionales. El primer bloque ya pertenece a la adquisición. Ante indisponibilidad o imposibilidad aritmética de cobertura detener sin consultar resultados.
- **Custodia y admisión ciega.** Permiso individual, secuencias y recibos encadenados, SHA-256, pares atómicos, cuadrícula exacta, cronología, OHLCV y cruces comprobados. Reconciliar marcas previas solapadas donde sean comparables. Separar máscara técnica y custodia de cualquier salida económica. No exponer estados con etiquetas, retornos ni acumulados durante la carga. Solo tras verificar el archivo completo y el 95 % nominal global y por ciclo liberar una medición y una repetición idéntica de integridad. Comparar hashes antes de publicar. Si una guarda falla, preservar pares y recibos. Reanudar únicamente secuencias no enviadas tras reconciliar el diario y el saldo autorizado. Una llamada enviada cuenta aunque falle. Sin reintentos automáticos ni ampliación del techo.
- **Presupuesto.** Hasta cinco jornadas de ingeniería con revisión en la segunda y al cierre. Preparación, pruebas y custodia incluidas. Reservar hasta una hora de estación supervisada, armado 1.200 s y ventana de envíos 600 s, permiso fresco <2.500 ms. El antecedente de 122 envíos en 60,955 s da unos 143 s por proporción para 286, sin garantía. Proyección CSV de 395,4 MiB a densidad anterior, reserva física de 6 GiB para inventario y temporales. Arranque mínimo de 16 GiB libres, RAM disponible 3,5 GiB y margen de compromiso 6,5 GiB. Durante toda fase intensiva, 10/3/6 GiB respectivamente y crecimiento privado de JForex ≤512 MiB. Sin paralelismo ni mantenimiento. El presupuesto abre revisión, no termina MoneyWay.

**Aprobación solicitada.** Una réplica histórica de estimación con C1 incluido, bajo la condición previa de independencia, sin rebajar el 95 % ni el estándar de potencia confirmatoria. Denegar el acceso si se exige potencia ≥80 % para 10 pb en esta única población. No se propone un segundo estudio.
