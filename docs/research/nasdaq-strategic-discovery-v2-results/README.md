# Nasdaq · Strategic Discovery V2 · Resultado de calificación temporal

**28/12/2026 · NO GO para adquirir los tres años.** Se completaron las 122 lecturas previstas. La presencia de fechas y de aperturas M1 está demostrada en los 782 prefijos. El diagnóstico de actividad bilateral llega al 94,37 % global y al 90,80 % en C3. El [protocolo congelado](../nasdaq-strategic-discovery-v2/README.md) exige 95 % en ambos niveles. La causa de cada minuto plano sigue sin determinarse. No se autoriza convertir esas filas en actividad ni tratarlas automáticamente como fallos definitivos del proveedor.

[Decisión sellada](decision.json) · [782 fechas](coverage.tsv) · [44 incidencias](incidents.tsv) · [Agregados](summary.tsv) · [Recibos](receipts.tsv) · [Auditoría técnica](audit.json)

## Resultado por ciclo

| Ciclo | Fechas | Prefijo con volumen bilateral | Cobertura | Mínimo | Margen en fechas | Formación inicial | Decisión |
|---|---:|---:|---:|---:|---:|---:|---:|
| C2 | 260 | 247 | 95,00 % | 247 | 0 | 248 | 255 |
| C3 | 261 | 237 | 90,80 % | 248 | −11 | 238 | 253 |
| C4 | 261 | 254 | 97,32 % | 248 | +6 | 255 | 257 |
| Total | 782 | 738 | 94,37 % | 743 | −5 | 741 | 765 |

El prefijo exige 539 M1 y 107 M5, con aperturas desde las 07:00 UTC y cierre anterior a las 16:00 UTC. Formación inicial y decisión se miden por separado. De las 44 fechas, 27 presentan incidencias solo en formación, tres solo en decisión y 14 en ambas. En 15 fechas la diferencia es un solo minuto. No se introdujo tolerancia. Al separar también las planas positivas en cualquier lado quedan 643 prefijos en la sensibilidad conservadora. No se aplicó esta sensibilidad como criterio de exclusión.

La primera mitad cronológica aporta 357/390 prefijos y la segunda 381/392. Por régimen proyectado, invierno 247/272 y verano 491/510. El contraste exige conservar la distribución temporal. No se seleccionó una estación, mitad o subconjunto según sus resultados.

## Incidencias y límites

