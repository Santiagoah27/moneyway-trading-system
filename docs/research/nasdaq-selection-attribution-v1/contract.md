# Atribución de selección y exposición V1 · Especificación previa

Base c86d98336d4a80342e0cda9b925e15553d6550f2. Santiago autoriza «Economic Selection & Exposure Attribution V1» sobre los registros de decisiones de [Ridge V1](../nasdaq-conditional-expectation-v1/contract.md) y [Ridge V2](../nasdaq-ridge-annual-v2/contract.md). Diagnóstico retrospectivo de MoneyWay. Mantener CoverageBlocked. Sin cambiar la autorización de las fuentes, reabrir cotizaciones, entrenar, generar predicciones o cursar órdenes. Solo las columnas económicas ya calculadas en los registros privados sellados. Sin mezclar las dos poblaciones. Duplicar el cálculo para control de integridad.

## Pregunta y detectabilidad

Prioridad previa: ¿la selección de fechas de Reduced aporta valor bilateral frente a igual frecuencia y mezcla de lados dentro de cada ciclo, antes de atribuir valor a la elección diaria del signo? Reduced se eligió tras observar ambas muestras. Toda evidencia es exploratoria. Mantener el brazo completo expansivo original, Full de V2, Frozen de V1 donde existe, Reduced, AlwaysBuy, Mix y abstención (InterceptOnly verificado). No elegir al mejor modelo o contexto. No extrapolar el modelo fijo de 2020 al descubrimiento.

Estimar el diferencial por apertura con etiqueta común. Tratar los dos últimos componentes de información, selección neta y elección de lado, por separado. Para considerar consistente la prioridad de selección exigir asociación positiva, límites inferiores positivos en ambas longitudes y poblaciones, y signo positivo al retirar cada ciclo. Documentar también concentración, aportación bruta sin ahorro, dispersión y sensibilidad. El resto es diagnóstico sin promover alternativas. No derivar causalidad ni validación de estas condiciones. El criterio no autoriza construir un modelo.

## Identidad

Por ciclo diciembre–noviembre, utilizar las fechas con decisión y retorno bilateral observable en todos los brazos. Mantener adicionalmente los denominadores publicados de cada uno. Sesiones sin entrada o salida de mercado no tienen Y para referenciar exposición. Solo pueden contribuir al saldo publicado si fueron abstenciones reales a cero. No convertir ausencias en ceros. Verificar por fila ambas identidades BUY = Y − K y SELL = −Y − K, con la normalización por el medio de entrada existente. Si fallan, detener el cálculo simétrico. Los datos se serializaron a nueve decimales. Usar enteros de 10⁻⁹ pb y fracciones para el puente exacto, conservar las diferencias entre identidad, suma del registro y agregado publicado, y exigir que estén dentro de los límites de redondeo.

Para actividad a de 0 o 1, lado firmado s de −1, 0 o 1, frecuencia p = media(a) y dirección media activa m = suma(s)/suma(a), usar m = 0 sin actividad. En Mix a es la actividad de Full y s es a por el signo medio de Full resuelto en ese ciclo, recuperado exactamente de las cantidades, sin redondear su proporción. Conserva el resultado registrado. Referencia contable uniforme con las mismas proporciones efectivas de BUY, SELL y abstención por ciclo. No es ejecutable. Para medias sobre sesiones comunes:

- Exposición direccional al mercado D = p m media(Y).
- Selección bruta S = m media((a − p) Y).
- Elección del lado L = media((s − a m) Y).
- Coste por frecuencia F = −p media(K).
- Coste por calendario C = −media((a − p) K).

Referencia uniforme D + F. Referencia de fechas elegidas con mezcla constante D + F + S + C. Selección neta S + C. Elección diaria adicional L. Total D + F + S + C + L. Para Full la segunda referencia coincide con Mix dentro del redondeo. La selección definida así mide retorno firmado con mezcla fija, no previsión de magnitud. Con m cercano a cero puede valer poco incluso si se identifican jornadas de gran amplitud. La referencia absorbe la variación entre ciclos de frecuencia y mezcla.

Segundo puente, alternativo y no sumable al primero: respecto a AlwaysBuy, sumar movimiento omitido −media((1−a)Y), ahorro media((1−a)K) y cambio de lado media((s−a)Y). Ahorro por frecuencia (1−p)media(K), más C. Mostrar estrés adicional de 1 y 2 pb por actividad, sin volver a decidir. Los costes uniformes adicionales se cancelan frente a igual frecuencia.

## Estabilidad y precisión

Agregar por número de observaciones comunes, conservar ciclos y retirar cada ciclo sin rehacer las decisiones. Para concentración diaria repartir D y F según Y y K de la jornada con p y m de su ciclo. Informar participación de los cinco mayores aportes positivos, mejor mes y saldo sin él, sin convertirlos en reglas. Son contabilidades con pesos fijos. Calcular además la desviación diaria y el error estándar de las medias.

Remuestreo temporal conjunto sobre las fechas nominales completas de los cinco ciclos evaluados de cada población. Bloques móviles no circulares de 5 y 10, con truncamiento, PCG64 20261203 reiniciada por longitud y población, 4.999 réplicas en grupos de 64. Retener los huecos al sortear y recomputar los denominadores y referencias dentro de cada ciclo. Decisiones, resultados y mezcla histórica de Mix fijos. Informar límites básicos unilaterales separados del 95 %, réplicas indefinidas y efecto detectable orientativo de 80 % como 2,486475 veces el error estándar. No ajustar modelos. La incertidumbre condicional no incorpora estimación histórica, selección de Reduced, múltiples investigaciones ni posibles sesgos de datos faltantes. No sumar muestras ni declarar significación confirmatoria. USD 0, un hilo, guardas continuas de 10/3/6 GiB, máximo cuatro horas técnicas.
