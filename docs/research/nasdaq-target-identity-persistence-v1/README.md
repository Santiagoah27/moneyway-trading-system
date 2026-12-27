# Nasdaq · identidad del objetivo y calidad de persistencia I/J

**NO GO para Integrated V6.** El [informe final](results.md) y los
[casos individuales](cases.md) documentan la doble reproducción de
583 sesiones P1. La gestión parcial con BE directo conserva las 63
aperturas de las 11:00 y mejora +5,1171 R frente a TP-B, pero todavía
pierde 3,1808 R brutos. La [verificación final](verification.md) incluye
incidencias de recursos, pruebas y alcance de la [evidencia](p1-reproduction.json).

Investigación experimental aislada. El [protocolo](protocol.md) y el
[manifiesto](manifest.json) fijan las hipótesis, las 16 series y los
controles. [La reconstrucción previa](baseline.tsv) utiliza solo resultados
publicados. Véanse la [atribución preliminar](prior.md), la [comparación de Development](development.md) y la [custodia](custody.md).
Los importes son R brutos modelados y las cotizaciones son
indicativas. El reloj histórico sigue siendo condicional. Se mantienen
`IndependentHoldoutPreserved = true` y `DemoPromotionAuthorized = false`.

## Qué se contrasta

El motor V4 evalúa el objetivo de sesión bajo su variante B. El TP local
de ese control usa `NasdaqStructuralExit.Choose('B')`. El nombre TP-A en
V5 corresponde precisamente a esa primitiva. La investigación compara
precios, conjuntos de referencias y geometría en los prefijos y comprueba
las aperturas en cada ciclo completo. No se duplican los resultados de
I1 cuando coincide con TP-A. La letra B del TP indica la preferencia
por extensiones M5 de V5. SC-B1 es la invalidación previa a la entrada.
B1 de gestión es el BE directo posterior. Son decisiones distintas.

Los nombres de reloj, de menos a más permisivo, son `Off`, `P0T0`,
`P1T0` y `P1T1`. Los tres últimos conservan el estudio de sincronización
original. Off conserva la vía A de NasdaqSetupPersistence con veto SC-B1.
Se vuelve a pasar por el motor de objetivos y la reserva única. Las
variantes de gestión sin prefijo usan P1T1. D50 usa mitad en A y mitad en
B solo con dos referencias legítimas y una misma apertura viable. Las
combinaciones D+B1 y D+B2 conservan la segunda pierna con la protección
correspondiente. Se mantienen los controles internos congelados de
gestión para comprobar su hash. Solo se comparan las series del manifiesto.

## Trazabilidad

Las tablas se leen por población, fecha de Bogotá y ventana. Las marcas
ISO de la evidencia de cálculo se expresan en UTC nominal. En baseline
la hora de entrada se expresa en Bogotá. Las ventanas se solapan.
Un campo ND expresa ausencia o incertidumbre. Un par con un lado ausente
carece de delta resuelto.

| Tabla | Unidad y lectura |
|---|---|
| calendar | Todas las fechas, incluso sin posición. Apertura o motivo por brazo. |
| opportunities | Todas las oportunidades del control, incluso sin señal protegida. |
| waiting | Eventos relevantes de la espera P1T1, intentos, reloj, protección, soporte y vetos. No es un registro de ticks. |
| signals | Señales con protección, todas en P1T1 y las de reserva en los otros relojes. Primer intento, cambio de pivote, tramo favorable y contacto posterior separados. |
| references | Inventario por señal. Marco, padres, coordenadas, contacto y vigencia. Las columnas de distancia a la entrada se rellenan al observar una apertura B. |
| vetoes | Pérdida de origen por cierre B1 y penetración B2 en el prefijo de entrada V4 cuando existen casos. |
| slots | Toda reserva o apertura por política, geometría, identidad, detalles de las piernas y resultado. La gestión conserva el TP final de B. |
| attribution | Una fila por fecha con apertura original o principal. Los precios A y B son propuestas disponibles en la señal, aunque no se abra una posición. |
| pairs | Contrastes por fecha con apertura o reserva distinta. La posición sustituida cuenta como baja y alta. |
| paired | Matrices completas y anuales. `delta` suma parejas resueltas. `differenceOfKnownSums` compara agregados conocidos sin imputar operaciones. |
| effects y groups | Efectos emparejados y métricas por mecanismo diagnosticado en los controles, nunca filtros de admisión. |
| metrics | Economía agregada y anual sobre las fechas efectivamente incluidas. |

