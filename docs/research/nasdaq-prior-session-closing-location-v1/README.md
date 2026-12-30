# Nasdaq Prior Session Closing Location V1

**Archivar la especificación.** Añadir la ubicación del cierre anterior a Reduced BUY Only redujo el resultado bilateral en 1,007 pb por sesión comparable original y 0,952 pb por sesión reciente. El diferencial fue negativo en siete de diez ciclos y en las cuatro mitades de 30 meses. Conservar Reduced BUY Only como referencia experimental. Development expuesto, `CoverageBlocked`, sin promoción.

[Contrato previo](contract.md) · [Economía por periodo](periods.tsv) · [Contraste por periodo](paired.tsv) · [Cambios de compra](changes.tsv) · [Frecuencia y exposición](references.tsv) · [Pronósticos](calibration.tsv) · [Ajustes](models.tsv) · [Concentración](sensitivity.tsv) · [Incertidumbre](uncertainty.tsv) · [Integridad](evidence.json)

## Qué cambió

Ridge anual expansivo usó las tres columnas de Reduced y una sola columna adicional. Al cierre de la sesión anterior, Z = 2(C − L)/(H − L) − 1, usando la apertura de 09:30 y los medios Bid/Ask de cada hora entera desde 10:00 ET hasta el cierre, incluido el anticipado. Son extremos muestreados y pueden omitir los máximos y mínimos intradía reales. Misma máscara de cinco sesiones previas, mismo objetivo bruto y mismo coste previsto. Decisión a las 10:00, compra modelada a las 10:01 Ask si se supera el coste previsto más 2 pb y salida Bid al cierre. Sin descuento adicional del margen.

La columna estuvo disponible en las 718 decisiones potenciales del entrenamiento inicial, con 715 etiquetas sobre 756 abiertas (94,58 %). En evaluación se conservaron las 1.240 y 1.042 etiquetas de mercado y las 113 y 337 compras originales. Se reprodujeron predicciones, costes, decisiones y saldos de Reduced contra los registros originales. El registro de compra adicional del 03/07/2017 tuvo entrada disponible y cierre anticipado sin precio válido. Se mantiene censurado. La etiqueta ya faltaba en el control, que se abstuvo. De ahí que la cobertura informativa se conserve y la resolución económica difiera.

## Economía modelada en pb

Muestra original de diciembre de 2016 a noviembre de 2021. Reciente parcial de diciembre de 2021 a noviembre de 2026. Saldos aditivos sin capitalización, órdenes ni costes completos acreditados. Cada expectativa por sesión usa los resultados conocidos del brazo, incluidas abstenciones válidas. La frecuencia es señales entre decisiones disponibles.

| Medida | Original Reduced | Original Location | Reciente Reduced | Reciente Location |
|---|---:|---:|---:|---:|
| Conocidas / abiertas | 1.242/1.258 | 1.241/1.258 | 1.044/1.254 | 1.044/1.254 |
| Sin decisión / abstenciones | 16 / 1.129 | 16 / 1.035 | 210 / 707 | 210 / 656 |
| Resueltas / señales | 113/113 | 206/207 | 337/337 | 388/388 |
| Participación | 9,10 % | 16,67 % | 32,28 % | 37,16 % |
| Ganadoras / perdedoras | 70 / 43 | 119 / 87 | 203 / 134 | 223 / 165 |
| Acierto | 61,95 % | 57,77 % | 60,24 % | 57,47 % |
| Bruto acumulado | 2.281,54 | 1.154,52 | 2.727,82 | 1.775,17 |
| Coste bilateral acumulado | 136,81 | 259,80 | 273,83 | 315,50 |
| Saldo bilateral | 2.144,74 | 894,72 | 2.453,99 | 1.459,67 |
| Por compra resuelta | 18,980 | 4,343 | 7,282 | 3,762 |
| Por sesión conocida | 1,727 | 0,721 | 2,351 | 1,398 |
| Por sesión con 1 / 2 pb extra | 1,636 / 1,545 | 0,555 / 0,389 | 2,028 / 1,705 | 1,027 / 0,655 |
| Profit Factor | 1,671 | 1,144 | 1,183 | 1,093 |
| Drawdown de cierres conocidos | 471,43 | 1.150,82 | 1.314,73 | 1.215,20 |
| Trayectorias completas | 113 | 205 | 330 | 379 |
| MAE media / máxima | 65,25 / 519,20 | 61,44 / 519,20 | 82,10 / 708,89 | 79,72 / 708,89 |

