# Nasdaq Structural Resumption · Exploración económica V1

**28/12/2026 · Development exploratorio · NO GO.** El modelo bruto Bid perdió **6,9104 R** en 73 operaciones resueltas. Ganó el 57,53 % de las veces, pero la ganancia media fue de 0,5736 R frente a pérdidas de 1 R. Los tres ciclos terminaron en negativo en la evidencia observada. El candidato no supera el cribado. La expectativa de la población completa y la rentabilidad neta siguen sin identificar.

## Mandato y evidencia

Santiago aprobó expresamente la [propuesta](../nasdaq-interruption-aware-eligibility-v1/proposal.json) por SHA-256
`e173da7ea1b664a9a2c0bd1633d610c7cccc98ce665d055d48071fea3a4e8adb`
y fijó Bid para la [exploración](../nasdaq-interruption-aware-eligibility-v1/exploration.md) desde `e507be8692316dae2bb7d342deed2ead336baef6`. La aprobación sustituye el estado pendiente de esa solicitud exclusivamente en este alcance. Una hipótesis propia `candidate`, EXP-NQ-STRUCTURAL-RESUMPTION-V1 1.0.0 frente a abstención, sin búsqueda de parámetros. Se implementó el modelo de [Discovery V1 §§3–5](../nasdaq-strategic-discovery-v1/README.md) sobre [C2–C4](../nasdaq-strategic-discovery-v2/README.md). La exposición técnica previa de [tres ventanas parciales](../nasdaq-interruption-aware-eligibility-v1/cuts.tsv) está documentada. Los controles V4/V5 permanecen N/D por falta de equivalencia acreditada de reloj e instrumento. Sin confirmación del mentor, admisión canónica ni autorización operativa.

**Archivos auditables.** [Libro de 782 fechas y curva de cierres](sessions.tsv) · [144 filas por periodo y partición](periods.tsv) · [intervalos y huellas del muestreo](bootstrap.tsv). Hora de Bogotá UTC−5. En el libro, `known` es la hora de conocimiento, `through` el último corte utilizado y `ND` en grossR indica ausencia de cierre identificable. El estado distingue abstenciones de incógnitas.

## Población y embudo

| Grupo | Fechas | Abstenciones | N/D | Abiertas | Ganadas | Perdidas | Censuradas | R observadas | R/fecha conocida | Entradas/20 fechas |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Principal | 738 | 665 | 0 | 73 | 42 | 31 | 0 | −6,9104 | −0,009364 | 1,978 |
| Anexo | 44 | 1 | 43 | 0 | 0 | 0 | 0 | 0 por una abstención | 0 sobre 1 | 0 observadas |
| Calendario | 782 | 666 | 43 | 73 | 42 | 31 | 0 | −6,9104 | −0,009351 | 1,867 observadas |

La suma S incluye solo cierres identificados. En la media por fecha, K cuenta esos cierres y las abstenciones demostradas. U cuenta las incógnitas. En el calendario K=739 y U=43. La media desconocida que equilibraría el saldo es −S/U = +0,1607 R por fecha faltante. Es una identidad, sin imputación ni límites acreditados. El archivo de periodos conserva N, K, U, S, S/K y −S/U por grupo. Una suma observada nula solo procede de evidencia conocida. La frecuencia nominal es un recuento de entradas demostradas.

De 738 prefijos completos, 115 carecieron de estructura. De las 623 primeras secuencias, 423 terminaron por contacto con referencias, 114 por interrupción de la realineación y 3 por expiración. Hubo 83 reservas y 10 contactos con TP durante el minuto de espera. Las 73 restantes abrieron. La gestión continuó después de las 11:00 en cuatro casos. Los 73 cierres tuvieron contacto unilateral, sin doble contacto, salida por gap ni censura.

El anexo mantiene ocho prefijos vacíos, 33 rupturas de formación y dos decisiones pendientes al perder continuidad (05/12/2018 y 29/03/2021). El 02/01/2020 se confirmó el cuarto pivote a las 10:00, empezó el retroceso a las 10:01, se congeló a las 10:04 y se canceló a las 10:06. La interrupción de las 10:24 dejó intacta esa abstención. Las 44 fechas siguen fuera de la máscara principal.

## Economía identificada

