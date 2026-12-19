# Nasdaq · disponibilidad de SL estructural y sincronización V1

**Decisión experimental.** En 64 fechas expuestas de Development, esperar un HL/LH no produjo una señal nueva utilizable. Proteger una reacción o el origen permitió describir cuatro de las seis ramas bloqueadas, en tres de cuatro eventos, sin conseguir una sola apertura adicional. Ninguna política mejoró el R observado. No hay evidencia de que el stop previo fuera sistemáticamente demasiado amplio.

## Alcance reproducible

[Protocolo y fuentes](nasdaq-stop-synchronization-v1-protocol.md) congelados antes del contraste, SHA-256 LF `777385cd3c7e4da8c593140976e9328807f07a5198b4b1c58da165fafea9d965`. [Inventario](nasdaq-stop-synchronization-v1.ndjson) SHA-256 LF `9e1441a0a871123139810d45d676af25a7f645f7f6ff7179f8102a4f7dea709c`. [Métricas](nasdaq-stop-synchronization-v1-metrics.json). Sin holdout. US100, proveedor Demo UTC+3 condicional. Horas de tablas en Bogotá. Solo evidencia nominal cerrada, sin afirmar recepción autenticada ni secuencia intrabar.

Reproducción cronológica desde preparación de los 136 candidatos originales mediante el cursor canónico. Se cotejan dos trazas comprimidas por fecha, las identidades por rama y el estudio TP completo en la primera señal. La clave de unión con [TP V1](nasdaq-structural-tp-v1.ndjson) es día, arm, key, marketEventId y referenceKey. Allí constan inventario, contactos y horas de disponibilidad de objetivos. El [registro por etapas](nasdaq-directional-models-v1-stages.ndjson) y [direcciones](nasdaq-directional-models-v1-paired.ndjson) preservan el contexto por candidato sin veto. No se duplican los paquetes de velas. El inventario de este estudio detalla solo ramas con señal, incluyendo SC compartida diagnóstica. El resto permanece en los controles originales.

Primera letra del código de resultado A = sesión A y TP A, B = sesión B y TP B. Segunda letra = SL. EA solo comprueba el control de sesión E con TP y SL originales. Las decisiones originales sin geometría de la sensibilidad quedan en initial. Las reservas de esa sensibilidad usan solo geometrías según TP V1. La reserva por sesión y el desenlace proceden del simulador integrado con todos los candidatos concurrentes autorizados, nunca de sumar ramas. Los campos de selección alternativa se leen en comparison, la procedencia del TP original sigue en el estudio congelado. Resultados contrafactuales sin cotización ejecutable.

## Reconstrucción de la sensibilidad

Todas las ramas afectadas son SC de vigencia indeterminada. Ancla = apertura M5 activa. Cruce = apertura M1, observable al minuto siguiente. El retroceso es el primer registro del escaneo. Los objetivos de sesión y TP B estaban intactos en T. El cierre adverso M5 estricto ya había invalidado todos los HL/LH antes del FVG. No faltaba historia. La última estructura del lado protector era LL en BUY y HH en SELL.

| Fecha y referencia | Cruce | Ancla | SC | FVG | Retroceso | T | Rotos/confirmados y última pérdida | Sesión / TP |
|---|---|---|---|---|---|---|---|---|
| 24 jul AL | 08:42 | 09:00 | 09:10 | 09:55 | 10:02 | 10:11 | 7/7 08:30 | 28570,7 / 28343 |
| 27 jul AL | 08:32 | 09:40 | 09:55 | 11:05 | 11:06 | 11:11 | 10/10 10:35 | 28627,7 / 28063,3 |
| 19 ago LL y AL | 08:49 y 08:51 | 09:15 | 09:30 | 09:45 | 09:46 | 09:54 | 8/8 08:50 | 29688,7 / 29566,7 |
| 26 ago LH y AH | 08:31 y 08:44 | 08:55 | 09:15 | 09:30 | 09:31 | 09:46 | 12/12 08:45 | 29079,1 / 29101,9 |

| Fecha | Potencial y primer cierre posible | Primer HL/LH posterior, solo diagnóstico | Causa de abstención B |
|---|---|---|---|
| 24 jul | 28226,7 a las 10:15, sin confirmar | HL 28220,2 a las 10:20 | Contacto TP 10:12 |
| 27 jul | Sin extremo pendiente | HL 27912,8 a las 11:25 | Arbitraje compartido desde T |
| 19 ago | 29459,1 a las 09:55, sin confirmar | HL 29458,9 a las 10:00 | Dos identidades, toma opuesta 09:57 |
| 26 ago | 29183,9 a las 09:50, sin confirmar | LH 29213,3 a las 10:00 | Dos identidades, inversión del FVG 09:50 |

