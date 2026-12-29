# Nasdaq Independent Directional Replication V2 · cierre por cobertura

**Bloqueada por datos.** No hay estimación económica de la réplica ni evidencia externa a favor o en contra del indicio. El primer ciclo admite como máximo 245/260 pares frente a los 247 necesarios. Se interrumpieron los envíos antes de conceder el permiso 8, sin recortar fechas ni relajar el criterio.

[Enmienda congelada](amendment.md) · [Método de origen](../nasdaq-opening-range-directional-replication-v1/README.md) · [Verificación independiente del corte](../../../tools/research/directional_replication_v2/verify_stop.py)

## Ejecución y atribución del bloqueo

28/12/2026 Bogotá. Un inicio Local Run de NQDirectionV2 en JForex4 Demo, sin permisos ampliados. Se aprobó la enmienda sobre 049caa0fe17c7775e1c1d749e09164e5c71aa1dc. Antes del acceso se verificaron los sellos, la identidad del terminal, las bibliotecas, el alcance y la correspondencia de los calendarios. Las 22 sondas técnicas y las 14 huellas anteriores quedaron incluidas para cotejo al llegar a sus intervalos. Solo se alcanzó la primera sonda de diciembre de 2013. No se repitió el intento anterior. No se consultaron las poblaciones protegidas.

De 21:36:14,445 a 21:36:21,770 Bogotá se enviaron 7/204 consultas, todas con respuesta, recibo y acuse. Tres bloques bilaterales sellados y un cuarto con solo Bid. 103.680 filas Bid y 77.760 Ask, 10.084.189 bytes CSV privados. Bid desde el 29/11/2013 14:30 hasta el 09/02/2014 14:30 UTC exclusivo. Ask hasta el 22/01/2014 14:30 UTC exclusivo. El monitor denegó el permiso para Ask del cuarto bloque. El aviso PERMIT IOException corresponde a esa denegación. No hubo octava llamada al proveedor.

| Fecha ET | Observación Bid en la apertura | Sesiones sin par admisible |
|---|---|---|
| 22/01/2014 | 11 minutos sin actividad, de 09:30 a 09:40 inclusive | 22 y 23 de enero |
| 27/01/2014 | 30 minutos sin actividad, primera M1 activa de contado a las 12:36 | 27 y 28 de enero |
| 06/02/2014 | 30 minutos sin actividad y ninguna M1 activa en el horario de contado | 6 y 7 de febrero |

Existen timestamps. El hecho observado es volumen nulo. El archivo no permite establecer si se trata de cierre, fallo de suministro o ausencia real de actividad. No se imputan precios ni se presume una causa. Cada apertura es necesaria para el estado del día y como precedente inmediato de la siguiente sesión de contado. El cierre del 6 de febrero tampoco está disponible y no suma otra pérdida.

| Ciclo | Nominales | Contado | Mínimo | Estado |
|---|---:|---:|---:|---|
| 2013–14 | 260 | 251 | 247 | Techo 245 (94,23 %) |
| 2014–15 | 261 | 252 | 248 | Sin adquisición |
| 2015–16 | 262 | 253 | 249 | Sin adquisición |
| 2016–17 | 261 | 252 | 248 | Sin adquisición |
| 2017–18, C1 | 261 | 252 | 248 | Sin adquisición |

El máximo matemático agregado es 1.254/1.305 si todo lo desconocido fuese admisible. El requisito por ciclo sigue siendo vinculante. Entre las 47 sesiones abiertas alcanzadas hay 34 pares bilaterales comprobados, 7 posibles pendientes de Ask y 6 imposibles con el Bid recibido. El campo interno valid=41 del monitor al contar un lado incompleto representa 34 + 7. El control de parada usa el techo optimista. La revisión separada de timestamps y actividad confirma que ni con Ask perfecto se recuperan los seis pares. No se permite continuar la descarga en este manifiesto.

## Comparación solicitada

