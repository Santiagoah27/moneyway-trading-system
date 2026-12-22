# Nasdaq · Réplica de políticas H4 en septiembre de 2026

`EXP-NQ-EXTENDED-DEVELOPMENT-H4-POLICY-REPLICATION-V1` · 22 de diciembre de 2026.
Base `30cd7d3e1a7e956068cf5f6b5b11506262b822bf`. Autorización expresa del
propietario para estos dos bloques de Development. Hipótesis MoneyWay aisladas
bajo [ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md),
[0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md) y
[0030](../decisions/0030-authorize-retrospective-development-datasets.md).
La [especificación humana](../strategies/nasdaq/strategy-specification.md)
mantiene la alineación H4. Filtrar por candidato no reproduce la invalidación
humana de toda la jornada. El intervalo experimental llega a las 11:30 Bogotá
y la continuación FVG sigue siendo obligatoria en este experimento.

**Resultado.** H4 obligatorio evitó una pérdida de 1 R el 4 de septiembre
al excluir todas las claves del mes. Las otras dos políticas produjeron
la misma posición bajo un único objetivo. La evidencia es insuficiente
para elegir una política.

## Protocolo y cadena de evidencia

- [Control de 64 sesiones](nasdaq-h4-contextual-vs-mandatory-filter-v1.ndjson)
  `9f73865ef3b936c623de8f6d207417dc462f406a53d5a7d613a05ea0af57b6f2`.
  [Protocolo original](nasdaq-h4-contextual-vs-mandatory-filter-v1-protocol.md)
  `7c2cb6a9d9444cd31f323b5c9fc27cedead39cf26d2f708dc1a9ad0ca25b3ac7`.
- Preselección externa del 21 de diciembre
  `70c0ac2db73b3a25007669033dd1f7f4d7ef6c935eb2de0bfe5ccaebeb1b1590`.
  Se verificaron los cinco archivos del procedimiento antes de adquirir.
  El [registro](../../src/backend/MoneyWay.Worker/NasdaqRetrospectiveAuthorizations.json)
  conserva los alcances anteriores y añade dos entradas por hash.
- [Protocolo de extensión](nasdaq-extended-development-h4-policy-replication-v1-protocol.json)
  `a3b184df68dabd6094ffd30ed6854b3531223e8f3b2bc6aeb756e75f597308ee`
  sellado antes del replay. Incluye los SHA-256 de adquisición, originales,
  metadatos, paquetes y cobertura, los huecos por apertura nativa y los cortes
  por hipótesis. Las huellas de documentos de Git usan UTF-8 LF.

La adquisición por `copy_rates_range` se hizo después del cierre de la séptima
observación. OANDA Global Markets Limited, `OANDA_Global-Demo-1`, US100 Demo,
MT5 6411, biblioteca 5.0.6231. El símbolo indicó `SYMBOL_CHART_MODE_LAST` (1),
un decimal y punto 0,1. Los 29 intervalos solicitados devolvieron éxito.
El reloj local situó la extracción y primera verificación entre
17:44:53.193278 y 17:44:53.740861 UTC del 22 de diciembre. Los originales y
metadatos externos conservan enteros nativos, límites pedidos y devueltos,
filas y estado de MT5. El éxito de la API no demuestra sincronización
histórica ni el instante real de disponibilidad. Sin ticks, interpolación,
relleno de huecos o sustitución de fechas.

| Bloque | Septiembre | Límites nativos [inicio, fin) | H4 | H1 | M5 | M1 |
|---|---|---|---:|---:|---:|---:|
| 1 | 3, 4, 7 | 01 20:00 – 08 00:00 | 23 | 49 | 450 | 3179 |
| 2 | 11, 14–18, 21, 22 | 09 20:00 – 23 08:00 | 53 | 132 | 1200 | 10380 |

Se consultó la unión de los intervalos necesarios para los tres relojes.
H4 incluye el prefijo acotado del bloque hasta el último cierre visible.
H1 cubre las 15 horas previas a preparación. M5 y M1 parten seis horas
antes y llegan al corte de entrada. Solo M1 se extiende para observar la
salida. Ambos bloques excluyen el 8 de septiembre en bruto y en Bogotá
para las tres proyecciones. Quedan separados de julio, agosto y del
calentamiento de octubre que empieza el 24 de septiembre. Sin acceso a
la reserva independiente.

