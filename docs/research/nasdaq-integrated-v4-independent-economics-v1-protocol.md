# Nasdaq Integrated V4 · protocolo económico independiente V1

Congelado para validación técnica, 22 de diciembre de 2026. El [ADR propuesto](../decisions/0033-propose-isolated-nasdaq-independent-evaluation.md)
no amplía permisos. La [configuración](nasdaq-integrated-v4-independent-economics-v1-configuration.json)
fija versión, motor c14992da34632a594dca32c670cfa56d4301b939,
insumos y calendarios. Todos los componentes de estrategia, contexto,
reserva y simulación corresponden al árbol de ese commit. La evidencia
de resultados queda fuera del proceso de decisión.

## Pregunta, tiempo y autoridad

Estimar R bruto contrafactual medio por sesión de US100 OANDA_Global-Demo-1
en una población sin exposición previa. El [horario humano](../strategies/nasdaq/strategy-specification.md)
determina la variante principal AuditedWindow [08:30,11:00) Bogotá.
Research [08:30,11:30) es solo contraste. A y B son dos estimaciones
separadas, sin selección ni combinación de retornos.

Reproducir el [motor congelado](nasdaq-integrated-v4-causal-lifecycle-v1-protocol.md).
CopyRatesRange nativo sin mapear, restar 3 h una vez, disponible al cierre
nominal. UTC+3 es una hipótesis histórica. Preparación 08:00, prefijos
H1 de 15 h y M5/M1 desde 02:00. Exigir malla estricta continua para cada
ventana hasta su último prefijo anterior al corte. H4 usa el tramo
autorizado desde el inicio del paquete, piso de inventario de 40 h,
mantiene huecos y cobertura insuficiente como diagnósticos contextuales.
Reloj, H4 contextual, memoria M5, precedencia, FVG opcional, primera
realineación, SL A, TP B y reserva única permanecen fijos. No consumir
sufijos para decidir. La gestión de ambas ventanas conserva el horizonte
de V4 a partir de las 11:30 hasta el primer hueco M1, fin del paquete
o medianoche local, lo primero que ocurra. Conservar censuras y colisiones.
Sin interpolar. Sin reabrir oportunidades.

## Población y disyunción

Se usa solo metadato del [inventario histórico](nasdaq-independent-historical-dataset-qualification-v1.md)
y de los registros permitidos. Excluir cada intervalo completo, incluidos
prefijos y gestión, en nativo y en Bogotá con offsets 0, +2 y +3.

| Exposición 2026 | Alcance excluido |
|---|---|
| Documental | Junio 22, 24, 26 en revisión y 23 Development |
| Reservada | Junio 25 Validation y 30 HeldOut. Noviembre 23 y 24 protegidos, respectivamente, por el plan previo |
| Mentor | Junio 29 y septiembre 8 |
| Development 75 | Julio 21 fechas, agosto 21, septiembre 3, 4, 7, 11, 14–18, 21, 22 y octubre 22 fechas. Lista exacta en los cinco paquetes |
| Rangos nativos [inicio, fin) | 01/07 08–01/08 00, 29/07 00–01/09 00, 01/09 20–08/09 00, 09/09 20–23/09 08, 24/09 00–31/10 00 |
| Prefijos | Incluidos 1–2 julio, 29–31 julio, 1–2 y 9–10 septiembre, 24–30 septiembre y los días intermedios |
| Operacional | Sonda desde 6 noviembre, archivos posteriores y prefijos. Sesiones inspeccionadas 14–18, 21 y 22 diciembre. Bloquear nuevas fechas desde noviembre en esta propuesta |

Objetivo propuesto H-RETRO-04 del inventario, todos los lunes a viernes
2022–2025, 1.043 fechas Bogotá. Es el intervalo anual completo más amplio
allí declarado, anterior a Development. Incluye H-RETRO-03 una sola vez.
Bloque continuo, prefijo desde 27/12/2021 00:00 nativo, fin exclusivo
01/01/2026 08:00 nativo. División anual de custodia sin reiniciar prefijos.
Lista ISO ordenada, un LF por fecha, sin BOM, SHA-256 en configuración.
Propuesta retrospectiva sin calificar, sin evidencia local de retención,
custodia ni independencia externa. Ningún reemplazo de fechas. No usar
H-FWD-01, mayo o años parciales como sustitutos. No tocar Validation,
HeldOut ni reservar sesiones futuras. El sello de alcance se distingue
del futuro sello de población con procedencia y cobertura verificadas.

## Estimandos y denominadores

Una fila por fecha y configuración, máximo una posición. Separar candidatos
por clave, cruces por dirección e instante y posiciones por fecha, lado,
realineación, apertura y protección. Comparar las seis parejas en la
intersección de fechas observables. Contar coincidencias, sustituciones y
exclusivas por lado de la comparación. Diferencia izquierda menos derecha.
Nunca sumar brazos correlacionados. Mes y sentido muestran conteos y R.
La pérdida de cobertura se publica con su motivo, incluso sin operaciones.

