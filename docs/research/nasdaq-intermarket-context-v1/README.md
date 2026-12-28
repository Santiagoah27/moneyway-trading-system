# Nasdaq y S&P 500 · Context Discovery V1

28 de diciembre de 2026 · `candidate` · Development y P1 expuestas · ejecución exclusivamente histórica.

**Contexto sin mejora económica demostrada. Cerrar esta línea sin incorporar el S&P a MoneyWay.** El S&P contiene variación distinta al Nasdaq, pero su utilidad incremental cambia de signo entre brazos. No hay fundamento para una siguiente hipótesis independiente, filtro o veto.

## Qué se pudo observar

En la ventana principal, al reservar las 67 aperturas distintas de P1, hay 65 contextos utilizables. En 54 coinciden los signos y en 11 difieren. En Development se distinguen solo nueve aperturas y una discordancia. La sesión del 12/08/2026 es la única con S&P alineado en las aperturas de Development de los tres brazos. Los brazos comparten fechas, entradas y desenlaces.

| Población y ventana | Fechas en población | Reservas observables / fechas con reserva | Aperturas observables / fechas con apertura |
|---|---:|---:|---:|
| Development 11:00 | 75 | 13/13 | 9/9 |
| Development 11:30 | 75 | 13/13 | 9/9 |
| P1 11:00 | 583 | 81/84 | 65/67 |
| P1 11:30 | 583 | 85/88 | 68/70 |

Se preservan 101 parejas de series íntegras por timestamp, 98 con actividad en ambos prefijos completos. Ocho M1 planas sin volumen dejan tres fechas P1 sin contexto. El S&P registra una el 02/07/2024 a las 14:14 UTC y otra el 04/07/2024 a las 14:51. Nasdaq registra seis el 26/08/2024 de 15:15 a 15:20 UTC inclusive. No se atribuye una causa a la inactividad. El 04/07 hubo reserva sin apertura. Las otras dos fechas aportan pérdidas conservadas en N/D, una en V4 y dos en cada V5.

## Resultado económico

S&P respecto a la dirección en la reserva, ventana 11:00. Cada celda muestra aperturas / resueltas, ganadoras/perdedoras, media R y suma R. Ningún contexto neutral. Los desenlaces desconocidos cuentan como aperturas, sin R. Las métricas completas, incluidos PF, ganancia y pérdida medias, MFE y MAE, están en [metrics.tsv](metrics.tsv).

| Población y brazo | Alineado | Contrario | Sin contexto | R total observado |
|---|---|---|---|---:|
| Development V4 | 1/1 · 1/0 · +0,369 · +0,369 | 4/4 · 3/1 · +0,153 · +0,610 | — | +0,979 |
| Development TP-A | 1/1 · 1/0 · +0,369 · +0,369 | 8/8 · 6/2 · +0,329 · +2,635 | — | +3,003 |
| Development TP-B | 1/1 · 1/0 · +0,478 · +0,478 | 8/7 · 5/2 · +0,889 · +6,221 | — | +6,698 |
| P1 V4 | 24/23 · 12/11 · −0,198 · −4,547 | 15/14 · 10/4 · +0,492 · +6,894 | 1/1 · 0/1 · −1 · −1 | +1,347 |
| P1 TP-A | 27/26 · 14/12 · −0,158 · −4,106 | 26/25 · 15/10 · +0,018 · +0,443 | 2/2 · 0/2 · −1 · −2 | −5,663 |
| P1 TP-B | 29/28 · 16/12 · +0,040 · +1,132 | 32/31 · 12/19 · −0,240 · −7,429 | 2/2 · 0/2 · −1 · −2 | −8,298 |

## Información adicional al Nasdaq

Contraste principal en P1. Se mantiene el signo de Nasdaq y se compara media R con S&P alineado menos contrario. Se indican tamaños resueltos y percentiles descriptivos del 95 % de las réplicas definidas. [Contrastes y soporte](contrasts.tsv) · [Estabilidad temporal](periods.tsv) · [Errores por periodo omitido](errors.tsv).

| Brazo | Nasdaq alineado | Nasdaq contrario | Reducción de ECM al añadir S&P en reserva / apertura, unidades de R al cuadrado |
|---|---|---|---:|
| V4 | 20 vs 3 · −0,648 [−1,318, −0,127] | 3 vs 11 · −0,640 [−2,078, +0,556] | +0,0385 / +0,0506 |
| TP-A | 21 vs 3 · −0,630 [−1,310, −0,106] | 5 vs 22 · +0,012 [−0,973, +1,036] | +0,0411 / +0,0462 |
| TP-B | 21 vs 4 · −0,234 [−1,109, +0,741] | 7 vs 27 · +1,008 [−0,218, +2,230] | −0,0289 / −0,0248 |

Las dos diferencias negativas con intervalos que excluyen cero comparten exactamente tres ganadoras del grupo contrario (02/06/2022, 05/07/2022 y 17/03/2025). El remuestreo no puede crear nuevas discordancias. En TP-A la estimación pasa a −0,154 R [−1,011, +0,804] en la apertura. En TP-B cambia el desenlace del 17/03/2025 y se añade el 01/06/2023. Tampoco es concluyente la ventaja aparente de +1,008 R en el otro estrato.

Con retornos continuos, el ECM de reserva en P1 pasa de 1,5636 a 1,5251 en V4, de 0,8558 a 0,8147 en TP-A y de 1,2854 a 1,3143 en TP-B. Empeora en 2022 para V4, en 2025 para TP-A y en tres de cuatro años para TP-B. En 11:30 persiste la combinación de signos. En Development las reducciones correspondientes son −9,769, +1,431 y +2,262 con solo 5, 9 y 8 casos resueltos. Dentro del signo Nasdaq alineado se compara una fecha contra una, y en el contrario falta un lado entero. El tamaño efectivo no permite replicar el resultado.

