# Nasdaq · Archivo bruto V1 · Ejecución real

**Adquirido, conciliado y en cuarentena privada.** El 28/12/2026 Santiago autorizó la copia real en Historical Raw Archive V1 — Execution §2 sobre `7c2529f961e41f7a3c6cfa3ad58904ef85e66f7a`. La autorización queda consumida. El [manifiesto previo](manifest.json) conserva el estado anterior a la liberación. Las [condiciones de evaluación](evaluation.md) siguen pendientes.

## Fundamento y límites

Revisión documental acotada del 28/12, 13:57–13:59 Bogotá. El [ejemplo oficial](https://wiki.dukascopy.com/en/development/strategy-api/practices/write-bars-in-file) documenta lectura mediante IHistory.getBars y persistencia local. [History bars](https://wiki.dukascopy.com/en/development/strategy-api/historical-data/history-bars) advierte sobre el coste de memoria de consultas síncronas grandes. Se usaron bloques secuenciales de hasta 25.920 M1 por lado bajo monitor. No se identificó una cuota numérica inferior aplicable a este flujo. El [canal Demo](https://wiki.dukascopy.com/en/development/strategy-api/historical-data/overview-historical-data/) proporciona históricos y la [guía de Desktop](https://www.dukascopy.com/swiss/sk/marketwatch/articles/jforex-installation-and-setup/) contempla almacenamiento de años de históricos y pruebas privadas. La [página de exportación indexada](https://www.dukascopy.com/swiss/english/marketwatch/historical/?ibref=8507&lang=en) también describe Historical Data Manager. El acceso directo redirigió a la portada. No se usó ese canal alternativo.

Las [condiciones del sitio, §§3–4](https://www.dukascopy.com/swiss/english/legal-pages/terms-of-use/) restringen la creación de bases a partir del contenido del sitio y su extracción automática. La única fuente de precios fue el servicio autenticado de JForex4 Demo local. Se consideró documentado el uso privado acotado autorizado para investigación y backtesting. No se identificó exigencia escrita adicional para esa operación. Se contó con la declaración previa del propietario sobre las condiciones generales de Demo, sin examinar un contrato individual. No se infieren derechos comerciales, de redistribución o conservación ilimitada.

## Conciliación

| Medida | Resultado |
|---|---|
| Instrumento y alcance | USATECH.IDX/USD M1 NO_FILTER, [01/12/2018 20:00, 01/12/2021 05:00) UTC con contexto |
| Primer envío y última respuesta | 14:08:30.146–14:09:31.101 Bogotá, 60,955 s |
| Ejecución | Una, 61 pares sellados, 122 permisos/envíos/respuestas/confirmaciones, cero reintentos |
| Filas | 1.577.340 Bid y 1.577.340 Ask, 3.154.680 en total |
| Tamaño lógico | 177.599.575 bytes CSV, 177.752.931 bytes con custodia dentro de quarantine |
| Guardas mínimas en concesiones | Disco 16,370 GiB, RAM 4,240 GiB y margen de compromiso 9,809 GiB |
| Integridad | Segunda lectura completa local, 122 hashes de calificación reproducidos en sus tramos originales, comprobación de máscaras reutilizadas, secuencia, OHLCV y pares sin discrepancias de integridad |
| Estado final | Quarantined, monitor finalizado, pin de ejecución preservado y desarmado |

El CSV anterior del 14/01/2020 omitía [21:15,23:00) UTC. La API devolvió 105 planas sin volumen por lado allí. En el archivo hay 553.117 planas cero por lado. Se preservaron sin imputación ni crédito de actividad. Se verificó presencia bilateral en los 782 prefijos y la misma actividad efectiva que en [V2](../nasdaq-strategic-discovery-v2-results/README.md). C2 247/260, C3 237/261, C4 254/261, total 738/782 (94,37 %). Marzo de 2020 conserva sus 22 fechas. El 95 % global y por ciclo sigue vigente. Evaluación económica bloqueada. Sin backtests, consultas sintéticas adicionales, acceso a reservas independientes ni cambios operativos o estratégicos.

## Huellas SHA-256 de la estación privada

Los originales permanecen en `C:/MoneyWay/session/nq-raw-archive-v1-766daee3/quarantine`. No se publican precios.

| Archivo | SHA-256 |
|---|---|
| manifest.json | `5a22061be1ff15b220648370a985b0db2208dfd6be799d8e43337adcc534a34f` |
| NQRawArchiveV1.jfx | `a5ff8f0e97043a50a01fd76f530db0102fd5fccabb5c9399eba6d9c6f9299c75` |
| owner.json | `eceb5691cfdc768b0b0211a8716672e4095c0b95f6c3ebdeaaa572a5fd8022c4` |
| retention.json | `2142c3ad7f4bbb6a3fa5e68e63eca0f65bd68c5020600cf6184c0abf8b0de5b1` |
| release.json | `5b3dbb13ad8acf98a82b4d3ff70a5bf71bf386a9bb3534a21eaae63c63b0df43` |
| quarantine/complete.json | `8251d32976cb53c7ad1a2b00313d445c35faa8fa636f652aae00d2f645d9c578` |
| reconciliation.json | `9bdd6d144a51a244ba2ee562453a880d26de18ba9fff03da2f5915cec827b128` |
| custody-index.json | `0d32328020ffd2aa9c04fdcbbc6993f6ef70b392e354b47fff64082fb3fc928b` |