| Reloj nominal | H1 faltantes / 165 | M5 faltantes / 1254 | M1 faltantes / 6270 | H4 faltantes / 110 | Fechas intradía completas |
|---|---:|---:|---:|---:|---:|
| UTC+0 | 17 | 0 | 0 | 23 | 0/11 |
| UTC+2 | 11 | 0 | 0 | 23 | 0/11 |
| UTC+3 | 0 | 0 | 0 | 18 | 11/11 |

Cada proyección resta el desplazamiento una vez. La comparación congelada
usa +3 con disponibilidad nominal al cierre. Cada fecha exige 210 prefijos
y 209 pasos desde las 08:00, omitiendo el cierre del minuto anterior a las
08:30. H4 se mide sobre diez cierres de rejilla y se extiende por el episodio
contiguo visible. Los lunes 7, 14 y 21 faltan seis de diez a +3. La falta
exclusiva de H4 conserva las jornadas intradía. El seguimiento se detiene
en el primer hueco M1 posterior a las 11:30 o en el límite de fecha o
paquete, lo que ocurra primero. A +3 terminó a las 16:59 UTC del 7
(11:59 Bogotá) y a las 21:00 UTC en las otras diez fechas.

## Diseño emparejado

Se fija F al primer cruce observable de cada clave. A exige `Passed`,
B conserva el contexto y C descarta solo `Contrary`. C conserva conflicto,
alternativa opuesta, indeterminación y cobertura H4 ausente. Se usan
`NasdaqH4PolicyComparison`, Integrated V2/V3, la reserva consolidada del
primer intento y el simulador existentes. Los brazos internos B y C
corresponden a objetivos de sesión A y B, ambos con TP B y SL A.
Cada uno se mide por separado. Se compara la identidad económica contra B,
sin adjudicar resultados hipotéticos a rechazos. Las fechas de septiembre
son Development adicional. El agregado cronológico es solo descriptivo.

## Resultado económico

La única posición distinta de las del control apareció con el objetivo
de sesión B el 4 de septiembre. F estaba en conflicto al cruce de London
Low a las 09:57 Bogotá (E compatible). Las políticas B y C compartieron
`20260904/LL/M1/1788544560`. Reserva a las 11:21, BUY modelada a las
11:22 en 29521,4, SL 29451,9 y TP 29653,1. El cierre M1 de las 12:35
acreditó solo el stop (`StopOnlyInMinute`, −1 R). Es seguimiento histórico
posterior a la ventana de entradas. Con objetivo de sesión A la misma
clave terminó en `TargetNotEstablished`. La política A eliminó la clave
por conflicto antes de evaluar ese desenlace.

Las filas agrupadas indican igualdad de métricas para cada combinación
indicada. G/P son cierres ganadores y perdedores. No hubo planos ni
entradas incompletas. Frecuencia por fecha comparable. Media y mediana
sobre cierres. DD mide la caída máxima de R acumulado al cerrar desde
un máximo anterior, con origen cero. Omite la trayectoria intraposición.
PF es beneficio bruto dividido por pérdidas absolutas. Sin pérdidas no
hay denominador. Sin cierres, R y DD quedan sin definir. Costes efectivos,
spread de ejecución, deslizamiento y R neto N/D.

