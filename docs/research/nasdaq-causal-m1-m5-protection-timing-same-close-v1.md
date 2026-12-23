# Nasdaq · Sincronización de protección M5 y realineación M1 V1

`EXP-NQ-M1-M5-PROTECTION-TIMING-SAME-CLOSE-V1` · Development ·
`candidate` · `human_validation_required`. Base
`fb9e199a74fcdc7ac9627101b6ec873f695bf5c5`.

**Decisión experimental.** P1 permite observar el inicio de una corrección
mientras se espera el SL. T1 permite decidir al disponer de las dos evidencias
cerradas cuando son requisitos conjuntos. La entrada sigue diferida y exige
protección válida. La coincidencia horaria no prueba precedencia, cotización
ejecutable ni recepción simultánea. Una dependencia de orden estricto o un
conflicto material siguen impidiendo usar la igualdad.

La persistencia explica las fechas adicionales frente a V4. P y T cambian
la elección de intento y el precio en fechas ya recuperadas. La ventaja
bruta de T1 depende por completo de una sola sesión conocida.

## Contrato y autoridad

La [fuente auditada, §§14–15](../strategies/nasdaq/strategy-specification.md)
distingue retroceso, realineación y elegibilidad. NQ-M1-003 hereda el cierre
de NQ-M1-002 en la cadena aprobada. Esto permite considerar requisitos de
entrada, incluido NQ-SL-001. La confirmación humana del concepto SL HL/LH
no determina el algoritmo de pivote ni exige que esté confirmado al iniciar
la corrección. La igualdad del hecho de señal tampoco adjudica una igualdad
SL/señal. Orden humano obligatorio, workflow y disponibilidad auténtica
siguen sujetos a ADR 0003, 0004 y 0025. ADR 0027–0032 delimitan la
investigación, ventanas y relojes. La variante opcional de FVG y el detector
de corrección siguen siendo hipótesis.

- [Continuación](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqOptionalContinuation.cs)
  y [detector](../../src/backend/MoneyWay.Application/Research/Nasdaq/M1RealignmentCandidate.cs)
  conservan identidad desde el disparador y `PullbackRangeReclaim`. Inicio
  efectivo es la apertura del cuerpo opuesto, reconocible solo al cerrarlo.
  `PullbackConfirmedAtUtc` registra esa primera observación. Exigimos otro
  intento tras la señal original, con observación anterior a su recuperación.
- [SL activo](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqActiveStructuralStop.cs)
  y [salida](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqStructuralExit.cs)
  evalúan estructura ya confirmada al corte. Se mantienen SL-A y TP-B
  [contextuales](nasdaq-m5-contextual-structural-stop-loss-resolution-v1.md).
  El umbral es el máximo entre la primera disponibilidad de protección y la
  del pivote seleccionado, incluso si cambió. La geometría se calcula al
  cierre elegido y se comprueba de nuevo para el precio modelado.
- [Persistencia](nasdaq-causal-setup-persistence-first-executable-realignment-v1.md)
  conserva oposición, soporte, origen IFVG, consumo de objetivo, pérdidas
  estructurales y cobertura. [SC](nasdaq-causal-sc-origin-structural-invalidation-v1.md)
  original conserva `ScInvalidationUndefined`. B1 y B2 mantienen sus vetos
  propios, incluida la apertura. Una invalidación simultánea domina. Una
  reserva rechazada consume el cupo. Sin reentrada.
- [Selector](../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqProtectionTiming.cs)
  usa el reloj nominal de Development UTC+3 proyectado a UTC. En Bogotá
  equivale a restar ocho horas a la coordenada nativa. La entrada exige
  disponibilidad conjunta antes de la apertura y ventana aún abierta.
  Una publicación de protección posterior al cierre efectivo M1 no rescata
  esa señal, aunque también se haya demorado la recepción M1. La evidencia
  tardía se ensaya en pruebas. El estudio histórico carece de sellos
  autenticados de recepción simultánea.

### Diseño emparejado y controles

Se reprodujeron V4 y persistencia antes de editar. El [protocolo](nasdaq-causal-m1-m5-protection-timing-same-close-v1-protocol.md)
fija 75 fechas, 152 claves, las ventanas [08:30,11:00) y [08:30,11:30)
Bogotá, dos objetivos y tres políticas SC. Son 48 celdas y 3.600 evaluaciones
fecha/celda sobre las mismas fechas. El resultado conocido de octubre excluye
una interpretación ciega. Sin Validation, HeldOut, H-RETRO-04 o datos nuevos.

