# EXP-NQ-H4-CAUSAL-STRUCTURAL-TURN-MEMBERSHIP-V1

Preinscripción, 21 de diciembre de 2026. Base 4948908ee96807d18fe4d03fe8804e62d12acdfd.
Diagnóstico candidato MoneyWay bajo ADR 0027. No autoriza señales, admisión ni órdenes.
Sin precios posteriores para seleccionar reglas ni selección por beneficio. Nada de
diciembre, adjudicaciones ciegas o holdout como insumo.

## Población y unidad

Reproducir A0/A/B/C según [linaje V1](nasdaq-h4-structural-reference-lineage-v1-protocol.md).
Congelar su NDJSON de 777127 bytes LF y SHA-256
`08b1b9e26b1628ad6af48b5b5c56c7fc283f77d97504e063b362fb4fb43542ff`.
Usar sus paquetes H4 originales autorizados, 64 días, 136 claves, 385 observaciones,
13 UTC y cortes originales, reloj nominal +3, diez velas y episodio sin mezclar.
Primario Cross en episodio. Sin sonda antes de Cross. Conservar la sesión sin
candidato y los huecos. Medir por día, por incidencia de ruptura y perfil, por
identidad física y por clave de manera separada. Una incidencia de D por link del
control en orden original. Conservar estado anterior incluso si queda excluida.

## D · hipótesis local de membresía, sin dirección

Partir de la vela de pivote roto y la ruptura observada del mismo perfil.
Hipótesis condicional de origen, sin asumir par previo validado. Trabajar solo
con prefijos cerrados y disponibles. Se admite visibilidad al límite de apertura,
sin inferir precedencia intravela. No trasladar la etiqueta de pivote al pasado.
Una ruptura excluida por el control o sin prefijo previo disponible no valida.
Primera vela de cuerpo correctivo desde el extremo inclusive y estrictamente
anterior a la ruptura (bajista para BUY, alcista para SELL). El doji no inicia.
Registrar falta de inicio a esa fecha sin buscarlo en el futuro.

Aproximar el grupo final del origen por **todos** los intervalos contiguos
maximales que contienen la vela extrema y comparten al menos un precio de cuerpo
(intersección cerrada global no vacía). Limitar al historial del horizonte hasta el
inicio correctivo inclusive y al extremo geométrico del pivote. Cada extensión
debe respetar el mismo extremo. No seleccionar por longitud. Mantener el singleton
solo si no hay extensión compatible. No inferir que el mentor utiliza esta regla.
El origen queda condicionado a la confirmación y al inicio correctivo. Si un
cierre posterior al pivote ya rompió estrictamente su coordenada corporal antes
del evento, registrar ese testigo y excluir esa explicación para el evento actual.
Una extensión estricta de mecha de origen sin ruptura antes del evento destruye
la atribución a ese origen. No cambiar a otro pivote silenciosamente.

Para el giro protegido usar los cálculos de corrección existentes. Desde la primera
correctiva incluir continuaciones y dojis hasta el primer cuerpo de impulso.
Este aporta mecha, no cuerpo, incluso si valida al cierre (extensión experimental
cuando coincide con la ruptura). Después conservar el candidato hasta migración
estricta de mecha. Registrar migración efectiva, primer cuerpo de vuelta y reinicios.
Si el propio cierre de ruptura migra un candidato ya provisional, aplicar la rama
direccional 007 o conservar incertidumbre 008. En 009 contrastar todos los grupos
maximales de intersección corporal que contienen la migración efectiva dentro de
la corrección, con su ancla exacta, excluida la vela de validación. Esta restricción
experimental no se atribuye al ADR. Una ruptura pendiente puede preceder a la
primera vuelta. No inventar la validación previa del episodio ni su invalidación.

Separar las 145 incidencias NoMember en forma excluyente. Primero falta temporal
(no hubo inicio antes de la ruptura o dependencias tardías), después alternativas
múltiples, luego evidencia insuficiente (sin ruta o con orden incierto) y por último
ruta única. Un pivote opuesto ausente no impide estudiar una corrección por cuerpo.
Conservar las rutas compatibles, incluidos todos sus propietarios empatados.

## E y F

E usa solo una ruta única y orden resuelto. No promover dobles extremos del origen
ni eventos simultáneos del perfil. Precio estructural y ancla por primitivas del
repositorio. El precio del giro debe quedar estrictamente al otro lado de la
referencia rota. La protección nace al conocerse la ruptura y sus dependencias.
Primera pérdida por cierre estricto contra el cuerpo, mecha y empate no bastan.
Registrar también pérdida contra ancla para contraste. Un regreso no borra una
pérdida de esa identidad. No inferir reversión.

F relaciona rutas únicas por conjuntos de miembros corporales, anclas y dependencias.
Equivalencia exige mismo lado, ruptura, miembros de origen y giro y mismos testigos
de ancla. Inclusión estricta del conjunto de miembros del giro acredita anidamiento
de miembros solamente. Separar solapamiento parcial, dependencia común, disyunción
e incertidumbre. Independencia documental exige intervalos de evidencia disjuntos
incluidos los flancos y sin miembros compartidos. Separar pares de perfiles de
identidades físicas. Colapsar equivalentes, conservar oposición viva incluida la
dependiente como conflicto. F usa los lados vivos de E con veto de contradicción
si ya existía concurrencia del control A o dos vínculos B independientes opuestos.
El veto no aporta un lado único. No sumar todas las familias de A o C. Informar
separadamente oposición propia, heredada e irresuelta. Sin voto ni prioridad.

Comparar F con B y C, E con B, F con E y los controles entre sí. Reconstruir los
ocho episodios y el 2 de octubre. Verificar dos veces SHA-256 LF, controles, prefijos,
regresión y recursos. Únicamente considerar comparación integrada si existen trazas
reproducibles sin adelanto temporal y una salida definida incluidas abstenciones.
No implementar una integración en esta fase.
