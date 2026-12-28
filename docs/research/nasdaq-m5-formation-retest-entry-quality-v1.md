# Nasdaq · Formación M5, retorno y calidad de entrada V1

27/12/2026 · US100 OANDA Demo · solo investigación · [diseño previo](nasdaq-m5-formation-retest-entry-quality-v1-protocol.md).

**Decisión.** El perfil de tres velas posteriores reduce la frecuencia en dos tercios.
Las dos pérdidas originales desaparecen junto con más R ganador que perdedor.
Las dos entradas retrasadas mantienen el stop y aumentan la distancia de riesgo.
No se acredita una mejora replicable ni se propone incorporar B a V6.

## Evidencia y autoridad

El cambio [9f42fbc](https://github.com/Santiagoah27/moneyway-trading-system/commit/9f42fbc8431d6deb6acf528767c603c5106e471c)
de Santiago Alfonso Herrera, 13/10/2026 19:35:36 Bogotá, registra la revisión humana
en [§13](../strategies/nasdaq/strategy-specification.md#13-5m-continuation-fvg).
Este es el texto documental exacto. No se atribuye al mentor como cita oral.

> **Optional continuation confirmation correction (2026-10-13).** Direct human source review establishes that continuation FVG is additional confirmation, not a universal entry prerequisite. After canonical NQ-M5-001, M1 may proceed without a selected FVG or without a quality confirmation; no negative/placeholder FVG is synthesized. Approved FVG evidence available before the M1 event remains associated as optional supporting evidence, with its exact source, quality and causal contracts unchanged. No confidence percentage, score, size or strength threshold is defined. Explicit Rejected, Conflict, invalid selected evidence and DataUnavailable are not clean absence: preserve safe Waiting/human-validation/data-unavailable behavior and the existing candidate-local replacement process. NQ-FVG-001/002 remain registered, but non-required; NQ-M1-001 depends on NQ-M5-001, with effective pullback time no earlier than trigger confirmation. This clarification supersedes universal mandatory-FVG statements and FVG-only M1 ancestry elsewhere in this specification; realignment and same-close eligibility retain their existing semantics.

El [ADR 0025](../decisions/0025-define-nasdaq-demo-human-evidence-contract.md)
lo aplica al borrador `nasdaq-0.1.0-draft`. La calidad aprobada solo se asocia
si la evidencia precede al retroceso. Un identificador experimental en la señal
puede ser posterior al inicio de ese retroceso. No acredita revisión humana.
La corrección conserva su autoridad y sigue sin promoción ACTIVE.

Se reutilizaron las cuatro huellas de `SHA256SUMS` en
`C:/MoneyWay/session/nasdaq-mentor-evidence-reconciliation-v1/`
(informe.md, fuentes.tsv, development.tsv y p1.tsv).
La lectura previa de la clase del 30/06 ilustra inversión SC o IFVG, posterior
formación y paso a M1 (26:54–28:06). El retorno físico a la zona ya formada
puede faltar (31:06–33:06). El ejemplo del 29/06 (55:44–56:16) exige esperar
al cierre 09:05. La M1 de 09:04 queda excluida y el dibujo posterior sigue
sin operación ni R. El test es sintético y comprueba el orden temporal.
La ilustración deja abierta la universalidad de la formación y qué velas
pueden compartir la inversión y la continuación.

## Equivalencia y causalidad

- **A** replica las dos series principales de [V5](nasdaq-integrated-v5-causal-lifecycle-v1.md)
  y coteja salidas y cronologías completas contra su archivo congelado.
  **C** anota A a partir de las velas disponibles al cierre de cada señal.
  No genera otra cartera.
- **D** reutiliza el [brazo A histórico](nasdaq-optional-continuation-causal-m1-v1.md),
  objetivo de sesión B, H4 contextual y cierre 11:30. Cuatro aperturas,
  tres ganadoras y una pérdida, +0,2775 R. Comparte ancla C3, con un único
  destino local, sin la invalidación SC B1 ni la persistencia de V5.
  El 04/09, LL, el veto SC a las 10:35 en el nuevo contraste precede a la
  apertura histórica de 11:22 (−1 R). Para las otras tres operaciones de D,
  el [registro histórico](nasdaq-optional-continuation-causal-m1-v1.ndjson)
  coincide con B y TP-A a 11:30 en claves, trigger, reserva y resultado
  completo. Por tanto, el +1 R respecto de D procede de la invalidación
  del 04/09. Ambos exigían formación. El antiguo brazo B vetaba la primera
  oportunidad sin soporte conservando la reserva, con cero aperturas.
  [Confirmación](nasdaq-fvg-confirmation-comparison-v1.md),
  [ruta opcional](nasdaq-m5-to-m1-optional-fvg-path-v2.md),
  [V4](nasdaq-integrated-v4-causal-lifecycle-v1.md) y
  [persistencia](nasdaq-causal-setup-persistence-first-executable-realignment-v1.md)
  tampoco comparan espera hasta C3 con toda la cadena V5.
- **B** es el único contraste de conducta nuevo. Usa los mismos prefijos
  `StrategyReplayContext.AsOfUtc`, trigger, objetivo de sesión y origen SC B1.
  Se exige la primera continuación direccional `MiddleCloseConfirmation` con
  apertura C1 desde el trigger y C3 cerrada, como mínimo 15 minutos después.
  Se excluyen el origen IFVG y secuencias solapadas. El retroceso M1 abre
  desde C3, seguido de realineación. Retorno significa intersección de la zona
  con el rango M1 cerrado posterior hasta la señal. No es requisito.
  Continúan los vetos, persistencia ante SL ausente, P1T1, SL estructural A,
  reserva única, sin reentrada y horizonte original. Se contrastan TP-A/B.
  D+B1 y D+B2 cambiarían también la gestión. La auditoría previa descartó
  protección por primer toque de sesión en las 33 pérdidas P1 de TP-B.
  No se reabrió ese contraste.

Los cálculos usan UTC+3 condicional y horarios Bogotá. El reloj sigue sin autenticar.
Se filtran las velas por disponibilidad en el cursor. Las formaciones observadas
después de la señal se registran aparte, sin revivir rutas ni anticipar información.
El seguimiento diagnóstico termina en el último corte disponible de cada rama.

## Development 2026 · 75 fechas por ventana

[Sesiones, señales, rutas y salidas](nasdaq-m5-formation-retest-entry-quality-v1.ndjson) ·
[Reconstrucción desde el prefijo de cada señal](nasdaq-m5-formation-retest-entry-quality-v1-cuts.ndjson).

G/P/I cuenta ganadoras, perdedoras e incompletas. R bruto sobre riesgo efectivo,
E por resuelta, PF como suma positiva sobre pérdida absoluta, DD máximo acumulado
en R cerrado en orden de fecha. Sin mejor descuenta la mayor ganancia. MFE y
MAE son medianas en R de recorridos garantizados hasta salida o último dato,
incluidos prefijos incompletos. N/D en ausencia de denominador o de desenlace.
No se imputa cero. Costes y neto N/D. Las ventanas se solapan, sin agregarlas.

| Fin exclusivo | Ruta | TP | Aperturas | G/P/I | R bruto | E | PF | DD | Sin mejor | MFE | MAE |
|---|---|---|---:|---|---:|---:|---:|---:|---:|---:|---:|
| 11:00 | A | A | 9 | 7/2/0 | +3,0034 | +0,3337 | 2,5017 | 1 | +0,8630 | 0,4177 | 0,4301 |
| 11:00 | B | A | 3 | 3/0/0 | +1,2775 | +0,4258 | N/D | 0 | +0,4514 | 0,2902 | 0,0410 |
| 11:00 | A | B | 9 | 6/2/1 | +6,6982 | +0,8373 | 4,3491 | 1 | +3,0016 | 0,6555 | 0,4301 |
| 11:00 | B | B | 3 | 1/1/1 | −0,3197 | −0,1598 | 0,6803 | 1 | −1,0000 | 0,6803 | 0,7716 |
| 11:30 | A | A | 9 | 7/2/0 | +3,0034 | +0,3337 | 2,5017 | 1 | +0,8630 | 0,4177 | 0,4301 |
| 11:30 | B | A | 3 | 3/0/0 | +1,2775 | +0,4258 | N/D | 0 | +0,4514 | 0,2902 | 0,0410 |
| 11:30 | A | B | 9 | 6/2/1 | +6,6982 | +0,8373 | 4,3491 | 1 | +3,0016 | 0,6555 | 0,4301 |
| 11:30 | B | B | 3 | 1/1/1 | −0,3197 | −0,1598 | 0,6803 | 1 | −1,0000 | 0,6803 | 0,7716 |

En cada ventana A por SC suma +2,5857 / +6,0427 R (8 aperturas, una incompleta
con TP-B) y por IFVG +0,4177 / +0,6555 R (1). B por SC +1,1163 / +0,6803 R
(2, una incompleta con TP-B) y por IFVG +0,1612 / −1 R (1).
Las sumas brutas de TP-B tienen censura en fechas distintas. No son un delta
emparejado. El mejor E aparente de B con TP-A procede de solo tres cierres.

### Identidad y tiempos

C conserva 9/9 aperturas de A. En las 17 señales por clave de cada ventana
(incluidos conflictos), 0 con zona válida, 0 formadas sin registrar, 17 sin
formación admisible y 0 indeterminadas en ese corte bajo el perfil. Todas
las aperturas tienen zonas previas del mismo sentido fuera de la secuencia.
Hay solapamientos en 11/08, 31/08 y 18/09. El origen IFVG se comprueba aparte.
No existe grupo confirmado dentro de A para estimar calidad relativa.
Las ocho señales por clave de B tienen C3 vigente e identidad verificada.

| Fecha | Trigger | Apertura A | C3 posterior a A o nueva | Resultado de la espera en B |
|---|---|---|---|---|
| 22/07 | SC 09:10 | 09:43 | 10:40 | SC invalidado 10:10, zona tardía |
| 11/08 | IFVG 09:00 | 09:48 | 09:55 | inversión 10:10 |
| 12/08 | SC 10:05 | 10:12 | ninguna al corte | espera hasta el final |
| 25/08 | SC 09:40 | 09:53 | 10:35 | toma opuesta 10:34, zona tardía |
| 31/08 | SC 09:45 | 09:56 | 10:55 | sin realineación a 10:59, inversión 11:00 solo en ventana extensa |
| 18/09 | SC 09:55 | 10:01 | 10:30 | inversión 10:35 |
| 02/10 | SC 09:45 | 09:52 | 10:00 | señal 10:03 sin retorno, entrada 10:04 |
| 07/10 | SC 08:55 | 09:16 | 09:25 | contacto 09:31, señal 09:32, entrada 09:33 |
| 21/10 | SC 08:50 | 08:58 | 10:35 | objetivo consumido 09:03, zona tardía |
| 29/10 | IFVG 09:05 | conflicto 09:15 | 09:25 | contacto 09:28, señal 09:33, entrada 09:34 |

De las nueve originales, ocho forman después, cinco antes del veto o corte,
dos progresan. En B, de 38/39 rutas reconstruibles a 11:00/11:30, 18/18
llegan a formación, 12/12 a realineación. Cuatro por ventana sin SL activo
terminan en dos colisiones y dos cancelaciones. Ocho claves producen cinco
reservas, con conflictos el 13/08 y 24/08. AL y LL del 29/10 convergen en
una sola apertura. La formación sin contacto del 02/10 demuestra que B
no impone retorno. El número de casos impide atribuir valor al retest.

- De 12 % a 4 % por sesión (−8 puntos, −66,7 % relativo). Cero aperturas
  idénticas A/B, siete desaparecidas, dos retrasadas, una nueva.
  Ninguna comparación de resultados a precio y hora idénticos es estimable.
- Sin sustitución desaparecen dos pérdidas de −1 R cada una (22/07 y 18/09)
  y cinco ganadoras de +2,4599 R con TP-A. Con TP-B salen las mismas pérdidas,
  cuatro ganadoras de +2,3405 R y una incompleta el 25/08. La nueva del
  29/10 aporta +0,1612 / −1 R. Con TP-B queda una pérdida en B.
- El 02/10 SELL se retrasa 12 min, de 30990 a 30920,1, SL 31049,3.
  Riesgo 59,3 a 129,2 puntos. TP-A pasa de +0,4030 a +0,2902 R y TP-B
  de +2,6610 a +0,6803 R. El 07/10 BUY se retrasa 17 min, de 30994,4
  a 31042,7, SL 30976,6. Riesgo 17,8 a 66,1. TP-A pasa de +2,1404
  a +0,8260 R y TP-B de +3,6966 a N/D. Cambian el precio y la geometría.

## P1 · 583 sesiones expuestas · atribución limitada

[Inventario de 129 filas en dos ventanas](nasdaq-m5-formation-retest-entry-quality-v1-p1.tsv).
Se unió el p1.tsv anterior por ventana, día y clave con
[p1-signals](nasdaq-target-identity-persistence-v1/p1-signals.tsv) P1T1 y
[p1-waiting](nasdaq-target-identity-persistence-v1/p1-waiting.tsv).
Se comprobó la correspondencia con A2 de
[p1-paths](nasdaq-contextual-tp-protection-v1/p1-paths.tsv).
`B_state` en la tabla P1 designa el desenlace de TP-B original.
No se ejecutó B en P1 ni se le atribuyen resultados.

`minC3` es trigger + 15 min, límite inferior por el perfil. Para soporte
registrado se deriva C3 de la apertura C1 del identificador + 15 min y se
cotejan identidad y disponibilidad en la espera. `TooEarly` exige señal
estrictamente anterior al mínimo. `Unknown` incluye tres señales exactamente
en el mínimo, sin inferir presencia ni ausencia. El inicio del retroceso del
intento ejecutado se compara por separado. `Ordered` solo acredita el orden
observado. La misma apertura bajo B sigue sin demostrarse.

| Fin | Evidencia en señal | G/P/I TP-B | R bruto | E | Sin mejor |
|---|---|---|---:|---:|---:|
| 11:00 | registrada | 1/1/0 | +1,6498 | +0,8249 | −1 |
| 11:00 | demasiado pronto | 19/17/2 | −4,5955 | −0,1277 | −6,5897 |
| 11:00 | insuficiente | 8/15/0 | −5,3521 | −0,2327 | −9,0450 |
| 11:30 | registrada | 1/2/0 | +0,6498 | +0,2166 | −2 |
| 11:30 | demasiado pronto | 20/17/2 | −3,9592 | −0,1070 | −5,9533 |
| 11:30 | insuficiente | 8/16/0 | −6,3521 | −0,2647 | −10,0450 |

A las 11:00 de las 33 pérdidas hay 1 registrada, 17 demasiado tempranas y
15 sin evidencia suficiente. En 45/63 aperturas el intento M1 empieza
demasiado pronto (22 ganadoras, 21 pérdidas y 2 incompletas), 17 quedan
indeterminadas y una está ordenada. A las 11:30 son 46/66 (23/21/2),
18 indeterminadas y dos ordenadas. No se pueden contar como operaciones
perdidas, evitadas, preservadas o retrasadas por B sin su trayectoria causal.

En la ganadora SC del 31/03/2025 (+2,6498 R), el retroceso de 09:39 empieza
antes de C3 09:40 aunque la señal de 09:42 tenga soporte. En la pérdida SC
del 09/06/2025 C3 llega 10:20, retroceso 10:24 y señal 10:28. Solo a 11:30
se añade la pérdida IFVG del 05/09/2023 con C3 10:40, retroceso 11:03 y
señal 11:05. Las tres proceden de persistencia. La única ganadora explica
todo el saldo positivo del grupo registrado.

| Prioridades 11:00 | n | Registrada | Temprana | N/D | Intento incompatible |
|---|---:|---:|---:|---:|---:|
| Pérdidas comunes, MFE mediana 0,1459 R | 24 | 1 | 10 | 13 | 14 |
| Persistencia exclusiva | 19 | 2 | 1 | 16 | 4 |
| Solo cambio de TP | 13 | 0 | 12 | 1 | 13 |
| Unión de las tres | 39 | 2 | 17 | 20 | 23 |
| Ganadoras comunes | 22 | 1 | 15 | 6 | 18 |
| Unión de las cuatro | 53 | 2 | 30 | 21 | 37 |

Los grupos se solapan. Las 19 recuperadas suman −4,0035 R TP-B y las 13
de cambio exclusivo −10,3079 R. No son contribuciones sumables con las
pérdidas comunes. Las 22 ganadoras comunes suman +18,4095 R TP-B.
Se desconocen las formaciones no registradas, los retornos y la vigencia
posterior en P1 cuando faltan prefijos.

| P1 V5 TP-B | 11:00 n / R | 11:30 n / R |
|---|---|---|
| SC | 41 / −8,5575 | 42 / −9,5575 |
| IFVG | 22 / +0,2596 | 24 / −0,1040 |
| 2022 | 17 / +2,0975 | 18 / +1,0975 |
| 2023 | 9 / −0,0100 | 10 / −1,0100 |
| 2024 | 19 / −6,0113 | 20 / −5,3749 |
| 2025 | 18 / −4,3740 | 18 / −4,3740 |
| Total | 63 / −8,2978 | 66 / −9,6615 |

IFVG 11:00 cae a −3,4333 R sin la mejor. Con TP-A el control suma
−5,6634 R (29/24/10) y −6,0270 R (30/25/11) respectivamente.
No se accedió a nuevos precios P1 ni a Validation o HeldOut.
No se acredita ventaja direccional ni rentabilidad neta.

## Reproducción y decisión

Con Development autorizado, usar `MONEYWAY_BINDING_DEVELOPMENT_ROOT` para el
directorio de los cinco paquetes y `MONEYWAY_STUDY_PROTOCOL` para la ruta
absoluta de [las fechas](nasdaq-integrated-development-v1.json).
El test `M5FormationQualityDevelopment` compara ambos NDJSON y el protocolo
sin necesidad de exportar. Reproducción secuencial, dos ventanas por fecha.
La segunda pasada cotejó el archivo de sesiones byte por byte y añadió
la verificación de zonas por prefijo. Huellas SHA-256 sobre UTF-8 con LF.

| Artefacto | SHA-256 |
|---|---|
| Protocolo | `0931b360937e607506082478b23ff93b889ef814777486d524f54a58b9e61372` |
| Sesiones | `1db06fbc4436893f35e1d247d2302d3e4d3e5f9bf28aa0d723186d01f3e0f229` |
| Cortes | `4cb816fbd4598546887554ad9a64657c0a062be0bd40f56145d31a7846dd31a7` |
| P1 | `6b858bac321c3cbd67e73b0dec6722249bdcfdad7a2b9eb160a469dc2950e14d` |

Se verificaron los 31 archivos de código y dependencias de la congelación
V5 contra los objetos Git y los archivos locales normalizados a LF.
Restauración y compilación secuenciales correctas. Once pruebas unitarias
focalizadas y dos pasadas Development satisfactorias. La regresión
`dotnet test MoneyWay.sln --no-build -m:1 --tl:off` pasó 5.172 pruebas,
con 59 omitidas y cero fallos. Incluye las unitarias focalizadas.
El contraste Development se ejecutó por separado con sus entradas explícitas.
Los mínimos muestreados en las pasadas y la regresión fueron 19,082 GiB
de disco, 4,028 GiB de RAM disponible y 10,563 GiB de margen de compromiso.

El contrato experimental es reproducible. La exigencia estratégica universal
sigue en `human_validation_required`. No hay mejora material acreditada,
candidato V6 respaldado ni promoción Demo. El mecanismo residual es la
latencia mínima que introduce excluir secuencias solapadas con el trigger.
Su efecto en el riesgo de las dos entradas retrasadas es observable.

**Única acción siguiente.** Solicitar una anotación humana del ejemplo del
29/06 en la clase del 30/06 que marque el cierre de inversión, C1, C2 y C3,
y determine si la vela de inversión puede integrar la continuación.
