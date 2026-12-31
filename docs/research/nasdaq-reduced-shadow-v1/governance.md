# Propuesta de enmienda · enero de 2027

**Pendiente de decisión expresa de Santiago.** Alcance de la autorización del
30/12/2026 limitado a preparar y probar sin datos reales. No consume reservas.
El [mandato 0034](../../decisions/0034-adopt-economic-decision-system-mandate.md)
no otorga derechos de acceso. Sigue vigente [CoverageBlocked](../nasdaq-reduced-buy-v1/README.md).
El contrato de [etapa A](../nasdaq-reduced-buy-v1/prospective.md) proponía diferir
la lectura económica hasta el corte. Se propone sustituir esa cláusula solo
para el piloto por liberación diaria después del cierre, conciliación y revisión
técnica. Un evento sin sello válido solo permite comunicar la incidencia.

## Decisión propuesta

Evaluar la transferencia del único ajuste fijo de diciembre de 2025, con 2.909
etiquetas previas y 88 sesiones conocidas propias. Un mes permite detectar fallos
de recepción, custodia o medición y observar la selección frente a AlwaysBuy.
La dirección de las ganancias del mes no determinará la selección de la próxima
hipótesis. La supervisión diferida preservaría mejor el cegamiento. La visibilidad
diaria aporta valor al piloto técnico si se reconoce la exposición humana,
se conserva un solo modelo y se prohíbe cambiar la campaña por el saldo.

Se propone retirar del [cribado prospectivo anterior P-VAL-01](../nasdaq-quantitative-validation-protocol-v2.md)
exclusivamente estas 19 aperturas. Se sacrifica su independencia para ese cribado
y cualquier confirmación de desarrollos influidos por la lectura posterior.

| Enero de 2027 ET | Sesiones que se propone reasignar |
|---|---|
| Primera semana | 04, 05, 06, 07, 08 |
| Segunda semana | 11, 12, 13, 14, 15 |
| Tercera semana | 19, 20, 21, 22 |
| Cuarta semana | 25, 26, 27, 28, 29 |

