# Nasdaq Profitability Research 02 — tiempo entre ancla y confirmación M5

**Resultado descriptivo inconcluso para rentabilidad.** En agosto, V3 habilitó siete realineamientos en ocho sesiones que V2 bloqueó por requerir reemplazar el ancla. Cuatro quedaron sin bracket elegible. Las tres entradas incrementales dieron un TP, un SL y una posición incompleta. El intervalo ancla→M5 mostró una mediana mayor entre las extensiones con entrada que entre las confirmadas sin entrada, como en julio y octubre. Los rangos se solapan y las dos salidas resueltas de agosto no establecen una relación con R.

Se ejecutó el protocolo congelado `MW-NQ-ANCHOR-M5-TIMING-DEV-202608-V1`, SHA-256 `9db882bce0bf6d61dee433297689c124b3260d47ae0480326ae288109ad14cb3`. Base ejecutada `06e7ddcb999dcd3d32b9c89ae7c46214872a1234`. Paquete agosto `f74feac2cc7e02c0d5cfd627c77dde7dab99cfc3ad54894d40e3f104d09f59c1`. Se conserva la disponibilidad nominal al cierre, la ventana de entrada [08:30,11:30) Bogotá, entrada T+1, y seguimiento del resultado sólo con M1 continuo. Las hipótesis no son muestras independientes. [Protocolo](nasdaq-anchor-confirmation-timing-v1.md) · [Baseline](nasdaq-profitability-baseline-v1.md)

## Gate y reproducción integral

El sello de caracterización registra `elapsed`, sin errores, y sus tres hashes coinciden. SHA-256 del sello `a3226c19e4280e33c5a1d89c91c983e18ce5aa8f7ff871e138beb5f46e8d8253`. No se detectó adquisición de caracterización activa. Se usaron directorios externos aislados y copias de los arneses de octubre.

| Artefacto regenerado | SHA-256, idéntico al archivado |
|---|---|
| Julio V2/V3 | `2fa2e64d9635d8e0c796fe32063ceefe5d4dbe9568bf8207821ae703f310a004` |
| Octubre V2 | `68fec9d4a79de7f427d6d5cc14e450feff8af47d8aecd3e4971bfabf95e0070d` |
| Octubre V3 | `eeb0efe3824414bef9266889fb7951170afe8f9178e45663d80e48dd8fac3dc7` |
| Octubre V3 seguimiento | `2495a6777bd31bd1e60efc40e6e99385a59b7b3a3d2dce78178f3248ce371f0b` |
| Diagnóstico emparejado original, reconstruido por el extractor archivado | `d112b53a1310feab4849f791efd9436861fb87ade269b0d3f72a76d30ef87263` |

Se repitió la comprobación directa de anclas y primeros contactos de octubre. En las 43 sesiones a UTC+3, V2/V3 reproducen 41/41 tomas, 2/13 M5, 2/11 M1, 2/6 entradas y 1/5 resueltas tras seguimiento. Julio 3 permanece incompleta en ambos. R bruto V2/V3 +0,4726/−3,5274, expectativa +0,4726/−0,7055 y drawdown cerrado 0/3,5274 R. Octubre 12 y 29 siguen incompletas a las 11:30 y resuelven SL durante el seguimiento.

## Agosto, 21 sesiones pareadas

Los ocho archivos originales y manifiestos concuerdan con sus pins. Las filas H4/H1/M5/M1 fueron 144/552/6.624/33.120. En UTC+3 los 21 prefijos tienen todos los slots H1/M5/M1 exigidos. La agregación exacta M1→M5 coincide donde están todos los componentes, incluido todo el intervalo M5 exigido. H4 se registra aparte y no determina elegibilidad. UTC y UTC+2 se abstienen por inventario H1 en las 21 fechas de cada brazo, con 31 y 21 slots ausentes respectivamente. No se infirió cierre de cotización a partir de esos huecos.

