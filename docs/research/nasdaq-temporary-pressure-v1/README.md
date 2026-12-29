# Nasdaq Intraday Temporary Price Pressure & Economic Recovery V1

**29/12/2026 · EconomicOrStabilityVeto · Archivar esta especificación.** El movimiento contrario medio de +1,515 puntos básicos (pb) desde la entrada queda por debajo del cruce modelado de 2,162 pb. El saldo bilateral es −0,647 pb por episodio resuelto y −0,291 pb por sesión conocida. Hay cobertura suficiente. Los cuatro contrastes dejan incertidumbre sobre el signo. El caso para desarrollar una estrategia falla por economía y estabilidad.

[Contrato previo](contract.md) · [Cobertura y economía](periods.tsv) · [Comparadores](comparisons.tsv) · [Robustez](sensitivity.tsv) · [Incertidumbre](uncertainty.tsv) · [Sellos](evidence.json)

## Qué permitió observar el archivo

MoneyWay, EXP-NQ-TEMPORARY-PRESSURE-V1, Development expuesto de JForex USATECH.IDX/USD. Un solo episodio posible por sesión regular, sin selección por desenlace. En el primer bloque de 15 minutos con desplazamiento medio al cuadrado mayor que la suma de cuadrados de sus incrementos, se distingue spread final superior a la mediana de las marcas previas (Wide) de Ordinary. «Medio» designa (Bid + Ask)/2. La medida detecta alineación, no identifica un shock raro. La diferencia de spread promedió +0,159 puntos del CFD en los Wide resueltos. La clase existe antes de medir la recuperación. No observamos presión institucional ni podemos separar las políticas del proveedor de la liquidez del subyacente.

- 2.087 fechas conservadas. 73 cierres, 2.014 abiertas incluidas 18 abreviadas. Antes de calcular desenlaces se identificaron 896 Wide (44,49 % de abiertas), 1.094 Ordinary y 2 sin episodio. En 22 faltó información para identificar el primero. Las 1.096 abstenciones conocidas aportan cero al primario por sesión.
- Tras esperar un minuto, exposición contraria durante 30 minutos. Se observaron 896 entradas aproximadas y 895 salidas. La salida del 31/07/2014 queda censurada. Resolución 99,89 %. Cobertura económica 1.991/2.014 (98,86 %), 382 bloques disjuntos informativos, 373 con controles emparejados. Sin imputar las 23 incógnitas. Las dependencias son distintas de [Closing Pressure](../nasdaq-closing-pressure-v1/README.md), cuyo bloqueo permanece.
- Entre extremos de decisión y salida la recuperación firmada media fue +1,161 pb, media de fracciones individuales +0,37 % del desplazamiento. Entre las 891 trayectorias completas, 188 (21,10 %) volvieron al origen o lo cruzaron en cierre M1. Mediana de 17 minutos desde la decisión solo entre las que lo alcanzaron, una durante la espera. Cuatro resoluciones con trayectoria incompleta conservan sus extremos. MFE/MAE medias desde entrada 18,797/17,815 pb sobre cierres medios. Ni las excursiones ni el contacto constituyen una salida capturable.
- Bruto por sesión +0,681 pb. Por episodio, Bid a Bid +1,502 y Ask a Ask +1,527 pb, consistentes con el bruto entre medios. El signo observado no requiere alternar caras. Queda sin identificar el efecto de desincronización intraminuto o de cambios en las cotizaciones del CFD. No se acredita neto ejecutable ni transferencia a OANDA.

## Comparación sobre exposiciones equivalentes

| Medición en pb por episodio | n | Wide | Control | Diferencia |
|---|---:|---:|---:|---:|
| Bilateral frente a incondicional, mismo archivo, minuto y lado | 895 | −0,647 | −2,198 | +1,551 |
| Bilateral frente a Ordinary interpolado | 842 | −0,713 | −1,914 | +1,201 |
| Entre medios frente a Ordinary interpolado | 842 | +1,464 | +0,091 | +1,373 |

El control por desplazamiento usa el mismo signo, minuto y archivo, interpolando por magnitud en pb. 53 episodios carecen de soporte común y permanecen en el saldo absoluto. Se usaron 724 fechas Ordinary con peso positivo, máximo acumulado de 6,12. El control puede reutilizar fechas y comparar años distintos dentro de un archivo. Los desgloses atribuyen cada contraste al periodo del episodio Wide. Solo la comparación es retrospectiva. No se opera el control ni se infiere causalidad de la diferencia. La diferencia bilateral frente a Ordinary cambia de −0,591 pb en 2013–18 a +4,230 en 2018–21.

## Economía y estabilidad

