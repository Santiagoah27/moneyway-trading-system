# Nasdaq Independent Directional Replication V1 · cierre de ejecución

28/12/2026, Bogotá. **Bloqueada por datos en la primera solicitud.** La asociación permanece sin estimación externa. La incertidumbre estadística de la réplica tampoco se puede medir. No se activó otra investigación.

## Decisiones anteriores a la consulta

- [Paquete aprobado](../nasdaq-opening-range-directional-replication-v1/approval.json), [enmienda de estabilidad](amendment.md), [declaración y sustitución de custodio](clearance.md), [matriz de exposición](overlap.tsv). La aceptación de potencia limitada se mantiene. Se admitieron los siete ciclos, incluido C1, para intentar la adquisición. Control funcional bajo un propietario, sin custodia humana independiente.
- Misma definición de amplitud, horizonte y cálculo. Los siete signos anuales tienen uso descriptivo. Permanecen el contraste primario, ambas mitades, sensibilidad al día y mes de mayor contribución, referencia incondicional y vetos económicos. Ni la potencia ni el criterio de estabilidad causaron la parada.
- [Preparación](../../../tools/research/directional_replication/prepare.py) sobre las plantillas verificadas, [admisión técnica](../../../tools/research/directional_replication/control.py), [medición cerrada](../../../tools/research/directional_replication/analysis.py) y [pruebas](../../../tools/research/directional_replication/checks.py). Calendario de 1.827 fechas más una apertura previa, 65 cierres y 16 sesiones breves. Se verificaron relojes Windows, límites, tabla de 143 bloques, versiones de bibliotecas y huellas de los 14 marcadores C1 comparables. No se llegó a reconciliar C1 con una descarga nueva.
- Siete comprobaciones sintéticas correctas sobre calendario, continuidad, causalidad, estadística de bloques, decisión con un año negativo, presupuesto y lector. La prueba sin red rechazó live, remoto y ausencia de monitor. Ejercitó dos solicitudes simuladas, recuperación y detección de alteración. La compilación local del fuente se comprobó con ECJ. Santiago compiló aparte en JForex4 Demo. El JFX se vinculó por nombre de clase en el contenedor, formato, tamaño, fecha y hash. No se demuestra identidad de bytecode mediante inspección del contenedor.

## Intento real y parada

A las 19:23:48,915 Bogotá, 29/12/2026 00:23:48,915 UTC, quedó registrado el envío 1, USATECH.IDX/USD M1 Bid NO_FILTER, desde 30/11/2011 14:30 hasta 18/12/2011 14:30 UTC exclusivo. Permiso de 61 ms desde la concesión. El lector creó `1.part` vacío y emitió `NQDirectionV1 STOP 1 IOException`. El monitor registró el alto. Un permiso, un envío de 286 posibles, cero respuestas selladas, cero barras admitidas, cero pares de bloques y ningún envío Ask. Ninguna lectura de resultados económicos.

La existencia del parcial sitúa el fallo en la persistencia posterior a la llamada a getBars. Los 19 archivos asociados de caché Bid M1 tenían cero bytes. Se examinaron sus metadatos, sin extraer cotizaciones. Evidencia compatible con una respuesta vacía. El aviso genérico no registra el número devuelto ni discrimina entre guardas del lector y errores de E/S. No demuestra por sí solo una fecha de inicio de retención del proveedor. Los permisos previos y el envío coinciden. La recuperación en frío rechazó el intento sin resultado, sin reenvío. No usar Start otra vez.

## Límite aritmético, sin imputación

La solicitud consumida deja sin Bid utilizable la apertura del 30 de noviembre de 2011 y doce sesiones de diciembre (1–2, 5–9 y 12–16). La del 19 requiere la apertura del 16. La primera pareja todavía posible sería la del 20. Incluso si llegara todo el resto, el techo del primer ciclo es 251 − 12 − 1 = **238/262 (90,84 %)** frente a 249 exigidas. Faltan al menos 11. El máximo global teórico sería 1.749/1.827 (95,73 %), insuficiente para salvar el incumplimiento por ciclo. Se verificó con la máscara de límites y, por separado, enumerando pares de aperturas de contado consecutivas. Los techos no son coberturas observadas. Los demás ciclos siguen sin medir.

## Comparación económica

El [indicio retrospectivo](../nasdaq-opening-range-directional-replication-v1/README.md) fue Δ firmado +14,697 pb. En [Development expuesto](../nasdaq-opening-range-state-v1/README.md), 745/782 pares, High 343, Reference 402. Alzas 58,02 % y 52,49 %. Spread descriptivo S medio de 1,320 y 1,336 pb. C3 quedó en 246/261. La frecuencia secundaria no superó la jerarquía confirmatoria. No se recalculó esa muestra.

En réplica son N/D el Δ, medias, frecuencias, referencia incondicional, contribuciones anuales, semestres, meses, mitades, retiradas, límites de incertidumbre, S, R − S y proxy Bid/Ask. Sin ejecución acreditada ni retorno neto. Cero pases económicos y cero reproducciones económicas. Se cotejaron nuevamente la cadena del intento, los sellos y la imposibilidad de cobertura. No se utilizó Validation ni HeldOut.

## Custodia y decisión

Estación privada `C:/MoneyWay/session/nq-opening-direction-replica-v1-fdd9df94`. Buzón local `Strategies/files/NQDir_65df6b9745d9` de JForex4. Recursos en GiB al envío y al sellar el fallo, respectivamente, según el monitor de Windows. Disco 18,80 y 18,80, RAM disponible 4,07 y 3,96, margen de compromiso 10,07 y 10,06. Ninguna guarda de recursos provocó la parada.

| Artefacto | SHA-256 |
|---|---|
| Tabla previa | `65df6b9745d99cd480eb722d521d052dbb22be4a1cf687fce8243d52f6af9c94` |
| Manifiesto congelado | `32ce702e412d6ec5af0d4214cb9fbc145baa9f58617b439af90ff84dba3e8cc1` |
| NQDirectionV1.jfx | `e3dd5d195ae2e7f1858e5b6540acf7ddd2ca6b44813e862edd53afc49a7e7a6e` |
| release.json | `50446e252aa4840ce87ec1132b5985ba9b11cc80bda58e2b3a76272eeb543eda` |
| blocked-attempt.json | `a5b30bdbdb658113fedcd76feb4d0a1810c853159b06d74369cb24d67737fafa` |

**Recomendación.** Mantener el indicio sin promoción y cerrar este intento. Antes de plantear otra ejecución, aclarar con Dukascopy si JForex Demo conserva M1 bilateral del primer intervalo y cómo interpreta una respuesta vacía. Sin contacto automático, reintentos, recortes ni nuevas variantes.
