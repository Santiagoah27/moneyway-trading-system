# Nasdaq · eficiencia de entrada, riesgo estructural e invalidación causal V1

**Decisión de investigación del 26 de diciembre de 2026. No integrar E/F/G
en V6.** Los brazos ejecutables conservaron la frecuencia, pero ninguna
variante derivada de V5 alcanza expectativa bruta positiva en P1. El
cambio de TP pesa más en el deterioro de V5 que el incremento de aperturas.
No se acredita rentabilidad de V4. La muestra es expuesta y temporalmente
condicional. Sin promoción, cambio de estrategia activa o autorización
operativa.

[Informe técnico y económico completo](results.md) · [matriz de atribución previa](phase-1.md)
· [protocolo congelado](protocol.md) · [Development](development.md)
· [convenciones y fuentes](interpretation.md) · [custodia](custody.md)
· [reproducción P1](p1-reproduction.json)

## Respuestas a las doce preguntas

1. **Por qué empeora V5.** A las 11:00 los cierres conocidos de V4 suman
   +1,347247 R y los de V5 TP-B −8,297841 R. En trece aperturas comunes
   solo cambia el objetivo y se pierden 7,699485 R. Las cuatro bajas
   retiran +2,234694 R netos y las 27 altas suman +0,289090 R.
2. **Qué cambia la selección.** De las 27 altas, 19 proceden de persistencia
   con protección posterior, seis de conservar TP-B tras consumirse TP-A
   y dos requieren ambas condiciones. La pérdida del origen SC explica
   las cuatro bajas. El incremento neto es 23. Las
   [comparaciones entre pasos](p1-steps.tsv) aíslan también el inicio
   temprano del pullback y la disponibilidad conjunta.
3. **PullbackRangeReclaim.** No se demuestra una demora material evitable
   por la regla de rango completo. Se conserva de V4 a V5.
4. **E1.** La única recuperación correctiva temprana entre 356 rutas
   con corte M1 fue el 22 de marzo de 2022. Faltaba el SL obligatorio y
   la señal ejecutable posterior pertenece a otro intento. Mejora de
   precio, latencia ejecutable y R de esa entrada quedan N/D.
5. **E2.** Una espera obligatoria perdería al menos siete TP directos por
   +4,421477 R. Otros dos retornos llegaron tarde a las 11:00. No hay
   contrato de ejecución que permita asignar beneficio a los contactos.
6. **F1.** Distingue antigüedad, confirmación y vigencia. Trece controles
   usan un extremo anterior al ancla. Ocho son ganadores y uno incompleto.
   La antigüedad no justifica sustituir el SL.
7. **F2.** Cambia una protección, conserva 12,8 puntos y amplía el riesgo
   de 31,8 a 59,7 puntos. Pierde 0,188110 R a riesgo monetario inicial
   igual. Conserva las ganadoras sin evitar pérdidas.
8. **G.** G1 reduce tres de los 24 SL comunes y otras dos pérdidas de B.
   Las cinco siguen siendo pérdidas. Sacrifica una ganadora a las 11:00
   y otra en la extensión. El delta de G1-B cambia de +0,771008 R en
   los 61 pares resueltos a −0,223645 R en 64 pares a las 11:30. En
   las dos censuras del control, G1 realiza −1,210126 R sin delta
   comparable. G2 no permite deducir una salida de escenario.
9. **Contribución individual.** Ver [pares](p1-pairs.tsv) y
   [desglose](p1-paired.tsv). A las 11:00 F2 aporta −0,188110 R sobre
   cada TP. G1-A resta 0,909935 R en los pares resueltos. E1, E2,
   F1 y G2 permanecen descriptivos.
10. **Gestión.** Conservar D+B1 y D+B2 como comparadores separados.
    A las 11:00 D+B1 recupera +5,117066 R respecto de B y D+B2 recupera
    +4,963533 R con DD observado de 9,19 frente a 10,16 R. G1+B1
    deteriora los pares en ambas ventanas. G1+B2 cambia de signo entre
    ventanas. No se justifica combinarlos con D.
11. **Frecuencia.** Sobre 583 días, V4, TP-A y TP-B abren 40, 55 y 63
    posiciones hasta las 11:00 y 41, 57 y 66 hasta las 11:30. Cada
    contrafactual F/G conserva exactamente las reservas abiertas de su
    control. No se transforma un diagnóstico E en una apertura.
12. **V6.** No hay base suficiente para construirla. La mejor suma
    conocida derivada de V5 a las 11:00 es −3,180776 R en D+B1. Incluso
    limitando la sensibilidad a los dos TP máximos de las posiciones
    censuradas, la cota superior es −1,593870 R. Las hipótesis surgieron
    tras conocer resultados de P1. La sensibilidad a unas pocas fechas
    y la diferencia frente a Development limitan la generalización.

## Inventario y alcance de una posible V6

