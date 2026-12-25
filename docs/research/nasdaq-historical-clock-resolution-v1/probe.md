# US100 · Contraste contemporáneo de tres aperturas M1

25 de diciembre de 2026. Verificación autorizada por el propietario, sin
exposición histórica adicional. OANDA Global Markets Limited, cuenta
Demo en OANDA_Global-Demo-1, US100, MT5 6411, Python 3.13.7 y
MetaTrader5 5.0.6231. La descarga histórica usó terminal 6246.
El proceso 8056 estaba activo antes y después, conectado y sin permiso
de negociación. Se cerró exclusivamente la conexión Python.

Se usó `record-000000025631.json` del collector original, SHA-256
`4d90ce8b88c1de4309bf90840db61354a4d411bedde09e03d2a383df97747f94`.
El SHA-256 del sondeo asociado coincide con el registro,
`ba36e0e37ece3ba8df4d1c1de7f59aba43e403bd499e2424dff005a9d489289b`.
Se compararon las posiciones 3, 2 y 1 del marco M1 en orden cronológico.
Se descartó la barra actual. La hora nativa se tomó de la serie MQL5
del mismo terminal que alimenta el gráfico. No hubo lectura visual de píxeles.

| Etiqueta nativa 24 dic | Entero nativo y Python | UTC candidato +2 | Bogotá candidata |
|---|---:|---|---|
| 20:10 | 1798143000 | 18:10 | 13:10 |
| 20:11 | 1798143060 | 18:11 | 13:11 |
| 20:12 | 1798143120 | 18:12 | 13:12 |

Dos llamadas de solo lectura a [copy_rates_range](https://www.mql5.com/en/docs/python_metatrader5/mt5copyratesrange_py)
para US100, TIMEFRAME_M1, con argumentos datetime conscientes de UTC
y extremos incluidos. Huella sobre tres filas en orden cronológico de
open, high, low, close, cada precio como `float(v).hex()`, JSON compacto
de listas ASCII sin espacios ni salto final.

- 07:31:25.486389–07:31:25.491327 UTC del host. Al consultar las
  coordenadas 20:10–20:12 coinciden los tres enteros y todos los OHLC
  con MQL5. SHA-256 común
  `d1fa90fb5eec6f6eb8dc06b7cd970a6a524c8e387ebf24c3db2374ed5c17d548`.
- 07:31:25.497768–07:31:25.498374 UTC del host. Consultando 18:10–18:12
  se obtienen 1798135800, 1798135860 y 1798135920 con OHLC diferentes.
  SHA-256 `6cee89fa64013134b742dee249a24a9d5aeead09f39bd3eaa884452c2ed36fd6`.

El registro del día 24 muestra 20:13:02 de servidor frente a 18:13:02
GMT candidato del host. Windows informó sincronización con time.windows.com
a las 22:41:04 de Bogotá el 24, posterior al registro. La
[referencia festiva externa](https://www.oanda.com/bvi-en/cfds/holiday-trading-hours/)
anuncia el cierre temprano de índices de EE. UU. a las 13:14 del 24 de
diciembre, compatible con este límite si se interpreta en hora del este.
Ninguna de estas referencias certifica por separado el UTC físico de cada
barra. Queda demostrada la igualdad contemporánea Python–MQL5 de esta
muestra. No se transfiere a otro build ni se infiere recepción histórica.