| Ciclo dic–nov | Prefijos | Cobertura | Entradas | G/P | S en R | R/cierre | PF | DD de cierres R |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| C2 2018–19 | 247/260 | 95,00 % | 24 | 12/12 | −5,3565 | −0,2232 | 0,5536 | 5,7508 |
| C3 2019–20 | 237/261 | 90,80 % | 29 | 18/11 | −0,0630 | −0,0022 | 0,9943 | 3,8571 |
| C4 2020–21 | 254/261 | 97,32 % | 20 | 12/8 | −1,4909 | −0,0745 | 0,8136 | 3,3304 |
| Total | 738/782 | 94,37 % | 73 | 42/31 | −6,9104 | −0,0947 | 0,7771 | 7,3402 |

Por semestre dic–may y jun–nov, respectivamente, C2 aportó −2,6726 y −2,6839 R, C3 −1,7160 y +1,6530 R, C4 −0,8949 y −0,5961 R. Las dos mitades de 18 meses aportaron −7,0725 y +0,1620 R en 39 y 34 cierres. El peor retroceso de la curva conocida va del pico del 08/01/2019 al 22/05/2020. Al corte del 30/11/2021 seguía 7,1782 R bajo el pico, sin recuperación observada en 1.057 días naturales. Tiempo de recuperación censurado. Rachas perdedoras entre cierres conocidos de longitudes 1, 2, 3 y 5 en 12, 4, 2 y 1 ocasiones. Las incógnitas impiden reconstruir una cuenta continua.

**Distribución mensual.** Cada celda indica S en R / aperturas / U. Un mes con U positivo es parcial, incluso si la suma de la parte conocida es cero.

| Mes | C2 | C3 | C4 |
|---|---:|---:|---:|
| Dic | -0.2661 / 3 / 3 | +0.0000 / 0 / 8 | +0.7545 / 2 / 2 |
| Ene | -2.4661 / 4 / 2 | -0.6296 / 3 / 1 | +0.0849 / 3 / 1 |
| Feb | -0.1991 / 4 / 1 | +2.5689 / 4 / 1 | -0.5598 / 2 / 0 |
| Mar | +0.0088 / 1 / 1 | -0.7982 / 2 / 8 | +0.8255 / 1 / 1 |
| Abr | +0.4427 / 1 / 2 | -0.8571 / 4 / 1 | +0.0000 / 0 / 3 |
| May | -0.1927 / 2 / 1 | -2.0000 / 2 / 0 | -2.0000 / 2 / 0 |
| Jun | -1.0000 / 1 / 0 | +2.0683 / 1 / 0 | -0.3552 / 2 / 0 |
| Jul | -1.0000 / 1 / 1 | +1.1497 / 4 / 0 | +1.6055 / 4 / 0 |
| Ago | +0.5020 / 2 / 0 | -1.3435 / 4 / 0 | +0.0000 / 0 / 0 |
| Sep | -0.6763 / 2 / 0 | +0.9307 / 1 / 1 | +0.0818 / 1 / 0 |
| Oct | -0.6362 / 2 / 1 | -2.0000 / 2 / 0 | +0.0000 / 0 / 0 |
| Nov | +0.1266 / 1 / 1 | +0.8476 / 2 / 3 | -1.9281 / 3 / 0 |

Media de 2,03 aperturas observadas al mes. Hubo 14 meses positivos, 18 negativos, cero planos con actividad y cuatro sin operaciones observadas. Solo agosto y octubre de 2021 acreditan ausencia de operaciones en todo el mes. Diciembre de 2019 y abril de 2021 son parciales. De los 36 meses, 20 contienen incógnitas. Cuartiles inferior y superior por rango superior de las sumas conocidas −0,8571 y +0,4427 R, mediana −0,0964 R. Mediana de los 32 meses con actividad −0,2326 R. En los 14 completos con exposición, cinco positivos y nueve negativos, mediana −0,6180 R y suma −6,4555 R. Peor mes observado enero de 2019. Racha máxima de tres meses negativos consecutivos.

**Marzo de 2020.** Las 22 fechas se mantienen. Hubo 12 abstenciones, +0,2018 R el día 2, −1 R el día 10 y ocho decisiones desconocidas. Saldo observado −0,7982 R, total del mes N/D. La concentración de faltantes en estrés limita la extrapolación.

## Mecanismo y sensibilidad