La MAE mide retroceso desde el medio inicial a cierres medios M1 con trayectoria completa. Puede omitir extremos intraminuto. El drawdown reciente mejoró 99,53 pb y el original empeoró 679,39 pb. El candidato conservó saldo positivo bajo estrés de 2 pb en ambas muestras, insuficiente ante el deterioro incremental.

## Atribución

| Compras resueltas y saldo bilateral | Original | Reciente |
|---|---:|---:|
| Conservadas | 81 / +1.948,56 | 259 / +908,64 |
| Añadidas | 125 / −1.053,83 | 129 / +551,03 |
| Omitidas, resultado que obtenía Reduced | 32 / +196,18 | 78 / +1.545,35 |
| Incremento total, añadidas menos omitidas | −1.250,01 | −994,32 |
| Incremento bruto | −1.127,02 | −952,65 |
| Aumento de costes | 122,99 | 41,67 |
| Incremento por sesión emparejada | −1,007 | −0,952 |
| Incremento con 1 / 2 pb extra por compra | −1,082 / −1,157 | −1,001 / −1,050 |

El deterioro se originó principalmente antes del spread. En la muestra original las compras añadidas ya perdían 891,12 pb brutos. En la reciente ganaron dinero modelado, pero se dejaron fuera compras con casi el triple de su saldo. La descomposición es contable y no acredita un mecanismo causal de mercado.

Sobre las 1.240/1.042 sesiones con etiqueta común de mercado, el candidato obtuvo 0,722/1,401 pb por sesión frente a 0,276/2,007 de AlwaysBuy y −0,045/0,626 de la exposición ponderada por su frecuencia en cada ciclo. Abstención permanente vale cero. La contribución de selección frente a frecuencia equivalente cae de 1,808 a 0,767 pb en la original y de 1,821 a 0,775 en la reciente. El cambio de frecuencia aporta +0,034/+0,091 pb. Estas ponderaciones retrospectivas no constituyen políticas ejecutables. El contraste principal incluye también abstenciones comunes sin etiqueta, con denominadores 1.241/1.044.

## Estabilidad y capacidad predictiva

| Ciclo desde diciembre | Saldo candidato | Diferencia con Reduced |
|---|---:|---:|
| 2016 | +384,36 | +328,14 |
| 2017 | −768,42 | −1.003,23 |
| 2018 | +1,12 | −157,16 |
| 2019 | +721,81 | −249,53 |
| 2020 | +555,84 | −168,23 |
| 2021 | −56,73 | +252,32 |
| 2022 | +560,88 | −384,35 |
| 2023 | −102,29 | −260,03 |
| 2024 | +499,04 | −620,41 |
| 2025 | +558,78 | +18,15 |

Los diferenciales por sesión de las mitades fueron −0,946 y −1,068 pb en la original, −0,277 y −1,848 en la reciente. Por mes civil hubo 25/26/9 meses mejores/peores/iguales en la original y 26/24/2 en la reciente con ocho meses N/D. [Periodos](periods.tsv) y [diferenciales](paired.tsv) incluyen todos los meses, semestres y años civiles, incluso parciales. Sin anualizar.