| Ciclo diciembre–noviembre | Conocidas/abiertas | Resueltas | Bruto pb | Cruce pb | Bilateral pb |
|---|---:|---:|---:|---:|---:|
| 2013–14 | 243/251 | 115 | +2,661 | 4,677 | −2,016 |
| 2014–15 | 245/252 | 139 | +3,287 | 2,820 | +0,466 |
| 2015–16 | 252/253 | 134 | −1,241 | 2,310 | −3,551 |
| 2016–17 | 252/252 | 86 | +2,463 | 1,845 | +0,618 |
| 2017–18 | 249/252 | 84 | −0,571 | 1,545 | −2,116 |
| 2018–19 | 249/250 | 91 | −1,961 | 1,383 | −3,343 |
| 2019–20 | 249/252 | 119 | +6,512 | 1,360 | +5,153 |
| 2020–21 | 252/252 | 127 | −0,011 | 0,939 | −0,950 |

Las medias corresponden a episodios resueltos. Tres de ocho ciclos positivos. Por archivo −1,375 y +0,559 pb. Por mitades cronológicas −1,244 y +0,025 pb. En la segunda mitad el bruto bajó de +1,706 a +1,300 pb y el cruce de 2,950 a 1,275. La mejora del saldo entre mitades coincide con una fricción menor pese a menor recuperación bruta.

425 positivos y 470 negativos, PF 0,942, suma −579,177 pb y drawdown máximo aditivo de cierres conocidos de 1.456,466 pb. Sin capitalización ni riesgo de cuenta. Los cinco mayores positivos concentran 9,57 % de ganancias. Sin el mejor episodio la media bilateral baja a −1,115 pb, sin el mejor mes (marzo de 2020) a −1,157 y sin el peor episodio permanece en −0,436. Las ocho exclusiones individuales de ciclo dejan saldo negativo. El coste medio total de equilibrio sería 1,515 pb. Con +1 o +2 pb adicionales hipotéticos por recorrido, −1,647 o −2,647 pb. Se desconocen comisiones, latencia, deslizamiento y fills. Ningún doble descuento de spread.

## Incertidumbre y límites

Límites básicos unilaterales separados al 95 % en pb. 9.999 réplicas por longitud, sin indefinidas. El remuestreo por archivo conserva todas las fechas nominales como base y recalcula ambos controles. La interpolación por vecinos con reutilización puede ser sensible a cambios de soporte y empates en el remuestreo. Límites exploratorios sin garantía de cobertura exacta.

| Contraste | Bloques de 5 | Bloques de 10 |
|---|---:|---:|
| Bilateral por sesión conocida | −1,116 a +0,475 | −1,112 a +0,482 |
| Incremento frente a incondicional por exposición | −0,319 a +3,289 | −0,324 a +3,311 |
| Incremento bilateral por pareja | −1,913 a +4,090 | −1,817 a +4,020 |
| Incremento entre medios por pareja | −1,711 a +4,273 | −1,623 a +4,213 |

El incremento bilateral emparejado es inferior al efecto detectable orientativo a 80 % de potencia (4,45–4,51 pb). La incertidumbre impide declarar ausencia universal del efecto. El veto observado basta para archivar sin seleccionar periodos, subgrupos u horizontes. Sin acceso a poblaciones protegidas. Ambos archivos son Development repetidamente expuesto.

## Integridad

[Evaluador](../../../tools/research/nasdaq_temporary_pressure.py) · [Pruebas](../../../tests/tools/test_nasdaq_temporary_pressure.py). El lector común permite indicar los minutos necesarios y conserva su selección predeterminada. El original de Closing Pressure queda identificado en 2c8a4d0a. Contrato LF SHA-256 `3e7ffc818953f60c5d85ba74e7887287a3ff9946589e8b786bb4a527acd054bd`. Dos pasadas en total, verificación de 163 pares sellados en cada una, calendarios y cadena de custodia, NumPy local 2.5.5, un hilo. 34,565 s hasta la segunda verificación, 659 controles, mínimos disco/RAM/margen 18,586/4,507/9,831 GiB. Menos de 2 MiB de resultados y registros. USD 0.

Presupuesto de pasadas agotado. Para verificar sin reevaluar, cotejar SHA-256 LF de evidence.json con ambos pass*.json en %LOCALAPPDATA%/MoneyWay-TemporaryPressure-2c8a4d0a. Sello común `893c5225df44e0624d8b696e72ca333f5f09d537edf647772390a61fa4c33701`. Comprobar private contra ambos pass*.tsv y tables contra los cuatro TSV publicados. La congelación exclusiva impide repetir desde el mismo directorio. Se cotejaron por separado las identidades bilaterales, interpolación y aritmética de los agregados sobre el registro derivado. 43 pruebas focalizadas superadas. Sin publicación de precios ni de registros diarios.
