# Nasdaq Quantitative Validation Protocol V2

**Estado: Prepared_PendingOwnerApproval.** Propuesta del 3 de diciembre
de 2026 que revisa el [protocolo cuantitativo V1](nasdaq-quantitative-validation-protocol-v1.md).
Mantiene congelado EXP-NQ-CONSOLIDATED-RESEARCH-V1 v1.0.0, commit
7ca22555ad604d83cae1bcebee8fc8d1368a81f7, manifiesto SHA-256
ca3f6236fa3956564cf16a59a547b6358a017de91f70392e43d3f93d0c9d1ccd.
El 18 de diciembre se informa el alcance de preparación alcanzado.
La confirmación financiera sigue su propio calendario.

## Cohortes y exposición previa

Se revisaron el registro de paquetes Development, sus rangos de
calentamiento, la función de exclusiones, los nombres de expedientes
locales y la documentación de adquisiciones. La revisión se limitó a
metadatos. Development cuantitativo comprende 64 fechas de julio, agosto
y octubre. El paquete de octubre termina el 31 de octubre a las 00:00
en coordenadas nativas antes de aplicar offsets. También existe
Development documental del 23 de junio y de noviembre/diciembre.
El registro conserva el 22, 24 y 26 de junio como revisión, el
25 y 30 de junio y el 23 y 24 de noviembre como fechas protegidas,
y el 29 de junio y 8 de septiembre como expuestas al mentor.
La sonda del 10 de noviembre incluye H4 desde el **6 de noviembre
08:00 nativo**. Acredita ese extracto, con alcance insuficiente para
establecer la retención de series completas. Diciembre 3 es evidencia
operativa conocida, fuera de las nuevas cohortes.
[Registro Development](../decisions/0030-authorize-retrospective-development-datasets.md) ·
[Primera adquisición MT5](../market-data/mt5-first-real-acquisition.md).

| Cohorte propuesta | Fechas Bogotá | Alcance |
| --- | --- | --- |
| H-FWD-01 | 3, 4 y 5 nov. 2026 | Tres fechas posteriores al Development cuantitativo. Avance cronológico con adquisición retrospectiva. |
| H-RETRO-01 | 4–29 may. 2026, lunes a viernes | Veinte fechas anteriores a Development. Prueba retrospectiva independiente si califica. |
| P-OBS-01 | 9–17 dic. 2026, lunes a viernes | Siete oportunidades de observación prospectiva, sujetas a autorización y condiciones operativas. |
| P-VAL-01 | 4 ene.–31 dic. 2027, lunes a viernes | Hasta 260 fechas futuras de screening prospectivo. |
| P-HO-01 | 10 ene. 2028–4 ene. 2030, lunes a viernes | Hasta 520 fechas futuras. Embargo del 1 al 9 de enero de 2028. Apertura condicionada a selección y potencia. |

En las ventanas históricas propuestas no se encontró uso previo para
ajuste en el inventario revisado. **La independencia aún requiere
confirmación.** Antes de leer precios, un custodio debe contrastar los
límites nativos y su proyección bajo UTC, UTC+3 y UTC+2, incluido el
calentamiento, con registros de acceso, exportaciones y exposición humana
fuera del repositorio. Excluir del reclamo independiente cualquier fecha
con conflicto o exposición desconocida. Registrar cierres documentados,
datos faltantes y exclusiones, sin sustituir fechas ni agrupar las dos
cohortes históricas. Sus resultados no eligen un carril para P-HO-01.
Si el calendario prospectivo vence antes del preregistro, fijar nuevas
fechas futuras en una versión posterior. Ninguna fecha propuesta se
registra o se declara observada mediante este documento.

### Adquisición histórica acotada

- H-FWD-01 solicita desde el **1 nov. 17:00 Bogotá** hasta el
  **5 nov. 11:30 Bogotá**. H-RETRO-01 solicita del
  **27 abr. 00:00 Bogotá** al **29 may. 11:30 Bogotá**. Puntuar solo
  las fechas de la tabla. Registrar los límites nativos y comprobar
  solapamientos bajo las tres hipótesis antes del acceso. El 2 de
  noviembre queda fuera de puntuación cerca del cambio de reloj.
