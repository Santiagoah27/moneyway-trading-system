# Nasdaq Independent Historical Dataset Qualification V1

**Estado: Prepared_PendingOwnerApproval.** Revisión de metadatos al
3 de diciembre de 2026 para el
[protocolo cuantitativo V2](nasdaq-quantitative-validation-protocol-v2.md).
Sin nuevas cohortes calificadas. Sin acceso a OHLC, indicadores o
resultados protegidos, consultas al terminal ni exportaciones nuevas.

## Evidencia y exposición

Se contrastaron las tres entradas del registro de autorización, sus
límites de origen y calentamiento, las exclusiones en código, los
manifiestos de adquisición H4/H1/M5/M1 y el inventario documental de
expedientes locales. Se verificaron los SHA-256 de los ocho manifiestos
de julio y agosto y sus referencias al hash original, sin abrir precios.
Octubre es el paquete legado; su manifiesto documenta una adquisición,
y el registro no contiene pins de fuente para ese paquete legado.

| Fuente conocida | Estado | H4 / H1 / M5 / M1 devueltos según manifiesto |
| --- | --- | --- |
| Julio 2026, 21 fechas | Development, incluido su calentamiento | 137 / 525 / 6 300 / 31 499 |
| Agosto 2026, 21 fechas; solicitud desde 29 jul. | Development, incluido su calentamiento | 144 / 552 / 6 624 / 33 120 |
| Octubre 2026, 22 fechas; solicitud desde 24 sep. | Development legado, incluido su calentamiento | 162 / 621 / 7 452 / 37 260 |

Los manifiestos identifican OANDA_Global-Demo-1 y US100. Los conteos
documentan filas devueltas, con completitud por sesión pendiente fuera
del alcance de esta auditoría. Junio contiene fechas de revisión,
Development (23), protegidas (25 y 30) y mentor (29). También se
excluye el 8 de septiembre, expuesto al mentor. No abrir el 23/24 de
noviembre ni sus ventanas reservadas. Las sondas/capturas técnicas de
noviembre y diciembre y sus prefijos quedan en la lista de exposición
a contrastar. La sonda documentada del 10 de noviembre llega al 6 de
noviembre 08:00 nativo en H4. Las adquisiciones, prefijos parciales y
resultados previos no se convierten en muestras independientes.
[Registro y autorización](../decisions/0030-authorize-retrospective-development-datasets.md) ·
[Primera sonda auténtica](../market-data/mt5-first-real-acquisition.md).

## Retención y cohortes propuestas

