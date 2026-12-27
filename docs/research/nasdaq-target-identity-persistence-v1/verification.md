# Verificación final · 26 de diciembre de 2026

La firma separada de [I/J](custody.md) fue válida para el registro
`3ac675ed32ee8d3f8b3573f5dabb6c8c375ff1da89f738c8afaba115ecc9a445`.
Se comprobaron 45 archivos, operador, manifiesto y seis destinos antes
de iniciar. No se usó una autorización anterior para abrir precios.
El SHA-256 de la firma es
`9af9fb7786d8dbdf270a5eaddbd74dfe7bc9a2ecf5d01def1cf88450dd133404`.
El registro local de 27 archivos anterior a la firma tiene SHA-256
`e57863d99e581c7dd239db64337796ea5bd03d108339231da843fadd94cdf0c7`.
El único cambio a esos archivos tras la firma fue añadir al índice
README los enlaces y el resumen del resultado. Se mantienen los bytes
de código experimental, configuración y controles. Los nuevos archivos
incluyen los resultados, el informe y pruebas sobre las tablas finales.

## Integridad y ejecución

- Dos pasadas independientes del cálculo en la misma muestra expuesta.
  Se verificaron el orden, los hashes previos de cada cohorte, los
  diez registros de acceso y los 583 pares de archivos de sesión.
  Cada fecha reata sus seis filas de control, gestión anterior y registro
  E/F/G. La [prueba de reproducción](p1-reproduction.json) conserva las
  puntas de cadena, los hashes del ejecutable y los sellos de cierre.
- La regeneración de las 13 tablas de P1 desde los resultados firmados
  verificó sus bytes sin una tercera apertura de precios. Las doce tablas
  de Development también se reprodujeron. [SHA256SUMS](SHA256SUMS) usa
  texto LF. Las tablas detallan coordenadas derivadas y registros de
  investigación, sin paquetes de cotizaciones originales.
- Se aplicaron mínimos de 10.240 MiB de disco, 3.072 MiB de RAM y
  6.144 MiB de margen de compromiso. Muestreo cada cuatro segundos
  durante las cargas supervisadas. Las dos pasadas de P1 registraron
  mínimos de 23.060, 3.175 y 9.080 MiB respectivamente. La generación
  de tablas registró 24.190, 3.158 y 9.255 MiB. El margen físico fue
  estrecho. No se alteró la configuración de la estación.
- Durante la verificación posterior se observaron dos recibos nuevos
  del collector original. El 25637 registra indisponibilidad y el 25638
  recuperación. Se verificaron los enlaces y hashes de las sondas desde
  el 25636. El diario de MT5 registró además reconexión y sincronización
  sin posiciones ni órdenes en ese instante. El último encabezado M1
  sigue en 2026-12-24 20:13 nativo. La integridad de estos registros
  no acredita frescura ni conectividad continua. No constituyen entradas
  del análisis histórico.
- Se comprobaron el manifiesto operativo y los hashes de las publicaciones
  y sus recibos de frontera para las siete fechas prospectivas de diciembre.
  Sin cambios en la Demo, MT5, collector, estrategias activas, tareas ni
  admisión temporal. Ejecución de MoneyWay deshabilitada. Windows Update
  y CBS conservaban indicadores pendientes. No se reinició Windows.

## Validaciones e incidencias

La [regresión previa](custody.md) se completó antes del acceso. Tras
P1, dos intentos de repetir la solución completa se detuvieron en
integración por RAM disponible de 2.989 y 2.886 MiB. El monitor detuvo
solo los procesos de esas pruebas. Domain y Application habían concluido.
Se ejecutaron las suites restantes en secuencia sobre los mismos
binarios. Un límite experimental de 384 MiB al heap administrado de
pruebas produjo cinco fallos de integración. La salida conservada
muestra excepciones de memoria en las trazas disponibles. Tras
recuperarse el margen físico se retiró ese límite local y se repitió
la suite completa de integración con un procesador, conservación de
memoria 6 y las guardas de la estación activas. Mínimos de esa ejecución
de 23.786, 3.668 y 9.256 MiB. Ningún ajuste de estrategia, de datos,
de validadores, de aserciones o de umbrales de seguridad.

| Última ejecución completa de cada suite | Pasaron | Fallaron | Omitidas |
|---|---:|---:|---:|
| Domain | 228 | 0 | 0 |
| Application | 3.640 | 0 | 0 |
| Integración | 1.289 | 0 | 17 |
| Backtesting | 45 | 0 | 0 |
| Python | 109 | 0 | 0 |

Las 17 omisiones condicionadas al entorno ya existían en la regresión
previa. No se contabilizan como aprobadas. Las once pruebas Python
focalizadas incluyen seis reconciliaciones de resultados publicables.
Se comprobó unicidad, órdenes de tiempo, conjuntos de IDs, riesgo,
ausencia de pierna ficticia, cambios de escenario, vetos, totales
anuales y conservación de la censura. Las validaciones por separado
no se vuelven a sumar a los totales.