| UTC+3 | V2 | V3 |
|---|---:|---:|
| Tomas / M5 / M1 | 20 / 0 / 0 | 20 / 7 / 7 |
| Brackets elegibles / reservas / entradas | 0 / 0 / 0 | 3 / 3 / 3 |
| Abstenciones antes de entrada | 21 | 18 |
| TP / SL / incompletas / ambiguas, al corte y tras seguimiento | 0 / 0 / 0 / 0 | 1 / 1 / 1 / 0 |
| R bruto / expectativa por resuelta / drawdown cerrado | NotAvailable | −0,7173 / −0,3587 / 1,0000 |
| Acierto / Profit Factor bruto | NotAvailable | 1/2 / 0,2827 |
| Frecuencia sobre sesiones | 0/21 | 3/21 |
| Costos / R neto | NotAvailable | NotAvailable |

Bloqueos previos a entrada en V2: 8 reemplazos sin definición, 5 objetivos ya alcanzados, 4 órdenes toma/trigger sin resolver, 3 primeros triggers ambiguos y 1 primera toma opuesta. En V3: 5 objetivos ya alcanzados, 4 órdenes toma/trigger sin resolver, 4 primeros triggers ambiguos, 4 pivotes de protección atravesados sin reemplazo elegible y 1 primera toma opuesta. Las ocho extensiones contienen las 43 revisiones aceptadas. No hubo revisiones fuera de esa cohorte, ni entradas compartidas o exclusivas de V2. El 7 de agosto pertenece a las extensiones, revisó una vez y se abstuvo por primer trigger ambiguo, sin intervalo M5.

### Intervalos continuos y resultados individuales

El vínculo entre ancla final y confirmación se verificó en 7/7 confirmaciones de V3 mediante identidad de observación y transición aceptada. V2 no registró confirmaciones y no existe diferencia pareada de intervalos en agosto. La cohorte V3 incluye una extensión sin M5 y conserva los cuatro realineamientos sin bracket. No hubo M5 sin M1 ni bracket elegible sin entrada.

| Ago. | Revisiones | Toma→ancla | Ancla→M5 | M5→M1 | Toma→apertura | Resultado |
|---|---:|---:|---:|---:|---:|---|
| 4 | 16 | 115 | 5 | 19 | — | Sin bracket |
| 13 | 12 | 65 | 5 | 6 | — | Sin bracket |
| 25 | 1 | 15 | 10 | 15 | 41 | TP |
| 5 | 3 | 15 | 15 | 12 | — | Sin bracket |
| 26 | 3 | 25 | 15 | 7 | — | Sin bracket |
| 31 | 3 | 20 | 15 | 10 | 46 | SL |
| 24 | 4 | 20 | 30 | 4 | 55 | Incompleta |

Intervalos en minutos. En las tres entradas transcurrió 1 minuto de M1 a apertura. La mediana M5→M1 fue 10 min (4–19). El diagnóstico conserva los eventos, disponibilidad nominal, cortes verificables, slots faltantes y nulos cuando no hay evidencia. Las horas siguientes son Bogotá y la salida indica cierre de la vela de evidencia.

| Ago. | Entrada modelada / SL / TP | Salida o límite | R bruto | MFE / MAE en puntos |
|---|---|---|---:|---|
| 24 | BUY 09:30 a 28.945,5 / 28.886,8 / 29.216,5 | Incompleta al primer hueco M1, 16:00, tras 390 min continuos | — | 227,5 / 10,2 |
| 25 | SELL 09:16 a 29.198,9 / 29.353,5 / 29.155,2 | TP 09:24, contacto [7;8] min | +0,2827 | [43,7;46,3] / 12,9 |
| 31 | BUY 09:56 a 29.364,3 / 29.335,9 / 29.486,5 | SL 11:02, contacto [65;66] min | −1,0000 | 31,9 / [28,4;33,8] |

La MFE en R por fecha es 3,8756; [0,2827;0,2995]; 1,1232. La MAE en R es 0,1738; 0,0834; [1,0000;1,1901]. El contacto acreditado aporta el límite inferior, y el rango de la vela terminal el superior. La posición incompleta queda fuera de R, expectativa y drawdown.

### Contraste predeclarado de extensiones V3

