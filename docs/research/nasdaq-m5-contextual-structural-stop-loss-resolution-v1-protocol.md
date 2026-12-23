# Nasdaq M5 · Protocolo de resolución contextual V1

Se congela sobre dev 8302c312672e2b4097aeaa8e6ee633d1ff8553ff antes de calcular las variantes.
`EXP-NQ-M5-CONTEXTUAL-STRUCTURAL-SL-RESOLUTION-V1` es una hipótesis MoneyWay, estado
`candidate`. [§15](../strategies/nasdaq/strategy-specification.md#15-stop-loss)
confirma el concepto HL/LH y mecha. El algoritmo de relevancia y el precio ejecutable
siguen sin definir. La admisión canónica, las señales y la ejecución están prohibidas.

## Datos y control

Solo los cinco paquetes fijados por Population de Development, 75 fechas y
152 cruces US100 OANDA, proyección nominal UTC+3, evidencia disponible al cierre.
[Control V4](nasdaq-integrated-v4-causal-lifecycle-v1.ndjson)
`4382b622288a20f8ba59ab307a25898796ed929aaa56953d055b3e6619546eac`.
[SC](nasdaq-causal-sc-origin-structural-invalidation-v1.ndjson)
`2c73a9da9dcc0579ddd43074b2a5c3578b35b1ffd3aa3583e6f95772dbdc7943`.
Verificar cada traza y el horizonte original. Mantener contexto H4, orden,
cruce, reemplazos, arbitraje, disparador, objetivo A/B, FVG opcional y primera
realineación M1. Ventanas separadas [08:30,11:00) y [08:30,11:30) Bogotá.
Cortes UTC estrictos con M5 y M1 continuos desde las 02:00. Una discrepancia de
identidad, cobertura o disponibilidad detiene la comparación. Sin adquisición,
relleno, otros conjuntos, autenticación temporal ni adjudicación del mentor.

La inspección previa del control encuentra 11/20 asociaciones bloqueadas en
8/15 eventos por objetivo. En los 15 eventos de B todos los HL/LH 1/1 previos
perdieron vigencia por cierre. Tres tienen un extremo de lado pertinente sin
vecino derecho. Este estudio es exploratorio, sin inferencia fuera de muestra.

## Brazos independientes

BUY usa mínimos, SELL máximos por reflexión. Pivote estricto a izquierda y derecha,
formación al cierre del extremo y confirmación disponible al cierre del último
vecino. Un cierre M5 estrictamente adverso posterior a la confirmación elimina
para siempre la protección por mecha. Exigir lado protector estricto al cierre M1.
Registrar toda la cadena del lado pertinente, incluidos empates y simultaneidad.
Sin buffers, costes inferidos, trend completo ni filtros por resultado.

- A reproduce el detector 1/1 y NasdaqActiveStructuralStop sin cambios. Conserva
  supervivientes antes de elegir el último HL/LH, luego comprueba lado y ambigüedad.
- B1x1, B2x2 y B3x3 aplican ese mismo contrato por escala. B1x1 es control positivo.
  Informar desacuerdos de extremo o precio sin combinar perfiles.
- C, prioridad conceptual, compara el último pivote 1/1 del lado y su predecesor
  inmediato. El último debe pertenecer al episodio desde la apertura del ancla
  decisiva hasta la señal. Requerir memoria M5 completa del cruce y disparador
  verificado del mismo escenario. Para cada semilla congelar al confirmarse los
  grupos contiguos máximos de cuerpos con intersección común que la contienen
  dentro de su tripleta estricta, con el límite de mecha de la semilla.
  Reutilizar Clusters y StructuralTurnGeometryCalculator. Exigir una pertenencia
  única por giro, sin miembros compartidos ni pivotes simultáneos, y mínimo de
  cuerpo estrictamente mayor que el anterior para BUY o máximo estrictamente
  menor para SELL. No aceptar pérdida por cierre de la mecha anterior entre su
  confirmación y el inicio del nuevo giro. La mecha del último giro fija el SL
  documental. Puede coincidir con la toma solo bajo esas pruebas independientes.
  No buscar un par anterior si falla el último.
- D investiga memoria previa por escala. Exigir que las últimas relaciones
  HL/LH supervivientes 2/2 y 3/3 ya confirmadas estrictamente antes del cruce
  coincidan en extremo y mecha, sin empate ni simultaneidad. Usar la identidad
  3/3 más tardía solo tras verificar ambas. Exigir retesteo por el extremo del
  ancla decisiva dentro de la banda cerrada mecha a borde corporal del pivote,
  sin pérdida posterior por cierre de la mecha hasta la señal. Rechazar memoria
  incompleta, ambigüedad o referencia A activa distinta. Sin búsqueda más atrás
  por distancia ni rescate de referencias rotas.

## Espera diagnóstica y economía

Para cada bloqueo A registrar los extremos pendientes por escala que vencen a
sus vecinos ya cerrados y carecen de derecha completa. Buscar aparte el primer
nuevo HL/LH 1/1 confirmado después de la señal y antes del límite, todavía del lado
protector respecto al precio original. Distinguir la misma semilla pendiente de
una formación nueva. Medir latencia, contacto del objetivo, toma opuesta,
invalidación del IFVG y pérdida del soporte ya seleccionado hasta esa fecha
(o último corte sin protección), y B1/B2. Mantener colisiones sin orden intrabar.
La espera jamás realimenta SL, M1, reserva ni simulación. La persistencia y una
nueva entrada ejecutable quedan sin resolver.

Cambiar exclusivamente el pivote en la primera realineación. Reusar TP-B intacto,
geometría, primera reserva, conflictos, apertura diferida y simulador V4. Sin reentrada.
Cruzar cada brazo con SC original, B1 y B2 de NasdaqScOrigin. Registrar veto al
alinear y aplicar PairedSlot sobre la misma reserva al abrir, sin sustituirla.
No condicionar IFVG por SC. Separar las dos rutas del 4 de septiembre.
Mantener ScInvalidationUndefined y el protocolo económico independiente.

Contar por ventana, objetivo, brazo y condición SC. Denominadores separados de
cruces, asociaciones, eventos de mercado, fechas, reservas y aperturas. Recuperación
documental exige ausencia en A y referencia disponible ahora. Una operación se
empareja por día, claves y apertura, registrando también cambios de SL.
Informar ambigüedad, pérdidas y pendientes concurrentes por asociación, geometría
de señal y distancias de apertura, frecuencia y estadísticas de IntegratedEconomics
sobre cierres resueltos. Sin cero imputado ni R neto. Congelar UTF-8 LF, exigir
reproducción en otro proceso y regresión completa antes de publicar. Sin promoción.