| Hipótesis | Estado experimental | Evidencia y límite |
|---|---|---|
| B1 y B2 | SupportedCandidate | Protección de conversiones con costes de oportunidad diferentes |
| D50, D+B1 y D+B2 | SupportedCandidate | Moderan el deterioro de B sin acreditar expectativa positiva |
| C | InsufficientEvidence | No mejora el agregado de TP-B |
| E1 | DiagnosticOnly | No hay precio anterior con el mismo intento y SL disponible |
| E2 | DiagnosticOnly | Un contacto no acredita ejecución ni prioridad |
| F1 | DiagnosticOnly | Distingue vigencia y pertenencia, sin prioridad universal |
| F2 | InsufficientEvidence | Una sustitución, mismos puntos y peor R |
| G1-A | RejectedByEvidence | Reduce el resultado emparejado y sacrifica ganadoras en ambas ventanas |
| G1-B | InsufficientEvidence | Sensibilidad al corte, al cambio de censura y a una ganadora individual |
| G1+B1 | RejectedByEvidence | Pierde frente al BE directo en ambas comparaciones emparejadas |
| G1+B2 | InsufficientEvidence | Sin mejora consistente frente a B2 |
| G2 | DiagnosticOnly | Pérdida de una protección sin definición de cambio contrario de escenario |

Las clasificaciones se refieren a los usos contrastados en esta población.
`SupportedCandidate` solo identifica un contraste experimental defendible.
La correspondencia con el mentor y toda promoción requieren validación
humana. La condición de estrategia sigue siendo `candidate`.

Para un eventual diseño experimental conservar la adquisición causal de
V5, su reserva única, apertura diferida, SL estructural y ambos TP como
controles. Mantener B1 y B2 como referencias individuales y D+B1 y D+B2
como comparadores. No seleccionar un ganador mediante el máximo histórico.
Quedan sin evaluar E1+F1, E/F con D y G con D. Falta un fundamento
independiente para combinarlos. Quedan pendientes reloj y disponibilidad
histórica acreditados, costes verificables, evidencia independiente y
decisión del propietario. No se implementó Integrated V6.

## Validación y custodia

- Base de dev y origin/dev verificada en
  `a62718c39dd638d484ce4bdad6968c266d160e32`. Padre
  `77de25a534465952b42849e1ccb4da240635e2d7`. Los hashes de B/C/D se
  contrastaron con el commit original. Solo cambia en el código previo
  el registro del comando de investigación en Program.cs.
- Se verificaron la firma separada sobre el registro E/F/G, las tres DLL
  vinculadas, el inventario de 45 archivos, el operador y los seis destinos.
  Los diez registros de acceso coinciden con las cinco cohortes y los 16
  paquetes autorizados. Las 583 fechas de cada pasada reprodujeron las
  3.498 filas originales y sus controles de gestión. Hubo coincidencia
  byte a byte de los 583 expedientes entre pasadas y de las cadenas por
  cohorte. SHA-256 del vector ordenado de hashes de sesión
  `72c862689cd94e6948059722d01215219b665af5509203cabae375fa4c2f85e3`.
- Dos pasadas idénticas de Development. Sin restauración adicional.
  Build secuencial sin advertencias ni errores. Se corrigió una discrepancia
  de fecha entre julio y agosto en dos pruebas sintéticas. Las 78 pruebas
  focalizadas y las siete de integración por pasada quedaron aprobadas.
- Regresión previa a la firma con 5.192 pruebas .NET aprobadas, 17
  omitidas por dependencias locales y 93 pruebas de herramientas aprobadas.
  Mínimos de disco, RAM y margen de compromiso en P1 de 21.082, 3.141 y
  9.006 MiB. Las tres guardas se mantuvieron.
- Regresión posterior a P1 con `dotnet test MoneyWay.sln --no-build -m:1 --tl:off`,
  `DOTNET_PROCESSOR_COUNT=1` y `DOTNET_GCConserveMemory=6`. Pasaron 228
  pruebas de Domain, 3.637 de Application, 1.282 de integración y 45 de
  backtesting. En total 5.192 aprobadas, cero fallos y 17 de integración
  omitidas por requisitos de capturas, replays o PostgreSQL. Esos casos
  no quedan validados. Mínimos muestreados de disco, RAM y margen de
  compromiso de 22.285, 3.287 y 9.303 MiB. Pasaron las 98 pruebas de
  herramientas con `python -B -m unittest discover -s tests/tools -p 'test_*.py'`,
  incluidas cinco reconciliaciones nuevas sobre resultados publicados.
- Hitos operativos conservados. Las siete publicaciones prospectivas
  finales y sus recibos de frontera mantuvieron sus hashes. El recibo
  25636, fechado el 24 de diciembre, está íntegro y sin avance durante
  la investigación. No acredita frescura de adquisición. Windows Update
  y CBS indican reinicio pendiente. No se reinició Windows ni se
  programaron observaciones.

La [guía de custodia](custody.md) documenta la ejecución de P1 y
[Development](development.md) la reproducción local. Verificar
[SHA256SUMS](SHA256SUMS) con los bytes de texto normalizados a LF.
Los archivos externos de aprobación y firma se verifican como binarios,
sin normalizar ni volver a serializar.

`IndependentHoldoutPreserved = true` · `DemoPromotionAuthorized = false`.
