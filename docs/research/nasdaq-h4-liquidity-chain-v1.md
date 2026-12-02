# Nasdaq · Relevancia de liquidez H1 a partir de estructura H4

Candidato de investigación EXP-NQ-H4-LIQUIDITY-CHAIN-V1, versión 1.0.0.
Base integrada 7d32b8911b63a39f022fc5f2eff1b7088ead4d27, con 56cff60 y
21a0b5d como padres. El experimento anterior de pivote M5 sigue disponible
como comparación separada. Su resultado negativo en Development no aporta
una razón para sustituir el SC contextual en esta prueba. [ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md) · [Pivote M5 V1](nasdaq-m5-prior-confirmed-pivot-sc-v1.md)

## Primer enlace pendiente

El control congelado TriggerAnchored Downstream V1 calcula el tramo
toma → SC/IFVG → pullback/realineamiento M1 → referencias SL y TP. El FVG
de continuación se registra cuando aparece y es opcional. Este recorrido
usa inventario H1 y puede entregar geometría aun cuando el contexto H4 sea
provisional. Esa geometría es condicional. El primer enlace pendiente para
una cadena comenzada en H4 era decidir qué referencias H1 podían continuar
desde un contexto estructural calculado.

V2 de H4 exige un evento cualificado fresco para alinear contexto. V3
describe continuidad de eventos y deja su vigencia abierta. Esta feature
prueba una hipótesis más estrecha basada en el par confirmado y su lado
protector. Separar estructura, clasificación de contexto y vigencia evita
convertir el informe V3 en una regla confirmada. [H4 V2](nasdaq-h4-causal-context-research-v2.md) · [H4 V3](nasdaq-h4-context-continuity-research-v3.md) · [Control congelado](nasdaq-trigger-anchored-downstream-research-v1.md)

## Comparación versionada

- Ejecutar el recorrido congelado original una vez. Conservar sus conteos
  completos y las observaciones de mercado como diagnóstico. Comparar
  recorridos por la misma referencia, toma, configuración M5 y perfil M1.
- En el control pareado conservar el inventario H1 observable de Asia y
  London. En cada brazo nuevo usar un perfil H4 existente, 1/1, 2/2 o 3/3,
  sin elegir un ganador ni combinar perfiles. Solo cambian las referencias
  H1 que pueden progresar. Los dos tipos de brazo usan WindowEventOnly.
  Los otros perfiles del control original conservan sus conteos separados.
- A las 08:00 Bogotá exigir evidencia de una H4 original cerrada exactamente
  en esa frontera, par direccional confirmado por el clasificador existente y
  ausencia de incertidumbre por huecos o interacción ambigua. Usar el último
  High/Low confirmado y retener todos los pivotes fuente. Si comparten vela
  extrema o el par queda invertido, abstenerse.
- Comprobar cierres causales desde la confirmación de ambos extremos. Un
  cierre bajo el Low protector de un par alcista o sobre el High protector
  de un par bajista invalida el filtro. Igualdad y mecha no bastan. Un par
  alcista deja extremos H1 bajos como candidatos y uno bajista deja altos.
  El par se congela en preparación. Con una H4 recién cerrada de cuatro
  horas, la siguiente H4 cierra después de la ventana experimental
  [08:30, 11:30) Bogotá.
- Conservar Asia/London del mismo lado como referencias competidoras. Ante
  penetraciones de ambos lados en una vela, abstenerse sin ordenar mechas.
  La primera toma se obtiene con E1/E2/E3 existentes. Un trigger en el
  cierre del barrido o varios eventos de mercado empatados detienen la
  progresión. Conservamos las identidades de hipótesis equivalentes cuando
  describen el mismo evento de mercado.
- Consumir las observaciones congeladas de SC/IFVG y M1 que siguen siendo
  elegibles. El FVG de continuación conserva su estado como evidencia
  de apoyo. Un hueco M5 desconocido o invalidación IFVG antes del próximo
  paso detiene la progresión. Exigir continuidad de M1 desde el ancla y
  comprobar referencias SL y TP por separado en el realineamiento exacto.
  Los campos de progreso quedan vacíos desde el primer bloqueo. Las
  observaciones paralelas por debajo de un bloqueo quedan en la sección
  documental para poder diagnosticar el recorrido del control.

