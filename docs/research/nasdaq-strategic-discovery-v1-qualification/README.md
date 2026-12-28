# Nasdaq Strategic Discovery V1 · Calificación histórica de US100

**NO GO para adquirir C completa con la fuente actual.** El terminal entregó barras en los cuatro marcos para 14 de 18 días. Las cuatro sondas de 2020 devolvieron cero en todos los marcos. Faltan minutos en la ventana requerida de otras cuatro fechas bajo +2 y +3. La primera y la última fecha tuvieron datos. El historial intermedio y el reloj siguen pendientes de calificación.

## Decisión y alcance

El propietario aprobó en su mensaje «Protocol Approval & Historical Data Qualification» el [protocolo](../nasdaq-strategic-discovery-v1/README.md) y autorizó exclusivamente sus consultas ciegas. Se verifica la base dev y origin/dev `063b7b392c8cc4824205a3069f1abc457ac5738c`, el [sello](../nasdaq-strategic-discovery-v1/approval.json) `9e6ec747dfc53b14a8ec9536625f664e318fc132b701b5e29b454324df67693a` y sus tres objetos en Git y UTF-8 LF. La aceptación queda registrada aquí para conservar los bytes aprobados. La firma de custodia para adquisición está pendiente. La carpeta de calificación, la versión fijada del adaptador y el registro fueron decisiones técnicas de esta ejecución.

C sigue siendo Development retrospectivo para `EXP-NQ-STRUCTURAL-RESUMPTION-V1`. Permanecen la única hipótesis primaria, dos controles descriptivos, cero búsquedas, reserva única, frecuencia descriptiva, protección y límite de 10 R de caída por cierres en estrés como tolerancia experimental. Este informe califica disponibilidad. El estado de adjudicación estratégica sigue `data_unavailable`. Precios de escenario, entrada, SL, TP y R de operaciones quedan fuera del sondeo. Ejecución de broker y admisión canónica del estudio deshabilitadas.

## 1. Evidencia del terminal

28/12/2026 de 08:43:06 a 08:43:11 Bogotá según el reloj del host. OANDA Global Markets Limited, OANDA_Global-Demo-1, cuenta Demo, US100, terminal activo build 6411, 100.000.000 barras de límite configurado, API 5.0.6231. Se comprobó el PID y la ruta antes de conectar, cuenta, conexión y permiso algorítmico del terminal deshabilitado durante el sondeo y continuidad del PID al finalizar. El permiso de expertos propio de la cuenta figuraba habilitado. Se cerró únicamente la conexión del adaptador.

Se prepararon MetaTrader5 5.0.6231 y NumPy 2.3.5 en un directorio externo aislado mediante ruedas oficiales verificadas contra SHA-256 de PyPI. El [alcance local](scope.json) vincula custodio técnico, ejecutable, adaptador, paquetes, fechas y lector externo. Evidencias de la estación en `C:/MoneyWay/session/nq-strategic-discovery-qualification-v1-063b7b39/metadata-only`. La revisión de custodia se limitó al usuario y su estación. El registro de exposición humana y externa continúa abierto. El uso se limita a investigación del propietario sobre su terminal Demo. La licencia para conservación y reutilización masiva requiere comprobación.

[Registro de acceso](probes.ndjson) · [Tabla por fecha](coverage.tsv) · [Calendario aprobado](../nasdaq-strategic-discovery-v1/calendar.tsv). Las 18 fechas coinciden exactamente con las marcadas antes del sondeo. Cada petición cubre un día nativo desde las 00:00 hasta las 23:59:59 inclusive, enteros Unix conservados tal como los recibe la API. Una petición por fecha y marco, en serie, 72 de 72, cero repeticiones y 23.271 barras transitorias. La interfaz de barras entrega una matriz completa en memoria. El lector solo resumió marcas temporales y presencia y recuento positivo del campo spread. Se conservaron metadatos, intervalos sin barra y huellas de tiempos, sin persistir precios ni velas.

| Año civil | Días con filas / sondeos | M1 | M5 | H1 | H4 | Prefijo íntegro M1+M5 a +2 y +3 |
|---|---:|---:|---:|---:|---:|---:|
| 2017, diciembre | 1/1 | 1.361 | 274 | 24 | 6 | 1/1 |
| 2018 | 4/4 | 5.398 | 1.093 | 93 | 24 | 3/4 |
| 2019 | 4/4 | 5.459 | 1.093 | 93 | 24 | 4/4 |
| 2020 | 0/4 | 0 | 0 | 0 | 0 | 0/4 |
| 2021, hasta noviembre | 5/5 | 6.808 | 1.375 | 116 | 30 | 2/5 |
| Total | 14/18 | 19.026 | 3.835 | 326 | 84 | 10/18 |