En [Discovery expuesto](../nasdaq-opening-range-state-v1/README.md) se resumieron únicamente las etiquetas derivadas y selladas d, up, flat y s. Se recuperó el signo de d con up sin abrir precios ni ejecutar otra evaluación. De 782 fechas, 745 tenían etiqueta. C3 incumplía cobertura. El contraste secundario de frecuencia era descriptivo y la diferencia de medias firmadas, retrospectiva.

| Métrica | Discovery High | Discovery Reference | Réplica V2 |
|---|---:|---:|---|
| Observaciones con retorno | 343 | 402 | N/D |
| Frecuencia alcista | 58,02 % | 52,49 % | N/D |
| Media firmada, pb | +9,702 | −4,996 | N/D |
| Mediana firmada, pb | +13,003 | +4,420 | N/D |
| S medio, pb | 1,320 | 1,336 | N/D |
| Media tras S, pb | +8,382 | −6,332 | N/D |
| Ask inicial a Bid final | N/D | N/D | N/D |

Δ firmado High menos Reference fue +14,697 pb, tras S +14,714 pb. La media incondicional fue +1,771 pb. S usa el máximo de los spreads extremos, no permite recuperar el Ask inicial por separado y no cubre todos los costes. Sin rentabilidad neta acreditada.

La diferencia firmada fue positiva en 24/36 meses, 5/6 semestres y 3/3 ciclos (+7,764, +16,196 y +20,032 pb). Al retirar por separado el día y el mes de mayor contribución positiva quedó en +13,413 y +12,010 pb. Los [intervalos descriptivos de frecuencia](../nasdaq-opening-range-state-v1/uncertainty.tsv) incluyen cero con ambos bloques. No son intervalos de Δ firmado. En V2 todas las comparaciones de estabilidad, sensibilidad e inferencia son N/D. No se aplicó bootstrap ni se ejecutaron los pases económicos. Sin veredicto estadístico de rechazo ni respaldo.

## Evidencia y verificación

Estación privada `C:/MoneyWay/session/nq-direction-v2-049caa0f`. Se preservaron el bloque pendiente, recibos, archivos originales y marcas. La [preparación](../../../tools/research/directional_replication_v2/prepare.py) adapta las plantillas selladas. La primera prueba sintética detectó que el simulador usaba actividad artificial al solaparse con una máscara real. Se corrigió únicamente la referencia sintética y se añadió una prueba de rechazo explícito. Ocho pruebas superadas antes del acceso. Se cotejaron nuevamente los siete envíos, las huellas y los tres sellos de pareja. Se verificó el corte con calendario de invierno independiente. Los mínimos registrados fueron 18,507 GiB libres, 3,940 GiB de RAM y 9,595 GiB de margen de compromiso. El crecimiento privado de JForex alcanzó 10,31 MiB. Sin intervención en la Demo operativa ni habilitación de broker.

| Artefacto | SHA-256 |
|---|---|
| amendment.md LF | `d30101e90b8fc2bed9ee51dfe4e978f35cb8d93f308cbb43fa2b9ae070eafa7a` |
| proposed-blocks.tsv | `380771658dc08b02d3190e4c1431d8df56a4f894b34e0830a8f292c171df7966` |
| manifest.json | `4f16c0a5e969743becffb7d90a4de3954e5cffb570dcd2d265a0af3665fdcc89` |
| release.json | `e2bf900ec4f4b221fc5ae678211599250dcbdbc20dde073131643c84e1ce1f78` |
| blocked-attempt.json | `3cb1644566652e4adf0a159835417d41f43e9a91243d0e7ea4e857fbb5a5ff54` |

**Recomendación.** Mantener el indicio sin promoción. Antes de dedicar otro intento a esta población, solicitar a Dukascopy la explicación de las tres aperturas Bid M1 y si existen registros bilaterales originales recuperables para ellas. No se inició otra consulta ni se contactó al proveedor.
