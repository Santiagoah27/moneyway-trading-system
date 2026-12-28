# Nasdaq · Preparación de archivo bruto V1

28/12/2026 · America/Bogota · C2–C4 · Development exploratorio · [Manifiesto](manifest.json) · [Evaluación propuesta](evaluation.md)

**Preparado para revisión, bloqueado para adquisición.** Santiago aprobó separar adquisición histórica, custodia y elegibilidad en el checkpoint `766daee3dca5c4a873b9071fe2236b5f5acec98c`, SHA-256 de la [propuesta](../nasdaq-historical-data-semantic-contract-v1/proposal.json) `2a9ffac956f4d493ee76fb52a371f09325495cd7709106372d16ac78c3ce4bba`. Esta decisión sustituye exclusivamente el requisito de superar la cobertura de evaluación antes de conservar los originales. Se preservan los estados históricos de los documentos anteriores.

La autorización actual cubre preparación y pruebas artificiales. Cero permisos de precio. La conservación masiva privada sigue sin acreditarse. El texto de consulta y el canal previsto constan en la [propuesta de custodia](../nasdaq-historical-data-semantic-contract-v1/archive.md). No se contactó al proveedor. El calendario conserva 782 sesiones, incluido marzo de 2020. La [decisión de cobertura anterior](../nasdaq-strategic-discovery-v2-results/decision.json) sigue aplicándose a la evaluación.

## Controles

- [Lector](../../../tools/market-data/jforex/NQRawArchiveV1.java) derivado de NQDiscoveryV2. JForex Desktop Demo local exclusivamente, sin privilegios adicionales. Una única llamada getBars por permiso. ONE_MIN, USATECH.IDX/USD, NO_FILTER, Bid antes de Ask. La secuencia se fija por [61 bloques](../nasdaq-historical-data-semantic-contract-v1/proposed-blocks.tsv) desde 01/12/2018 20:00 UTC hasta 01/12/2021 05:00 UTC exclusivo. Última apertura inclusiva igual al extremo menos un minuto. Techo de 122 consultas y 3.154.680 filas. Se incluyen los 13 días cuyo contraste anterior usó máscaras o CSV. Ninguna consulta de prueba al proveedor.
- [Monitor](../../../tools/market-data/jforex/monitor.py) derivado del monitor V2. La [liberación](../../../tools/market-data/jforex/release_pin.py) es nula. La estación no contiene autorización ni JFX. Un archivo de configuración, bandera de consola o variable de entorno no basta. Una liberación posterior debe vincular evidencia contractual, autorización del propietario, binario Desktop y manifiesto por hashes revisados. Verificar antes exclusiones, límites del proveedor y compatibilidad con este ritmo. Si las condiciones exigen otro plan, detener y volver a sellar antes de adquirir.
- Revalidar proceso único e imagen esperada, librerías, fuente y binario, reloj, ámbito y guardas. Arranque 16/3,5/6,5 GiB de disco/RAM/margen, reserva de inventario de 6 GiB, mínimos continuos 10/3/6, crecimiento privado hasta 512 MiB. Ventana de armado 1.200 s, envíos hasta 600 s desde inicio y frescura de permiso inferior a 2.500 ms. Bloqueo exclusivo. La parada impide conceder otro permiso sin interrumpir el terminal. Una llamada ya enviada consume intento.
- [Custodia](../../../tools/market-data/jforex/custody.py) usa la carpeta local propia de la estrategia y cuarentena separada fuera de Git, en el mismo volumen Windows. Escritura exclusiva, confirmación de permisos por identificador de ejecución, marca de envío antes de leer. Registro por secuencia con reserva, huella de liberación, petición, tiempos y hash encadenado. Archivos ASCII sin encabezado y LF, columnas `openUtcMs,open,high,low,close,volume` con la representación original de Java, un archivo por lado. Conservar planas, no fabricar ausentes. Cualquier recuento inesperado, orden, timestamp, OHLC, volumen o cruce inválidos bloquea el siguiente permiso.
- Releer con SHA-256 y verificar simetría antes de publicar el par mediante cambio de nombre atómico del directorio en Windows. Los sellos de par acreditan custodia local, no liberación económica. Los segmentos V2 que cruzan bloques se contrastan al completar su extremo. Reconstruir la partición de los 122 hashes originales y las máscaras previas fuera del repositorio. Para los 12 pares reutilizados se contrasta la máscara. En el CSV del 14/01/2020 se registra aparte la presencia de planas cero en los 105 minutos omitidos del canal de exportación. Esa diferencia nunca acredita actividad. Cualquier otra deriva detiene el proceso. El sello final exige 122 hashes conciliados.
- Tras interrupción conservar estación, buzón, permisos, resultados y temporales sin sobrescribir. Reconstruir desde el principio por lectura local, revisar la cadena y continuar solo por el primer lado sin permiso previo. Un Bid verificado permite continuar por su Ask. Una respuesta íntegra sin publicar permite completar el sellado local. Un permiso sin resultado íntegro, un temporal ambiguo o una discrepancia exigen conciliación y decisión del propietario. Sin reintento automático. El archivo completo se queda en cuarentena sin consumo por motores o adaptadores.

## Validación reproducible sin terminal de mercado

El [doble Java](../../../tests/tools/NQArchiveOffline.java) implementa IHistory mediante proxies locales y genera datos artificiales. La prueba integra el mismo lector, permisos, verificador y archivos que la custodia. El doble comprueba instrumento, modalidad, orden, filtro y límites de cada llamada. [Python](../../../tests/tools/run_jforex_offline.py) calcula independientemente las huellas artificiales con los tramos de calificación. La prueba no arma el monitor de producción ni escribe en las carpetas de JForex. Los archivos artificiales efímeros se limitan a su propio directorio temporal.

Desde la raíz del repositorio, con la distribución local verificada y una carpeta de compilación de prueba separada, se puede reproducir únicamente la validación sintética.

```powershell
$j = "$env:LOCALAPPDATA/Programs/JForex4"
$l = "$j/libs/demo/4.9.16"
$v = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))).FullName
& "$j/jre/bin/java.exe" -Xmx128m -XX:ActiveProcessorCount=1 -jar "$l/ecj-3.20.0.1d.jar" -proc:none -1.8 -encoding UTF-8 -classpath "$l/jforex-api-4.9.8.jar" -d $v tools/market-data/jforex/NQRawArchiveV1.java tests/tools/NQArchiveOffline.java
if ($LASTEXITCODE -ne 0) { throw 'Reference compile failed' }
python -B tests/tools/test_nasdaq_raw_archive.py
if ($LASTEXITCODE -ne 0) { throw 'Unit validation failed' }
python -B tests/tools/run_jforex_offline.py $v
```

Pasaron las [12 pruebas unitarias](../../../tests/tools/test_nasdaq_raw_archive.py) y las seis situaciones sintéticas del manifiesto. El tiempo y mínimos corresponden al recorrido artificial, sin medir memoria privada del proceso Desktop. La clase ECJ de referencia no sustituye el JFX final. No se comprobó el sandbox de escritura de Desktop con precios reales, la retención contractual ni la equivalencia temporal operativa. No se modificaron motores ni servicios. No se ejecutaron backtests, señales, evaluación económica o consultas de disponibilidad.
