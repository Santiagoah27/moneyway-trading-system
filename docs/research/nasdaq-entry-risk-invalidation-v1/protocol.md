# EXP-NQ-ENTRY-RISK-INVALIDATION-V1 · protocolo anterior a resultados

25 de diciembre de 2026. Hipótesis experimentales del proyecto, derivadas
de [la atribución previa](phase-1.md) y resultados expuestos. No se
atribuyen al mentor. Aplican [especificación Nasdaq §§14–17](../../strategies/nasdaq/strategy-specification.md),
ADR 0027 y los contratos de custodia anteriores. Sin promoción, admisión,
señales ni ejecución. Este trabajo no implementa V6.

## Población, referencia y riesgo

- Development original 75 para comportamiento. P1 expuesta y condicional
  de 583 fechas de 2022 a 2025, mismo manifiesto de B/C/D, cohortes,
  16 paquetes físicos sellados y prefijos necesarios. Usar exclusivamente
  las fechas P1 declaradas. Sin P3, Validation, HeldOut, H-RETRO-04 ni
  2017–2020. Sin descarga o relleno. La firma previa no cubre esta
  comparación. Solo tras nueva firma y verificación de binarios y destinos.
- Conservar proyección nominal +3 de R2, prefijo M1 hasta primer hueco,
  límite de adquisición o medianoche. M5 postventana únicamente para
  gestión. Cortar la inferencia al primer hueco. Bogotá [08:30,11:00)
  y [08:30,11:30) separadas. Evidencia nominal por cierre. No autentica
  reloj, recepción, bid/ask ni ejecución. Dos pasadas y coincidencia exacta.
- Reproducir por fecha las seis filas originales de V4 objetivo de sesión B
  y V5 principal TP-A y TP-B. Reproducir también todo el registro de
  gestión anterior antes de evaluar los nuevos brazos. Conservar divergencias
  de elegibilidad, censura y reserva aun si no abre. Usar los relojes ya
  existentes SC-B1/P0T0, P1T0, P1T1 y SC-Control/P1T1 en TP-A. Los pasos
  explican diferencias dentro de esa secuencia, sin asumir aditividad
  entre ramas ni atribuir a una apertura vetada la economía de otra.
- Unidad de análisis de posiciones para F y G igual a la apertura real
  del control modelado correspondiente. Consumen una sola reserva y nunca
  generan otra oportunidad. No afectar candidatos, ventanas ni autorización.
  Atribuir diferencias con el mismo objetivo y entrada. Evaluar todos los
  cierres, incluidas ganadoras, señales de solo B y 24 pérdidas comunes.

## E · diagnóstico anterior a decidir una nueva entrada

E0 usa la realineación vigente. Según [§14](../../strategies/nasdaq/strategy-specification.md)
el giro del cuerpo no es suficiente y una ruptura automática universal
está sin resolver. [El antecedente](../nasdaq-causal-setup-persistence-first-executable-realignment-v1.md)
solo auditó la espera tras la primera realineación sin SL y halló cero
casos adicionales. E1 amplía el inventario a intentos anteriores a la
primera señal en las rutas con escaneo y a las señales recuperadas por V5.
Reutilizar SwingOnly, último High BUY o Low SELL estricto 1/1 del tramo
correctivo del mismo intento, no dual y confirmado antes del cierre
alineado, todavía sin recuperar el rango. Registrar primera observación,
identidad y tiempo del pivote por ruta. En intentos de aperturas observadas
contrastar latencia y apertura indicativa un minuto después solo si es
previa a E0, sin usar ese precio para detectar el evento. Documentar
SL contemporáneo, objetivo conocido, contactos, geometría y consumo
del movimiento. Evitar un fill si no hay prueba de continuidad de toda la
rama. No sustituir el motor de reserva ni recuperar episodios cancelados.

E2 usa exclusivamente como diagnóstico el primer contacto nominal con
el borde ya recuperado del rango del intento, desde la apertura de control
y antes de la salida y el corte de entrada. Distinguir TP sin retorno,
contacto simultáneo sin orden, retorno tardío y observación incompleta.
Una mecha no es confirmación de reentrada. La estrategia no define orden,
prioridad, ejecución ni segundo disparador de retest. No simular un límite
pasivo ni un beneficio retroactivo. E1 y E2 no pueden modificar la
frecuencia ni generar un estimador de expectativa sin un contrato completo.

## F · pertenencia y contraste de sensibilidad

