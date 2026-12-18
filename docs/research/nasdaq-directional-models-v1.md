# Nasdaq · Comparación causal de dirección V1

**Conclusión.** La preparación original pierde contexto por el horizonte de diez velas. Extender el mismo evaluador sin atravesar huecos aporta evidencia en ambas direcciones y descubre conflictos. H1 y M15 permiten observar transiciones intradía. Ningún filtro positivo respalda una de las tres geometrías en su realineación. Un solo resultado contrafactual no identifica una ventaja predictiva.

## Trazabilidad

[Protocolo, contratos y fuentes](nasdaq-directional-models-v1-protocol.md) sellados antes de comparar. SHA-256 UTF-8 LF `2454e708f6b5d737be4e5881b74c3272d4cc89df88911a774d9479aa23545833`. Muestra expuesta. Las 64 fechas contienen 136 identidades, no observaciones independientes. Un mismo día puede aportar ambos lados. El 20 de agosto se conserva sin candidato.

- [Índice de hitos y procedencia](nasdaq-directional-models-v1-stages.ndjson). Dos inventarios y 64 pares gzip idénticos. Los tiempos son los de conocimiento nominal de cada etapa. Las afirmaciones M5 conservan su ID. El cruce se compara al cierre de la primera M1 demostrada, un minuto después de su apertura. El inventario original conserva la hora de apertura.
- [Resultados emparejados](nasdaq-directional-models-v1-paired.ndjson), SHA-256 `04429def04e407b4b567d46df7d8e6671f0cd4449f41c9297ac80370669ecb6b`. Una fila por día. Relacionar paired por candidateId con rows del índice y con [el inventario original](nasdaq-integrated-development-v1-sessions.ndjson). Cada observations.t remite a evidence.t, con estado, protección, confirmación, pivotes e invalidaciones para A, B1 y B15. H y L identifican pivotes, Dual simultaneidad sin precedencia. Cada ID de vela conserva la apertura nativa en segundos, con resta de 10800 para proyectar UTC. B15 concatena sus tres M5 en orden. Los campos original y episode contienen perfiles H4, eventos, causas y aperturas ausentes. Las horas de tablas narrativas son Bogotá.
- [Métricas globales, mensuales, transiciones y resultado emparejado](nasdaq-directional-models-v1-metrics.json). Cada etapa muestra cambios respecto de H4, preparación fija y corte anterior. El pase es local a esa etapa, sin concatenar permisos ni sustituir la vigencia. Las geometrías emparejadas son intersecciones retrospectivas con el inventario, nunca entradas del evaluador. En E no se interpreta la ausencia de filtro como soporte. En C y D, cobertura alternativa indica solo que el modelo no devuelve Unavailable. No equivale a reparar H4.

## Diagnóstico de las 136 clasificaciones originales

| Causa primaria | Casos | Evidencia |
|---|---:|---|
| Ventana H4 incompleta | 27 | 13 lunes, cuatro de diez cierres disponibles |
| Pivotes insuficientes | 76 | 28 sin dos extremos de ninguno de los lados, 24 sin dos altos solamente y 24 sin dos bajos solamente |
| Estructura mixta sin escenario decisivo | 14 | Pares incompatibles entre altos y bajos |
| Ambigüedad | 4 | Último alto y bajo en la misma vela, aun con HH y HL |
| Estructura alcista | 10 | Seis BUY y cuatro SELL |
| Estructura bajista | 2 | Dos BUY contradichos |
| Estructura mixta con ruptura direccional | 3 | Tres contradicciones, 30 julio, 12 agosto y 14 octubre |

Las filas 2–4 suman los 94 indeterminados. En 62 de los 76 con parejas insuficientes hay referencias provisionales en 1/1. Usarlas anticiparía confirmación. Los perfiles 2/2 y 3/3 carecen de parejas completas en los 109 casos con cobertura. El algoritmo reúne direcciones distintas de estructura, contexto, persistencia y escenarios. No exige unanimidad de los tres perfiles. El único soporte procede de seis compras del 15 y 29 de julio y 14 de agosto. La ruptura puede inclinar un contexto mixto, sin demostrar tendencia persistente. No hubo rescate adicional por wickfill retenido en la ventana corta. No se identificó un error de código que explique las abstenciones.

El historial H4 se cierra a las 08:00 y no vuelve a cerrar hasta las 12:00 bajo esta proyección. Las 78 aperturas faltantes de sábado/domingo se verificaron directamente en los tres paquetes. No hay secuencia continua que permita recuperar las 27 clasificaciones. No se etiquetan como cierres autenticados. El episodio extiende la ventana en 39 sesiones y llega hasta 28 barras. Entre los 94 indeterminados, 16 pasan a soporte, 19 a contradicción, 12 a conflicto y 47 siguen sin dirección. Dos soportes y dos contradicciones anteriores también pasan a conflicto. Hay 16 conflictos en total. La ampliación separa pérdida de memoria y falta de datos, sin acreditar la dirección verdadera.