P0 exige inicio desde el umbral. Como inicio < primera observación < cierre
de realineación, P0 implica T0. El efecto de T en P0 es estructuralmente
inidentificable. P0-T0 y P0-T1 reproducen C. P1-T1 reproduce B. P1-T0
permite inicio previo pero exige umbral estrictamente anterior al cierre.
No desplaza la señal descartada. Espera otro intento completo.

C contiene los prefijos necesarios hasta la primera decisión posible de
cada variante. Se leen cortes y vetos, sin usar la elegibilidad, geometría
o desenlace publicado para seleccionar. La reproducción enlaza los originales
en fechas con esperas, vuelve a escanear M1, calcula protección y geometría
para el intento elegido y aplica reserva y simulación existentes. Se reutiliza
V4 donde no hay espera. El contraste con B/C verifica intento, estado, geometría,
reserva y desenlace. Los originales se conservan íntegros. Se registra el
primer corte admisible aunque falle la geometría.

## Reconstrucción del 7 de octubre · BUY

Paquete Development de octubre
`6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b`.
Clave `20261007/LL/M1/1791391020`. Horas de Bogotá, precios en puntos.

| Corte | Evidencia disponible y decisión |
|---|---|
| 08:38 | Cruce LL 30991,6. Todavía falta confirmar el disparador. |
| 08:55 | SC alcista al cerrar en 30998,6 sobre 30995,0. Ancla M5/1791391500 abierta 08:45 con mínimo previo 30930,6. Objetivo de sesión B 31266,6. |
| 08:57 | Primera realineación 31007,2 sin SL activo. TP local inicial 31060,2. No se reserva. Tampoco hay protección en los cierres de 08:59 y 09:10. |
| 09:10 | La vela M5 abierta 09:05 deja 30976,6, por encima de 30930,6. La izquierda 09:00 tiene mínimo 30983,9. Falta la derecha. |
| 09:12–09:13 | Nuevo intento ligado al SC de 13:55 UTC, dirección Bullish, ventana correspondiente y apertura 14:12 UTC. Cuerpo 30995,2 → 30984,7, máximo 31000,6. |
| 09:14 | Cierre 30989,0 dentro del rango. Falta la recuperación y aún no cerró M5. |
| 09:15 | La derecha M5 abierta 09:10 cierra con mínimo 30984,2. HL estricto 1/1 confirmado. M1/1791393240 cierra en 31003,9 sobre 31000,6. Sin veto de origen, objetivo, soporte u oposición ni colisión pendiente. |
| 09:15 | P1-T1 admite el intento. Con SL 30976,6 y TP local intacto 31032,5 de la vela 08:55, riesgo de referencia 27,3 y recompensa 28,6. Reserva única. |
| 09:16 | Apertura 30994,4, conocida documentalmente al cierre 09:17. Riesgo 17,8 y recompensa 38,1. TP acreditado 09:21, +2,140449 R. |
| Alternativa | P0 descarta el inicio anterior y P1-T0 descarta la igualdad. Nuevo intento 09:15, observado 09:16, recupera 31009,1 a 09:17. Abre 09:18 a 31011,1 con el mismo SL/TP. +0,620290 R. |

La barra M1 de recuperación tiene mínimo 30989,2 y máximo 31009,0.
Ninguno consume el SL o el TP. La derecha M5 y M1 comparten cierre,
sin evidencia del orden intrabar. La primera reserva exige la interacción
P1 × T1. El caso no introduce excepciones por fecha en el algoritmo.

## Contribuciones adicionales frente a V4

Objetivo B. Cada celda muestra apertura Bogotá y R bruto. Las dos P0 coinciden.
Solo el 7 de octubre también añade una operación en A.

