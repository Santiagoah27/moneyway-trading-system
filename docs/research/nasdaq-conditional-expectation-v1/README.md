# Nasdaq Conditional Economic Expectation Discovery V1

**CoverageBlocked · 29/12/2026 · Sin promoción.** El primer entrenamiento tuvo 715/756 etiquetas válidas (94,58 %), cuatro menos de las 719 necesarias. El contrato exige ≥95 % en cada entrenamiento acumulado. Se conserva el resultado descriptivo de las cinco evaluaciones. También falla la exigencia estadística de positividad conjunta. Mantener el modelo congelado como referencia exploratoria.

[Contrato sellado](contract.md) · [Cobertura](coverage.tsv) · [Ajustes](models.tsv) · [Economía](economics.tsv) · [Calibración](calibration.tsv) · [Sensibilidad](sensitivity.tsv) · [Incertidumbre](uncertainty.tsv) · [Huellas](evidence.json)

## Disponibilidad y causalidad

Solo USATECH.IDX/USD JForex M1 Bid/Ask en Development ya expuesto. Se verificaron las cadenas de 163 pares de bloques y los calendarios de ambos archivos. Las 2.087 fechas incluyen 73 cierres y 2.014 abiertas. Tres ciclos iniciales desde diciembre de 2013 y cinco evaluaciones posteriores, cada una con todos los ciclos anteriores. Se preservan los cierres breves y las cinco sesiones previas consecutivas, incluso en la frontera de los archivos. Sin sustituciones.

El umbral por entrenamiento acumulado es una decisión metodológica de este contrato fijada antes de medir. En los tres primeros ciclos faltan 38 contextos, incluidos los cinco sin historia inicial suficiente, y tres etiquetas adicionales por extremos. Entre los 38 hay 14 con falta solo del retorno acumulado y cuatro solo de volatilidad previa. No se cambiaron dependencias ni denominadores. El segundo entrenamiento alcanza 95,63 %, los demás superan 95 %. El bloqueo del primero permanece.

En cada fecha la información se cierra a las 10:00 ET. La entrada se aproxima con el Open de 10:01, documentable al terminar la M1, y la salida con el Close del minuto final. Son 359 minutos de exposición ordinaria o 179 en cierre breve. El pronóstico anual, la estandarización y el spread de salida esperado solo dependen del entrenamiento. El margen de 2 pb decide la abstención. El saldo base descuenta únicamente el cruce observado entre lados. La sensibilidad resta una fricción adicional sin cambiar las decisiones.

## Resultados exploratorios

Medias de Full en puntos básicos (pb). Los ciclos se identifican en los TSV por el año de diciembre inicial. La cobertura económica usa abstenciones válidas y exposiciones resueltas sobre sesiones abiertas.

| Ciclo | Entrenamiento | Conocidas/abiertas | Resueltas | Bruto por exposición | Bilateral por exposición | Bilateral por sesión |
|---|---:|---:|---:|---:|---:|---:|
| 2016–17 | 715 | 249/252 | 29 | +13,772 | +11,965 | +1,394 |
| 2017–18 | 964 | 246/252 | 83 | −9,998 | −11,495 | −3,878 |
| 2018–19 | 1.209 | 249/250 | 52 | +12,086 | +10,660 | +2,226 |
| 2019–20 | 1.458 | 245/252 | 75 | +33,573 | +32,177 | +9,850 |
| 2020–21 | 1.703 | 252/252 | 138 | +5,582 | +4,666 | +2,555 |
| Total | — | 1.241/1.258 | 377 | +9,248 | +7,969 | +2,421 |

Hubo 16 contextos desconocidos y 1.242 decisiones, con 864 abstenciones (69,57 %), 229 BUY y 149 SELL. Una salida BUY censurada el 03/07/2017. Solo abstenciones demostradas aportan cero por sesión. Cobertura económica 98,65 %, resolución 99,74 %, 188 bloques informativos. 208 saldos positivos de 377. PF 1,235, suma 3.004,45 pb y drawdown máximo aditivo de cierres conocidos 1.707,55 pb. Sin tamaño de cuenta ni capitalización. Excursión adversa media 69,22 pb y máxima 448,79 pb en 373 trayectorias completas de cierres medios M1. Los extremos intraminuto y el riesgo monetario permanecen indeterminados.

| Brazo | Resueltas | Bilateral por exposición | Por sesión conocida | Incremento de Full por sesión común |
|---|---:|---:|---:|---:|
| Full | 377 | +7,969 | +2,421 | — |
| InterceptOnly | 0 | N/D | 0 | +2,421 |
| Reduced | 143 | +10,546 | +1,214 | +1,206 |
| AlwaysBuy | 1.240 | +0,276 | +0,276 | +2,147 |
| Mix | 377 | +2,036 | +0,619 | +1,802 |

El intercepto nunca superó el coste previsto más el margen. Reduced usa solo gap, retorno y volatilidad de apertura. Su mayor media por exposición viene con menor frecuencia y menor media por sesión. El incremento por sesión se recalcula sobre 1.241 fechas comunes, salvo 1.240 frente a AlwaysBuy. Mix pondera los dos lados por proporción BUY de resueltas del ciclo en las fechas seleccionadas por Full. Es retrospectivo, solo controla dirección, y su peso nunca alimenta la predicción.