La geometría disponible limitó el pago de los aciertos. Se ganaron 24,0896 R y se perdieron 31 R. A igual número de aciertos habría hecho falta una ganancia media de 0,7381 R para equilibrar las pérdidas. Con las medias observadas, el acierto de equilibrio aritmético sería 63,55 %. En 36 de las 42 ganadoras, el TP pagaba menos de 1 R. La relación objetivo/riesgo al abrir fue 0,8428 de media y 0,5339 de mediana. En las pérdidas la mediana era 0,8544, frente a 0,3567 en los aciertos. Riesgo inicial medio de 22,2761 puntos y mediano de 19,5100.

Entre reserva y apertura, la mediana de esa relación pasó de 0,6106 a 0,5339. Empeoró en 40 casos y mejoró en 33. De las 56 aperturas con menos de 1 R disponible, 49 ya estaban en esa condición al reservar. Siete cruzaron en cada sentido. Esto sitúa la limitación frecuente antes de la espera. El recuento por unidad R describe la geometría y no introduce un filtro. No se identifica por separado el efecto causal de la dirección, la calidad del pivote, el TP o el tiempo de espera. **Siguiente investigación única** reconstruir en las trazas existentes cuánto recorrido hacia el tercer pivote quedaba al confirmar la estructura y cuánto se consumió hasta la reserva, sin modificar la estrategia ni seleccionar variantes.

La mayor ganadora (27/02/2019, +2,8009 R) representa el 11,63 % de las ganancias, y las tres mayores el 28,53 %. Al retirar solo esa operación quedan −9,7113 R y PF 0,6867. Sin febrero de 2020, mejor saldo mensual observado (+2,5689 R, parcial), quedan −9,4793 R y PF 0,6840. La pérdida tampoco depende de un único mes malo.

| Excursión media por operación en R | MFE mínimo–máximo | MAE adversa en magnitud mínimo–máximo |
|---|---:|---:|
| Todas | 0,4711–0,4823 | 0,5922–0,5991 |
| Ganadoras | 0,5736–0,5736 | 0,2913–0,3032 |
| Perdedoras | 0,3324–0,3585 | 1,0000–1,0000 |

Se incluyen las barras previas al cierre, la apertura del minuto terminal y el contacto demostrado. El extremo contrario del minuto de salida solo limita la excursión posible. Las diferencias entre cotas reflejan orden intraminuto desconocido. Desde apertura hasta evidencia de salida transcurrieron 938 minutos acumulados, mediana de nueve. Se conocieron 4 cierres en la hora de las 08, 41 en la de las 09, 24 en la de las 10 y 4 en la de las 11, entre 08:37 y 11:07. Son cortes de evidencia, sin precisión de fill intraminuto.

## Costes y riesgo

| Capa | S | R/cierre | Alcance |
|---|---:|---:|---|
| Bruta Bid | −6,9104 | −0,0947 | Modelo OHLC |
| Bid/Ask con costes calibrados, base P50 | N/D | N/D | Faltan trazas ejecutables y calibración independiente |
| Estrés P90 | N/D | N/D | Sin latencia, deslizamiento ni piso de spread acreditados por franja |
| Neto conciliado | N/D | N/D | Sin fills, vigencia contractual, tamaño, cargos y flujos conciliados |
| Sensibilidad −0,05 R/cierre | −10,5604 | −0,1447 | Hipotética sobre bruto |
| Sensibilidad −0,10 R/cierre | −14,2104 | −0,1947 | Hipotética sobre bruto |

La diferencia media Ask−Bid de aperturas M1 fue 1,6805 puntos y la de cierres del minuto de salida 1,6782. La mediana de la primera respecto al riesgo inicial fue 6,27 %. Son diferencias de barras, sin sincronización de ticks ni acreditación de precios ejecutables al contacto. BUY necesitaría Ask al entrar y Bid al salir, SELL Bid y luego Ask. Faltan además comisiones y financiación verificables. No se restó el spread a posteriori. Los dos descuentos son alternativas aritméticas preaprobadas y no se acumulan. El DD de cierres bruto conocido está bajo 10 R, pero ese límite se evalúa bajo estrés y en una trayectoria identificada. Riesgo controlado N/D.

## Incertidumbre y decisión