Cinco extremos pendientes por rama representan tres extremos únicos. Cero confirmaciones de esos extremos, incluso contando diagnósticos tras cancelación. Las relaciones posteriores son pivotes diferentes. De seis ramas, una queda fuera por arbitraje y cuatro tienen competidor desde T. En seguimiento técnico paralelo terminan cinco antes de poder fijar protección, incluida la única sin competencia. Sin reservas congeladas en esas fechas. Ninguna de seis logra el par protección y realineación fresca. El intervalo desde protección válida a señal y desde cruce a apertura nueva queda indefinido. No se puede medir un cambio de distancia por esperar. Se observa pérdida del TP en la única espera independiente.

Minutos por rama, mínimo / mediana / máximo. Cruce a SC 28 / 40 / 83, SC a FVG 15 / 15 / 70, FVG a T 6 / 12,5 / 16 y T al siguiente HL/LH técnico 6 / 11,5 / 14. No hay IFVG entre estos seis disparadores. Los dos casos de agosto cuentan por cada cruce, sin multiplicar intentos. En el primario llegan a señal 11 ramas, 10 con resolución original. Solo tres carecen de SL (24 jul y 26 ago), con TP A consumido a 28316,4 y 29148,2 respectivamente. Ninguna inicia espera. C aporta una referencia y D dos sin geometría nueva.

## Geometrías adicionales con sesión y TP B

El estudio no sustituye la asociación humana HL/LH. C y D cambian ese requisito como hipótesis ajenas al contrato original. Se exige pivote simple confirmado, desplazamiento por cierre y ausencia de retorno al extremo desde confirmación. No basta tocar liquidez. En todas las filas el TP estaba disponible, la espera adicional es cero y se usa el cierre de señal.

| Fecha y SL | Apertura y confirmación del pivote | Entrada de referencia | SL | TP | Riesgo | Recompensa | Ratio | Disposición |
|---|---|---:|---:|---:|---:|---:|---:|---|
| 24 jul C | 09:45 / 09:55 | 28287,7 | 28119,8 | 28343 | 167,9 | 55,3 | 0,3294 | Reserva, contacto antes de apertura |
| 27 jul C | 10:35 / 10:45 | 28016,7 | 27846 | 28063,3 | 170,7 | 46,6 | 0,2730 | Solo documental |
| 27 jul D | 09:40 / 09:50 | 28016,7 | 27804,3 | 28063,3 | 212,4 | 46,6 | 0,2194 | Solo documental |
| 26 ago D, LH y AH | 08:55 / 09:05 | 29153,9 | 29277,9 | 29101,9 | 124 | 52 | 0,4194 | Una reserva rechazada por conflicto |

El 19 de agosto ninguna alternativa cumple. En 22 ramas de sensibilidad (13 con resolución original), A y B producen 16 geometrías de 11 eventos, C 18 de 13 y D 19 de 13. Solo 8, 8, 9 y 10 respectivamente provienen de ramas con resolución original. En las 16 comparables C amplía dos riesgos y D amplía quince, ninguno disminuye. Medianas de riesgo / recompensa / ratio sobre la población de cada política, incluida la composición nueva, A y B 89,9 / 75,65 / 1,0094, C 99,5 / 52,7 / 0,5877 y D 142,4 / 52 / 0,4440. La mejora es de disponibilidad documental. No se demuestra protección equivalente ni mayor eficiencia.

## Economía bruta y regresiones

| Configuración | Geometrías | Reservas | Sin apertura tras reserva | Entradas / TP / SL | R total | Media por resuelta |
|---|---:|---:|---:|---|---:|---:|
| AA, AB, AC cada una | 3 | 2 | 1 | 1 / 1 / 0 | +0,290248 | +0,290248 |
| AD | 3 | 2 | 1 | 1 / 1 / 0 | +0,271542 | +0,271542 |
| BA, BB cada una | 16 | 5 | 3 | 2 / 2 / 0 | +1,116269 | +0,558134 |
| BC | 18 | 6 | 4 | 2 / 2 / 0 | +1,116269 | +0,558134 |
| BD | 19 | 6 | 4 | 2 / 2 / 0 | +0,758607 | +0,379304 |

