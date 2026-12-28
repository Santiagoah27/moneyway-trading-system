# Nasdaq · Elegibilidad causal ante interrupciones V1

**Calificación cerrada. NO GO formal.** El archivo es íntegro para el inventario de 782 fechas. El prefijo M1/M5 requerido por EXP-NQ-STRUCTURAL-RESUMPTION-V1 está completo en 738. El análisis causal conserva además una cancelación anterior al hueco, fuera del cómputo formal. No se observaron desenlaces económicos.

[Clasificación de las 44 fechas](decisions.tsv) · [87 intervalos y tramos intactos](incidents.tsv) · [Cortes por lado](cuts.tsv) · [782 fechas](sessions.tsv) · [Resumen](summary.tsv) · [Siguiente evaluación propuesta](exploration.md) · [Paquete pendiente de aprobación](proposal.json)

## Fuente y autoridad

El propietario autorizó esta calificación desde `abc8c58f3838182227529832471074bdfee09325`. Se aplican [Discovery V1 §§2–3](../nasdaq-strategic-discovery-v1/README.md), [V2](../nasdaq-strategic-discovery-v2/README.md) y la [separación de custodia aprobada](../nasdaq-historical-data-semantic-contract-v1/README.md). El estado estratégico permanece experimental. El archivo adquirido y la inspección técnica no constituyen evidencia de ejecución ni validación financiera.

Única fuente de mercado, [archivo privado](../nasdaq-raw-archive-v1/execution.md) de Dukascopy USATECH.IDX/USD. Se verificó el índice SHA-256 `0d32328020ffd2aa9c04fdcbbc6993f6ef70b392e354b47fff64082fb3fc928b`, las 428 entradas de cuarentena y 61 pares, reutilizando el [verificador de custodia](../../../tools/market-data/jforex/custody.py). Las 3.154.680 barras concuerdan en cronología, tamaño de las series, OHLCV y simetría de aperturas. Los datos de calificación anteriores solo sirven de contraste documental. No se consultó JForex, ni otra población, ni se publicó ningún precio.

## Cobertura y decisión

| Ciclo | Fechas | Eligible técnico | NotEvaluable formal | Cobertura | Mínimo | Margen |
|---|---:|---:|---:|---:|---:|---:|
| C2 | 260 | 247 | 13 | 95,00 % | 247 | 0 |
| C3 | 261 | 237 | 24 | 90,80 % | 248 | −11 |
| C4 | 261 | 254 | 7 | 97,32 % | 248 | +6 |
| Global | 782 | 738 | 44 | 94,37 % | 743 | −5 |

La máscara formal se selló antes de inspeccionar dependencias estructurales. Fechas de Bogotá, UTC−5, horas locales, intervalos de apertura con fin exclusivo. Desde las 02:00 hasta cierres anteriores a las 11:00 se exigen 539 M1 y 107 grupos M5 completos. La preparación utiliza 390 M1 y 78 M5 antes de la ventana de 08:30. Las restantes son 149 y 29. Todas las ventanas tienen filas bilaterales. La prueba exige volumen positivo a ambos lados, conserva las planas positivas según V2 y no presume liquidez ejecutable. Asia, H1 y H4 no intervienen en esta máscara. No se descontaron festivos ni se redujo el umbral.

| Primera incidencia u observación | C2 | C3 | C4 | Total | Decisión al llegar el hueco |
|---|---:|---:|---:|---:|---|
| Prefijo entero sin actividad bilateral | 3 | 3 | 2 | 8 | NotEvaluable |
| Formación parcial interrumpida | 9 | 20 | 4 | 33 | NotEvaluable |
| Estructura pendiente durante la ventana | 1 | 0 | 1 | 2 | NotEvaluable |
| Cancelación anterior e irreversible | 0 | 1 | 0 | 1 | NoTrade diagnóstico |

Hay 43 decisiones indeterminadas y una abstención demostrable en los dos diagnósticos de lado. No se convierte esa abstención en una fecha formal adicional. No se asignan resultados a las 738 sesiones completas. Los 87 tramos afectados suman 6.448 minutos y afectan a 1.332 grupos M5. Ninguna de las 44 satisface las 107 M5 completas, incluso prescindiendo de la exigencia M1 independiente. Los 14 casos con pérdidas en ambos tramos se cuentan por su primera incidencia. No se reconstruye una secuencia tras el hueco.

## Qué se pudo observar

