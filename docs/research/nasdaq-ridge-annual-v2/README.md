# Nasdaq · Ridge V2 con aprendizaje expansivo anual

**Development retrospectivo expuesto · CoverageBlocked · Sin promoción.** El ajuste anual B mejoró el saldo frente al congelado A en 331,40 pb sobre 1.044 sesiones conocidas comunes. El incremento medio de 0,317 pb por sesión no demuestra superioridad. B mejoró en dos de los cinco ciclos. Sumó −8,76 pb entre 2022 y 2025 y +682,60 pb en las 66 sesiones conocidas de 2026. Sin la mejor exposición o sin el mejor mes el saldo conjunto es negativo. Conservar el procedimiento como referencia de investigación, sin cambiar la prueba virtual de Ridge V1.

[Contrato y extensión de P1](contract.md) · [Ajustes](models.tsv) · [Cobertura](training.tsv) · [Disponibilidad](availability.tsv) · [Años y meses](monthly.md) · [Economía completa](periods.tsv) · [Calibración](calibration.tsv) · [Remuestreo](uncertainty.tsv) · [Concentración](sensitivity.tsv) · [Sellos](evidence.json)

## Comparación emparejada

Una predicción por apertura admisible. Las medias por sesión incluyen abstenciones observadas y excluyen desconocidos. Operación significa exposición modelada resuelta. El saldo y el drawdown son aditivos en pb, sin capitalizar. El drawdown se reinicia al principio de cada periodo. Las coberturas son porcentajes sobre aperturas. Sin dimensionamiento, stops, objetivos, órdenes ni imputación. El margen de 2 pb interviene solo en la decisión. El coste realizado cruza Bid/Ask de entrada y salida. No acredita fills, comisiones, latencia ni rentabilidad neta.

| Métrica | A congelado | B anual |
|---|---:|---:|
| Exposiciones resueltas | 624 | 501 |
| Ganadoras / perdedoras | 326 / 298 | 267 / 234 |
| Acierto | 52,24 % | 53,29 % |
| Abstenciones | 420 | 543 |
| PF | 1,014 | 1,030 |
| Bruta por operación | 1,375 | 2,199 |
| Cruce por operación | 0,827 | 0,854 |
| Bilateral por operación | 0,549 | 1,345 |
| Bilateral por sesión | 0,328 | 0,645 |
| Por sesión con 1 pb extra | −0,270 | 0,166 |
| Por sesión con 2 pb extra | −0,867 | −0,314 |
| Acumulado bilateral | 342,44 | 673,84 |
| Drawdown máximo | 2.383,18 | 1.620,85 |
| MAE media / máxima | 75,80 / 499,65 | 82,21 / 708,89 |
| Trayectorias completas | 615 | 491 |

La menor caída acumulada de B coincide con 123 operaciones menos y con excursiones adversas mayores por exposición. No implica menor riesgo por operación. Los cruces medios difieren porque cambia la selección de fechas. En la primera mitad de 30 meses el incremento por sesión fue +2,672 pb, en la segunda −2,802. B solo obtuvo −0,442 y +2,087 pb por sesión respectivamente. En 2022 mitigó la pérdida, en 2024 se acercó a cero. En 2023, 2025 y 2026 parcial empeoró. Ni el cambio de signo ni las diferencias entre años identifican causalmente obsolescencia.

## Ciclos diciembre–noviembre

| Inicio | Ajuste válidas / abiertas | Evaluación conocidas / abiertas | A pb/sesión | B pb/sesión | B − A |
|---|---:|---:|---:|---:|---:|
| Dic. 2021 | 1.955 / 2.014 | 223 / 252 | −4,699 | −1,379 | +3,320 |
| Dic. 2022 | 2.178 / 2.266 | 248 / 251 | −2,750 | −1,539 | +1,211 |
| Dic. 2023 | 2.425 / 2.517 | 249 / 251 | +0,096 | +0,033 | −0,063 |
| Dic. 2024 | 2.674 / 2.768 | 236 / 249 | +5,060 | +3,444 | −1,615 |
| Dic. 2025 | 2.909 / 3.017 | 88 / 251 | +9,709 | +6,158 | −3,551 |

Cada ajuste entrenó exclusivamente hasta el noviembre anterior e incluyó las etiquetas disponibles aunque el modelo se hubiera abstenido. La diferencia entre etiquetas y decisiones explica que no todas las sesiones conocidas se incorporen al ajuste siguiente. Los cinco entrenamientos nuevos alcanzan el 95 %. El fallo histórico de 715/756 se conserva. La cobertura económica es 1.044/1.254 (83,25 %) y falla también en los ciclos iniciados en 2021, 2024 y 2025. Sobre el perímetro autorizado son 1.044/1.071 (97,48 %), métrica descriptiva que no sustituye la formal. Resolución del 100 % para A y B, 195 bloques disjuntos informativos.