Cada celda de temporalidad suma filas del sondeo. La columna de prefijo evalúa disponibilidad hasta la última decisión, excluye gestión posterior. Las 72 respuestas tuvieron código 1, con 56 series pobladas y 16 vacías. El terminal limita lo que puede entregar a la historia disponible para gráficos. El éxito genérico de la llamada admite cero elementos. Las causas posibles incluyen retención, sincronización, discontinuidad del instrumento o caché local. La muestra no identifica cuál ocurrió. [Copy rates range](https://www.mql5.com/en/docs/python_metatrader5/mt5copyratesrange_py) · [Códigos MT5](https://www.mql5.com/en/docs/python_metatrader5/mt5lasterror_py).

### Integridad y dependencia del reloj

El registro conserva por respuesta el primer y último entero, intervalos faltantes en segundos relativos a medianoche con fin exclusivo y SHA-256 de aperturas ordenadas int64 little-endian. Se reconstruyeron todas las mallas y las huellas desde los huecos. Se observaron cero duplicados, inversiones o aperturas desalineadas. Cada slot M5 disponible tenía al menos una apertura M1 y viceversa por agrupación. **104 M5** contaban con menos de cinco M1. La ausencia puede corresponder a pausas o falta de actualización. No se rellenan minutos ni se infiere continuidad OHLC de la coincidencia temporal.

- El 14/01, 14/04, 14/07 y 13/10 de 2020 faltó el día nativo completo en M1, M5, H1 y H4. Cada uno de esos días falla la malla intradía de C bajo las tres proyecciones.
- En [02:00,11:00) Bogotá se exigen 539 M1 y 107 M5 con cierre estrictamente anterior al corte. A +2 se buscan aperturas desde las 09:00 nativas y a +3 desde las 10:00. El 09/01/2018 faltan 29 y 17 M1 respectivamente. El 12/01, 13/04 y 13/07 de 2021 faltan 3/3, 3/3 y 7/4. En +0 también falla el 01/12/2017. El 12/01/2021 consta un hueco nativo de 14:59 a 15:00. Clasificar la causa exige un calendario fechado.
- M5 satisface el prefijo en 14/18 con los tres relojes. M1 lo satisface en 9/18 a +0 y 10/18 a +2 y +3. Las 15 H1 están en 10/18 a +2 y 14/18 a +3. Las intersecciones H1/M5/M1 son 8 y 10 respectivamente. En +0 falta el día anterior para evaluar H1. H4 ofrece seis ranuras en cada día con datos. Las 40 horas de preparación de H4, la última disponibilidad válida y el horizonte de gestión completo quedan N/D por el límite de un día por sonda.
- Conservar separadas etiquetas crudas y disponibilidad al cierre. La [evidencia de reloj](../nasdaq-historical-clock-resolution-v1/README.md) deja pendiente acreditar el calendario de servidor, cambios estacionales, cierres especiales, pausas y recepción para el periodo. No elegir la proyección según recuento. Los controles congelados exigen además compatibilidad de +3. Un día con cierres programados, otro con error de sincronización y otro sin actualización requieren causas documentadas por separado.

## 2. Viabilidad de las 1.043 fechas

Los 1.043 laborables son el universo previsto. La muestra sistemática incluye 16 martes y dos extremos. Las tasas de las sondas carecen de representatividad probabilística. La extrapolación mecánica de 10/18 equivale a unas **579 fechas** con el prefijo bajo +2/+3 y la de 9/18 a unas **522** bajo +0. Son escenarios de capacidad con incertidumbre alta. La población efectivamente evaluable sigue N/D. Si faltase todo 2020, el máximo nominal sería 781, aun concediendo cobertura al resto.

| Bloque diciembre–noviembre | Laborables | Piso 95 % | Prefijo M1/M5 en muestra +2 y +3 |
|---|---:|---:|---:|
| C1 | 261 | 248 | 4/5 |
| C2 | 260 | 247 | 4/4 |
| C3 | 261 | 248 | 0/4 |
| C4 | 261 | 248 | 2/5 |
| Total | 1.043 | 991 | 10/18 |

La puerta de calidad exige también 95 % en cada ciclo y ausencia de pérdidas estacionales sistemáticas. Los pisos se recalculan exclusivamente por cierres completos acreditados antes de revelar resultados. Los ocho fallos de prefijo observados bajo ambas hipótesis dan un techo aritmético de 1.035 si persisten y las demás fechas son perfectas. No prueban por sí solos un incumplimiento definitivo del 95 %. Ninguna fecha tiene aún acreditada la cobertura integral para la futura evaluación.

## 3. Exclusiones y evidencia económica

Se cotejaron contra la [auditoría aprobada](../nasdaq-strategic-discovery-v1/audit.json) los registros de metadatos de las 20 particiones previas y cinco paquetes A. El intervalo nativo de C [24/11/2017,02/12/2021) incluye preparación y gestión. Su unión civil conservadora en Bogotá bajo 0/+2/+3 va del 23/11/2017 al 01/12/2021. El primer expediente H-RETRO-04 solicitado comienza el 27/12/2021 nativo y el primer lote registrado arranca el 01/01/2022 a las 05:00. Se excluyen todos los años expuestos 2022–2025, P1 completa y prefijos, todo 2026 incluidas las 75 sesiones, y las reservas desde 2027 por calendario. D y E se mantuvieron cerradas. La revisión local de nombres e índices no resuelve exportaciones externas, acceso humano ni uso previo ajeno al registro. Exigir constancia del custodio antes de adquirir. Registrar estas 18 fechas como sondeo técnico de C y conservar su clasificación Development.

El campo spread estaba presente en todas las respuestas pobladas. En M1 apareció un valor positivo en 5.447 de 19.026 filas. En las nueve fechas de 2017–2019 el recuento fue cero. El 12/01/2021 hubo dos de 1.363 y en las otras cuatro de 2021 todas las M1 devueltas tenían valor positivo. En M5, H1 y H4 fueron 1.102, 93 y 24 filas positivas. Un cero almacenado carece de acreditación de coste cero. Un campo por barra no reconstruye una trayectoria ejecutable Bid/Ask. [Estructura de barras](https://www.mql5.com/en/docs/python_metatrader5/mt5copyratesrange_py) · [Spreads variables de índices](https://help.oanda.com/bvi/en/faqs/index-cfds.htm).

La evidencia monetaria preservada del 04/12/2026 coincide byte por byte con las dos huellas del expediente aprobado. Registra spread de 2,1 puntos, tick y punto de 0,1, valor de tick 0,1 USD, contrato 1 y paso de volumen 0,01 en esa captura. El vínculo histórico por evento sigue pendiente, al igual que tarifa por cuenta, comisiones, financiación y ajustes, conversiones, slippage y latencia por lado y tamaño. La retención de ticks queda desconocida. No hay calibración histórica acreditada P50/P90 ni expectativa neta identificable. Aplicar [costes V1](../nasdaq-demo-execution-costs-v1.md) y §4 del protocolo. Distinguir el inventario de OHLC de la calificación para inferencia neta.

## 4. Recursos y decisión del propietario

El sondeo consumió 4,54 s de tiempo transcurrido según host y 3,26 s acumulados entre solicitudes y respuestas, con guardas incluidas en el entorno. La carpeta externa de metadatos ocupa 45.707 bytes lógicos. Los mínimos disponibles fueron 18,094 GiB de disco, 5,291 GiB de RAM y 11,275 GiB de margen de compromiso. La variación de espacio libre incluye caché del terminal y actividad concurrente.

El [manifiesto de adquisición](acquisition-manifest.json) divide 1.469 días nativos en 50 lotes civiles y cuatro marcos, hasta 200 consultas secuenciales. Máximo teórico de 2.582.502 filas, 0,144–0,308 GiB lógicos con 60–128 bytes por fila. Reservar 6 GiB físicos y exigir 16/3,5/6,5 GiB iniciales y 10/3/6 sostenidos en disco, RAM y margen. Vigilar cada lote y parar al último verificado. Se mantienen 1–3 h de estimación para adquisición y custodia con caché disponible. La latencia de sondas aisladas no predice las transferencias mensuales. Coste monetario, licencias y tiempos de soporte pendientes.

**Siguiente decisión recomendada.** Solicitar al proveedor confirmación técnica fechada de la retención y discontinuidades de US100 en ese servidor para 2020, del calendario histórico y de la disponibilidad Bid/Ask. La solicitud externa queda pendiente del propietario. El manifiesto está preparado para revisión y bloqueado para ejecución. La firma futura requiere fijar custodio, derechos de uso, ejecutable, huellas e inventario de exposición. El inventario completo y cualquier evaluación necesitan órdenes separadas.

Si el proveedor confirma la pérdida, considerar un archivo íntegro del mismo CFD y servidor bajo licencia verificable. Una fuente alternativa como [Dukascopy](https://wiki.dukascopy.com/en/development/data-export/) requiere calificación propia de instrumento, ambos lados, años, horarios y derechos, un protocolo nuevo y una población separada. Mezclar proveedores o ajustar años según el rendimiento invalida la comparación.

[Alcance y huellas del lector](scope.json) · [Respuestas y guardas](probes.ndjson) · [Cobertura nominal](coverage.tsv) · [Manifiesto de revisión](acquisition-manifest.json). Las huellas documentales usan UTF-8 LF. Para auditar, reconstruir cada malla nativa de 86.400 segundos con pasos de 60, 300, 3.600 o 14.400. Retirar los intervalos missingSeconds relativos al inicio de la petición, verificar conteo y extremos y calcular SHA-256 de las aperturas originales int64 little-endian. El registro conserva horas de host y códigos del adaptador. Los precios y resultados quedan fuera de los artefactos.