El 1 y 18 son festivos. Fines de semana 2–3, 9–10, 16–17, 23–24 y 30–31.
Sin cierre abreviado entre las aperturas propuestas, conforme al
[calendario Nasdaq](https://www.nasdaq.com/market-activity/stock-market-holiday-schedule).
La [tabla ordinaria de Dukascopy](https://www.dukascopy.com/swiss/english/cfd/range-of-markets/)
sitúa la pausa invernal de USATECH a las 21:15–23:00 UTC. El cierre de contado
a las 21:00 UTC cabe en el horario ordinario. Exigir avisos fechados y suscripción
efectiva antes de cada fecha. Un recorte del CFD no altera el reloj de contado.
Una interrupción real conserva la decisión ya admitida y puede censurar su desenlace.

El [censo](census.json) detalla todas las aperturas, cierres y prefijos.
El primer contexto incluye 24 (abreviada), 28, 29, 30 y 31/12/2026. El 25 es
festivo. Solo O del 24, C del 30 y O más siete cierres del 31 se necesitan
el día 4. Los ordinales se desplazan una apertura cada sesión. El 28 y 29 se
usan posteriormente. El piloto requiere permiso para los prefijos de diciembre
incluso si otra investigación tenía permiso propio. Prohibido leer, modificar
o reutilizar las autorizaciones, fuentes privadas o resultados de RidgeDec31.

- No hay sustituciones. Si el paquete no está autorizado y listo antes del
  primer preflight, caduca esta propuesta. Volver a decidir sin reconstruir días.
- Mantener reservado el resto de P-VAL-01. Registrar exposición de los contextos
  solapados. Del 1 al 5 de febrero un contrato con cinco antecedentes podría
  depender de enero. Exigir revisión antes de alegar independencia. No reasignar
  ni consultar febrero. Embargo del 01 al 09/01/2028 y P-HO-01 del 10/01/2028
  al 04/01/2030 intactos.
- Ninguna fecha del piloto se incorpora automáticamente a entrenamiento,
  Development, Validation o promoción. Ante revelaciones registrar destinatario,
  fecha, contenido y análisis influidos. El carácter prospectivo solo se sostiene
  respecto al modelo congelado con decisión acreditada a tiempo.

## Datos y permisos pendientes

JForex4 Demo local, `USATECH.IDX/USD` M1 Bid y Ask. Mantener la
[interpretación acotada de uso privado](../nasdaq-raw-archive-v1/execution.md)
y confirmar que siguen aplicando las condiciones de la cuenta y el proveedor.
Sin redistribución, scraping, endpoints de órdenes ni derechos comerciales
presuntos. Aprobación futura específica para recepción, conservación privada
hasta la conciliación y revisión conjunta, y política de retención posterior
acordada antes de habilitar. Sin copia de precios en Git o servicios externos.

En cada jornada se acreditan de nuevo 10 parejas de contexto en preapertura,
30 de apertura y dos extremos, también ante abstención. Máximo 798 parejas
(1.596 lados), 711 minutos distintos, 87 repeticiones de contexto programadas.
380 consultas lógicas históricas de un lado y 608 eventos bilaterales
seleccionados. El flujo suscrito de JForex puede entregar eventos adicionales
que se descartan. Cero sondeos adicionales o reintentos. Con una sesión previa
abreviada serían 39 parejas, supuesto ajeno a estas 19 sesiones.
Sin recorrido completo, MAE intradía ni simulación de fills.

## Custodia y prueba externa

Santiago autorizaría el censo y conservaría el expediente de liberación.
Separar funcionalmente captura, custodia y verificación bajo permisos locales
mínimos. El supervisor conserva evidencia privada en un directorio por modelo
y fecha. El custodio mantiene una segunda copia en otra raíz privada controlada,
verifica recibos, guarda por separado los hashes terminales y congela el registro
de accesos. Requerir copia independiente del disco principal o respaldo cifrado
ya disponible antes de arrancar. Verificar restauración. Sin independencia
organizativa atribuida. El segundo verificador reproduce bajo un rol separado
antes de liberar el parte. Si esos controles no están disponibles, no activar.

Los JSON de cada intento se crean en exclusiva con escritura sincronizada y
relectura en dos raíces. Encadenamiento SHA-256 de eventos y jornadas. Las
copias son detectables ante alteración al contrastar el índice externo. No
garantizan almacenamiento físicamente inmutable. El índice diario debe quedar
fuera del control de escritura del monitor. Un fallo de copia, sello o cadena
detiene la liberación. Conservar ambas copias, aislar, investigar y registrar
exposición. Sin reintento, sustitución ni corrección silenciosa. Solo se admite
la lectura de un prefijo interrumpido con su último hash acreditado.

Propuesta de anterioridad a coste cero mediante [FreeTSA](https://freetsa.org/index_en.php)
y [RFC 3161 con OpenSSL](https://docs.openssl.org/3.2/man1/openssl-ts/).
Un máximo de 19 solicitudes de campaña y una prueba técnica previa. Sin reintentos. Envío futuro
solo tras permiso explícito mediante HTTPS a `https://freetsa.org/tsr`.
La consulta contiene la huella SHA-512 de un compromiso con dominio separado,
encadenado al recibo privado con sal aleatoria de 256 bits, más nonce.
El proveedor observaría la IP y el momento de conexión. Nunca recibe identidad
del candidato, decisión, datos, sal, documentos, credenciales ni claves.

Validar previamente las huellas de OpenSSL, raíz y firmante, procedencia,
vigencia y estado de revocación. Preservar el expediente de confianza, TSQ y
TSR. Comprobar cadena, firma, desafío e impronta. Exigir que todo el intervalo
de la hora firmada, incluida precisión de impresión y ±500 ms declarados,
quede dentro de [10:00,10:01) ET y que la verificación local finalice antes
de las 10:01. Rechazar cualquier fallo, tiempo ambiguo o formato desconocido.
La [política pública](https://freetsa.org/freetsa.html) indica servicio sin
garantía de disponibilidad, precisión o latencia, máximo una solicitud por segundo
por IP. La evidencia atestigua la existencia del compromiso, sin certificar la
veracidad del feed. Antes de activar, verificar compatibilidad con una prueba
inerte incluida en la propuesta de aprobación, fuera del cupo
de mercado. No se ha contactado al servicio de sellado.

## Cierre y decisión

Corte fijo al finalizar el 29/01/2027 y su conciliación. Suspender antes por
revocación, seguridad, integridad o incumplimiento de permisos. Registrar ausencias,
sin extender el mes. No detener ni prolongar por rentabilidad. Política conocida
= abstenciones válidas + BUY resueltas. Las 19 aperturas forman el denominador.
Con el 95 % histórico se necesitarían las 19. Mantener resolución ≥90 %, las
60 resueltas y 30 bloques informativos históricos como exigencias formales que
un mes no satisface. Sin reinterpretar cobertura histórica. El [análisis de
detectabilidad](../nasdaq-economic-information-sufficiency-v1.md) ya sitúa el
efecto detectable frente a AlwaysBuy por encima de 11 pb/sesión incluso en el
escenario de 260 observaciones comparables. Las 19 ofrecen información técnica
y estimaciones descriptivas con alta incertidumbre.

Exigir para recomendar continuidad técnica que toda decisión publicada sea
reproducible y puntual, que el censo y los comparadores estén conciliados y
que no quede ningún fallo de custodia pendiente. Con incidencias, resolverlas
antes de una nueva decisión humana. Un mes favorable o adverso no autoriza
ajustes, prolongación automática, validación financiera ni Demo 1.1.