| Población | Objetivo | Política | Reservas / rechazos | Entradas | Frec. | G/P | Acierto | R bruto | Media | Mediana | PF | DD | R/sesión |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Control 64 | ambos | A | 1/0 | 1 | 1,56% | 1/0 | 100% | +0,161197 | 0,161197 | 0,161197 | N/D | 0 | 0,002519 |
| Control 64 | ambos | B | 5/2 | 3 | 4,69% | 3/0 | 100% | +1,277466 | 0,425822 | 0,290248 | N/D | 0 | 0,019960 |
| Control 64 | ambos | C | 4/1 | 3 | 4,69% | 3/0 | 100% | +1,277466 | 0,425822 | 0,290248 | N/D | 0 | 0,019960 |
| Bloque 1 · 3 | ambos | A | 0/0 | 0 | 0% | 0/0 | N/D | N/D | N/D | N/D | N/D | N/D | N/D |
| Bloque 1 · 3 | A | B, C | 0/0 | 0 | 0% | 0/0 | N/D | N/D | N/D | N/D | N/D | N/D | N/D |
| Bloque 1 · 3 | B | B, C | 1/0 | 1 | 33,33% | 0/1 | 0% | −1 | −1 | −1 | 0 | 1 | −0,333333 |
| Bloque 2 · 8 | ambos | A, B, C | 0/0 | 0 | 0% | 0/0 | N/D | N/D | N/D | N/D | N/D | N/D | N/D |
| Septiembre 11 | ambos | A | 0/0 | 0 | 0% | 0/0 | N/D | N/D | N/D | N/D | N/D | N/D | N/D |
| Septiembre 11 | A | B, C | 0/0 | 0 | 0% | 0/0 | N/D | N/D | N/D | N/D | N/D | N/D | N/D |
| Septiembre 11 | B | B, C | 1/0 | 1 | 9,09% | 0/1 | 0% | −1 | −1 | −1 | 0 | 1 | −0,090909 |
| Conjunto 75 | ambos | A | 1/0 | 1 | 1,33% | 1/0 | 100% | +0,161197 | 0,161197 | 0,161197 | N/D | 0 | 0,002149 |
| Conjunto 75 | A | B | 5/2 | 3 | 4% | 3/0 | 100% | +1,277466 | 0,425822 | 0,290248 | N/D | 0 | 0,017033 |
| Conjunto 75 | A | C | 4/1 | 3 | 4% | 3/0 | 100% | +1,277466 | 0,425822 | 0,290248 | N/D | 0 | 0,017033 |
| Conjunto 75 | B | B | 6/2 | 4 | 5,33% | 3/1 | 75% | +0,277466 | 0,069366 | 0,225722 | 1,277466 | 1 | 0,003700 |
| Conjunto 75 | B | C | 5/1 | 4 | 5,33% | 3/1 | 75% | +0,277466 | 0,069366 | 0,225722 | 1,277466 | 1 | 0,003700 |

Las medias por signo son +0,161197 R para la única ganancia de A,
+0,425822 R para las tres de B o C en el control y el conjunto, y −1 R
donde existe pérdida. Las demás quedan indefinidas. El archivo incluye
`IntegratedEconomics` por población y categoría de la primera reserva.
El campo `byContext` usa el tamaño de cada subconjunto (etiqueta vacía
cuando no hubo origen). El control conserva sus denominadores originales.

## Embudo y atribución

Las etapas hasta geometría cuentan claves. El par x/y identifica objetivos
de sesión A/B cuando difieren. Los conteos de reserva y posteriores son
por fecha. Estructura se refiere a disponibilidad M5. Resolución indica
que el arbitraje permitió continuar.

| Población | Política | Cruces | Retenidos | Estructura | Confirmados | Resueltos | FVG | Pullback | Realineación | Geometría |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Control | A | 136 | 25 | 20 | 17 | 12 | 4 | 4 | 2 | 2 |
| Control | B | 136 | 136 | 87 | 74 | 46 | 27 | 23 | 11/13 | 8 |
| Control | C | 136 | 100 | 68 | 55 | 36 | 19 | 16 | 9 | 6 |
| Bloque 1 | A | 5 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Bloque 1 | B, C | 5 | 5 | 4 | 4 | 2 | 2 | 2 | 0/1 | 0/1 |
| Bloque 2 | A | 11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Bloque 2 | B, C | 11 | 11 | 11 | 9 | 3 | 1 | 1 | 0 | 0 |
| Septiembre | A | 16 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Septiembre | B, C | 16 | 16 | 15 | 13 | 5 | 3 | 3 | 0/1 | 0/1 |
| Conjunto | A | 152 | 25 | 20 | 17 | 12 | 4 | 4 | 2 | 2 |
| Conjunto | B | 152 | 152 | 102 | 87 | 51 | 30 | 26 | 11/14 | 8/9 |
| Conjunto | C | 152 | 116 | 83 | 68 | 41 | 22 | 19 | 9/10 | 6/7 |

En septiembre hubo ocho cruces indeterminados, cuatro en conflicto y
cuatro sin cobertura H4. Ningún `Passed`, `Contrary` ni
`OppositeAlternative`. A excluyó todos al cruce. B y C dieron el mismo
resultado en cada fecha y objetivo. El 7 y el 17 no hubo cruce. Para
las otras nueve fechas el [detalle por clave](nasdaq-extended-development-h4-policy-replication-v1.ndjson)
conserva el primer instante, el contexto, la decisión de cada rama y la
comparación con B. Ocho claves acabaron en `TriggerArbitrationUnresolved`,
tres en `MaterialEventsAtSameCut`, dos en `TriggerContextInvalidated`,
una en `StructuralAvailabilityUnavailable` y otra en `ContinuationInverted`.
La clave restante corresponde a London Low del 4 y depende del objetivo. Ninguna reserva
nueva necesitó consolidación de varios orígenes.