| Fecha | P0 | P1-T0 | P1-T1 | Atribución |
|---|---|---|---|---|
| 22 jul | 09:54 −1 | 09:43 −1 | 09:43 −1 | SC. Protección 09:30, pivote vigente 09:40. Inicio 09:35 y recuperación 09:42. P1 adelanta 11 min y conserva la pérdida. |
| 11 ago | 09:48 +0,417683 | igual | igual | IFVG. SL 09:30, inicio 09:42 y recuperación 09:47. Basta persistencia. |
| 25 ago | 10:12 +0,932551 | 09:53 +0,466270 | 09:53 +0,466270 | SC. Primera señal 09:48, nuevo cuerpo abierto 09:48 y observado 09:49. HL 29136,9 confirmado 09:50. Recuperación 09:52. P1 basta, con menor R. |
| 4 sep | 10:59 +0,650442 | igual | igual | Solo SC original. B2 invalida 10:20 y B1 10:35 antes de la protección 10:55. El IFVG distinto pierde el objetivo local. |
| 7 oct | 09:18 +0,620290 | 09:18 +0,620290 | 09:16 +2,140449 | La igualdad solo es utilizable con P1. |

El 13 de agosto sigue la reserva conflictiva de dos asociaciones a las
10:26, sin apertura. El 26 de agosto la inversión a las 09:50 del FVG
de 09:30 termina la espera. El 1 de octubre el objetivo local consumido
coincide con realineación a las 09:40. Se conserva la abstención.

## Resultados por configuración

Los dos horarios dan las mismas métricas. Las filas agrupadas indican
configuraciones distintas con resultados iguales. No sumar ventanas, SC u
objetivos. Se mantienen los 4 originales de A (+1,979031 R) y los 5 de B
(+0,979031 R). Todos los desenlaces con apertura están resueltos.
Sin costes suficientes, R neto queda sin calcular.

| Objetivo y SC | Tiempo | G/P | Frecuencia | R bruto | Media R | Mediana R | R/sesión | PF | DD R | Sin 7 oct | Sin mejor |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A todos | P0 y P1-T0 | 5/0 | 6,67 % | 2,599321 | 0,519864 | 0,439726 | 0,034658 | — | 0 | 1,979031 | 1,831715 |
| A todos | P1-T1 | 5/0 | 6,67 % | 4,119480 | 0,823896 | 0,439726 | 0,054926 | — | 0 | 1,979031 | 1,979031 |
| B original | P0 | 8/2 | 13,33 % | 2,599997 | 0,260000 | 0,428704 | 0,034667 | 2,299999 | 1 | 1,979707 | 1,667446 |
| B original | P1-T0 | 8/2 | 13,33 % | 2,133716 | 0,213372 | 0,428704 | 0,028450 | 2,066858 | 1 | 1,513426 | 1,366110 |
| B original | P1-T1 | 8/2 | 13,33 % | 3,653875 | 0,365388 | 0,428704 | 0,048718 | 2,826938 | 1 | 1,513426 | 1,513426 |
| B B1/B2 | P0 | 7/2 | 12 % | 1,949555 | 0,216617 | 0,417683 | 0,025994 | 1,974777 | 1 | 1,329265 | 1,017003 |
| B B1/B2 | P1-T0 | 7/2 | 12 % | 1,483273 | 0,164808 | 0,417683 | 0,019777 | 1,741637 | 1 | 0,862983 | 0,715668 |
| B B1/B2 | P1-T1 | 7/2 | 12 % | 3,003433 | 0,333715 | 0,417683 | 0,040046 | 2,501716 | 1 | 0,862983 | 0,862983 |

PF sin pérdidas queda indefinido. Cada exclusión suprime una fecha entera
(74 sesiones). La mejor operación de P1-T1 es el 7 de octubre. En P1-T0
es el 31 de agosto. En P0 es el 31 de agosto para A y el 25 de agosto para B.
Las diferencias se calculan antes del redondeo. El 7 de octubre aporta el
71,27 % del saldo bruto de B B1/B2 P1-T1. Sin esa fecha, P1 pierde
0,466281 R frente a P0 y queda incluso por debajo de V4 B.

| Objetivo | P con T0 | P con T1 | T con P0 | T con P1 | Interacción R |
|---|---:|---:|---:|---:|---:|
| A | 0 | +1,520160 | 0 por construcción | +1,520160 | +1,520160 |
| B | −0,466281 | +1,053878 | 0 por construcción | +1,520160 | +1,520160 |