Una M1 solo informa al cierre modelado. Si el minuto sin actividad abre a las 09:30, la ausencia se conoce a las 09:31 y el cierre anterior de las 09:30 sigue válido. Ningún precio se interpola. El primer hueco previo a la ventana deja desconocida la cadena de pivotes y sus cancelaciones. Esto impide afirmar que se habría tomado o descartado una oportunidad.

Solo tres fechas alcanzan las 08:30 con formación continua y pierden después la cobertura requerida. Se truncaron ambas series antes de la primera apertura afectada y se comprobaron todos los prefijos de la ventana hasta ese corte. Se utilizaron M5 cerradas, pivotes estrictos conocidos al cierre de la vecina derecha, reinicio por extremo dual, secuencia sin comprimir, primera geometría y contactos, y la primera tentativa M1 de recuperación. Los lados se diagnosticaron por separado sin seleccionar el más favorable. Ninguna inferencia usa la evolución posterior al corte.

| Fecha | Tramo utilizable desde 08:30 | Primer hueco | Se conoce | Conclusión |
|---|---:|---|---|---|
| 05/12/2018 | 60 min | 09:30 | 09:31 | Sin cuarto pivote calificante hasta el corte. No se conoce el resto de la ventana. |
| 02/01/2020 | 114 min | 10:24 | 10:25 | Cuarto pivote confirmado 10:00, primer cuerpo contrario 10:01, rango congelado 10:04, nuevo contrario 10:06 sin recuperación confirmada. Terminación sin reentrada. |
| 29/03/2021 | 42 min | 09:12 | 09:13 | Sin cuarto pivote calificante hasta el corte. La M5 que cierra 09:15 queda incompleta. |

El 02/01 el segundo extremo cierra a las 09:30 Bid y 09:35 Ask. La identidad de la secuencia difiere, aunque la cancelación coincide en causa y hora. El minuto sin volumen de las 10:24 resulta irrelevante para esa decisión ya cerrada. Una comprobación separada en aritmética decimal confirmó los tres cortes y ambos lados. No se simuló apertura, contacto de salida, P&L ni R.

## Causas y censura

- Los 87 intervalos del prefijo son planas sin volumen bilateral en el archivo. Su causa permanece `UnresolvedDataAvailability`. No se demostró corrupción, ausencia efectiva de actualizaciones con canal íntegro, interrupción extraordinaria individual ni pausa oficial dentro de esos intervalos. La continuidad de timestamps no prueba actividad.
- Según la [conciliación anterior](../nasdaq-historical-data-semantic-contract-v1/README.md), la pausa acreditada del 17/02/2020 de 13:00 a 18:00 Bogotá cae en gestión. No explica el hueco de las 06:14. Los ocho prefijos enteramente vacíos se conservan. El aviso general de marzo no certifica intervalos particulares. Marzo de 2020 conserva 22 fechas, 14 completas y ocho rotas en formación, con 23 tramos y 1.776 minutos afectados.
- La primera pérdida de actividad a partir de 10:59 es un límite potencial de gestión o de evidencia de apertura diferida. En las 738 fechas completas ocurre entre 11:43 y 16:15. En 479 inicia a las 15:15 y en 233 a las 16:15, horas compatibles con la pausa ordinaria proyectada. En las otras 26 ocurre antes. No se aplicó esta información al filtro de entrada.
- Ninguna de las 44 acreditó una posición anterior al hueco. En las 738 restantes, el número de posiciones `Censored` sigue N/D. Exige una posición conocida que siga abierta al perder la evidencia o al horizonte, o un desenlace ambiguo. Una salida ya observada se conserva. Una apertura no demostrada queda indeterminada y no se trata como posición. No se resuelve a través de una reapertura.

## Reproducción

Ejecutar desde la raíz en la estación de custodia, sin conexión al proveedor.

```powershell
python -B tests/tools/test_nasdaq_interruption_eligibility.py
python -B tools/research/audit_nasdaq_interruption_eligibility.py
```

Los TSV son UTF-8 LF. El [auditor](../../../tools/research/audit_nasdaq_interruption_eligibility.py) exige coincidencia con los sellos y rechaza sustituir resultados. El estado `outcomeStatus=NotAssessed` corresponde al inventario previo al diagnóstico. Cruzar por `dayBogota` con [decisions.tsv](decisions.tsv) para consultar la decisión al primer hueco. Los guiones denotan ausencia de evento o campo inaplicable. `firstTailGap` considera la cola por separado, sin borrar pérdidas anteriores. Los cierres de los extremos de [cuts.tsv](cuts.tsv) preceden a su confirmación por una M5. El identificador de traza es versión, fecha y lado, vinculado al índice de custodia.