- Ocho prefijos completos sin volumen y 36 con actividad parcial. De las ocho fechas, cuatro registran volumen en otro tramo del mismo día civil de Bogotá. Se mantienen los 782 días. No se descontó ningún cierre completo sin acreditación externa del instrumento y la fecha.
- Como sensibilidad únicamente, retirar los ocho prefijos vacíos daría 738/774 (95,35 %) en conjunto. En C3, retirar sus tres prefijos vacíos daría 237/258 (91,86 %). Aun en ese supuesto se exigirían 246, nueve más. Con el denominador congelado de 261 hacen falta once. Ninguna de estas simulaciones cambia el veredicto.
- C3 tiene tres prefijos sin volumen (25/12/2019, 01/01/2020 y 10/04/2020) y 21 parciales. Nueve de los parciales tienen un único minuto inactivo. Marzo de 2020 concentra 1.776 de 1.809 minutos sin volumen de los parciales de C3 (98,18 %) en los días 9, 12, 13, 16, 17, 18, 20 y 24. Incluso acreditar los ocho dejaría 245/261, por debajo del mínimo nominal. La concentración no demuestra por sí sola un cierre, un problema de captura ni un mecanismo de relleno.
- [Dukascopy publicó una pausa de USATECH el 17/02/2020](https://www.dukascopy.com/europe/english/about/ournews/market-closures-on-president-s-day-dbl201738/) de 18:00 a 23:00 UTC. La máscara de gestión coincide. El minuto de formación sin volumen de las 11:14 UTC queda fuera. El [aviso navideño de 2019](https://www.dukascopy.com/europe/english/about/ournews/market-closures-on-christmas-and-new-year-dbl201708/) remite al calendario de pausas. Por sí solo no acredita las fechas que pueden descontarse.

## Contexto y gestión

| Diagnóstico de grupos completos con volumen | C2 | C3 | C4 | Total |
|---|---:|---:|---:|---:|
| Asia, nueve H1 | 118 | 155 | 163 | 436 |
| Londres, seis H1 | 249 | 238 | 256 | 743 |
| Ambas sesiones H1 | 116 | 151 | 161 | 428 |
| Diez H4 consecutivas | 0 | 0 | 0 | 0 |
| Última H4 completa | 253 | 242 | 256 | 751 |
| Primera interrupción coincidente con pausa proyectada | 245 | 247 | 250 | 742 |

Hay alcance temporal para inspeccionar las 40 horas de calentamiento. Ninguna ventana acredita 2.400 minutos activos consecutivos. Esto no establece ausencia de velas H4 nativas. Las agrupaciones UTC son diagnósticas y los controles con equivalencia pendiente siguen N/D. La prueba primaria depende de M1 y M5.

La gestión se midió desde las 15:59 UTC hasta la primera ausencia de actividad o las 05:00 UTC del día siguiente. En 494 fechas la primera coincide con la pausa proyectada de las 20:15 y en 248 con la de las 21:15. Quedan 40 incidencias distintas. Ninguna cola acredita actividad ininterrumpida hasta medianoche local. No se infieren pérdidas ni exclusiones de entrada por estas pausas. Los rangos del TSV son minutos UTC desde medianoche, con fin exclusivo. Los valores a partir de 1.440 pertenecen al día siguiente. El guion indica conjunto vacío.

## Integridad y recursos

El [manifiesto](../nasdaq-strategic-discovery-v2/manifest.json) se cotejó con el registro de liberación, la huella local JFX y los archivos de estación. La declaración del propietario no sustituye una auditoría externa ni otorga derechos de almacenamiento masivo. Se verificaron 491 marcas y 244 registros del monitor. Los 61 pares de solicitudes fueron consecutivos, con permisos de 0 a 111 ms, sin reintentos. Se preservó una copia de 3.406.880 bytes lógicos de registros y archivos técnicos antes de añadir su índice.

Se recibieron 3.117.240 barras M1 nuevas entre ambos lados. Se reutilizaron doce pares de máscaras de API y un par CSV. Cada lado abarca 1.577.340 minutos de transporte. Solo faltan las 105 aperturas de la pausa del CSV de enero de 2020. No se atribuye equivalencia de filtros. Hay 553.012 minutos planos sin volumen por lado en todo el intervalo, incluidos fines de semana y pausas. Los 387 minutos planos con volumen Bid y 1.165 Ask se mantuvieron diferenciados. Sin duplicados ni cruces OHLC detectados por el lector y sin aperturas desemparejadas. El segundo cálculo reprodujo las máscaras, las ventanas y los 48 grupos de resumen. Los hashes de precios reportados coinciden con el diario. Las máscaras no permiten recalcular los precios originales.

Ejecución entre 12:46:51.667 y 12:48:17.397 Bogotá. Tiempo total 85,730 s, de los cuales 64,034 s en getBars. Mínimos observados de disco, RAM y margen de compromiso de 16,556 / 3,730 / 9,728 GiB. Incremento privado máximo de 18,78 MiB. No se hicieron nuevas consultas en la conciliación. Sin backtests, acceso a Validation o HeldOut, cambios operativos ni reapertura de C1.

## Decisión de adquisición

La propia calidad temporal impide avanzar. Tampoco están acreditados los derechos de conservación masiva. No se emite un manifiesto ejecutable de adquisición ni una lista de entradas autorizadas. Las ocho llamadas sin asignar no son permiso de reintento. El diagnóstico sigue siendo Development exploratorio.

**Siguiente acción única.** Solicitar a Dukascopy la clasificación histórica de los intervalos de C3 consignados en incidents.tsv y el calendario fechado de USATECH para determinar qué minutos admiten evidencia de actividad y qué cierres completos pueden documentarse. No enviar precios, completar huecos ni modificar ventanas. No se ha contactado al proveedor.