Los contrastes de frecuencia son cero. El adelanto de entrada reduce
latencia, sin establecer superioridad económica. Una única observación
distingue igualdad y precedencia estricta en cada comparación.

### Vigencia y actividad

Pares = asociaciones / disparadores distintos. Espera excluye veto inicial.
Cancelación incluye veto inicial y colisión. Hay una colisión temporal
y cuatro reservas conflictivas por celda. Geometrías cuentan asociaciones,
reservas cuentan sesiones.

| Objetivo | SC | Sin SL inicial | Espera | Protección posterior | Cancelación | Geometrías | Reservas |
|---|---|---:|---:|---:|---:|---:|---:|
| A | original | 11/8 | 11/8 | 3/2 | 8/6 | 13 | 9 |
| A | B1 y B2 | 11/8 | 10/7 | 3/2 | 8/6 | 13 | 9 |
| B | original | 20/15 | 20/15 | 7/6 | 13/9 | 18 | 14 |
| B | B1 | 20/15 | 19/14 | 6/5 | 14/10 | 17 | 13 |
| B | B2 | 20/15 | 18/13 | 6/5 | 14/10 | 17 | 13 |

En las ternas el orden es P0 (ambas), P1-T0, P1-T1. Cierres distintos por
minuto y sentido hasta la decisión. Inicio temprano se mide entre intentos
realineados protegidos sin veto. Latencia media en minutos desde la primera
realineación sin SL hasta la apertura de las operaciones añadidas.

| Objetivo y SC | Nuevas realineaciones | Inicio temprano | Posteriores a SL | Conjuntas observadas | Elegibles | Conjuntas aceptadas | Latencia |
|---|---|---:|---|---:|---:|---|---|
| A original | 13/13/12 | 1 | 2/2/1 | 1 | 2 | 0/0/1 | 21/21/19 |
| A B1/B2 | 11/11/10 | 1 | 2/2/1 | 1 | 2 | 0/0/1 | 21/21/19 |
| B original | 24/22/21 | 3 | 8/6/5 | 1 | 6 | 0/0/1 | 31,4/25,4/25 |
| B B1 | 20/18/17 | 3 | 7/5/4 | 1 | 5 | 0/0/1 | 31,75/24,25/23,75 |
| B B2 | 19/17/16 | 3 | 7/5/4 | 1 | 5 | 0/0/1 | 31,75/24,25/23,75 |

### Desglose bruto y concentración

| Objetivo y SC | Tiempo | Julio | Agosto | Septiembre | Octubre | SC | IFVG |
|---|---|---:|---:|---:|---:|---:|---:|
| A todos | P0 y P1-T0 | — | 1,136269 | — | 1,463051 | 2,599321 | — |
| A todos | P1-T1 | — | 1,136269 | — | 2,983211 | 4,119480 | — |
| B original | P0 | −1 | 2,486503 | −0,349558 | 1,463051 | 2,182314 | 0,417683 |
| B original | P1-T0 | −1 | 2,020222 | −0,349558 | 1,463051 | 1,716033 | 0,417683 |
| B original | P1-T1 | −1 | 2,020222 | −0,349558 | 2,983211 | 3,236192 | 0,417683 |
| B B1/B2 | P0 | −1 | 2,486503 | −1 | 1,463051 | 1,531872 | 0,417683 |
| B B1/B2 | P1-T0 | −1 | 2,020222 | −1 | 1,463051 | 1,065590 | 0,417683 |
| B B1/B2 | P1-T1 | −1 | 2,020222 | −1 | 2,983211 | 2,585750 | 0,417683 |

El guion indica ausencia de operaciones. La única IFVG aporta la misma
cantidad en las cuatro variantes B. Las métricas mensuales usan las fechas
de cada mes. Cada tipo de disparador conserva el calendario de 75 sesiones.

## Composición propuesta para Integrated V5

