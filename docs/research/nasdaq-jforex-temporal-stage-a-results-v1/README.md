# Nasdaq · Calificación temporal JForex V1 · Resultado A

**28/12/2026 · Etapa A completa. NO GO para B y la adquisición completa.** El primer M5 de formación sigue sin actividad acreditada en 15 fechas de C1. La viabilidad de V1 con esta evidencia está bloqueada. La causa exacta de esas barras sigue indeterminada.

[Plan aprobado](../nasdaq-jforex-temporal-qualification-v1/approval.json) · [Recibos](receipts.tsv) · [Detalle temporal](coverage.tsv) · [Ciclos](cycles.tsv) · [Resultado sellado](result.json) · [Alternativa de tres años](c2-c4-review.json)

## Ejecución y custodia

El propietario aprobó exclusivamente A, aportó evidencia de compilación en Demo Local y declaró desconocer otros accesos o evaluaciones. Esta declaración tiene alcance personal. Se verificaron hash del manifiesto, plan, archivos de estación, identidad del JFX local, bibliotecas, evidencia anterior y reservas. El JFX quedó vinculado a la liberación por su huella, sin atestación del código cargado en memoria.

El monitor concluyó con código 0, 18 envíos y 18 respuestas, 36 registros y 75 marcas. Entre 12:27:36.526 y 12:27:41.268 Bogotá transcurrieron 4,742 s, de ellos 1,722 s acumulados en getBars. Sin reintentos. Las 115.620 filas procesadas incluyen ambos lados y tramos coincidentes entre filtros. La estación conservó metadatos técnicos, sin exportar los precios. Se verificaron la correspondencia de los hashes declarados con el diario y las huellas de los archivos. No es posible recalcular el OHLCV original desde las máscaras.

Mínimos de las 36 lecturas en GiB de disco, RAM disponible y margen de compromiso, respectivamente, 16,624 / 4,238 / 10,262. Crecimiento privado máximo observado de 5,93 MiB. El auditor sellado y un recálculo independiente coincidieron en las ventanas. Copia verificada de marcas, diario, liberación y resumen en `C:/MoneyWay/session/nq-jforex-temporal-v1-3c7a7e97/sealed-stage-a-results-v1`.

## Qué demuestra el contraste

Se cotejaron 39.420 aperturas por lado, incluidas las [máscaras R2](../nasdaq-jforex-qualification-results-v1/README.md) previamente medidas. En ese dominio NO_FILTER tiene 39.420 filas y WEEKENDS mantiene 28.470. Las 10.950 eliminadas eran planas sin volumen. El filtro conservó otras 8.927 con esas mismas características. No eliminó minutos de volumen positivo. Sin asimetrías de presencia, cruces OHLC registrados ni cambios de máscara en los minutos conservados.

En las primeras 14 jornadas hábiles del 1 al 20 de diciembre de 2017 y el 9 de enero de 2018 se repite el patrón. Primer volumen bilateral a las 07:05 UTC y último a las 20:59. Los cinco minutos desde las 07:00 UTC (02:00 Bogotá) son planos y sin volumen en ambos lados bajo ambos filtros. Son 75 minutos críticos. Hay actividad posterior en las 15 fechas, por lo que no se pueden descontar como cierres completos. El contraste no autentica una pausa oficial, un fallo del proveedor o el origen sintético de una barra. Los [avisos históricos](../nasdaq-jforex-temporal-qualification-v1/README.md) no demuestran todos los horarios ordinarios.

El 10/04/2018 hay volumen desde las 06:05 UTC y el prefijo está completo. El 10/07/2018 hay volumen desde las 00:00. Las planas positivas de enero y octubre de 2019 permanecen. El 13/04/2021 conserva dos minutos sin volumen en formación. No se determina una fecha de cambio de régimen ni se atribuye toda incidencia del proveedor a C1.

## Primeras 14 jornadas de C1