Las 210 aperturas desconocidas incluyen 178 sin adquirir (22 en diciembre de 2021 y 156 en 2026), cinco prefijos protegidos de septiembre de 2025, 17 contextos fuera de alcance y diez entradas sin actividad bilateral suficiente. En 2026 solo julio a octubre aportan decisiones. Se conocen 66 de 73 aperturas autorizadas sobre 229 abiertas hasta noviembre. Diciembre de 2026 está fuera del contrato. No se leen datos de RidgeDec30 ni se accede a reservas. Dos fechas con predicción carecen de etiqueta bilateral, pero ambos candidatos se abstuvieron. Se usan 1.042 etiquetas para calibración y para el cruce con AlwaysBuy.

## Información incremental y estabilidad

El intercepto se mantuvo bajo la barrera de exposición de InterceptOnly. Las pendientes estandarizadas, en pb por desviación de entrenamiento, cambiaron entre el primer y último ajuste. El retorno previo siguió negativo (−4,97 a −4,29) y el gap perdió peso (+3,57 a +1,36). El retorno y la RV de apertura ganaron peso (+1,28 a +2,32 y +0,58 a +2,03). El retorno de cuatro sesiones se acercó a cero y cambió de signo durante el recorrido. La RV previa pasó de +0,96 a −0,02. El spread de salida previsto bajó de 2,13 a 1,72 pb. Estas pendientes dependen de su escala anual y de las correlaciones entre entradas. No prueban una causa económica.

La correlación entre pronóstico y retorno fue 0,0406 para B y 0,0470 para A. La ventaja media prevista por operación de B fue +7,262 pb frente a +1,345 observados. B quedó por debajo de Reduced (−1,750 pb por sesión), AlwaysBuy (−1,360) y Mix (−0,302), y superó InterceptOnly (+0,645). Reduced usa las variables 4–6, AlwaysBuy se expone con contexto y Mix es retrospectivo. Ningún control queda seleccionado. En el TSV, Full representa B y Frozen representa A. La columna deltaBase de cada comparador mide Full menos ese brazo sobre fechas comunes.

En 52 meses con datos, B cerró 28 positivos y A 27. De 41 meses completos con exposición de B la mediana fue +51,22 pb. Sin la mejor operación quedan −310,09 pb y sin abril de 2022, −102,52 pb. Sin el ciclo iniciado en diciembre de 2024 quedan −139,02 pb. Son exclusiones contables sin reentrenar. El resultado depende de pocos movimientos.

## Incertidumbre y controles

| Bloque nominal | B − A | Error estándar | Límite inferior | Límite superior | MDE 80 % |
|---|---:|---:|---:|---:|---:|
| 5 | 0,317 | 2,500 | −4,375 | 3,825 | 6,217 |
| 10 | 0,317 | 2,432 | −4,051 | 3,948 | 6,048 |

Límites unilaterales básicos del 95 % por separado. 4.999 remuestreos por longitud, reajustando las cinco normalizaciones, costes esperados, ajustes anuales y controles en cada réplica. Cero réplicas indefinidas. El efecto estimado está muy por debajo de la magnitud detectable orientativa. También los límites de B por sesión incluyen cero. No hay superioridad acreditada ni evidencia concluyente de ausencia de efecto. La inferencia no corrige el uso repetido de Development, el sesgo de cobertura o el cambio de régimen.

## Verificación y reproducción

Un batch y una reproducción en 97,13 s. SHA-256 idéntico de ambos registros de evidencia `26780e28f6306ed239cbfe4287630995db7c54cb4f09d81734b58aabed2037df`. Los archivos privados se conservan en `%LOCALAPPDATA%\MoneyWay-Ridge-Annual-c15ae056`. Sin publicar precios. El [programa aislado](../../../tools/research/nasdaq_ridge_annual.py) requiere los cuatro archivos privados originales en sus rutas, NumPy 2.5.5 existente, un hilo y un directorio de salida sin usar. Los mínimos de disco, RAM y margen de compromiso fueron 18,399 / 4,198 / 9,670 GiB. Sin cambios en servicios o estrategias. La reproducción corresponde al mismo entorno.

Validación con las 13 pruebas V1 y las [siete de extensión](../../../tests/tools/test_nasdaq_ridge_annual.py). Se contrastaron los cortes, medias, escalas, previsión de costes, umbrales y resultados desde los registros privados. Identidad de las 1.044 decisiones de A con la transferencia original y el registro corregido de 2026. No se volvieron a estimar candidatos al revisar el informe.

**Corrección de agrupación posterior al sellado.** La condición `if len(key)==7` del cálculo de concentración también incluía la etiqueta agregada `2022-25`. Esta carece de cobertura completa y su saldo fue negativo, por lo que no fue ni un mes completo ni el mejor mes. El código publicado exige `if part and key == part[0]["day"][:7]`. Se cotejaron los 60 meses reales desde el registro congelado, reproduciendo número de completos, mediana, mejor mes y saldo sin el mejor mes. Las predicciones, etiquetas, incertidumbre y tablas permanecen intactas. El hash de la fuente ejecutada consta en evidence.json. Revertir únicamente esa expresión en memoria reproduce el hash original. SHA-256 LF del programa corregido `0f16b88faf94c90bf02a8555e2f7339bee6b7fa20fbe00543deefb48ca44186f`.
