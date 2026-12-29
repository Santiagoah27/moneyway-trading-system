# Recuperación de cobertura V3

**Cierre del 29/12/2026.** [Resultados y verificación de la réplica](results.md) · [Recuperación de la consulta 67](recovery-067.md). Adquisición y reproducción terminadas. El 95 % sobre sesiones abiertas se alcanzó globalmente y en los cinco ciclos. El indicio direccional positivo no se replicó. No repetir los lanzamientos.

## Registro histórico del 28/12/2026 · instrucciones de reanudación ya agotadas

**Pendiente de inicio manual en JForex4 Demo.** El monitor venció el 28/12/2026 a las 22:32:50 y a las 22:55:56 de Bogotá. Ninguna de las dos ventanas recibió un inicio admitido durante sus 1.200 segundos. La captura del lector a las 03:34:59 GMT del 29 de diciembre corresponde al intervalo entre ambas. Se verificaron y archivaron los dos tickets vencidos sin modificar el lector. No hubo permiso 8, consulta adicional, descarga duplicada ni evaluación económica. No se ha determinado la elegibilidad final.

[Enmienda anterior a resultados](amendment.md) · [Código](../../../tools/research/directional_replication_v3/pipeline.py) · [Controles](../../../tools/research/directional_replication_v3/checks.py) · [Verificador](../../../tools/research/directional_replication_v3/verify.py)

## Evidencia disponible

Se copiaron dentro de custodia privada los siete envíos verificados de V2, sin cambiar los originales. Son 181.440 filas, 103.680 Bid y 77.760 Ask. Los tres pares completos llegan al 22/01/2014 14:30 UTC exclusivo. Hasta el 21 de enero inclusive hay 37 fechas nominales, tres cierres y 34 aperturas con las tres dependencias bilaterales verificadas. En 33 hay al menos una M1 interior con actividad indeterminada, fuera de las dependencias exigidas. El resultado parcial no autoriza una estimación.

El cuarto bloque solo tiene Bid. No acreditar con ese lado las 41 fechas potenciales del recuento preliminar V2. Las aperturas del 22 y 27 de enero y 6 de febrero ya impiden acreditar actividad bilateral positiva. Incluyendo sus sucesoras son seis pérdidas de cobertura conocidas, sin atribución automática al proveedor. El techo del primer ciclo es 245 de 251 abiertas (97,61 %) y 245 de 260 nominales (94,23 %). Queda margen para seis pérdidas adicionales bajo V3. Los ciclos restantes y la cobertura conjunta son N/D.

La custodia se completa aunque la elegibilidad resulte inalcanzable. Si la cobertura falla, conservar el archivo y detener el análisis económico. Si pasa, el evaluador V2 se reutiliza con la raíz del archivo V3. La igualdad de resultados de dos pases precede a cualquier publicación y sigue siendo necesaria la revisión del sesgo por faltantes.

## Reanudación para el operador técnico

Estación privada `C:/MoneyWay/session/nq-direction-v3-77fc59cf`. Se conserva el JFX original de V2. El archivo `release.json` V3 tiene SHA-256 `d50154ab55efe1c1430d277a8fc1c6e940d37ae1d8b39b3a99c8f298eed8b420`. El SHA-256 de la enmienda en LF es `330cd62899f281cc61bd9dd58aa68b9678b171a66017a5cb11555f1a948c445d`. El ticket vencido se archivó una sola vez. El verificador conserva la relación entre la señal anterior de V2 y su copia histórica en el buzón.

1. Con JForex4 Demo abierto y el lector detenido, abrir una sola vez `Iniciar-Monitor.cmd` desde la estación privada. El operador decide cuándo comienza la espera. El lanzador comprueba el sello V3, los dos vencimientos, los registros originales y la secuencia 8. Conserva el monitor, su límite de 20 minutos y sus guardas. Para comprobar sin armar, usar `Iniciar-Monitor.cmd --check`. Los dos tickets históricos ya se archivaron. No repetir `--park`.
2. Solo tras el mensaje **MONITOR LISTO**, seleccionar `NQDirectionV2` en Strategies y pulsar Start una vez en Local Run, sin recompilar ni habilitar Full Access. Mantener abierta la consola. Ante un error o vencimiento conservar el mensaje y no repetir. El lanzador no inicia JForex ni automatiza su interfaz.
3. Al finalizar la adquisición, el lanzador coteja la cadena, llama a la calificación sellada y verifica el resultado. La evaluación y la reproducción solo se ejecutan si se acredita la elegibilidad. Comunicar el resultado a Codex para revisar la cobertura y, si procede, los agregados. No publicar precios ni reconectar para reproducir.

Seis pruebas sintéticas aprobadas para calendario, redondeo, cobertura parcial, dependencia entre ciclos, cierre breve, actividad interior, denominadores, veto por ciclo y máscara bilateral. Las rutas de archivo completo y reproducción sobre datos reales quedan pendientes.
