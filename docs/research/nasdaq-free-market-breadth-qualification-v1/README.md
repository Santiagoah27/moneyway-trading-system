# Nasdaq · Calificación de participación interna con Alpaca IEX V1

**CONDITIONAL — Free Source Partially Qualified.** REST permite describir la participación de los valores que tienen barra IEX en el minuto. Ninguno de los 30 cortes identifica el balance exacto de todos los componentes. Recomiendo detener aquí la ampliación histórica. La incertidumbre de cobertura y la falta de versiones observables en tiempo real impiden calificar esta reconstrucción como entrada causal del Nasdaq-100.

29/12/2026 · NQ-FREE-BREADTH-QUALIFICATION-V1 · Development expuesto · [Propuesta V2](../nasdaq-free-market-breadth-feasibility-v2/README.md) en `05f69d42957325823c466699aebac51de9b3ab2a`. El propietario autorizó el piloto y precisó que se calcule B sobre los observados, junto con ambos límites. Esta precisión sustituye la indicación de mostrar solo los límites cuando X > 0. El requisito de integridad para acreditar una reconstrucción exacta permanece vigente. El piloto no cambia el umbral económico de cobertura por sesiones ni evalúa señales, precios futuros o rentabilidad.

## Resultado de la captura privada

Doce solicitudes secuenciales y doce respuestas HTTP 200 en [barras multivalor](https://docs.alpaca.markets/us/reference/stockbars). Un lote diario y uno M1 por sesión, `feed=iex`, `adjustment=raw`, `asof` de la observación. Cero reintentos, redirecciones seguidas, páginas adicionales o peticiones de cuenta, SIP o negociación. Se agotó el presupuesto de llamadas. Coste incremental USD 0 con Basic. Sin contratar servicios.

| Fecha ET | D1 anterior | Referencias | M1 válidas | Cobertura M1 | X | Valores 5/5 | Valores 0/5 |
|---|---|---:|---:|---:|---:|---:|---:|
| 18/12/2020 | 17/12 | 103/103 | 361/515 | 70,10 % | 154 | 38 | 4 |
| 21/12/2020 | 18/12 | 102/102 | 411/510 | 80,59 % | 99 | 46 | 0 |
| 12/03/2021 | 11/03 | 102/102 | 388/510 | 76,08 % | 122 | 48 | 2 |
| 15/03/2021 | 12/03 | 102/102 | 367/510 | 71,96 % | 143 | 42 | 2 |
| 05/11/2021 | 04/11 | 102/102 | 378/510 | 74,12 % | 132 | 50 | 4 |
| 08/11/2021 | 05/11 | 102/102 | 315/510 | 61,76 % | 195 | 34 | 6 |
| **Total** | | **613/613** | **2.220/3.065** | **72,43 %** | **845** | **258** | **18** |

Se recibieron 2.833 de 3.678 barras posibles. La revisión encontró cero duplicados, anomalías de OHLC, volumen o recuento de transacciones bajo los controles implementados, símbolos inesperados o timestamps fuera de rejilla. Las 845 incógnitas (27,57 %) son minutos sin barra en la respuesta. La ausencia puede deberse a falta de transacciones aptas. La [FAQ de Alpaca](https://docs.alpaca.markets/us/docs/market-data-faq) explica las diferencias entre plazas. No se atribuyó una causa por ausencia, ni se arrastró un cierre reciente.

De 613 pares valor–sesión, los recuentos para 0, 1, 2, 3, 4 y 5 minutos observados fueron 18, 55, 73, 107, 102 y 258. De 111 símbolos, 17 cubrieron todos sus minutos aplicables. Entre los 94 presentes las seis jornadas, solo 10 alcanzaron 30/30 y el mínimo fue 7/30. El conjunto observado varía con la negociación en IEX. No se puede suponer una muestra aleatoria de los componentes.

## Interpretación e incertidumbre

Para cada valor se comparó el cierre M1 con el cierre D1 previo de IEX en decimales exactos. A, D y U registran superior, inferior e igual. X conserva falta o invalidez de datos. La referencia D1 acredita una barra del día esperado. El cierre oficial de subasta Nasdaq queda sin verificar. El contraste incorpora el movimiento nocturno, los efectos mecánicos de dividendos y el movimiento regular. No identifica participación desde la apertura.

- Cada corte cumple `A + D + U + X = N`. La suma de celdas es 946 A, 1.266 D, 8 U y 845 X. Las observaciones se repiten dentro de sesión.
- `B = (A − D)/(N − X)` describe solo a los observados. Queda N/D si todos faltan. El balance completo está acotado por `[(A − D − X)/N, (A − D + X)/N]`, condicionado a los estados observados y sus referencias. Es un límite aritmético, sin interpretación probabilística ni corrección de sesgos de plaza.
- De 30 intervalos, 18 incluyen cero, 10 quedan por debajo y 2 por encima. Anchura entre 0,2745 y 0,9608 en una escala de −1 a +1. En las seis barras de 09:59 ET faltan 161 de 613 celdas y solo tres intervalos excluyen cero. Un signo identificado no acredita capacidad predictiva.
- Los archivos privados `components.csv` y `breadth.csv` detallan respectivamente los 613 pares con sus cinco estados y los 30 cortes con N, A, D, U, X, B y límites. `capture/result.json` incluye máscaras, motivos y extremo de la cadena de recibos. No se distribuyen precios ni series individuales en Git.

## Tiempo, universo e identidad

Se reutilizó la composición reconciliada en V2. Las listas se fijaron antes de consultar. Se conservaron las clases separadas, las bajas posteriores y las altas efectivas. El [rebalanceo de diciembre](https://ir.nasdaq.com/node/102851) explica el paso de 103 a 102. También se respetaron [HON por ALXN](https://ir.nasdaq.com/node/103676) y [CRWD por MXIM](https://ir.nasdaq.com/news-releases/news-release-details/crowdstrike-holdings-inc-join-nasdaq-100-index-beginning-august). Hubo referencias para todas las apariciones de ALXN, MXIM y CTXS. Su cobertura M1 fue 17/20, 12/20 y 5/5.

Se conservó la corrección histórica CTRP → TCOM de V2 y FB en 2021, anterior al [cambio efectivo a META](https://investor.atmeta.com/investor-news/press-release-details/2022/Meta-Platforms-Inc.-to-Change-Ticker-Symbol-to-META-on-June-9/default.aspx). Los desdoblamientos contrastados de [Tesla](https://ir.tesla.com/_flysystem/s3/sec/000156459020039353/tsla-8k_20200811.html) y [NVIDIA](https://nvidianews.nvidia.com/news/nvidia-announces-financial-results-for-second-quarter-fiscal-2022/) quedan fuera de los seis pares cierre–observación. El [calendario de Apple](https://investor.apple.com/dividend-history/default.aspx) incluye un dividendo con fecha de registro 08/11/2021. No se ajustaron precios ni se usó la fecha de registro como fecha ex. No se detectó una colisión de identidad en los controles puntuales. No hay certificación exhaustiva de acciones corporativas o identificadores permanentes para los 613 pares. Las métricas son relaciones de precios raw, sujetas a esta limitación.

Los cinco inicios de barra abarcan 09:58–10:02 de Nueva York. El rango UTC empieza a las 13:58 el 15/03 y el 05/11 de 2021, a las 14:58 en las demás fechas. Termina 299 segundos después, inclusivo. La fecha anterior usa su propio desfase incluso al cruzar DST. A las 10:00 el último intervalo teóricamente cerrado es 09:59. La barra de 10:00 cierra a las 10:01. [Alpaca puede revisar las barras](https://docs.alpaca.markets/us/docs/real-time-stock-pricing-data) por operaciones tardías. Ninguna hora de recepción actual acredita la versión disponible entonces. La prueba determina el primer cierre posible, sin demostrar disponibilidad histórica puntual.

## Acceso, capacidad y alternativa

[Paper Only](https://docs.alpaca.markets/us/docs/paper-trading) limita el uso a IEX. El lote histórico funcionó con las claves Paper introducidas en consola local oculta. No se consultaron facturación ni permisos de cuenta. [Basic](https://docs.alpaca.markets/us/docs/about-market-data-api) documenta 200 consultas históricas por minuto, limitación para los 15 minutos recientes y 30 símbolos por WebSocket. Solo se comprobaron los doce lotes autorizados. El límite de streaming impide suscribir simultáneamente 102–103 valores por ese canal. La latencia de barras recientes y su equivalencia con el histórico quedan abiertas. La cobertura IEX en 2018–2019 sigue sin acreditar según el [antecedente de soporte](https://forum.alpaca.markets/t/cannot-get-historical-bar-data-before-2020/12415).

Los [términos públicos](https://files.alpaca.markets/disclosures/library/TermsAndConditions.pdf) contemplan uso personal y no comercial. Custodia local privada limitada a la verificación. No se presume permiso de archivo perpetuo, redistribución o explotación comercial. Las credenciales solo se suministraron al proceso privado. El verificador publicado funciona sin red ni claves.

[dxFeed](https://kb.dxfeed.com/en/data/calculated-data/access-to-dxfeed-market-indicators.html) ofrece indicadores de mercado principal y compuestos diferenciados. Los tres recuentos ND de mercado principal podrían evitar depender de transacciones IEX en cada minuto. La [revisión V1](../nasdaq-market-breadth-feasibility-v1/README.md) deja pendientes precio, históricos, universo por fecha, tratamiento de valores sin transacciones y marcas originales de publicación. No se acreditó equivalencia con IEX ni con un CFD. Antes de ampliar, exigir evidencia de recuentos trazables para el universo completo, referencia y antigüedad del último precio por metodología, tratamiento de faltantes y revisiones, publicación observable, licencia y coste. No se inicia otra prueba ni compra.

## Verificación sin red

Captura 29/12/2026, 15:47:40–15:47:46 UTC. De primera solicitud a última respuesta, 6,103 s. GET individuales entre 440,475 y 560,305 ms, mediana 488,623 ms. CPU del proceso 0,781 s. Respuestas 299.567 bytes. En 537 muestras, mínimos de 18,619 GiB libres de disco, 3,681 GiB de RAM disponible y 9,624 GiB de margen de compromiso. Guardas respectivas de 10, 3 y 6 GiB. Sin incidencias.

| Artefacto | SHA-256 |
|---|---|
| Universo previo | `c9a1495cd89c51630a4a1ca685a135ccbe0939d991196b3a8ca5581b32205129` |
| Lector privado de un uso | `8c3a35d8dff98f6863bacee9e1bff61664850842974eadb0f7e0e117e2967468` |
| Último recibo encadenado | `3e8d1c425e1d9988d7b48c93e39ba224e979b0670e03ca7a057f0974bea3db71` |
| Resultado reproducido | `f7951bd699b54291a26ed312af46ea0aa122e34cab8a36344e8c58a4c485de85` |
| Manifiesto privado de 46 archivos | `647aca0d55ec689c59e31162d8fc752f5d4137578eea5fbb958ce9ea9fdf691c` |

Desde la raíz con Python 3.13 en PowerShell, sobre la custodia local existente. La primera orden solo usa datos sintéticos. La segunda comprueba el universo, cada petición, cuerpo, recibo, encadenamiento y la igualdad byte a byte del resultado. Contrastar el hash impreso con el publicado.

```powershell
python -I -S -B tests/tools/test_iex_breadth_v1.py -v
python -I -S -B tools/research/iex_breadth_v1/audit.py "$env:LOCALAPPDATA\MoneyWay-IEX-05f69d42"
```

Siete pruebas sintéticas, simulación aislada del lector con 3.678 barras ficticias, rechazo de alteración, repetición y denegación HTTP sin reintento. Se reprodujo el resultado y se cotejaron por separado los estados y los límites contra las respuestas privadas. El manifiesto cubre también los CSV. Sin adaptador persistente de adquisición en el proyecto, órdenes, backtests, cambios de motores ni acceso a poblaciones protegidas.