Al retirar el mejor aporte diario diferencial permanecen −1.621,29/−1.439,25 pb. Sin el mejor mes diferencial permanecen −1.474,07/−1.405,55. Ninguna retirada individual de ciclo cambia el signo. Al retirar las cinco mejores compras del propio candidato, su saldo absoluto pasa a −120,60/−914,34 pb.

El coeficiente de Z fue negativo en los diez ajustes, entre −2,735 y −1,042 pb por desviación de entrenamiento. Un cierre previo relativamente alto reducía la previsión bruta, manteniendo el resto fijo. Los entrenamientos se solapan. La persistencia del signo no acredita una reversión rentable. En todas las etiquetas, Pearson cambia de 0,022 a 0,040 y de 0,036 a 0,040. Spearman cambia de 0,011 a 0,032 y de 0,084 a 0,062. En compras resueltas la media prevista tras coste fue 4,107 frente a 4,343 pb observados en la original y 5,452 frente a 3,762 en la reciente. Una media mejor calibrada en la primera muestra coexistió con peor selección.

## Incertidumbre del incremento por sesión

| Muestra | Bloque | Estimación | Inferior 95 % | Superior 95 % | EE | Detectable 80 % |
|---|---:|---:|---:|---:|---:|---:|
| Original | 5 | −1,007 | −4,408 | −0,767 | 1,126 | 2,799 |
| Original | 10 | −1,007 | −4,522 | −0,813 | 1,139 | 2,832 |
| Reciente | 5 | −0,952 | −4,344 | +0,846 | 1,571 | 3,907 |
| Reciente | 10 | −0,952 | −4,311 | +0,859 | 1,566 | 3,893 |

Límites básicos unilaterales separados, 4.999 réplicas por muestra y longitud, sin indefinidas, reajustando ambos brazos. Ambos superiores originales contradicen mejora bajo el criterio congelado. El signo reciente sigue estadísticamente incierto. La detectabilidad marginal realizada supera la planificación de 1,61/2,09 pb. Cambiaron 157/1.241 y 207/1.044 decisiones emparejadas, más que el supuesto ilustrativo del 5 %. El remuestreo incorpora variación del ajuste y dependencia local, sin corregir la selección previa de Development, la cobertura parcial ni sesgos de la distribución remuestreada. Los límites individuales de expectativa absoluta abarcan cero.

Persisten el entrenamiento inicial insuficiente y el incumplimiento de cobertura reciente (83,25 % global y menos de 95 % en los ciclos iniciados en 2021, 2024 y 2025). Resolución del candidato 99,52 % y 100 %, con 137 y 195 bloques informativos respectivamente. Sin validación independiente ni rentabilidad neta acreditada. Aplicar el veto económico y de estabilidad. No invertir el signo ni buscar otro muestreo para rescatar la columna.

## Integridad

[Evaluador](../../../tools/research/nasdaq_prior_location.py) y [pruebas](../../../tests/tools/test_nasdaq_prior_location.py). Un hilo con NumPy 2.5.5. Ejecución privada con `python -B -u tools/research/nasdaq_prior_location.py` desde el repositorio, solo con custodia autorizada y destino nuevo. El proceso rechaza sobrescribir el directorio local `%LOCALAPPDATA%\MoneyWay-Closing-Location-d0218763`. SHA-256 del contrato LF `ca14973c109ce1a0122353e45993d38049abdeb2bcb082a89eebbcedaf3620c6`.

45 pruebas superadas entre la suite nueva y las de Opening Path, expectativa, extensión anual y horizonte corto. Batch y reproducción en 99,18 s. Registros privados de 3.391 fechas nominales y ocho tablas con hashes idénticos entre pasadas. Conciliación adicional de saldos, recuentos, estrés, drawdown y diferencias desde los registros privados. Mínimos observados de disco/RAM/margen de compromiso de 27,703/5,070/8,220 GiB. Paquete RidgeDec31 verificado sin ejecución. Sin descargas, acciones operativas ni costes adicionales.