La hipótesis del lado del par usa pivotes geométricos de MoneyWay, con
sus precios de mecha y sus tiempos de confirmación. La preparación exacta
y la ausencia de cierre invalidante son criterios del experimento. La
especificación auditada distingue precio estructural y ancla de protección,
requiere pertinencia contextual y permite ordenar una toma y trigger
en la misma vela cuando existe evidencia suficiente. La hipótesis aporta
una alternativa más estrecha. No se modela todavía la selección estructural
de 1H/4H, una cancelación anticipada por objetivo para cada setup, ni el
cierre de una operación. El final de la cadena de investigación con ambas
referencias se declara como SessionLifecycleUnresolved. [Especificación auditada](../strategies/nasdaq/strategy-specification.md)

### Criterios de medida

Las tomas/setup se deduplican por referencia y vela fuente, los triggers
por identidad de evento de mercado, y M1 por realineamiento de mercado.
Se conserva el ID del intento para medir pullbacks por perfil. Los bloqueos
se cuentan por asociación de política y perfil. Una etapa se cuenta solo si
se observaron sus dependencias previas. El control pareado empieza en H1.
Un brazo H4 cuenta H4 solo cuando el par causal admite dirección. Las
duraciones toma→trigger y trigger→realineamiento se expresan en cierres
nominales. Las abstenciones no aportan latencias ni resultados de mercado.

## Matriz de capacidad

I: alguna identificación experimental sin etiquetas. E: alguna condición
con evaluación determinista. O: etapa completa en la ruta publicada sin
selección discrecional. El denominador sigue siendo 12. La comparación
añade el estado G para indicar si el experimento integra la etapa con los
resultados causales de las anteriores, bajo su configuración y evidencia.

| Etapa | I/E/O antes → después | Cambio experimental en la integración |
| --- | --- | --- |
| Estructura H4 | Sí/Sí/No → igual | Reutiliza par y confirmación existentes. |
| Contexto H4 | Sí/Sí/No → igual | Expone la distinción entre evento fresco y persistencia bajo la hipótesis. |
| Identificación/relevancia H1 y estructural | Sí/Sí/No → igual | G nuevo para relevancia direccional del inventario H1 desde H4. La pertinencia de niveles estructurales aún necesita criterio propio. |
| Toma | Sí/Sí/No → igual | Reutiliza E1/E2/E3 y excluye progreso tras una toma ambigua. |
| SC M5 | Sí/Sí/No → igual | Reutiliza el contexto M5 congelado y sus referencias. |
| IFVG | Sí/Sí/No → igual | Conserva origen, tiempos e invalidación. |
| FVG de continuación | Sí/Sí/No → igual | Evidencia de soporte opcional desde el trigger. |
| Pullback M1 | Sí/Sí/No → igual | Reutiliza los perfiles M1 y el ancla de trigger. |
| Realineación M1 | Sí/Sí/No → igual | Exige la continuidad y la misma identidad del intento. |
| SL | Sí/Sí/No → igual | Reutiliza pivotes protectores a la hora exacta de M1. |
| TP | Sí/Sí/No → igual | Reutiliza escenarios de extremos de sesión y swings favorables. |
| Terminación | No/Sí/No → igual | Usa la frontera de la ventana. Cierre propio y lifecycle integral quedan sin resolver. |