| Tramo | Componentes con volumen bilateral | Días completos |
|---|---:|---:|
| Asia H1 | 0/126 | 0/14 |
| Londres H1 | 61/84 | 0/14 |
| H4 de contexto UTC | 37/140 | 0/14 |
| Última H4 a las 12:00 UTC | 9/14 | 9/14 |
| Aperturas de formación anteriores a 08:30 Bogotá | 5.372/5.460 M1 y 1.061/1.092 M5 | 0/14 |
| Decisión con cierre anterior a 11:00 | 2.083/2.086 M1 y 403/406 M5 | 13/14 |
| Prefijo completo exigido | 7.455/7.546 M1 y 1.464/1.498 M5 | 0/14 |

Se requieren todos los componentes del grupo. En H4 se cuentan ranuras por fecha, incluso cuando ventanas de contexto se superponen. H1/H4 son diagnósticos, sin aplicar sus carencias a la máscara del candidato. El 20/12 faltó volumen en decisión a las 13:34, 13:47 y 14:06 UTC. Desde 15:59 UTC la primera falta de actividad aparece a las 21:00 en las 14 fechas, tras 301 minutos. No se evaluaron posiciones. Un hueco posterior no invalida retrospectivamente la entrada. En el TSV los intervalos son minutos UTC desde medianoche con fin exclusivo. ND conserva ventanas sin sondear y el guion indica conjunto vacío.

## Decisión de cobertura

Hay 31 fechas distintas con evidencia parcial o completa del prefijo, incluidas 13 nuevas. Se conservan los canales CSV y API por separado en la trazabilidad. De 1.043 fechas, 1.012 carecen de sondeo. No hay medición del porcentaje poblacional definitivo. En cycles.tsv la última columna supone que todas las fechas no sondeadas pasan y mantiene sin acreditar los prefijos pendientes. No es una cota de admisibilidad independiente de la interpretación temporal.

C1 necesita 248/261. Con las primeras 14 sin acreditar solo serían posibles 247/261 (94,64 %). Al agregar el 09/01 quedan 246/261 (94,25 %), incluso si las 243 fechas sin medir fueran completas. Sería preciso acreditar al menos dos de las 15 además de todas las restantes, y resolver la pérdida sistemática. El protocolo impide declarar un fallo definitivo solo por volumen cero. Tampoco permite dar por válido el primer M5 contando filas planas. El veredicto operativo es detener la ampliación, con admisibilidad histórica pendiente. No se aplicó ajuste de denominador ni se incluyó el aviso del 16/01 como una falla observada.

## Alternativa previa a cualquier resultado económico

El [calendario para revisión](c2-c4-proposal.tsv) conserva íntegros C2, C3 y C4, incluidos festivos, casos inciertos y el 13/04/2021. Son 36 meses desde diciembre de 2018 hasta noviembre de 2021. La única partición propuesta procede del [plan anterior](../nasdaq-jforex-temporal-qualification-v1/README.md). No se optimizaron las fechas. La anomalía repetida se ha observado en C1 y falta descartar su repetición en las demás estaciones.

Mantener la hipótesis, ventanas, 95 % global y por ciclo, protección temporal, exclusiones, costes, presupuesto y pruebas de robustez. Mínimos nominales de 743/782 y 247/260, 248/261, 248/261. Se han observado 13 fechas de este intervalo, con 12 prefijos completos bajo el diagnóstico de volumen, y quedan 769 sin sondear. Ni esa fracción ni la mera presencia de filas acreditan el 95 %.

El [protocolo V1, §5](../nasdaq-strategic-discovery-v1/README.md) estima 814–4.589 fechas para el efecto y la potencia de planificación. Incluso en el extremo favorable faltan 32 fechas nominales. La alternativa solo se propone como Development exploratorio. Una revisión previa deberá resolver suficiencia, nueva partición cronológica de las dos mitades (propuesta de 18 meses cada una), permisos, escala, comparabilidad de filtros y custodia. No sustituye ni modifica V1.

**Única acción propuesta.** Revisar la población C2–C4 y su limitación de potencia antes de autorizar otro protocolo. La revisión no autoriza consultas. No se ejecutó B, adquisición masiva, evaluación económica ni acceso a Validation o HeldOut. Sin cambios en Demo, MT5, ACTIVE, Integrated V4/V5, admisión canónica o broker.