A retiene una corrección protegida en siete candidatos antes indeterminados. Dos reciben soporte y cinco contradicción. El 23–24 de julio conserva 29184,7, el 13 de agosto 29696,0 y el 29 de octubre 29350,7. Son hipótesis de protección, no etiquetas humanas de retroceso. El diagnóstico de expansión muestra el último evento, por lo que una ruptura opuesta en el mismo cierre sustituye al diagnóstico de retorno. No decide el sentido. La selección 1/1 no elimina ambigüedad de vértices duales. Ningún brazo usa información de libro ni imputaciones de recepción. Se contrastaron 7296 M5 con las cinco M1 de cada intervalo y sus OHLC coincidieron.

## Comparación

S, X, I y U significan soporte, contradicción, indeterminación (incluido conflicto) y cobertura insuficiente. La primera columna recoge preparación para el lado observado después. Las demás cuentan pases locales tras excluir cancelaciones conocidas.

| Brazo | 08:00 S/X/I/U | Cruce /136 | M5 /74 | FVG /27 | M1 /11 | Decisión /1 | Candidatos con cambio entre cortes |
|---|---|---:|---:|---:|---:|---:|---:|
| H4 | 6/9/94/27 | 6 | 5 | 1 | 0 | 0 | 0 |
| Episode | 20/26/63/27 | 20 | 14 | 5 | 2 | 0 | 0 |
| A | 14/19/76/27 | 14 | 10 | 3 | 2 | 0 | 0 |
| B1 | 29/33/74/0 | 24 | 6 | 1 | 0 | 0 | 22 |
| B15 | 26/50/60/0 | 15 | 5 | 0 | 0 | 0 | 59 |
| C | 0/0/136/0 | 0 | 20 | 8 | 5 | 0 | 20 |
| D | 3/12/121/0 | 2 | 1 | 0 | 0 | 0 | 13 |
| E | sin clasificación | 136 | 74 | 23 | 11 | 1 | 0 |

| Mes | Sesiones | Candidatos | Pases a la confirmación H4 / Episode / A / B1 / B15 / C / D / E |
|---|---:|---:|---|
| Julio | 21 | 44 | 4 / 2 / 2 / 0 / 0 / 2 / 0 / 21 |
| Agosto | 21 | 46 | 1 / 7 / 4 / 2 / 4 / 11 / 0 / 31 |
| Octubre | 22 | 46 | 0 / 5 / 4 / 4 / 1 / 7 / 1 / 22 |

- Al cruce, 53 tienen algún soporte, incluidos 23 con contradicción de otro brazo. Otros 60 solo tienen oposición y 23 no tienen dirección única en ningún brazo. En algún corte hay soporte local en 75 candidatos, nueve nunca tienen un sentido clasificable y 52 carecen de soporte pese a observar oposición. Esta unión describe heterogeneidad y no es una regla de selección. La incertidumbre verdadera no tiene etiqueta independiente.
- H1 y M15 tienen cobertura intradía completa. Entre los 27 originales sin cobertura, H1 aporta 8 soportes y 6 contradicciones, M15 uno y 13. Entre preparación y cruce H1 cambia en 10 casos y M15 en 42. A la confirmación ambos habrían mantenido 20 soportes si quedaran fijos a las 08:00, contra seis y cinco dinámicos. En M1 serían tres y cuatro fijos, ninguno dinámico. M15 contradice nueve de once realineaciones. Dinamismo no prueba detección más temprana de giros correctos. Un sesgo tendencial puede oponerse sistemáticamente a una entrada de reversión.
- C distingue 28 arbitrajes pendientes, 26 ramas únicas sin regreso estricto al cierre y 20 con regreso. No existe voto independiente del disparador. Siete de las 20 terminan en invalidación del contexto y ninguna llega a geometría. Cuatro hitos FVG observados ya tenían cancelación, tres por toma opuesta y uno por objetivo. En C solo ocho de doce soportes FVG permiten pase local. En B15 los dos ya habían caducado. Se conserva la evidencia sin reactivar candidatos.
- D al cruce deja 112 estructuras incompletas, ocho conflictos intradía, dos conflictos superiores, 13 acuerdos con contexto superior limitado y una continuidad. No se observó la rama de posible reversión respaldada por C. D describe desacuerdo sin aportar una ventaja demostrada. C no clasifica continuación opuesta como prueba de fallo.
- E cuantifica la ausencia de veto. Los 136 conservan bloqueos independientes. Ningún modelo positivo admite las dos geometrías BUY del 24 de agosto o la SELL de octubre en el corte de realineación. E preserva el conflicto entre las dos evidencias de agosto y la reserva rechazada. Una abstención sin resultado independiente no es un falso negativo demostrado.
- Se conservan igualdad estructural (47), autenticación, relevancia, H1 condicional, revisiones, cruces repetidos, independencia, vigencia, arbitraje (28), invalidación SC, FVG específico, SL/TP experimental, límites de apertura, quotes ejecutables, costes y validación independiente. Sin cambio de las ventanas originales. No se evaluó expectativa neta.