Frecuencia 1/64 (1,5625 %) y 2/64 (3,125 %). En los ocho brazos, cero abiertas incompletas y cero resultados ambiguos tras apertura, 100 % de acierto observado, media ganadora igual a la media por resuelta, descenso cerrado máximo 0 R. Factor de beneficio y media perdedora indefinidos. Conflictos el 24 de agosto en ambos grupos y además 13 de agosto y 29 de octubre en sensibilidad, más los rechazos de la tabla anterior. Sin imputar R a reservas sin apertura, señales bloqueadas ni resultados incompletos. Tamaño insuficiente para validar esperanza, sin costes reales.

- 2 oct SELL. Cruce 08:43, SC 09:45, FVG 10:00, señal 10:03, apertura +81 minutos a 30920,1. SL 31049,3, TP 30882,6, riesgo 129,2 y recompensa 37,5. B y C conservan +0,290248 R. D usa 31058,2, riesgo 138,1 y +0,271542 R. Persiste contradicción H4.
- 7 oct BUY. Cruce 08:37, confirmación 08:55, FVG 09:25, señal 09:32 y apertura +56 minutos a 31042,7 a las 09:33. Sensibilidad con TP 31097,3 y recompensa 54,6. A/B/C mantienen 30976,6, riesgo 66,1 y +0,826021 R. D cambia a 30930,6, riesgo 112,1 y +0,487065 R. El TP original de la comparación primaria estaba consumido.
- 20 jul SELL 09:57. Referencia 28731, SL 28892,1, TP B 28697,7, riesgo 161,1 y recompensa 33,3. Ningún cambio de precio o reserva. Arbitraje pendiente.
- 14 ago BUY, control de sesión E. Apertura 11:26 a 30015,4, SL 29970, TP 30026,5 y −1 R. Fuera del corte humano de las 11:00 y dentro de la extensión experimental exclusiva de las 11:30. No se contrastaron otros stops en ese control.

## Validación y trazabilidad

Con MONEYWAY_BINDING_DEVELOPMENT_ROOT en C:/MoneyWay/session y MONEYWAY_SYNC_EXPORT ausente, ejecutar `dotnet test tests/integration/MoneyWay.IntegrationTests -m:1 --filter FullyQualifiedName~NasdaqStopSynchronizationDevelopmentTests`. La exportación inicial exige archivo nuevo. `python -B tools/research/summarize_stop_synchronization.py` reproduce las métricas con el agregador de TP V1. Vectores de n, mínimo, mediana y máximo. El primer corte se compara con y sin sufijo. Los cortes de espera se evalúan por orden y se separan de diagnósticos posteriores. La simulación de apertura vuelve a comprobar el minuto intermedio. Se conservan los 47 bloqueos de igualdad en 38 fechas, los controles V2/V3 y la [evidencia de diciembre](nasdaq-arbitration-resolution-v1.md) por separado.

Registro de incidencias previo a la validación final. Primer intento de exportación, CompareStopPolicies, 42 s, ArgumentException «Original synchronized M5 and directional M1 evidence with provenance required». Se había enviado un minuto ordinario de espera al evaluador de realineación. Se separó el cálculo de pivotes mediante StrictConfirmedPivots y Classify y se reservó la evaluación direccional para señales reales. No hubo exportación parcial. Segundo intento correcto, 2 min 18 s. Primera agregación, AssertionError en la comprobación EA al comparar el acumulado de todo el control con la pérdida de agosto. Se corrigió la aserción para verificar exclusivamente la fecha solicitada, conservando también la ganancia de octubre. Sin cambios de protocolo ni de resultados.

## Preparación de Integrated V2

**Única implementación recomendada** — comparador experimental restringido Integrated V2. Congelar antes de ejecutar tres configuraciones anidadas sobre las mismas fechas. (1) reproducción V1 íntegra, (2) cambiar solo TP a B, (3) mantener TP B e introducir objetivo de sesión B. Esta separación permite medir disponibilidad local y luego continuidad del objetivo, sin optimizar por R. Mantener en todas dirección E con H4 original y episodio diagnósticos, precedencia estricta B de disponibilidad, arbitraje original de disparador único, vigencia SC sin resolver y control de origen IFVG, SL A y primera realineación M1 sin reintento. Mantener el mismo límite de una reserva, identidad, apertura y horizonte. No hace falta otro estudio aislado de tiempos antes de ese contraste. La pérdida estructural precede al FVG y ninguna espera sobrevivió. Esto no descarta otras hipótesis de tiempos en otra población.

La preparación es para comparar en Development. Persisten admisión temporal, igualdad, dirección, independencia, validez de candidato y de ancla, resolución SC/IFVG, protección ejecutable, costes y necesidad de validación independiente. Sin ensamblar V2, modificar ACTIVE, admitir señales, desplegar ni ejecutar órdenes.