## Alcance y fuentes

Santiago cerró Structural Resumption en las hipótesis evaluadas y autorizó únicamente contexto para las poblaciones expuestas. Hipótesis MoneyWay experimental, sin atribución al mentor. [Contrato](contract.md) fijado antes de disponer de la serie S&P. [Congelación](freeze.json) con SHA-256 `3ffd7ba27624563606055fa9a710b82e48c879c23d325f6891ce2d26b21138f1`. La autorización se limita a los prefijos registrados.

- [Development](../nasdaq-integrated-v5-causal-lifecycle-v1.md) usa las 75 sesiones del NDJSON homónimo. [P1](../nasdaq-historical-clock-resolution-v1/README.md) usa solo los 583 días de membership.tsv con P1=1 y sus salidas expuestas de pass-1, comprobadas individualmente. Se verifican las seis etiquetas por fecha. Se cuentan fechas dentro de cada brazo. Los días compartidos entre versiones o ventanas no son observaciones adicionales.
- La caché local del US 500 no cubría el histórico. Los resultados de operaciones tampoco incluían el precio base Nasdaq para todos los cortes. Se emplean dos CFD de [Dukascopy](https://www.dukascopy.com/swiss/english/cfd/range-of-markets/?lang=en) para medir el contexto, USA500.IDX/USD y USATECH.IDX/USD. Los resultados siguen siendo los registrados sobre US100 de OANDA. No se trasladan precios ni se recalculan ejecuciones.
- Mismo [uso privado documentado](../nasdaq-raw-archive-v1/execution.md) en JForex4 Demo Local Run, sin nuevas condiciones materiales identificadas para el instrumento. Sin reutilizar datos del archivo de tres años ni publicar cotizaciones. No se presume licencia comercial ni autorización de redistribución.
- Solo 13 fechas Development y 88 P1 tienen alguna reserva entre ambas ventanas. La unión exige un máximo de 8.029 minutos por índice. Las primeras dos parejas corresponden al 17/03/2022 y al 22/07/2026. La compilación local con ECJ sobre API 4.9.8 pasó antes de la ejecución. El monitor comprueba Demo local mediante el lector, vigila los recursos y limita cada permiso al símbolo y rango sellados.
- La cuadrícula de JForex comprueba simultaneidad nominal entre los **dos contextos**. La unión con los cortes OANDA conserva la hipótesis temporal de cada traza. P1 está seleccionada por equivalencia entre dos relojes en fechas principalmente estivales. Ni el instante de recepción en vivo ni el desfase real entre proveedores quedan autenticados. El cierre coincidente con la reserva es admisible en el modelo de disponibilidad al cierre. No demuestra ejecutabilidad con latencia cero.

## Lectura de las tablas

`signal` conserva todas las reservas. Los resultados económicos en ese corte pertenecen solo a las que luego abrieron, por lo que no estiman el rendimiento de las señales descartadas. `entry` actualiza el contexto de las aperturas. Una fila `all/all` cuenta el brazo completo. Las filas marginales y conjuntas se superponen. `ND` indica falta de observación o de denominador. MFE y MAE proceden de la trayectoria registrada, incluso cuando el desenlace queda abierto si existe trayectoria parcial. R bruto excluye costes. Los periodos sin eventos siguen en el calendario del remuestreo.

La diferencia dentro del mismo signo Nasdaq compara S&P alineado menos contrario. Una reducción positiva de error significa menor error al añadir el retorno orientado del S&P. El ajuste por periodos omitidos usa otros periodos, incluso posteriores. Solo diagnostica estabilidad retrospectiva. La dependencia entre índices y entre brazos, la exposición previa, el bajo número de discordancias y los múltiples contrastes impiden interpretar estas cifras como validación independiente.

## Custodia y reproducción

Estación privada `C:\MoneyWay\session\nq-intermarket-v1-4190b7eb`. Los originales y recibos están en `private`. Compilado JFX SHA-256 `63bbda149a3520bfbeeed2dcc65c71afe6fc477287c2da93f8854aea20a0ec2d`. El 28/12/2026 se completaron 202 solicitudes, permisos, envíos, respuestas y confirmaciones, sin reintentos. 16.058 barras en 948.865 bytes CSV. Entre primer envío y última respuesta transcurrieron 80,893 segundos. Mínimos al conceder permisos de 16,265 GiB de disco, 4,209 GiB de RAM y 10,053 GiB de margen de compromiso.

El cierre privado `complete.json` vincula los recibos encadenados y el sello de ejecución. Se contrastaron por separado los 895 registros derivados, incluyendo repeticiones por corte, ventana y brazo, y todas las aperturas P1 con las trazas publicadas. La matriz privada `contexts.tsv` tiene SHA-256 `f0b8ca3eee28b15c7a6b4b441759fe8c7ae46f432daa73f87c651f95680f2be9`. Dos lecturas locales produjeron los mismos cinco archivos. Para verificar en la estación con Python y NumPy 2.5.5, sin volver a adquirir datos, ejecutar desde la raíz:

```powershell
$env:OPENBLAS_NUM_THREADS="1"
python -B tools/research/report_intermarket_v1.py b4d2cc2440b30d9ea77caa70fa147aa44d6d0f6222aec947be587d68be9a3134
python -B -m unittest discover -s tests/tools -p test_intermarket_v1.py
python -B -m unittest discover -s tests/tools -p test_nasdaq_raw_archive.py
```

Se conservan el generador de la proyección y el monitor para auditoría. El permiso de adquisición está consumido. No se repite P1 ni se activa la admisión canónica, la ejecución de broker o cambios de estrategia.