## Regresiones

**2 octubre, London High 30953,6.** Cruce 08:43–08:44, SC 09:45, FVG 10:00, realineación y decisión 10:03, apertura modelada 10:04 conocida al cierre siguiente. H4 original indeterminado por un solo máximo confirmado 1/1. Episode contradice SELL por ruptura alcista 1/1 y estructura alcista 2/2. A observa expansión pero un vértice dual impide afirmar sentido. H1 alcista con protección 30689,2 en todos los cortes. M15 pasa de ambiguo a alcista en el corte SC, protección 30832,2. D pasa de incompleto a contradicción con contexto superior limitado. C espera hasta SC y permanece indeterminado porque el cierre 31016,4 supera el nivel. Estos estados persisten a las 10:00 y 10:03. Solo E omite el veto. Se conserva SELL 30920,1, SL 31049,3, TP 30882,6 y +0,290248 R bruto. Contrafactual por contradicción H4 e invalidación SC sin definir. Sin inferencia de rentabilidad.

**14 agosto.** AH SELL contradicho por H4, Episode y A alcistas (protección A 30040,2), B1 y B15 indeterminados al cruce, C sin disparador, D incompleto. Igualdad estructural intacta. LH SELL separado tiene a las 09:15 B15 bajista y rechazo C con IFVG y cierre 30136,8 bajo 30195,5. La invalidación de las 09:20 precede al hito FVG de las 10:05. Ninguna reclasificación posterior habilita la entrada.

**Diciembre fuera de muestra.** [Cortes H4 y evidencia humana](nasdaq-causal-h4-directional-compatibility-v1.md) y [seguimiento](nasdaq-integrated-causal-downstream-fvg-m1-v1.md). 14, recibo 14290, falta cobertura M1. 15, preparación 15651 alcista, 15687 conserva referencias distintas. 16, 17075, estructura bajista frente a fakeout alcista, orden sin resolver. 17, dirección indeterminada e IFVG SELL del 18580 invalidada por cierre 27075 sobre 27069,7 en 18585.

El 18 se inspeccionó por separado en modo lectura. Sonda de preparación 19802 SHA-256 92fb4ec5d5700c4db59405e2ac40c7a76c350212bdb48a54b1befad55d24851a. H4 histórica posición 1 de 27103,3 a 27277,3. Expansión alcista sin atribuir dirección validada. Posición cero excluida. Publicación de 20041 SHA-256 d6bd242bbeb440dbb4cb97821fde2ca8168079a69cc1f6cc9973a55cf997f5b3 conserva V2 UnresolvedSameSideAnchorReplacement y V3 AmbiguousFirstTrigger con SC e IFVG y diez revisiones. Sin introducir diciembre en el contraste.

## Reproducción y límites de ingeniería

1. Desde la raíz, Python 3.11 o posterior, ejecutar `python -B tools/research/extract_directional_stages.py C:/MoneyWay/session <archivo-nuevo>` con aserciones activas. Comparar hash con el índice. El lector consume el formato concreto de las trazas selladas. No es un parser general para otras versiones.
2. Definir `MONEYWAY_BINDING_DEVELOPMENT_ROOT=C:/MoneyWay/session` y ejecutar `dotnet test tests/integration/MoneyWay.IntegrationTests -m:1 --filter FullyQualifiedName~NasdaqDirectionalComparisonTests`. Sin MONEYWAY_STUDY_OUTPUT ni MONEYWAY_DIRECTION_EXPORT se compara la salida exacta. Una ruta nueva en MONEYWAY_DIRECTION_EXPORT exporta una copia. El primer intento de compilación falló por visibilidad de Compare y nulabilidad de frame antes de ejecutar la comparación. Se usó el informe público y se comprobó el frame. No hubo ajuste de contratos ni resultados descartados. En las pruebas sintéticas se separó el retorno de una ruptura opuesta al siguiente cierre para comprobar ambos diagnósticos.
3. `python -B tools/research/summarize_directional_models.py` valida las métricas. Un argumento opcional exporta a ruta nueva. Los evaluadores no leen ficheros. La prueba usa 281 cortes distintos fecha/hora y contrasta prefijos y sufijos añadidos para las estructuras y el rechazo. Estado y elegibilidad se separan. El corte de decisión coincide con la realineación de la única reserva con entrada. No se incorpora su vela posterior a la decisión.

**Siguiente implementación única.** Backtest integrado pareado de políticas direccionales con H4 fijo como referencia, Episode para aislar memoria, H1 fijo y actualizado para aislar el momento, C para contrastar rechazo y E como control. Aplicar el filtro en el corte predefinido de cada política antes de reservar, sin reutilizar intentos invalidados, y registrar exclusiones y costes no identificables. Mantener A como diagnóstico de sensibilidad, B15 y D como diagnósticos de conflicto. El estudio actual mantiene reservas intactas y no responde a cómo cambiarían al integrar el filtro.