Bloques móviles no circulares sobre las 782 fechas, preservando posiciones de la máscara. PCG64 reiniciado en 20261203 por longitud, enteros int32 uniformes de 0 a N−L, concatenación y truncamiento a N. 49.999 réplicas por longitud, mismos índices por partición. Solo contribuyen cierres a los estimadores por operación y a la curva. La media por fecha observada añade abstenciones demostradas. Cero réplicas indefinidas en estos estimadores condicionales. El estimando de población completa sigue N/D.

| L | Límites unilaterales 95 % R/fecha principal | IC bilateral 95 % R/cierre | IC 95 % PF | IC 95 % DD R |
|---|---:|---:|---:|---:|
| 5 | −0,02541 a +0,00519 | [−0,2882, +0,0863] | [0,2498, 1,0881] | [−7,0774, 10,5595] |
| 10 | −0,02582 a +0,00405 | [−0,2933, +0,0756] | [0,2340, 1,0749] | [−6,3198, 10,7351] |

Método básico 2θ−cuantil por rango superior, colas 5/95 % para límites unilaterales y 2,5/97,5 % para intervalos bilaterales. Los extremos inferiores negativos del DD son artefactos del método básico fuera del soporte físico. Los límites superiores exceden 10 R incluso en bruto. Correlación descriptiva entre fechas principales a rezagos de 1, 5 y 10 posiciones de calendario −0,066, −0,013 y +0,064. La dependencia residual y la falta de cobertura bajo estrés persisten.

Se superan 60 cierres, 90 % de resolución y 30 bloques informativos (73, 100 % y 62 bloques disjuntos completos de cinco). Fallan cobertura global y C3, la primera mitad, la mediana completa con exposición y ambas retiradas de concentración en bruto. Las 782 fechas son inferiores a las 814–4.589 planificadas para +0,02 R/fecha, potencia 80 %, desviaciones 0,20–0,475, dependencia 1,25 y cobertura 95 %. Sin prueba formal de ventaja ni de expectativa poblacional necesariamente negativa. Los resultados observados desaconsejan avanzar.

## Reproducción y límites

- [Motor aislado](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqStructuralResumption.cs), [lector y ejecución](../../../tools/research/StructuralResumption/execute.py) y [estadística](../../../tools/research/StructuralResumption/report.py). M1 bilaterales desde 02:00, primer corte sin actividad acreditada, M5 completas, cursor canónico, contexto acotado y pivotes estrictos. Ventana de confirmación [08:30, 11:00), SL en cuarto pivote y TP en tercero. Reserva única y apertura diferida, simulador de bracket existente, fin a medianoche. Sesiones aisladas. La máscara solo interviene en reconciliación e informe.
- Índice privado `0d32328020ffd2aa9c04fdcbbc6993f6ef70b392e354b47fff64082fb3fc928b`. 428 archivos verificados, 61 bloques, 3.154.680 barras bilaterales en total. Máscara `f4db64cb449d62204fe1104d7bd1419e69e6c1a7f6a8317f3ee53f7fb37aa664`. Sin descargas. Directorio privado `C:/MoneyWay/session/nq-structural-resumption-v1-e507be86`.
- Sello previo de configuración y ejecutables `0a5ea4a1b4af7de8141e0fc740c5084d6a3381928fe668ffb64be663a70db578`. SHA-256 común de las dos trazas `b8b1f835ae824e22b4f648f66457b7ce31dc18a03def100075acbec8fe0562f0`. 7,848 y 7,831 s hasta reconciliación. Ninguna lectura parcial de economía. Se agotaron las dos pasadas autorizadas. Para revisar agregados desde la raíz usar únicamente `python -B tools/research/StructuralResumption/report.py` con las trazas privadas verificadas y NumPy 2.5.5. Se usó la rueda local verificada contra RECORD, aislada fuera de Git, sin instalación global.
- .NET 10.0.302, Python 3.13.7. Una ambigüedad de nombre Version en el lanzador se corrigió antes del sello. Compilación secuencial final sin errores ni advertencias. Regresión acotada de 98 pruebas .NET incluida la focalizada inicial, ocho pruebas de interrupciones y tres contables sintéticas Python. Los agregados se verificaron de nuevo sin reproducir precios. Reservas mínimas muestreadas durante compilación, pruebas y evaluación de 16,27 GiB de disco, 3,61 GiB de RAM y 9,11 GiB de margen de compromiso o superiores. Sin acceso a Validation o HeldOut, sin despliegue, órdenes ni cambios en motores congelados.