| Componente | Decisión exclusivamente experimental | Límite vigente |
|---|---|---|
| H4 contextual | Conservar diagnóstico | Dirección obligatoria sin adjudicar |
| Memoria M5 | Conservar referencias causales V4 | La relevancia y el linaje siguen condicionados |
| IFVG independiente | Mantener rama y veto de origen | Una sola apertura en B |
| FVG de continuación opcional | Mantener selección y pérdida de soporte | No sustituye la cadena canónica aprobada |
| Persistencia | Conservar solo ante primer fallo por ausencia de SL | Caduca por cobertura, veto, reserva o corte |
| SC | Distinguir B1 de SC original, retener B2 como contraste | Definición canónica pendiente. Los vetos no son equivalentes |
| Primera realineación ejecutable | Otro intento, nunca recuperar la señal original | Detector experimental sin calibrar |
| Sincronización | P1-T1 bajo disponibilidad conjunta demostrable, P1-T0 como control | Precedencia obligatoria y conflictos prevalecen. Recepción real pendiente |
| Protección y objetivo | SL estructural obligatorio, SL-A y TP-B sin cambios | El selector concreto y los costes no están validados |
| Reserva | Cupo único y apertura diferida | Identidad convergente irresuelta conserva abstención |

**Única siguiente acción propuesta** — construir Integrated V5 aislado con
esta composición y el contraste emparejado estricto. La justificación es
que una corrección puede observarse antes de decidir y la protección debe
ser válida al decidir. La muestra no demuestra superioridad, sostenibilidad
ni aptitud operativa. V5 queda pendiente. Sin promoción, admisión canónica,
publisher o ejecución.

## Reproducción y archivos

- [Protocolo](nasdaq-causal-m1-m5-protection-timing-same-close-v1-protocol.md)
  `69af76b062db84a8dabf76bdaf4a65483df13f36614617adb9e2e93d98298d89`.
- [Cronologías](nasdaq-causal-m1-m5-protection-timing-same-close-v1.ndjson)
  `cbae864dc65c023f87ebf584f018ca530d31f45656aa16646fc877ddb7d1ab34`.
  Por fecha y ventana, `paired` enlaza objetivo, control y doce brazos.
  `paths.events` conserva cortes de observación, cambios de protección,
  cierres y vetos materiales. La clave, intento, minuto y hash de persistencia
  permiten recuperar los cortes intermedios. La geometría y el desenlace
  se registran por separado de la selección.
- [Métricas](nasdaq-causal-m1-m5-protection-timing-same-close-v1-metrics.json)
  `682f4e11216e9cda2854cab5d92a3f5daf80a7df5c1f581d58e8757006a4178d`.
  `summaries` incluye sensibilidades completas por celda y `effects`
  contiene los doce contrastes factoriales.
- [Pruebas unitarias](../../tests/unit/MoneyWay.Application.UnitTests/Research/Nasdaq/NasdaqProtectionTimingTests.cs)
  y [comparación](../../tests/integration/MoneyWay.IntegrationTests/NasdaqProtectionTimingDevelopmentTests.cs).
  Usar .NET 10 y los cinco paquetes Development autorizados, con
  `MONEYWAY_BINDING_DEVELOPMENT_ROOT` en su raíz y `MONEYWAY_STUDY_PROTOCOL`
  apuntando al [inventario](nasdaq-integrated-development-v1.json).
  `DOTNET_PROCESSOR_COUNT=1`, `DOTNET_CLI_USE_MSBUILD_SERVER=0`.
  Los hashes de texto son UTF-8 LF. El exportador optativo
  `MONEYWAY_TIMING_EXPORT=1` exige archivos de destino inexistentes.
  Para verificar los publicados se deja sin definir.

```powershell
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false --tl:off
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --filter "FullyQualifiedName~NasdaqProtectionTimingTests"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter "FullyQualifiedName~SetupPersistenceDevelopmentComparison"
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter "FullyQualifiedName~ProtectionTimingDevelopmentComparison"
dotnet test MoneyWay.sln --no-build -m:1 --tl:off
```

En el entorno con dependencias restauradas, build limpio, 144 pruebas
focalizadas aprobadas y dos procesos de comparación con hashes idénticos.
La regresión arrojó 5.098 aprobadas (228 dominio, 3.583 aplicación, 1.242
integración y 45 backtesting), cero fallos y 17 omisiones condicionadas por
insumos locales, PostgreSQL de prueba o exportación optativa. Una comprobación
separada sobre los archivos verificó la elección de intento y los agregados
de las 3.600 filas, incluidas las sensibilidades. Los mínimos muestreados
durante la validación fueron 23,926 GiB libres, 3.731 MiB disponibles y
9,882 GiB de margen de compromiso.