OANDA Global Markets documenta la descarga desde servidores MT5 y que
la profundidad depende de la resolución. No se encontró garantía de
fecha inicial o retención por periodo para US100 en el servidor Demo
exacto. La primera fecha de servidor en MT5 es por símbolo, aun cuando
se solicite con un timeframe. La primera fecha de serie y su
sincronización son comprobaciones útiles del terminal; la cobertura
exacta se comprueba por rango y resolución. Distinguir una limitación
del servidor de una descarga incompleta, estado no sincronizado o
límite local de barras. Una sola muestra o una copia posterior
no acredita disponibilidad histórica efectiva.
[OANDA MT5](https://help.oanda.com/bvi/en/faqs/mt5-user-guide-bvi.htm) ·
[Propiedades de serie MT5](https://www.mql5.com/en/docs/constants/tradingconstants/enum_series_info_integer) ·
[CopyRates](https://www.mql5.com/en/docs/series/copyrates).

| Cohorte, fechas Bogotá inclusivas | Fechas nominales | Calificación al 3 dic. |
| --- | ---: | --- |
| H-FWD-01, 3–5 nov. 2026 | 3 | Pendiente. Ausencia de uso para ajuste en el inventario, sin prueba de cobertura o independencia. Preferida por ser posterior a Development cuantitativo. |
| H-RETRO-01, 4–29 may. 2026, lunes a viernes | 20 | Pendiente. Sin exposición localizada y sin manifiesto US100 para este tramo. Retrospectiva anterior a Development. |
| H-RETRO-02, 5 ene.–24 abr. 2026, lunes a viernes | 80 | Propuesta de ampliación retrospectiva, sujeta a auditoría de rangos y cobertura. |
| H-RETRO-03, 1 oct.–31 dic. 2025, lunes a viernes | 66 | Propuesta de prueba de retención por año en el extremo más reciente de 2022–2025. |
| H-RETRO-04, años calendario 2022–2025, lunes a viernes | 1 043 | Techo de expansión anual, **incluye** H-RETRO-03. Ningún año calificado. Ejecutar primero comprobaciones de rango y luego autorizar por año. |

H-FWD-01 y H-RETRO-01 conservan los rangos de solicitud de V2.
Para H-RETRO-02, solicitar prefijo desde 1 ene. 2026 00:00 Bogotá y
terminar el 24 abr. a las 11:30. Para H-RETRO-03 y los lotes anuales,
solicitar hasta siete días de calendario de prefijo antes del primer día
de puntuación, sujeto al inicio del tramo continuo y al registro de
exclusiones. Un prefijo compartido se declara y cuenta una vez como
fuente. Nunca se autoriza por herencia de otro lote. Si el inicio está
censurado o invade un rango excluido, abstenerse hasta disponer de
evidencia suficiente dentro del rango autorizado. Retener cierres
documentados y fechas indisponibles en el ledger, sin reemplazos.
En particular, que H-FWD-01 preceda a la sonda del 6 no demuestra
independencia de prefijos de otras adquisiciones o accesos humanos.

US100 es el CFD nativo del broker. NQ/MNQ, el índice al contado, QQQ y
símbolos de terceros como USTEC no sustituyen su OHLC, sesión,
horario, bid/ask ni evidencia de publicación. Con autorización
separada podrían servir para verificar herramientas o estudiar
transferencia como otra fuente. Si falta M1 pero hay H4/H1/M5, se
puede documentar cobertura de esas etapas; la cadena MTF completa y el
resultado simulado siguen indisponibles.
[OANDA Global Markets, índice CFD y formación de precio](https://help.oanda.com/bvi/en/faqs/index-cfds.htm).

## Calentamiento y volumen

El Worker congela un piso H4 de **40 horas hasta preparación**
con bar cierre exacto a las 08:00 Bogotá. El candidato persistente
usa todo el tramo contiguo autorizado anterior si comienza antes
del piso. Registrar la primera apertura del tramo, su frontera y la
cantidad de H4 cerradas visibles. Un hueco corta el tramo, y un comienzo
truncado de exportación no demuestra dónde inició. Los perfiles 1/1,
2/2 y 3/3 necesitan como mínimo 3, 5 y 7 H4 para una sola
vecindad, con cierre de su lado derecho observable. Eso no garantiza
pares ni direcciones confirmados. Bajo un reloj sin cierre exacto,
mantener la abstención. Los prefijos del runner son H1 desde 15 h
antes de preparación y M5/M1 desde 6 h antes, ambos hasta 11:30.
Exigir H1 completo en las ventanas de sesión y conservar huecos
M5/M1 como límites. No interpolar, heredar estado tras huecos ni
convertir la hora nominal en hora observada.
[Candidato persistente](nasdaq-h4-persistent-episode-v1.md).

| Presupuesto continuo a 24 h, sin cierres | H4 | H1 | M5 | M1 |
| --- | ---: | ---: | ---: | ---: |
| H-FWD-01 + H-RETRO-01, con prefijos de V2 | 218 | 871 | 10 440 | 52 200 |
| H-RETRO-02, 110 días de puntuación calendario | 660 | 2 640 | 31 680 | 158 400 |
| H-RETRO-03, 92 días calendario | 552 | 2 208 | 26 496 | 132 480 |
| 2022–2025, 1 461 días calendario | 8 766 | 35 064 | 420 768 | 2 103 840 |

Las tres filas de ampliación presupuestan días calendario completos,
antes de prefijos. Siete días adicionales por lote añaden hasta 42 H4,
168 H1, 2 016 M5 y 10 080 M1. Los volúmenes reales dependen de
retención y horarios, con las fechas sin mercado aún en la lista
nominal. A 64–128 bytes por fila como estimación de almacenamiento,
2022–2025 necesitaría aproximadamente 164–329 MB de datos sin
informes, formatos de texto ni copias de custodia. Hacer un lote mensual
o trimestral primero, revisar metadatos y dimensionar almacenamiento
con el formato observado. No adquirir ticks en la primera fase.

## Autorización y ejecución bajo custodia

1. El propietario debe aprobar explícitamente el custodio, servidor Demo,
   símbolo, H4/H1/M5/M1, cohortes/rangos nativos y Bogotá incluyendo
   prefijos, cuota de adquisición, destino aislado y alcance de
   divulgación. Aprobar primero H-FWD-01 y H-RETRO-01 si convienen.
   Cada ampliación requiere alcance explícito. La aprobación excluye
   órdenes, credenciales live, acceso a Validation/HeldOut existentes,
   apertura de resultados y cambios al colector.
2. Sellar lista de fechas y contrastar registros de acceso, rangos de
   exportaciones y revisión humana externa bajo los tres offsets. El
   operador de esta revisión no acreditó custodia independiente ni
   ausencia de exposición fuera del inventario local. El custodio
   independiente debe tener acceso exclusivo a los bytes hasta la
   apertura aprobada. Sin separación real, registrar
   IndependenceUnverified y limitar cualquier conclusión a cobertura.
3. Tras autorización, usar la interfaz MT5 de solo lectura y el
   exportador CopyRatesRange existente bajo el alcance del custodio.
   Registrar por timeframe identidad, rango solicitado, sincronización,
   errores, política efectiva de barras, fecha mínima/máxima nativa,
   conteos, duplicados, huecos, cortes y SHA-256. La respuesta de
   cobertura publica solo metadatos. Si para comprobar el rango la
   API devuelve OHLC, estos bytes quedan aislados y sin acceso del
   equipo de estrategia. No arrancar otra terminal, tocar configuración
   ni intervenir el colector como parte de esta calificación.
4. Calificar un rango solo con fuente y exposición acreditadas,
   cobertura real de los cuatro timeframes y límites causales explícitos.
   Para análisis posterior, autorizar la apertura y usar el adaptador
   aislado de V2 tras probarlo con fixtures. No ampliar el registro
   Development ni pasar estos archivos al comando limitado a sus tres
   paquetes.

**Ruta próxima:** custodiar y comprobar primero noviembre; si falla
retención o cobertura, mantener el motivo y comprobar mayo como
cohorte anterior independiente. Tras esos resultados de metadatos,
presupuestar enero–abril o el trimestre 2025, sin inspeccionar rendimientos
para escoger un período. Si M1 nativo no se conserva, preservar las
abstenciones históricas y avanzar observación prospectiva autorizada.
El protocolo confirmatorio futuro, las exclusiones existentes y la
estrategia quedan intactos. CanonicalAdmissionPermitted=false.
OperationalSignal=false.
