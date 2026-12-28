# JForex Demo · Calificación del 14 de enero de 2020

**Muestra válida para el prefijo M1/M5. NO GO para adquirir la población completa.** Una de las cuatro fechas vacías de OANDA tiene evidencia real de otro CFD. No se sustituye ninguna serie. Se verificó 1 de las 18 fechas fijadas para Dukascopy. El siguiente lote queda preparado y sin ejecutar.

28/12/2026 · America/Bogota · dev `1afe610fee1a21e16042c1639a66add31e23447e`. [Protocolo congelado](../nasdaq-strategic-discovery-v1/README.md) · [Manifiesto anterior](../nasdaq-historical-data-acquisition-unblock-v1/acquisition-manifest.json) · [Metadatos verificados](sample.json) · [34 lecturas propuestas](remaining.tsv) · [Manifiesto de calificación](qualification-manifest.json)

## Evidencia reproducible

Santiago identifica dos exportaciones originales de JForex Demo de USATECH.IDX/USD. Se localizaron en Documentos de OneDrive. JForex4 estaba presente y el lanzador indicó versión de producto 4.27. Es procedencia declarada por el propietario y corroborada por los nombres y estructura. Los CSV no identifican internamente la cuenta, símbolo, lado, versión, filtro ni firma del proveedor. Los SHA-256 fijan los bytes recibidos. Sin copiar precios al repositorio ni modificar los originales.

| Lado | Bytes | Asignación local de Windows | SHA-256 original |
|---|---:|---:|---|
| Bid | 79.940 | 81.920 | `8ff15a693decb094897b4faa1a11430e90de6ae69f5d59563891b0dc4e78a344` |
| Ask | 80.455 | 81.920 | `ec7500c6de0580c1590c786e3c83807f6ec0e753c21b8c1a47450fd06515cb27` |

El verificador original coincide con su sello y falló por el identificador compacto del archivo. R2 se creó por separado en `C:/MoneyWay/session/nq-historical-unblock-v1-f3e829b4/evidence/jforex-20200114-v1/check_jforex_20200114_r2.py`. Solo se ajustaron el nombre exacto por lado, la cabecera Time (UTC) y la fecha yyyy.MM.dd HH:mm:ss. Se probaron rechazos de lado, zona, fecha, duplicado y segundos fuera de malla. La salida local `verification.json` y ambos lectores quedan identificados por hash en sample.json. No se cambió software del producto.