- Cierre de mercado acreditado fuera del denominador de mercado. Fecha
  sin cobertura o intento no resoluble queda sin retorno. Abstención
  observable y rechazo sin exposición valen cero por sesión. No atribuir
  cero a un trade inexistente. Frecuencia de aperturas sobre sesiones de
  mercado con cobertura. Contar abiertas sin resultado y ambiguas aparte.
- R bruto total y por trade solo en resueltas, media, mediana, distribución
  empírica ordenada, medias condicionadas por signo, PF como ganancias
  sobre pérdidas absolutas, nulo sin pérdidas. Drawdown de cierres desde
  capital cero en R. Rachas en orden de operaciones, plana o desconocida
  interrumpe la racha. Sin entrada no cambia una racha. Informar R sin la
  mejor ganadora como diagnóstico de concentración. Media por sesión
  sobre retornos observables. Publicar siempre los conteos faltantes.
- [Evidencia de costes](nasdaq-demo-execution-costs-v1.md). Los paquetes
  Development solo contienen OHLC y volumen de ticks. La instantánea
  del 4 de diciembre no acredita spread ni Bid/Ask a cada entrada y
  salida, contrato, tick, volúmenes permitidos, restricciones, tarifa,
  comisión, financiación, conversión, deslizamiento ni fills para esas
  operaciones. Riesgo precio = |entrada − SL|. Riesgo monetario requiere
  tamaño, contrato y conversión de débito. No asumir lotaje. Solo una
  nueva revisión con evidencia vinculada y NasdaqDemoExecutionCosts
  permitiría neto. En V1 R neto queda N/D. Sensibilidad hipotética propia
  de este protocolo de 0,05 y 0,10 R por trade resuelto, equivalentes al
  5% y 10% del riesgo inicial, resta única sin alterar fills ni reglas.
  Son pruebas de escala, sin estimación del broker ni veredicto neto.

## Incertidumbre y decisión predeclarada

Se adaptan supuestos de planificación del [protocolo cuantitativo V2](nasdaq-quantitative-validation-protocol-v2.md)
al bruto condicional. H0 por objetivo principal, media de sesión ≤ 0.
Dos objetivos, Bonferroni unilateral 0,05/2, potencia objetivo 80%.
Planificar para detectar 0,02 R/sesión, desviación 0,20 y sensibilidad
0,475, inflación por dependencia 1,25 y fracción utilizable 95%.
N = techo de ((z0,975 + z0,8) × desviación / 0,02)² × 1,25 / 0,95.
Son escenarios de diseño, no umbrales estratégicos. La potencia es
aproximada, no prueba independencia ni beneficio. Si los supuestos no
se justifican antes de abrir, no emitir conclusión confirmatoria.
Pisos auxiliares de V2 de 95% cobertura, 90% resolución, 60 cierres
y 30 bloques completos de cinco sesiones con cierres. No bastan por sí
solos. Exigir también potencia de referencia y ausencia de faltantes
materiales sin límites verificables. Ningún cierre anticipado.

Bootstrap móvil no circular de fechas de mercado ordenadas, conservando
faltantes y ceros. Reutilizar QuantitativeBlockBootstrap, 49.999 réplicas
por longitud 5 y 10, índices comunes SHA256-Counter-LE-v1, semilla
20261203, intervalos básicos, límites unilaterales 97,5%. Publicar hashes,
réplicas indefinidas y degeneración. El uso de intervalos en Development
es descriptivo. Las discontinuidades y cambios de régimen limitan la
inferencia. No anualizar.

- Evidencia favorable de signo bruto solamente con población independiente
  acreditada, protocolo completo, suficiencia, ambos límites inferiores
  positivos y persistencia de signo sin la mejor ganadora.
- Evidencia desfavorable con suficiencia y ambos superiores ≤ 0.
  Resto inconcluso, incluidas bandas degeneradas o indefinidas,
  dependencia no controlada o censura material. Informar A y B incluso
  si discrepan. Research nunca rescata un resultado. Fallos de integridad
  invalidan la ejecución. Conservar el original ante cambios posteriores.
- Nivel 1 mantiene las posiciones SC de V4. Nivel 2 no admite ninguna
  dependiente de ScInvalidationUndefined. H4 contextual no aprobado,
  reloj no autenticado, validación humana, ejecución y costes siguen
  separados. Ni la economía ni una ganadora acreditan supervivencia SC.
  Sin admisión canónica, señales, ejecución ni promoción.

Procedimiento de verificación en el [informe](nasdaq-integrated-v4-independent-economics-v1.md).
La ejecución autorizada en esta versión siempre devuelve diagnóstico
Development e inferencia independiente inconclusa.