En el control B rechazó las reservas del 13 y 24 de agosto por evidencia
de setup en conflicto. C vetó el primer caso por contradicción y conservó
el segundo sin cobertura. Los rechazos carecen de R. El 29 de octubre
dos orígenes equivalentes produjeron una sola posición en las tres políticas
(`Passed`, +0,161197 R). A excluyó las ganancias del 2 de octubre
(`Indeterminate`, +0,290248 R) y del 7 (`OppositeAlternative`, +0,826021 R).
C conservó todas las entradas de B. En el conjunto A conservó una,
excluyó dos ganancias y evitó una pérdida solo con objetivo B. Frente a B
no hubo entradas nuevas ni sustituidas para A o C.

**Veredicto experimental.** Septiembre aporta el primer ejemplo observado
de pérdida evitada por A. El filtro suprimió toda la exposición adicional.
Este caso no permite atribuirle capacidad para discriminar pérdidas.
Tampoco hay una prueba diferencial entre B y C en las fechas nuevas.
Una sola posición adicional y cuatro cierres como máximo por combinación
no bastan para seleccionar política, estimar rentabilidad futura ni promover
una hipótesis. Los resultados se mantienen fuera de ACTIVE y de la Demo.

## Reproducción y validación

Con la raíz externa de evidencia en `MONEYWAY_BINDING_DEVELOPMENT_ROOT`,
conservar el directorio `nasdaq-extended-development-h4-policy-replication-v1`
con `preselection.json`, `coverage.json`, `block-1` y `block-2`. Cada bloque
contiene los cuatro pares de archivos NPY/JSON y
`authorized-retrospective-packet-v1.json`. La reproducción usa los mismos
originales. Para comprobar los bytes del paquete de cada bloque se puede
ejecutar `tools/research/prepare_nasdaq_retrospective.py` con `--source`
apuntando a su carpeta, `--dataset development-2026-09-block-1` o
`development-2026-09-block-2` y `--output` con un destino nuevo.
Se requieren también los tres paquetes de control en las rutas relativas
del [inventario original](nasdaq-integrated-development-v1.json).

```powershell
$env:DOTNET_PROCESSOR_COUNT='1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MONEYWAY_STUDY_PROTOCOL=(Resolve-Path 'docs/research/nasdaq-integrated-development-v1.json').Path
dotnet restore MoneyWay.sln --disable-parallel -m:1
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --filter FullyQualifiedName~NasdaqH4PolicyComparisonTests
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqH4PolicyComparisonTests --logger "console;verbosity=detailed"
dotnet test MoneyWay.sln --no-build -m:1
```

La primera exportación con `MONEYWAY_SEPTEMBER_EXPORT=1` exige un archivo
inexistente. Dejar la variable sin definir para reproducir y comparar cada
byte en memoria. Ambas ejecuciones dieron el mismo SHA-256 LF
`a78793fce4ec5ccfb42d760fedab3601c2566d4ab3cef8e4bf5516c55bd0ee43`.
El control reprodujo su SHA-256 exacto. Se verificaron originales y metadatos
de las cinco poblaciones y los 33 inventarios fecha/reloj de septiembre.
Retirar las observaciones de salida posteriores al corte no cambió cortes
H4, caminos terminales, orígenes, instantes de reserva ni identificadores
de consolidación. Esta prueba deja que el desenlace cambie al retirar
evidencia futura. La causalidad es condicional al modelo nominal.

NuGet encontró los nueve proyectos al día. Compilación sin advertencias ni
errores. Pasaron las nueve unitarias H4 y tres verificaciones focalizadas
de alcance, separación y cobertura.

La regresión secuencial de la solución finalizó con 5018 aprobadas, cero
fallos y 17 omisiones condicionadas por material local, PostgreSQL de
prueba y exportaciones opcionales. Se recalcularon las métricas desde
las posiciones de los 24 grupos de bloque, extensión y conjunto.

| Medición | Disco libre GiB | RAM libre MiB | Margen de compromiso GiB |
|---|---:|---:|---:|
| Inicio | 10,363 | 4634 | 10,898 |
| Mínimos muestreados | 10,313 | 3819 | 10,074 |
| Fin de regresión | 10,396 | 4931 | 11,134 |

Muestras discretas del equipo. La validación terminó antes de la tarea de
descarga de Visual Studio prevista a las 14:06 Bogotá. El margen de disco
exige comprobarlo de nuevo antes de otra etapa intensiva. MT5, collector
y Demo siguieron activos. Se verificó la publicación final de la séptima
sesión y se preservaron las restricciones de ejecución y admisión.
