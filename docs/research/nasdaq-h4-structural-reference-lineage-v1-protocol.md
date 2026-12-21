# EXP-NQ-H4-STRUCTURAL-REFERENCE-LINEAGE-V1 · 1.0.0

Protocolo previo, 21 diciembre 2026. Base d020e6a631e5e507486e65b7f46f6eb7ce2b192b.
Hipótesis experimentales MoneyWay, ADR 0027. Sin órdenes, admisión, señales, ajuste ni promoción.

## Población y comparaciones

Repetir el [protocolo H4 anterior](nasdaq-h4-scenario-structural-validity-v1.md).
Sellos LF de la población Development V1 y de los resultados H4 de control
`80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38` y
`98dd7e7b0dbb82ed728a7fd30c5a0c5b66d018c7f818295d67844121336f3cf4`.
64 días, 136 identidades, 385 observaciones, incluida la fecha sin candidato en preparación.
Solo H4 US100 cerrado, UTC+3 nominal del paquete. No autenticar disponibilidad histórica.
Preparación 13 UTC y cada corte original, dos horizontes separados. Sonda desde Cross,
fuera del motor de relaciones. Medida primaria en episodio, Cross por clave y preparación
por fecha. Reproducir ambos conjuntos A0 (unión) y A (vigencia C anterior) sin cambios.
La referencia principal para transiciones es A. Mantener conflictos como clase separada.
No consultar precios posteriores para elegir modelo, resultados económicos, diciembre ni holdout.

## B · vínculos

Solo Breakout observable del control, mismo perfil y referencia elegida por H4ContextCandidate.
Para BUY considerar todos los mínimos estrictos formados entre la apertura del alto roto
y la apertura de ruptura. Invertir para SELL. Sin exigir tendencia completa ni HL/LH previo.
Es una prueba de participación temporal, no de causalidad económica. Confirmación y
máxima disponibilidad del prefijo hasta confirmación deben ser como máximo la apertura
de ruptura. La igualdad permite observar en el límite, sin afirmar precedencia estricta.
Conservar provisionales y extremos simultáneos sin resolver su orden. Nunca contar una
confirmación posterior como miembro anterior. Registrar hipótesis solo al conocerse el
cierre de ruptura y todas sus dependencias. Sin candidatos, varios candidatos, doble
extremo, eventos simultáneos o exclusión causal implican abstención para ese vínculo.

Una protección única nace con el evento y sigue vigente hasta primer cierre estricto
bajo su mínimo o sobre su máximo. Una pérdida previa al evento impide activarla.
La igualdad de precio y la mecha no invalidan. Nunca resucitar la misma referencia
dentro del historial observado ni inferir reversión. Una nueva referencia coexiste
sin precedencia automática. B solo une direcciones con protección viva. La ausencia
de vínculo en B no refuta el control. StructuralPrice queda desconocido.

## C · relaciones

Identidad física dentro de la misma fuente y horizonte por vela de extremo, lado y precio.
Separar manifestaciones de perfil y confirmación. Identidad de evento por vela de ruptura,
lado y referencia rota. Duplicado de vínculo si coinciden además las protecciones.
Registrar extremos compartidos incluso en conjuntos ambiguos. Anidamiento geométrico
solo si intervalo de formación a ruptura y banda entre pivotes están contenidos, ambos
con inclusión propia. No inferir jerarquía de mercado. Independencia documental de dos
vínculos vivos solo para intervalos disjuntos incluyendo flancos izquierdos, sin vértices
compartidos. Lo restante queda sin adjudicar. Igualdad de frontera no prueba orden.

C reúne A vigente y lados vivos únicos de B sin contar repeticiones. Conservar los
conflictos Concurrent del control y registrar aparte oposición de vínculos independientes.
Si dos lados sobreviven sin esa demostración, conflicto irresuelto. Atribuir a agregación
solo si el control demuestra retiro estructural y la oposición sigue ausente. Duplicar
un lado no crea su opuesto. Registrar dependencia de aportes previos cuando el par
geométrico comparte un vértice, sin adjudicar automáticamente otras familias.
No votar, ponderar ni imponer prioridad por escala. Sin cobertura, ninguna inferencia.

## Verificación

Contar por fecha y horizonte, con identidades físicas distintas dentro del corte,
separando incidencias por perfil y candidatos. Guardar marcas de tiempo de disponibilidad,
relaciones, pérdidas, direcciones y transiciones por clave. Inspeccionar los siete conflictos
previos y el 2 de octubre después del sello. Conservar seis controles y regresiones
Development. Verificar determinismo, sufijo futuro, empates, huecos y dos evaluaciones
con el mismo SHA-256 LF. El resultado solo justifica investigación diagnóstica.