- Tras autorización, comprobar identidad OANDA_Global-Demo-1 / US100,
  sincronización y primera fecha por serie. El custodio realiza un
  export controlado CopyRates H4/H1/M5/M1 y publica primero conteos,
  aperturas extremas nativas, errores, huecos y hashes, sin OHLC ni
  desenlaces para el equipo. Ni los metadatos de primera fecha ni la
  sonda de noviembre prueban cobertura en las ventanas propuestas.
  La retención de OANDA está pendiente de verificar.
  [SeriesInfoInteger](https://www.mql5.com/en/docs/series/seriesinfointeger) ·
  [CopyRates](https://www.mql5.com/en/docs/series/copyrates).
- Presupuesto bruto de ambos intervalos, sin cierres y con redondeo por
  bloque: unas 218 H4, 871 H1, 10 440 M5 y 52 200 M1. Verificar
  el prefijo H4 contiguo al corte de preparación, H1 original completo
  de Asia/Londres, M5 y M1 hasta la última decisión o resolución y el
  corte exclusivo de 11:30. Registrar abstención por huecos y
  calentamiento insuficiente. La disponibilidad nominal de velas se
  modela separadamente para cada reloj. No acredita hora UTC de mercado,
  primera disponibilidad o finalidad. El plan histórico inicial no
  requiere ticks para su reclamo técnico.
- El comando consolidado actual admite tres digests Development.
  Hace falta un adaptador de investigación aislado con registro
  aprobado y pruebas sintéticas de exclusión y corte. Mantener el
  allowlist Development y las particiones protegidas intactos. La
  aprobación del protocolo y la autorización de adquisición y lectura
  son pasos separados.

## Metodología y decisiones cuantitativas

**Familia.** Seis brazos H4 (tres perfiles en cada brazo de dirección y
escenario), dos modelos de entrada y 18 carriles SL/TP por brazo y
modelo. Los dos brackets con TP congelado aportan 6 cada uno
(3 SL × 2 TP). Las dos variantes de TP estructural aportan 3 cada una
(3 SL activos × 1 TP). Son **6 × 2 × (6+6+3+3) = 216** pruebas
primarias máximas con FVG opcional y un reloj principal. Fijarlo por
evidencia independiente antes de abrir Validation. Los otros relojes
son sensibilidad y comparten eventos. H1 y FVG obligatorio son
comparadores descriptivos. Mantener Holm unilateral al 5%, con p=1
para carriles no elegibles, y una sola prueba confirmatoria en HeldOut.

**Equivalencia.** Se auditó el manifiesto de composición. Los perfiles,
ramas, tiempos y políticas de bracket codifican diferencias de
comportamiento. No hay reducción semántica acreditada entre los 216.
Se admite deduplicar aliases si antes de abrir Validation se demuestra
identidad de inputs y función en todo el dominio, incluyendo selección,
tiempo causal, abstención, reserva, ejecución y costes. Los trades
coincidentes o correlacionados de Development no demuestran equivalencia.
Deduplicar por identidad de mercado, símbolo, fecha, realineación y lado
dentro de cada carril. Mantener la reserva y los empates existentes.
No sumar resultados entre carriles. Llevar el historial de ensayos
previos. DSR y PBO/CSCV conservan uso diagnóstico en investigación,
sujeto a registros suficientes y series comparables.
[DSR](https://davidhbailey.com/dhbpapers/deflated-sharpe.pdf) ·
[PBO](https://www.davidhbailey.com/dhbpapers/backtest-prob.pdf).

**Magnitud y potencia.** +0,02 R/sesión en V1 equivalía a +0,20 R/intento
con 10% de incidencia supuesta y +0,04 daba una diferencia de diseño
de +0,02 sobre aquel umbral. La incidencia, los costes y la
materialidad de esos valores no están acreditados. V2 propone
**H0: media neta por sesión ≤ 0** para estudiar evidencia de positividad
neta. +0,01, +0,02 y +0,04 R/sesión son escenarios de planificación.
Se propone **+0,02 R/sesión y 80% de potencia** como diseño de
referencia. Un mínimo económico adicional requeriría una justificación
de costes y producto antes del registro.

Con las desviaciones 0,20–0,475 R/sesión, inflación por dependencia
1,25 y cobertura 95% de V1, ese contraste requeriría **814–4 589
fechas** para una prueba confirmatoria. Reducir a la mitad el efecto
cuadruplica la necesidad y duplicarlo la reduce a un cuarto, antes de
redondear. Los 260/520 son presupuestos de calendario, no muestras
garantizadas para el 80%. Las 23 fechas históricas sirven para
cobertura e integridad. Estimar, antes de HeldOut, variabilidad,
dependencia y cobertura para el carril fijado, con efecto objetivo
congelado y sin usar precios HeldOut. Si la proyección es insuficiente,
mantener HeldOut cerrado. Un aumento requiere nuevo preregistro y
fechas futuras, sin extender una prueba por sus resultados.

**Inferencia y costes.** Mantener bootstrap móvil de V1, 49 999
réplicas, bloques contiguos de 5 y sensibilidad de 10 sesiones, semilla
fija e índices comunes entre carriles. Mantener pisos confirmatorios de
95% cobertura, 90% resolución, 60 desenlaces y 30 bloques no solapados
informativos, subordinados al cálculo de potencia. El estimando es R
neto por sesión elegible y la abstención observable vale cero.
Publicar por carril media condicional por trade, PF, drawdown e
intervalos. Faltantes, incompletos y SL/TP ambiguos conservan sus
estados y límites adverso/favorable solo si son verificables. Mantener
escenarios bruto, base P50 y estrés P90 de V1. Verificar bid/ask,
comisiones, contrato, tick, moneda, distancias y evidencia de latencia
y deslizamiento de la fuente exacta antes de confirmar P&L neto.
La observación puede reunir bid/ask y latencia de adquisición, con
fills pendientes. [Método y costes V1](nasdaq-quantitative-validation-protocol-v1.md).

**Selección y cierre.** En Validation prospectiva, aplicar los pisos y
Holm. Exigir que el límite inferior unilateral bajo estrés supere
cero con ambos bloques. Ordenar por p ajustado ascendente, límite
inferior de estrés descendente y luego ID ordinal. Congelar un
solo carril antes de HeldOut. En HeldOut, PASS financiero exige
potencia de diseño ≥80%, evidencia de costes y causalidad, y límites
inferiores netos unilaterales del 95% superiores a cero en base y
estrés, robustos al bloque alterno y a los límites adversos verificables.
FAIL por violación de integridad o por límite superior no positivo con
evidencia suficiente, incluso usando el límite favorable verificable.
INCONCLUSIVE por baja potencia, falta de muestra, costes, reloj u orden,
incertidumbre material o resultados sensibles a supuestos. Una
afirmación de concordancia humana requiere etiquetas independientes
y los pisos de V1. No probar un sustituto en el mismo HeldOut.

## Gates y calendario inmediato

| Gate | Criterio |
| --- | --- |
| **A. Evaluación histórica de investigación** | Autorización, aislamiento y procedencia, hashes repetibles, 100% de causalidad bajo el modelo declarado y ledger de las fechas. Puede informar cobertura parcial y abstenciones con resultados preliminares. |
| **B. Paper prospectivo de solo observación** | Autorización separada, identidad Demo, corte, recibos y primera disponibilidad, salida aislada y cero órdenes. Sin estimación causal de reloj y calentamiento suficiente se limita al diagnóstico de adquisición y se abstiene de decisiones dependientes de sesión. La potencia financiera no bloquea observación. |
| **C. Demo supervisada futura** | Aprobación independiente de versión, seguridad, alcance y ejecución. Evidencia temporal, reglas y límites de riesgo aprobados, costes verificables y calificación operativa de recuperación del proveedor. B y el cierre del 3 de diciembre no satisfacen por sí solos este gate. |
| **D. Confirmación de positividad neta** | Preregistro, cronología protegida, muestra y potencia, costes y PASS financiero de un carril en HeldOut. |

Identidad dudosa, hash roto, acceso fuera de partición y causalidad
insuficiente bloquean el consumo afectado. La calibración de costes,
la cobertura, la tasa de eventos y la potencia se pueden investigar
durante B. No atribuir finalidad ni UTC autenticado a Windows Time o
a la adquisición nominal. No se habilita Demo ni se genera una orden
por alcanzar un hito del calendario.

| Fecha objetivo de 2026 | Entrega condicionada |
| --- | --- |
| 3–4 dic. | Revisar aprobación, custodio y exposición. Sellar fechas y rangos, o registrar el bloqueo antes de acceso. |
| 7–8 dic. | Si se autoriza, verificar disponibilidad por timeframe con salida ciega de metadatos y preparar el adaptador aislado con fixtures. |
| 9–11 dic. | Si A cumple sus requisitos de entrada, evaluar las cohortes por separado. Iniciar P-OBS-01 solo con autorización y B satisfecho. |
| 14–17 dic. | Continuar observación autorizada, auditar cortes y reunir evidencia de bid/ask y costes. |
| 18 dic. | Publicar estado separado de A/B/C/D y congelar el ledger. Las carencias de Demo o potencia quedan explícitas. |

## Aprobación previa

- [ ] Aprobar cohortes, rangos, exclusiones y custodio tras revisar
      exposición, incluidos los prefijos.
- [ ] Aprobar criterios A/B/C/D, nulo cero, potencia, Holm y abstenciones.
- [ ] Autorizar por separado adquisición histórica y prospectiva de solo
      observación, sin órdenes ni credenciales live.
- [ ] Verificar fixtures y firmar registro y hashes antes de leer cada
      partición. Autorizar HeldOut solo tras congelar el carril y
      acreditar la potencia.

Pendientes: independencia y retención verificadas, adaptador aislado,
autorización de adquisición, evidencia causal de reloj, costes/fills
y muestra confirmatoria. Los registros anteriores quedan intactos.
CanonicalAdmissionPermitted=false. OperationalSignal=false.
