# Nasdaq Full Session Discovery V1

**Decisión única. Rechazar EXP-NQ-OPENING-TO-CLOSING-MOMENTUM-V1 y cerrar el experimento.** La media de +0,732 pb antes del spread baja a −0,479 pb al cruzar Bid/Ask. La mejora frente a una exposición independiente de igual mezcla es de +0,643 pb, pero el intervalo incluye cero y el signo cambia entre ciclos. No se justifica una propuesta de protección o gestión.

28/12/2026 · Desarrollo exploratorio · USATECH.IDX/USD · Base `d51c3bf87204c6e4140d68d4bad8fd45b9436b8a`. Santiago autorizó esta extensión experimental a la sesión regular completa. Estado `candidate`, sin atribución al mentor. Se mantienen ventanas operativas, elegibilidad formal anterior y poblaciones protegidas. No implica autorización de Integrated V6, Demo 1.1 ni operación alguna.

[Contrato previo](protocol.md) · [Cobertura](coverage.tsv) · [Inventario por fecha](availability.tsv) · [Economía y controles](periods.tsv) · [Dirección y excursiones](directions.tsv) · [Sensibilidad](sensitivity.tsv) · [Incertidumbre](uncertainty.tsv) · [Huellas](evidence.json)

## Medición

Adaptación de [Gao, Han, Li y Zhou (2018)](https://www.sciencedirect.com/science/article/pii/S0304405X18301351) a un CFD de Nasdaq. Se fijó el signo del cambio entre el cierre Bid regular de la fecha de negociación anterior y el cierre Bid del minuto de 09:59 ET. Se conserva la dirección hasta los últimos treinta minutos. La entrada es el primer precio del minuto programado, acreditado al finalizar ese minuto, y la salida el último del minuto de cierre. La decisión antecede a ambas cotizaciones. No hay exposición nocturna.

| Tipo | Fechas | Apertura Bogotá | Señal conocida | Entrada modelada | Cierre |
|---|---:|---|---|---|---|
| Ordinaria EDT | 497 | 08:30 | 09:00 | 14:30 | 15:00 |
| Ordinaria EST | 250 | 09:30 | 10:00 | 15:30 | 16:00 |
| Abreviada EDT | 1 | 08:30 | 09:00 | 11:30 | 12:00 |
| Abreviada EST | 6 | 09:30 | 10:00 | 12:30 | 13:00 |

Se reutilizó el [calendario estadounidense](../nasdaq-strategic-recovery-batch-v1/protocol.md) con horario de verano, festivos y cierres anticipados. Se verificaron las 3.016 conversiones con Eastern Standard Time y SA Pacific Standard Time de Windows. El cierre previo usa el horario de su propia fecha. Los siete cierres abreviados entraron en el total por decisión previa.

## Disponibilidad

| Ciclo diciembre–noviembre | Fechas | Sin sesión | Cierre previo disponible | Primeros 30 min completos | Últimos 30 min completos | Cierre actual disponible | Señales resueltas |
|---|---:|---:|---:|---:|---:|---:|---:|
| C2 2018–19 | 260 | 10 | 249 | 249 | 250 | 250 | 249 |
| C3 2019–20 | 261 | 9 | 252 | 249 | 252 | 252 | 252 |
| C4 2020–21 | 261 | 9 | 252 | 252 | 252 | 252 | 252 |
| Total | 782 | 28 | 753 | 750 | 754 | 754 | 753 |

Las 754 sesiones tienen pares M1 en el cierre de la primera media hora, el comienzo de la última y el cierre actual. Falta la referencia previa del 03/12/2018, fuera del alcance del archivo. Esa fecha aporta mercado incondicional sin aportar señal. Las 753 observaciones restantes produjeron 753 señales y aperturas resueltas, cero signos neutros y cero censuras. No hay bloqueo material de cobertura para este contrato.

De 754 sesiones, 743 tienen continuidad completa bajo la máscara de actividad y suspensiones. Hay huecos interiores en los primeros 30 minutos del 25/01/2019 y del 9, 12 y 16 de marzo de 2020. El retorno entre extremos seguía siendo observable en las cuatro. Las incidencias intermedias no exigen una trayectoria que el cálculo de señal no utiliza. La [suspensión del 18/03/2020](https://www.nyse.com/publicdocs/nyse/markets/nyse/Report_of_the_Market-Wide_Circuit_Breaker_Working_Group.pdf) queda entre ambas ventanas. Se conservaron los 22 días de marzo, sin interpolar ni deducir que una interrupción del contado fuera idéntica a la del CFD.

## Resultado por recorrido

Un punto básico (pb) es 0,01 %. El bruto utiliza Bid en ambos extremos. El modelo BUY cruza el Ask inicial y vende al Bid final. SELL vende al Bid inicial y recompra al Ask final. Los dos modelos comparten denominador Bid inicial. PF es el cociente de ganancias y pérdidas absolutas. Suma sin capitalización y drawdown desde el máximo de la suma de cierres, con origen cero.

| Modelo | Positivos / negativos | Acierto | Media pb | Suma pb | PF | Drawdown pb |
|---|---:|---:|---:|---:|---:|---:|
| Bruto | 378 / 375 | 50,20 % | +0,732 | +551,31 | 1,0585 | 1.524,88 |
| Bid/Ask | 363 / 390 | 48,21 % | −0,479 | −360,43 | 0,9635 | 1.929,15 |

| Dirección | N | Acierto Bid/Ask | Bruto pb | Spread pb | Bid/Ask pb | MFE / MAE medias pb |
|---|---:|---:|---:|---:|---:|---:|
| BUY | 444 | 49,10 % | +1,012 | 1,182 | −0,170 | 21,78 / 21,26 |
| SELL | 309 | 46,93 % | +0,330 | 1,252 | −0,922 | 25,95 / 25,52 |
| Ambas | 753 | 48,21 % | +0,732 | 1,211 | −0,479 | 23,49 / 23,01 |

Las excursiones son extremos Bid observados desde la entrada, sin atribuirles orden intraminuto ni captura. Los precios históricos son cotizaciones de un CFD en la ventana de contado. La aproximación de ejecución M1 no acredita simultaneidad de ticks, acceso al cierre de subasta, liquidez, latencia ni fills. El spread modelado no incorpora comisiones o deslizamiento. No se definen SL, TP, tamaño ni riesgo inicial. El drawdown no representa riesgo de cuenta.

## Valor incremental

Sobre las 754 últimas medias horas, el mercado Bid sin orientar promedió +0,478 pb y las exposiciones incondicionales con spread dieron −0,703 pb BUY y −1,716 pb SELL. La comparación emparejada usa las 753 fechas con señal.

| Referencia con spread | Media pb | Mejora de la señal pb |
|---|---:|---:|
| Siempre BUY | −0,719 | +0,240 |
| Siempre SELL | −1,700 | +1,222 |
| Mezcla independiente 444/753 BUY y 309/753 SELL | −1,122 | +0,643 |

La mezcla pondera los dos retornos medios incondicionales sin elegir el lado por fecha. Sus pesos son descriptivos. La ventaja relativa estimada es insuficiente para compensar el spread. En directions.tsv el incremento principal es el de Both. Al separar un solo lado, la mezcla dentro de ese subconjunto se reduce por construcción a ese lado y su diferencia es cero.

## Estabilidad y concentración

| Periodo | Resueltos | Media Bid/Ask pb | Incremento sobre mezcla pb | PF |
|---|---:|---:|---:|---:|
| C2 | 249 | −1,363 | −0,127 | 0,854 |
| C3 | 252 | +4,675 | +5,704 | 1,252 |
| C4 | 252 | −4,759 | −3,512 | 0,581 |
| Ordinarias EDT | 497 | +0,004 | +1,296 | 1,000 |
| Ordinarias EST | 249 | −2,163 | −1,467 | 0,828 |
| Abreviadas | 7 | +25,155 | +24,200 | 39,546 |

Solo 12/36 meses y 1/6 semestres fueron positivos tras spread. Las medias semestrales, de diciembre a mayo y de junio a noviembre, fueron −0,740 y −1,961 pb en C2, +13,590 y −3,960 en C3, −3,307 y −6,166 en C4. Marzo de 2020 aportó +1.593,57 pb frente a +1.178,22 pb en todo C3. Las siete jornadas abreviadas sumaron +176,08 pb, con seis positivas. Las 746 ordinarias resolubles sumaron −536,51 pb. El pequeño conjunto abreviado y las diferencias estacionales no autorizan seleccionar un subgrupo.

| Sensibilidad aplicada por separado | N | Media pb | PF |
|---|---:|---:|---:|
| Coste hipotético adicional de 1 pb | 753 | −1,479 | 0,892 |
| Coste hipotético adicional de 2 pb | 753 | −2,479 | 0,825 |
| Sin 13/03/2020 | 752 | −1,160 | 0,912 |
| Sin 13, 16 y 25/03/2020 | 750 | −2,066 | 0,843 |

Los costes adicionales son diagnósticos sin calibración. Los dos recortes no cambian el universo original. En las 49.999 réplicas por tamaño, se usaron los mismos bloques móviles para el contrato y los controles, manteniendo el calendario y recalculando la mezcla.

| Intervalo percentil 95 % en pb | Bloques de 5 | Bloques de 10 |
|---|---|---|
| Media Bid/Ask | [−3,934, +3,582] | [−3,553, +3,357] |
| Incremento sobre mezcla | [−2,775, +4,649] | [−2,306, +4,317] |
| Incremento sobre BUY | [−3,812, +4,616] | [−2,938, +3,859] |

El efecto incremental es incierto. La hipótesis incumple los requisitos de costes, estabilidad y robustez. No se inicia otra variante ni se reserva una evaluación independiente.

## Auditoría y reproducción

Contrato congelado antes de los resultados, SHA-256 LF `2a9b30aaf4c68d1c1ea062208ce41e9f254f137a01f92132b5b369c9539030ad`. Verificador original sobre 428 archivos, 61 pares y 3.154.680 barras M1. Dos ejecuciones completas reprodujeron el SHA-256 LF de evidence.json `99ba2b0e13c6a28f197e314064ec22c99a7d963b61a68be163d067142e4728f7`. Verificación decimal separada de 46.748 barras M1 de referencia y recorrido, incluidas las 753 direcciones, ambos retornos, spread y excursiones. Se reconciliaron las 364 filas de periodos. La matriz por fecha queda fuera de Git en `C:\MoneyWay\session\nq-full-session-v1-d51c3bf8\private.tsv`.

[Evaluador](../../../tools/research/nasdaq_full_session.py) · [Pruebas sintéticas](../../../tests/tools/test_nasdaq_full_session.py). En la estación con NumPy 2.5.5 ya disponible, desde la raíz:

```powershell
$env:OPENBLAS_NUM_THREADS="1"
python -B -m unittest discover -s tests/tools -p test_nasdaq_full_session.py
python -B tools/research/nasdaq_full_session.py
```
