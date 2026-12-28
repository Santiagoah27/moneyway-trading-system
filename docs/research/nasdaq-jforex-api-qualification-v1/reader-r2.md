# NQ17Probe R2 · Arranque supervisado de JForex Demo

28/12/2026, Bogotá. Base `df1d23e31d1d75785badaf5ede1019a380784bb5`. Continúa el [checkpoint de la API](README.md) con el [mismo alcance](../nasdaq-jforex-20200114-qualification-v1/remaining.tsv). [Huellas y traza del incidente](reader-r2.json).

## Diagnóstico

El monitor de R1 creó el directorio de intercambio a las 11:10:22 y terminó normalmente con `NO START` después de los 1.200 segundos de espera. El lector empezó a las 11:33:09. El sistema registró start.txt a las 11:33:09,064 y 1.request a las 11:33:09,065. La solicitud local corresponde exactamente a la primera fila, BID del 01/12/2017. A las 11:33:19,104 se creó error.txt con IOException.

El directorio contenía exclusivamente esos tres archivos. Ninguna autorización 1.ok, bloqueo halt, marca sent, respuesta ni bitácora del monitor. El lector pudo escribir. La validación posterior a la espera de diez segundos rechazó la ausencia de 1.ok. Es la causa deducida del flujo y los tiempos, sin traza de pila de R1. La marca sent es obligatoria antes de getBars. **Cero intentos de consulta al proveedor** en esta ejecución. Se conservaron los archivos originales.

## Corrección en la estación

Directorio `C:/MoneyWay/session/nq-jforex-qualification-v1-efa075b3/R2`. Los artefactos externos quedan identificados en el manifiesto. El directorio de intercambio de R2 es NQ17_8504ae38_R2 bajo IContext.getFilesDir. No se requieren permisos adicionales. El monitor verifica el proceso, la evidencia inalterada de R1 sin envíos, la huella del lector y el alcance. Un bloqueo exclusivo impide dos monitores simultáneos.

1. Abrir NQ17ProbeR2.java en JForex4 Demo y dejarlo preparado en Local run. No reutilizar NQ17Probe.jfx de R1.
2. Abrir IniciarMonitor.cmd inmediatamente antes de iniciar el lector. Esperar LISTO con la hora límite y dejar la consola abierta. El monitor actualiza una señal de presencia cada 400 ms. La ventana de inicio sigue siendo de veinte minutos.
3. Pulsar Start una sola vez. El lector comprueba la presencia reciente del monitor antes de crear start.txt. Se mantiene la autorización individual por fila, su frescura inferior a 2,5 s, espera de diez segundos, límite total de diez minutos, modo DEMO/LOCAL y reservas 10/3/6 GiB de disco, RAM y margen. Crecimiento privado máximo de 512 MiB. Sin órdenes ni cambios en MoneyWay.
4. Esperar COMPLETE - 34/34. Si aparece MONITOR_NOT_ARMED o MONITOR_OFFLINE_OR_EXPIRED sin inicio registrado, volver al paso 2 tras comprobar que no queda otro monitor activo. Si el lector ya creó start.txt, detenerse y conciliar marcas antes de cualquier reintento. No borrar archivos ni fabricar permisos.

## Verificación

La compilación externa de referencia usó ECJ y JForex API 4.9.8 locales. Se comprobó la identificación real del PID y la lectura de contadores de Windows. Con un proveedor simulado, aislado de JForex y sin red, se verificaron las 34 autorizaciones consecutivas, el resumen, el rechazo de Live y Remote, la caducidad, la ausencia del monitor y la prohibición de repetir el intento. Retirando la señal de autorización tras el inicio se reprodujo WAIT_PERMIT seq=1 NO_PERMIT_10S sin envíos. Las pruebas no aportan cobertura histórica. R2 todavía requiere su primera ejecución real desde Desktop. Se mantienen las 17 fechas pendientes, la muestra del 14/01/2020 y el bloqueo del lote completo.