## Estabilidad e interpretación

- Cruce medio observado 1,278 pb frente a 1,967 previstos en resueltas. Con +1/+2 pb adicionales quedan +6,969/+5,969 por exposición y +2,117/+1,813 por sesión. Las aproximaciones M1 no acreditan sincronía, fills, deslizamiento, tarifas ni transferencia al US100 de OANDA.
- Primera y segunda mitad de 30 meses +0,093/+4,722 pb por sesión. Por archivo evaluado −1,226/+4,841. El ciclo 2019–20 aporta 2.413,28 de los 3.004,45 pb (80,3 %). Sin ese ciclo quedan +0,594 por sesión. Todas las retiradas de ciclo conservan saldo positivo. Son exclusiones contables con predicciones fijas.
- Sin mejor exposición (20/03/2020) quedan +1,977 por sesión y sin mejor mes (abril 2020) +1,570. Los cinco mejores aportan 12,06 % de las ganancias. Mediana mensual +37,74 pb en 54 meses completos con exposición.
- Los coeficientes son pb de pronóstico bruto por una desviación de entrenamiento manteniendo constantes las otras variables. El retorno regular previo tiene signo negativo en cinco ajustes (−2,68 a −5,21), compatible con reversión parcial. El gap es positivo (+0,76 a +3,85). Las otras cuatro variables cambian de signo, tres en el último ajuste. El solapamiento del entrenamiento expansivo limita el valor de la coincidencia de signos. No se identifica causalidad ni se autoriza eliminar variables.
- En 1.240 etiquetas evaluables, correlación pronóstico/retorno 0,087. Error cuadrático medio 8.290,73 pb² frente a 8.346,20 de InterceptOnly y 8.338,20 de Reduced. En 377 exposiciones, ventaja prevista +5,321 pb frente a +7,969 observados y correlación 0,119. En 2017–18 se esperaban +5,196 y se obtuvieron −11,495. Calibración débil.

## Incertidumbre del ajuste

Límites unilaterales básicos separados al 95 % en pb por sesión. Cada longitud usa 4.999 réplicas sin indefinidas. Se reestimaron medias, escalas, pendientes, costes, decisiones y comparadores mediante pesos de bloques dentro de cada ciclo. La composición cronológica de cada entrenamiento quedó fija.

| Contraste | 5 fechas | 10 fechas |
|---|---:|---:|
| Full | −1,139 a +7,158 | −0,719 a +7,245 |
| Full con +2 pb | −1,448 a +6,807 | −1,016 a +6,855 |
| Frente a InterceptOnly | −1,418 a +7,067 | −0,950 a +7,143 |
| Frente a Reduced | −3,745 a +4,518 | −3,118 a +4,712 |
| Frente a AlwaysBuy | −2,577 a +8,189 | −1,777 a +7,991 |
| Frente a Mix | −2,582 a +5,003 | −1,897 a +5,097 |

Todos incluyen cero. InterceptOnly puede actuar al cambiar la media en el remuestreo. La precisión orientativa a 80 % para Full es de 5,98–6,35 pb por sesión, superior a la media observada. No hay potencia conjunta garantizada. Se conservan los retardos originales y los regímenes observados. La discontinuidad del umbral, los faltantes y la exposición histórica limitan la inferencia. Ningún periodo es confirmación independiente.

## Trazabilidad

[Laboratorio](../../../tools/research/nasdaq_conditional_expectation.py) · [Pruebas](../../../tests/tools/test_nasdaq_conditional_expectation.py). Contrato LF SHA-256 `4483b5ba985ff1d5be8e50d04e31455b635ff8617af1a86137229aba6a09b32c`. Una prueba sintética detectó un error de dimensiones corregido antes de medir. El primer arranque falló al resolver ARCHIVES antes de abrir precios. Se preservó el intento y se corrigió la referencia sin modificar el contrato. Se comprobó el arranque con datos simulados. Pasaron 13 pruebas propias y 43 relacionadas, incluidas invariancia futura, abstención y equivalencia de ajustes por lotes.

Presupuesto agotado. Una medición y su reproducción, 43,327 s hasta verificar la segunda, 659 controles. Mínimos de disco/RAM/margen 18,597/4,473/9,897 GiB, menos de 2 MiB de evidencia. NumPy 2.5.5 local, un hilo, USD 0. Se conservaron los registros privados en %LOCALAPPDATA%/MoneyWay-Ridge-4c7fbb48/batch, con la fecha de ciclo como clave de models.tsv. El intento previo está en el directorio padre. Sin publicar datos diarios. Comprobar sin reevaluar los hashes LF de las seis tablas y ambos pass*.tsv contra evidence.json, y ambos pass*.json contra el sello de evidence.json `c02461f3a889ef907f6474db6d5210befd482b029ee4989ed15abe49729d76ab`. Se verificaron además los pronósticos, costes y totales con el registro derivado.
