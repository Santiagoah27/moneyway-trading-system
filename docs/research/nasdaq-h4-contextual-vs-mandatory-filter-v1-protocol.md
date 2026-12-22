# EXP-NQ-H4-CONTEXTUAL-VS-MANDATORY-FILTER-V1

Protocolo previo · 21 diciembre 2026 · base 130d0b5f4cc1d77b2048a3375448d741a7de57dd.
Candidato MoneyWay aislado bajo ADR 0027. El propietario autoriza comparar
políticas, sin revisar la estrategia auditada, habilitar admisión ni ejecución.
Ya se conocen las tres ganancias y las dos reservas no resueltas. No ajustar
el detector ni el tratamiento de incertidumbre a esos resultados.

## Población cerrada

El [inventario](nasdaq-integrated-development-v1.json) UTF-8 LF
`80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38`
fija fechas, archivos y SHA-256 de paquetes y fuentes de las únicas 64 jornadas
autorizadas por ADR 0029 y 0030. Incluir incluso días sin cruce o posición.
US100 OANDA Global Markets MT5 Demo, 136 claves. Conservar los horizontes
del [comparador V3](nasdaq-integrated-v3-causal-comparison-v1.ndjson)
`b59e5a8c904cad97a1223e979405882f262e36ae5571b62530124e10743bc267`.
Mantener el [protocolo de reserva](nasdaq-causal-convergent-setup-identity-reservation-v1-protocol.md)
y su comparación consolidada
`e606bef7db258a4fbd64007667d0c16fdf701ce5ea34a773fc6951bdb9c3e782`.
Sin evidencia nueva, diciembre, replay externo o holdout.

Mismo cursor de cierres H4/H1/M5/M1, offset histórico +3 nominal, sin
autenticación de recepción. Bogotá, preparación 08:00, ventana experimental
[08:30,11:30), frontera humana 11:00 separada. Exigir cobertura estricta
intradiaria (15 H1, 114 M5, 570 M1, 210 prefijos, 209 pasos), paquetes y
metadatos verificados. Abortar ante discrepancia. Los huecos exclusivos del
episodio H4 son contexto ausente y no invalidan la integridad de otras series.

## Intervención

Una decisión por clave al primer cruce observable, con episodio acotado y
sonda visible. Conservar D (membresía local), E y F, enlaces vivos,
alternativas opuestas y carencias. Ninguna actualización desde cortes
posteriores. Vincular la evidencia D al archivo de membresía
`0375e0875ad19941265e47b711c99dfdfaa9b82bc6d04eb36b1e8b64b5cdccf5`.
El estado congelado de V3 identifica seis clases. Una dirección F única
con alternativa opuesta aún viable pertenece a la clase de alternativa,
incluso si F agregado parece contrario. Una sonda invisible o una vinculación
temporal inválida es error de integridad, fuera de esas seis clases.

- A exige Passed en F, exactamente V3 consolidado.
- B conserva todas las rutas V2 con diagnóstico H4, exactamente V2 consolidado.
- C excluye únicamente Contrary de V3, que requiere F contrario vigente,
  sin carencia, conflicto ni alternativa opuesta. Las incertidumbres
  conservan su nombre y nunca se convierten en Passed.

Reusar el recorrido congelado de cada candidato hasta geometría. Solo la
reserva combina candidatos. Recalcularla entre los supervivientes con las
identidades originales, sin transferir elegibilidad, reabrir reservas ni
sustituir la hora real del cruce. No cambiar la prueba de equivalencia de
procedencias (incluida su exigencia de cobertura), orden, señal, SL, TP,
riesgo ni salida. Comparar por separado objetivo de sesión A y B con TP B
y SL A. Verificar que la incertidumbre intravela del 24 de agosto persista.

## Medidas emparejadas

Registrar la primera exclusión frente a B con hora del cruce y terminal
que B alcanzó. Contar por etapa las claves supervivientes y las pérdidas
condicionales. Desde reserva contar sesiones. Distinguir intento rechazado,
oportunidad modelable y apertura. Para el contexto de B conservar todos los
orígenes de la primera reserva. Atribuir una sola vez cuando comparten clase.
Si discrepan, informar el conjunto por separado sin elegir una prioridad.
Comparar identidad, instante, precios y desenlace con B. Separar conservadas,
descartadas, cambiadas y nuevas. No proyectar resultados de rechazos.

Medir por política, mes y clase de B con IntegratedEconomics. Frecuencia por
fecha de exposición sobre las 64 sesiones o su mes. Informar tamaños,
ganancias, pérdidas, empates, incompletas, acierto, R bruto, media, mediana,
medias por signo, factor, drawdown de cierres y R por sesión. Sin cierre
no imputar cero. Sin pérdidas no estimar factor. Neto no disponible. No
anualizar ni escoger política por R. Exigir igualdad de controles A/B por
fecha y configuración, dos ejecuciones SHA-256 idénticas y regresión completa.