Identificación parcial 11/12, evaluación parcial 12/12 y autonomía publicada
0/12. Para la ruta publicada siguen pendientes contexto y relevancia H4/H1,
selección SC o IFVG, calidad de FVG, geometría de M1, elección y precio de SL
y TP, y evidencia de ejecución/cierre. Los criterios de investigación tienen
salida independiente de esas selecciones. Un resultado nominal de la cadena
experimental y un Standard canónico admitido son hitos distintos.
[Auditoría anterior](nasdaq-m5-prior-confirmed-pivot-sc-v1.md#auditoría-de-autonomía)

## Reproducción

El único día Development con H4/H1/M5/M1 registrado para este recorrido es
el 23 de junio de 2026. Las dos ventanas Development del laboratorio M5
pertenecen al mismo día y no constituyen dos sesiones multitemporales.
June 22, 24 y 26 siguen como revisión cronológica. June 25 Validation y
June 30 HeldOut no se consumieron. El Worker exige el hash publicado del
paquete Development. El control sintético modifica H4 de forma explícita
solo dentro de las pruebas. [Inventario de particiones](../market-data/nasdaq-multitimeframe-evidence-readiness-v1.md) · [Protocolo](nasdaq-pre-registered-validation-protocol-v1.md)

~~~powershell
$source = (Resolve-Path 'src/frontend/moneyway-web/src/research/context/data/june23-context.json').Path
$out = Join-Path $env:TEMP ('moneyway-h4-liquidity-' + [guid]::NewGuid())
dotnet run --no-build --no-launch-profile --project src/backend/MoneyWay.Worker -- nasdaq-session-liquidity --input $source --output $out --compare-h4-liquidity-chain-v1 --cutoff-utc 2026-06-23T16:30:00Z
~~~

Las horas de mercado son nominales documentales. Independencia de
validación, disponibilidad temporal autenticada, admisión y señal
operativa tienen indicadores false.

## Resultados

Los cortes documentales de 14:00 y 16:30 UTC del 23 de junio conservaron
el mismo progreso de los cuatro brazos. El control congelado, que abarca
todas sus políticas y conserva geometría condicional, registró cinco
triggers asociados a seis realineamientos M1 distintos. Tres realineamientos
tenían SL, seis TP y tres ambos. Su resultado H4 fue H4ContextUnavailable.
Su SHA-256 a 16:30 UTC volvió a ser
3c930b6a44ec20542673ef3ba981a29654d0bd5787f4092e609816bd7eb13a92.

| Brazo pareado | Referencias H1 elegibles | Tomas distintas | Trigger / pullback / M1 | SL / TP / ambos | Última etapa |
| --- | ---: | ---: | --- | --- | --- |
| Inventario completo | 4 | 2 | 0 / 0 / 0 | 0 / 0 / 0 | Toma |
| H4 1/1 | 0 | 0 | 0 / 0 / 0 | 0 / 0 / 0 | Abstención H4 |
| H4 2/2 | 0 | 0 | 0 / 0 / 0 | 0 / 0 / 0 | Abstención H4 |
| H4 3/3 | 0 | 0 | 0 / 0 / 0 | 0 / 0 / 0 | Abstención H4 |

El inventario pareado registra 96 asociaciones sin toma calificable, 32
fuera de ventana y 64 con orden toma–trigger indeterminado. Los tres brazos
H4 detienen sus 192 asociaciones en UnconfirmedH4Structure. Los dos setups
en el inventario son dos identidades de referencia y vela, no dos pruebas
independientes de oportunidad. Al faltar un trigger verificable no hay
latencia medida de ese tramo en Development. El nuevo resultado tampoco
acredita una cadena de investigación completa sobre ese día.

En el control completamente sintético, H4 alcista confirmado asignó los
lows H1, la toma se observó a 13:35, el SC a 13:40 y el realineamiento a
13:57 UTC. El recorrido alcanzó SL y TP y se detuvo en lifecycle. Las
latencias fueron cinco minutos hasta el trigger y 17 minutos desde el
trigger hasta M1. Otro control, con H4 sintético y las series Development
inferiores, comprobó filtrado alcista/bajista y comparó el informe entero
al mutar las cuatro fuentes después de un mismo corte.

| Corte del informe nuevo | SHA-256 |
| --- | --- |
| 14:00 UTC | a6a26de4e8b32049fcf2112eeaab5b3f423a1c73ba250d2c42e562ddf555fc9b |
| 16:30 UTC, repetido | 86bb168854be93c536579d5ebbbeae9e935aa154a619e26282b99530d8cc9014 |

## Próxima integración

Probar persistencia de H4 en un conjunto Development multitemporal con
más historia H4 de procedencia conservada. Fijar preparación, criterio,
perfiles y sesiones con antelación. Comparar H4 sin evento nuevo, H4
provisional y quiebre del pivote protector antes de observar el tramo M5.
La hipótesis no debe ganar cobertura forzando un ancla, dando preferencia
a un perfil ni utilizando sesiones reservadas. Cuando haya un recorrido
H4 que avance con evidencia, integrar cancelación por toque de un
objetivo congelado antes de M1. El control debe retener abstención ante
orden intrabar desconocido e impedir que un evento posterior reactive el
mismo recorrido.