Una segunda lectura independiente usó datetime, CSV y Decimal directamente sobre los originales. Se comprobaron límites OHLC, monotonía, igualdad de marcas, volumen, precisión y malla exacta. Para reproducir la huella común de tiempos concatenar las aperturas como yyyy-MM-ddTHH:mm:ssZ, una por línea con LF final, en ASCII. Campos separados por coma, punto decimal, líneas CRLF, precisión escrita de cero a tres decimales. Conservar decimales exactos. El [punto contractual publicado](https://www.dukascopy.com/swiss/english/cfd/range-of-markets/?lang=en) está en el segundo decimal. No deducir incremento mínimo, valor por lote histórico ni conversión directa a OANDA a partir de la precisión del CSV.

## Cobertura y causalidad

- 1.335 filas por lado entre 00:00 y 23:59 UTC. Cero duplicados, inversiones, OHLC inválidos, volúmenes cero, aperturas sin pareja o componentes Bid superiores a sus homólogos Ask. Dos Bid planos con volumen positivo, 23:41 y 23:42 UTC. Mantenerlos señalados. No se demostró relleno sintético.
- Ambas series carecen exactamente de [21:15,23:00) UTC, 16:15–18:00 Bogotá. Los 105 minutos coinciden con la [pausa invernal publicada](https://www.dukascopy.com/swiss/english/cfd/range-of-markets/?lang=en). No se encontró confirmación contractual fechada del 14/01/2020. La apertura 21:14 cierra a las 21:15 y la serie reaparece a las 23:00. La cabecera acredita UTC. La interpretación de apertura concuerda con la frontera observada y [JForex IHistory](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/IHistory.html). La disponibilidad retrospectiva se modela al cierre. No equivale a hora de recepción.
- Agrupación por lado en intervalos UTC [inicio,fin) desde medianoche. Hay 267 M5 completas, 22 H1 completas y cinco H4 completas. La H1 de las 21 contiene 15 minutos, la de las 22 ninguno y la última H4 contiene 135. Al aislar preventivamente los dos planos quedarían 266 M5, 21 H1 y cinco H4 completas. Es sensibilidad de calidad, sin descartar observaciones.
- Prefijo desde las 02:00 Bogotá con cierre estrictamente anterior a 11:00. **539/539 M1 y 107/107 M5** por lado, incluso aislando los dos planos. Aperturas UTC 07:00–15:58 y 07:00–15:50 inclusive. De 13:30 a 15:59 hay 150 aperturas M1, 149 cierres anteriores a 16:00. No incorporar la vela de las 15:59 a la decisión.
- El día UTC no incluye 22:00–24:00 del día anterior para las 15 H1 de preparación, las diez H4 de 40 horas ni el final de gestión a las 05:00 del día siguiente. La primera discontinuidad posterior al prefijo es 21:15 UTC. Aplicar censura si correspondiera, sin conectar el hueco. Los controles +3 requieren equivalencia de anclajes por separado. No se evaluaron señales ni posiciones.

## Evidencia de costes

Diferencia entre cierres Ask y Bid de la misma etiqueta M1, en unidades del índice. P90 por rango superior. Sin extremos intrabar combinados.

| Aperturas UTC inclusivas | n | Mínimo | Mediana | P90 | Máximo |
|---|---:|---:|---:|---:|---:|
| Día disponible | 1.335 | 0,90 | 3,39 | 3,49 | 3,61 |
| 07:00–15:58 | 539 | 0,93 | 3,42 | 3,50 | 3,57 |
| 13:30–15:58 | 149 | 0,93 | 1,48 | 3,48 | 3,55 |

Un cierre por lado no prueba simultaneidad del último tick ni precio ejecutado. No usar estas medianas como coste fijo. Faltan pares por evento, secuencia, escala contractual por vigencia, cantidad, latencia, deslizamiento, comisiones, ajustes, financiación y conversión. Sin calibración independiente por franja del §4 ni conclusión de viabilidad neta.

## Procedimiento para completar la calificación

El propietario confirmó haber aceptado solo las condiciones generales de Demo. [JForex API](https://www.dukascopy.com/swiss/english/forex/api/jforex-api/) documenta aplicaciones propias autenticadas y pruebas históricas. [IHistory](https://wiki.dukascopy.com/en/development/strategy-api/historical-data/overview-historical-data/) distingue el histórico de la alimentación Demo en tiempo real. Los [términos del sitio](https://www.dukascopy.com/swiss/english/legal-pages/terms-of-use/) restringen extracción automatizada y bases de datos de su contenido. No se aplican por analogía como licencia de API. No quedó acreditado el alcance contractual de la extracción programada, retención local, copias y comunicación de agregados para esta cuenta. No usar scraping, caché privada, credenciales ajenas ni endpoints de negociación.

**Consulta propuesta al proveedor, sin enviar.** «Con mi cuenta JForex Demo, ¿puedo usar IHistory para leer localmente 17 días UTC concretos de USATECH.IDX/USD en M1 Bid y Ask, sin coste, conservar los originales y una copia privada, derivar velas para investigación privada y comunicar métricas agregadas sin redistribuir precios? ¿Qué vigencia y límites aplican? ¿Pueden confirmar la pausa de 21:15 a 23:00 UTC del 14/01/2020, el significado de Time (UTC) y el filtro de pausas del Historical Data Manager?».

1. Si el acuerdo aplicable o la respuesta lo permite, usar una sola sesión Demo autenticada por el propietario. Preparar un lector aislado de IHistory, sin órdenes ni estrategia, fijar su versión y hash antes de usarlo. Esta entrega solo prepara el procedimiento y la lista. No instala ni ejecuta un lector de red. Si la única vía autorizada es manual, usar el mismo Historical Data Manager exclusivamente para los días faltantes con ambos lados en una operación cuando lo permita. No solicitar cuatro años para filtrar después.
2. Verificar el hash de remaining.tsv, identificador de instrumento y zona. Por fila, llamar a IHistory.getBars con Period.ONE_MIN, lado indicado y milisegundos UTC de la primera y última apertura **inclusivas**. Una lectura lógica por lado y fecha, máximo 34, sin repetir la muestra. Los posibles accesos internos de la plataforma no se contabilizan como llamadas directas del lector. Si el canal exige ampliar las fechas, parar. No solicitar ticks.
3. Registrar el filtro y versión. El [filtro NO_FILTER](https://www.dukascopy.com/client/javadoc3/com/dukascopy/api/Filter.html) conserva barras planas, WEEKENDS puede ocultarlas en pausas y festivos. Conservar la respuesta sin filtrar como inventario separado si se usa API. Etiquetar rellenos, intervalos cerrados y diferencias frente al CSV. Sin acreditar equivalencia de formación y filtros entre la primera exportación y el resto, no agrupar sus porcentajes como homogéneos.
4. Registrar por petición UTC, procedencia, huella, estado, bytes, filas, huecos, lado, orden, OHLC y disponibilidad. Sellar cada par permitido fuera de Git y reanudar solo pendientes. Distinguir error de consulta, respuesta vacía y cobertura parcial. No rellenar ni abrir fechas adyacentes. Los tres casos restantes de 2020 son 14/04, 14/07 y 13/10.
5. Informe por fecha y ciclo, incluido todo fallo. Ni 18 éxitos acreditarían 95 % global y por ciclo sin sesgo estacional. Mantener las 1.043 sesiones y los pisos 991 y 248/247/248/248 salvo cierres completos documentados según el protocolo. Separar la máscara del candidato M1/M5 del contexto y los controles. Mantener el resto del inventario bloqueado.

Los 17 pares restantes a densidad y formato idénticos representarían 2.726.715 bytes lógicos, sin garantizar el tamaño de API o caché. Un día y un lado a la vez. Verificar recursos al inicio y por petición. Guardas sostenidas de 10 GiB de disco, 3 GiB de RAM y 6 GiB de margen. Sin gastos, consultas adicionales, cambios operativos ni acceso a poblaciones protegidas.