Cada celda muestra n y mínimo/mediana/máximo de ancla→M5, en minutos. «Sin entrada» incluye sólo intervalos verificados, con el denominador completo visible.

| Cohorte | Confirmadas con intervalo / extensiones | Entraron | No entraron |
|---|---|---|---|
| Julio | 6/11 · 5/5/20 | 1/1 · 20/20/20 | 5/10 · 5/5/10 |
| Octubre | 5/6 · 10/20/75 | 3/3 · 20/25/75 | 2/3 · 10/15/20 |
| Agosto | 7/8 · 5/15/30 | 3/3 · 10/15/30 | 4/5 · 5/10/15 |

Hay **apoyo descriptivo** a una asociación con progresión hasta entrada. Octubre tiene contacto en 20 min entre rangos, y agosto se solapa entre 10 y 15 min. En agosto, una entrada a 10 min ganó y las cuatro confirmaciones sin entrada quedaron entre 5 y 15 min. El rango de pérdidas incrementales del baseline fue 20–75 min, mientras la pérdida de agosto ocurrió a 15 min. Eso contradice una explicación que restrinja las pérdidas a intervalos largos del baseline. Para rentabilidad, el contraste direccional de medianas es **inconcluso**, porque baseline no tiene TP en extensiones y agosto sólo aporta un TP y un SL resueltos (2/2 con intervalo verificable). La mayor excursión favorable de agosto fue la incompleta de 30 min. No se deriva umbral ni ventaja de V2 o V3.

### Censo descriptivo comparable, 64 fechas Development

| UTC+3 nominal | V2 | V3 |
|---|---:|---:|
| Tomas / M5 / M1 | 61 / 2 / 2 | 61 / 20 / 18 |
| Brackets / entradas / abstenciones previas | 2 / 2 / 62 | 9 / 9 / 55 |
| TP / SL / incompletas tras seguimiento | 1 / 0 / 1 | 2 / 5 / 2 |
| R bruto / expectativa / drawdown de cierres resueltos | +0,4726 / +0,4726 / 0 | −4,2447 / −0,6064 / 4,2447 |
| Frecuencia de entrada | 2/64 | 9/64 |

V3 suma siete salidas resueltas frente a una de V2. Las muestras son pequeñas, los datos ya estuvieron expuestos a investigación y las salidas dependen de elegibilidad y cobertura observable. R bruto OHLC no acredita disponibilidad real, precio ejecutable, resultado neto ni admisión canónica.

**Siguiente investigación única.** Predeclarar un diagnóstico emparejado de las **violaciones del pivote de protección observables al corte de evaluación del bracket tras la realineación**. Conservar las cuatro abstenciones de agosto y su complemento, verificar vela, orden causal, linaje y motivo, y cotejar con las extensiones de julio/octubre sin cambiar ActiveStop ni Lifecycle. El cuello de botella observado después de M1 justifica esta investigación antes de proponer reglas de tiempo.

## Reproducción

Ejecutar los comandos congelados del protocolo y, con la salida de agosto, ejecutar `python -B tools/research/extract_nasdaq_anchor_timing.py <packet> <worker-report> <worker-dll> <new-output> --commit <evaluated-commit>`. El extractor comprueba el censo, la continuidad hasta el primer hueco, la identidad del ancla activa, la apertura M1 y los límites terminales.

- Worker utilizado, SHA-256 `cda4414b65a843798179949cfa2bf464401afa5bde6702c455845e54b682db65`.
- Informe Worker de agosto, SHA-256 `22bf6c46f5cca71178768b1de1308d43fdf311dfeca2a288432d2734cfd2b794`.
- Diagnóstico de agosto, SHA-256 `e5fda45528615e734c20cbe1f3c61f29bc80fd372e48478d4e1d98492c96a353`. Dos extracciones idénticas.
- Directorio externo de esta ejecución `moneyway-profitability-02-e3c80bda582d448798afaa6b97b8a07b` en el temporal local.

P-VAL-01 quedó fuera de acceso y no se modificaron estrategias. La reproducción es del mismo agente. La validación independiente queda pendiente.