Las tablas se enlazan por día, ventana, política y setup. Los identificadores
separados por `|` mantienen todos los empates. `Episode` comienza en la
apertura de la vela ancla decisiva. `Historical` precede a esa frontera.
`Mixed` conserva ambas procedencias. Son comparaciones temporales. No
certifican por sí solas pertenencia económica al episodio. La activación
del objetivo de sesión tiene identidad distinta de los TP locales.
La llegada inicial de protección y la confirmación del pivote final
pueden diferir. En las señales sin espera se observa la protección en la
propia señal. El recorrido favorable hasta la señal se mide en puntos
desde el primer cierre. El de la M1 posterior se mide desde el cierre
protegido. No se suman como beneficio ni se usan para decidir.

Las extensiones preservadas se calculan frente a P1T1-B cuando B gana
más que A con objetivos diferentes y ambas resueltas positivas. Se
distingue retención completa, reducida, perdida y censurada. Ganadoras
retiradas mide pérdida de identidad de la posición, y sacrificadas mide
cambio de resultado conservando la entrada. La frecuencia usa las sesiones
cubiertas, sin extrapolar años incompletos. `perSessionR` usa sesiones con
resultado conocido o sin apertura. `knownRPerEligible` divide el acumulado
conocido por las fechas cubiertas. La sensibilidad retira la mejor
operación manteniendo el resto de la muestra. Ninguna cifra incluye
costes de ejecución ni acredita Bid/Ask.

## Reproducción y custodia

Desde la raíz del repositorio, `python -B -m tools.research.seal_nasdaq_target_identity`
valida el inventario previo y reproduce la tabla inicial y el manifiesto.
El alcance SHA-256 es `35e551bc5e2f82f4e6e9d39874edf4ab6bd7465de84c66df65dd60274295d23e`.
Los archivos textuales del repositorio usan LF al calcular hashes.
Los registros binarios externos usan sus bytes originales.

En el entorno autorizado de Development, ejecutar la prueba de integración
`NasdaqH4PolicyComparisonTests.TargetIdentityDevelopment` de forma secuencial,
con `MONEYWAY_BINDING_DEVELOPMENT_ROOT` apuntando a los paquetes de Development
y `MONEYWAY_IJ_DEV_EXPORT` igual a 1 y después 2. Los dos registros deben
ser idénticos. El control E/F/G completo se verifica contra su digest
original. Los archivos se crean una vez o se comparan sin sobrescribir.

P1 requiere firma separada del propietario sobre el registro del operador,
ejecutable y seis destinos. El Worker aislado acepta únicamente
`nasdaq-target-identity`, verifica la firma, el manifiesto, los motores
y la selección antes de cargar precios. Cada cohorte registra el acceso,
verifica los artefactos y reinicia su cadena de resultados. En cada fecha
se recalculan R2, B/C/D y E/F/G y se cotejan con los hashes anteriores.
El identificador de la aprobación anterior reproduce el contenido del
control histórico dentro del cálculo. La autorización efectiva es la nueva.
El Worker compara las dos pasadas antes de emitir el registro de cierre.

Para verificar las tablas de una población ya completada, ejecutar
`python -B -m tools.research.compare_nasdaq_target_identity development`
o su modalidad `p1` limitada al registro completo ya autorizado.
`--write` crea únicamente tablas ausentes. No se publican los archivos
de precios, las credenciales ni el material privado de firma.
