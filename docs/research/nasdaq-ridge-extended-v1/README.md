# Ridge V1 · Recuperación histórica de 2022 a 2025

**Corte del 29/12/2026 en Bogotá.** El encargo de Santiago «Ridge V1 Extended Historical Recovery» autoriza revisar el complemento de P1 y exige decisión expresa sobre cualquier excepción. El [protocolo de descubrimiento, §1](../nasdaq-strategic-discovery-v1/README.md) excluye los cuatro años completos. La [transferencia de 2026](../nasdaq-ridge-recent-2026/README.md) mantuvo ese límite. Bajo esa regla hay **cero sesiones ya habilitadas**. El [alcance propuesto](amendment.json) delimita la única excepción solicitada. SHA-256 de los bytes UTF-8 LF del JSON `288819215e672b9fb60d06c507d32177be7a71742bdc147c3523590bac106454`.

## Censo previo a cualquier evaluación

| Año | Fuera de P1 | Cerradas | Prefijo protegido | Dependencia temporal | Solo gobernanza | Fechas de contexto¹ | Consultas máximas | M1 por lado |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 2022 | 106 | 5 | 0 | 25 | 76 | 10 | 204 | 29.486 |
| 2023 | 145 | 9 | 0 | 46 | 90 | 16 | 272 | 34.966 |
| 2024 | 98 | 6 | 0 | 10 | 82 | 5 | 190 | 31.633 |
| 2025 | 111 | 7 | 5 | 19 | 80 | 5 | 186 | 30.853 |
| Total | 460 | 27 | 5 | 100 | 328 | 36 | 852 | 126.938 |

¹ Las 36 son un subconjunto de las 100 descartadas como objetivos. El fallo de sus propias dependencias permite aislar marcas de su jornada que otras fechas sí necesitan. La propuesta solo incluye esas 98 marcas. Ninguna de las 36 se puntúa.

El [inventario individual](eligibility.tsv) registra una fila por fecha, categoría y motivo, las cinco aperturas previas en orden inverso (t1 a t5), pertenencias nominales a P1, marcas denegadas, solapamientos origen>fecha P1 y uso propuesto. En cierres y prefijos los cinco ordinales son informativos. El guion indica ausencia o inaplicabilidad. La clasificación es exclusiva y se aplica en este orden.

1. Conciliar las dos ventanas del [inventario de pertenencia](../nasdaq-historical-clock-resolution-v1/membership.tsv) sobre los 1.043 días laborables. Se reservan las 583 identidades P1, incluso si el contado cerró. De las 460 restantes, 27 cierres y los [cinco prefijos](../nasdaq-h-retro-04-custody-v1-exposure.json) del 24–26 y 29–30 de septiembre de 2025 son inadmisibles. Se respeta la [rectificación de custodia](../nasdaq-h-retro-04-custody-v1.md).
2. Contar las cinco aperturas anteriores de contado sin saltar ninguna por falta de permiso. Según el [contrato congelado](../nasdaq-conditional-expectation-v1/contract.md), Ridge necesita la apertura t5, el cierre t2 y en t1 la apertura más cierres horarios desde 09:59 ET hasta el último minuto regular. De 428 jornadas, 89 necesitan precios de P1 y las cinco del 3 al 7 de enero de 2022 requieren diciembre de 2021, fuera del alcance. En 13, 14, 20 y 21 de julio de 2023 P1 figura únicamente en t3 o t4. Contar esos ordinales no requiere consultar su mercado.
3. Reservar también los tramos de origen de P1. Para cada fecha P1 proteger desde las 13:00 UTC menos el mayor valor entre 40 horas y cuatro horas por cada barra de `effectiveH4`, hasta las 05:00 UTC siguientes. Es una envolvente conservadora del [prefijo efectivo](../../../tools/research/resolve_nasdaq_clock_population.py) y del horizonte intradía. Impide además el 04/05/2023 por la apertura del 27/04, el 15–18/05/2023 por el prefijo del 19/05 y el 10/03/2025 por los prefijos del 11–13/03. La pertenencia nominal por sí sola dejaría pasar estos conflictos.
4. Las 328 restantes solo están bloqueadas por gobernanza. Aun con autorización, siguen sujetas a disponibilidad bilateral real. No se sustituyen marcas ausentes, no se rellena un hueco y un desconocido queda fuera de la media económica. La selección es parcial y estacional. No se anualiza ni se usa como validación independiente.

## Límites de la enmienda

El [manifiesto de intervalos](requests.tsv) especifica inicio inclusivo, fin exclusivo UTC y finalidad. Calendario estadounidense según [2022–24](https://ir.theice.com/press/news-details/2021/NYSE-Group-Announces-2022-2023-and-2024-Holiday-and-Early-Closings-Calendar/default.aspx), [2023–25](https://ir.theice.com/press/news-details/2022/NYSE-Group-Announces-2023-2024-and-2025-Holiday-and-Early-Closings-Calendar/default.aspx) y [cierre extraordinario de Nasdaq del 09/01/2025](https://ir.nasdaq.com/news-releases/news-release-details/nasdaq-announces-closure-its-us-markets-honor-national-day-0). Los intervalos incluyen 322 sesiones de 390 minutos y seis de 210 minutos (25/11/2022, 24/11/2023, 29/11 y 24/12 de 2024, 28/11 y 24/12 de 2025). Se deduplican los minutos ya presentes y se coteja la conversión UTC con Eastern Standard Time de Windows. Cada marca adicional ocupa un intervalo de un minuto.

Solo USATECH.IDX/USD M1 BID y ASK, NO_FILTER, JForex4 Demo local, custodia privada, 426 pares secuenciales sin reintentos, USD 0. Límites de recursos e aislamiento de RidgeDec30 del procedimiento reciente. Únicamente el [ajuste Full 2020](../nasdaq-conditional-expectation-v1/models.tsv) publicado, idéntica normalización, abstención, costes y horario de transferencia. El calendario de 2026 queda fuera de esta excepción. Permanecen intactos CoverageBlocked, las reglas anteriores, P1, Validation y HeldOut. Sin autorización operativa ni órdenes.