Usar [SL contextual](../nasdaq-m5-contextual-structural-stop-loss-resolution-v1.md),
perfil vigente de V5 sin barrido de escalas. BUY HL, SELL LH, confirmación
cerrada, continuidad, sin dualidad ni cierre M5 adverso posterior y lado
protector estricto. Identificar antecedente, apertura del extremo y
confirmación respecto a toma, ancla decisiva, disparador y señal M1.
F1 separa antigüedad de vigencia. Contar estructuras simultáneamente
válidas y registrar si la elegida antecede al episodio. La referencia
anterior al ancla puede seguir vigente. Ninguna sustitución por cercanía.

F2 contrasta de forma aislada la única protección del episodio ya
confirmada al disparador que continúa activa al realinear y abrir, distinta
del control y con formación independiente. Exigir que el pivote alternativo
nazca desde la apertura del ancla decisiva, que su confirmación preceda o
iguale al inicio de la fuente izquierda del control 1/1 y que la protección
de control se confirme después del trigger. Rechazar solapamiento, identidad
compartida, invalidez, geometría inválida o pluralidad. Conservar SL-A ante
duda. La hipótesis compara la protección del disparador con la de la
realineación. No declara superior una referencia por antigüedad.
En TP-A y TP-B mantener la entrada y TP. Recalcular el bracket completo
con el nuevo riesgo absoluto fijado al abrir. Informar puntos firmados,
R por unidad monetaria inicial igual y razón teórica de volúmenes
riesgo original / riesgo alternativo. Sin redondeo de lote ni capital real.
No derivar mejora de un cambio de denominador sin comparar puntos.

## G · invalidación y precedencia

G0 reproduce A, B y las protecciones congeladas. G1 pregunta si la
destrucción de la referencia que originó el disparador todavía puede
informar una salida de exposición existente. La anulación de una inversión
o el cierre más allá del extremo defendido contradicen la evidencia
originaria. Esto no demuestra la desaparición de toda la tesis ni autoriza
aplicar el veto de setup como cierre real.

1. Para SC reatar la cadena de sustitución e identidad de la M5 decisiva.
   Usar NasdaqScOrigin B1, primer cierre M5 estrictamente adverso al extremo
   original. B2 por penetración se registra solo como diagnóstico. Distinguir
   el B1/B2 de origen del B1/B2 de gestión de beneficio.
   Para IFVG verificar identidad, inversión y primer InversionInvalidated
   con la primitiva M5 existente. Exigir confirmación posterior a apertura.
2. G2 descriptivo registra pérdida por cierre de una nueva protección
   estructural del episodio, confirmada tras abrir y antes de perderse.
   No hay definición que la equipare a un SC contrario invalidante. No
   inventar una salida ni emplear una vela contraria aislada.
3. G1 usa el primer evento M5 válido aún en posición. Disponibilidad
   nominal al cierre t. Conservar la misma demora de una M1 completa
   de la apertura V5. Primera acción modelable a la apertura t+1 min,
   disponible documentalmente al cierre t+2. El bracket anterior rige hasta
   esa apertura inclusive para los gaps. Si sigue vivo y abre estrictamente
   dentro, la salida se modela a ese open antes de usar el rango de esa M1.
   Si falta cobertura conservar la censura. Un choque SL/TP intrabar
   anterior sin orden no se resuelve. No anticipar BE dentro de la
   M1 del contacto. Si A y la pérdida del trigger aparecen en el mismo
   cierre, registrar igualdad sin decidir orden intrabar.
4. Evaluar G1 sobre A y B por separado, y G1+B1 y G1+B2 sobre B, dado
   el solapamiento potencial con las siete conversiones. Usar la activación
   efectiva del brazo respectivo solo si ya está disponible. El primer
   cierre consume toda la posición. D50, D+B1 y D+B2 se reproducen sin
   G. Como invariantes de contabilidad de una fracción ya realizada, G no
   la vuelve a cerrar y solo el saldo puede recibir una salida posterior.
   No cruzar D con G ni combinar E/F sin precedencia y beneficio individual
   justificados. No rediseñar hipótesis tras observar P1.

## Análisis

Todas las fechas cubiertas son denominador de frecuencia. Reportar por
candidato y año, ganadoras originales, censuras, precio y riesgo,
expectativa por cierre, R conocido por fecha elegible y por fecha resuelta,
PF, DD desde cero, racha de pérdidas interrumpida por censura, ganancia y
pérdida medias, sensibilidad sin la mejor posición, MFE y MAE solo
diagnósticos hasta salida, con precedencia del open. Sin asignar cero a
la censura. R neto N/D. Los mecanismos sin definición causal completa
conservan N/D. No adoptar una variante por rendimiento máximo.
