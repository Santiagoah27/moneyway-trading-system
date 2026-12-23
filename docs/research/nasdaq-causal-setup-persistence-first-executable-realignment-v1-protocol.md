# Persistencia causal y primera realineación ejecutable · protocolo V1

`EXP-NQ-CAUSAL-SETUP-PERSISTENCE-FIRST-EXECUTABLE-REALIGNMENT-V1`.
Hipótesis MoneyWay `candidate` bajo ADR 0027. Fijada antes de la comparación
sobre dev 07d35e727de3eee08f4b6555fa6a6bd09fc30e09. El algoritmo de entrada,
la duración del setup, la equivalencia visual y el offset ejecutable siguen
sin resolución canónica. Ningún brazo concede autorización.

## Autoridad e inventario

La [especificación, §§13–15](../strategies/nasdaq/strategy-specification.md)
requiere cierre más allá del último swing correctivo y protección HL/LH.
El [protocolo FVG opcional](nasdaq-optional-continuation-causal-m1-v1-protocol.md)
documenta la corrección sobre ausencia limpia de FVG y la decisión experimental
de consumir la primera realineación incluso sin SL. La igualdad revisada entre
calidad FVG y pullback no adjudica la relación entre SL y señal.
Mantener sin cambios la interpretación experimental de V4. No trasladar una
aprobación entre zonas ni sustituir el detector por cambio corporal.

Solo los cinco paquetes Development autorizados, sus 75 fechas y 152 claves
US100 OANDA. UTC+3 nominal, disponibilidad al cierre, sin autenticación real.
[Control V4](nasdaq-integrated-v4-causal-lifecycle-v1.ndjson)
`4382b622288a20f8ba59ab307a25898796ed929aaa56953d055b3e6619546eac`.
[Diagnóstico SL](nasdaq-m5-contextual-structural-stop-loss-resolution-v1.ndjson)
`59b9d263a276752898c1d46a948f62654ca3e84ac0c9fd1ed8ca8bb6f4202bb8`.
[Contrastes SC](nasdaq-causal-sc-origin-structural-invalidation-v1.ndjson)
`2c73a9da9dcc0579ddd43074b2a5c3578b35b1ffd3aa3583e6f95772dbdc7943`.
Reproducir cada ventana completa y los inventarios anteriores. No usar resultados
de salida para decidir. Mantener H4 contextual, cruce, historial de anclas, primer
disparador y arbitraje, objetivos A/B y ventanas [08:30,11:00) y [08:30,11:30)
Bogotá independientes. Usar los horizontes de gestión V4.

## Diseño previo

- A conserva V4. Las demás rutas solo investigan una primera realineación con
  ActiveStructuralStopUnavailable. Las geometrías ya completas compiten intactas.
  Ninguna espera continúa tras la primera reserva de su sesión y configuración.
- B conserva el ancla M1 del disparador. Exigir otro intento PullbackRangeReclaim
  completo y distinto tras la primera señal fallida. Puede empezar antes de la
  confirmación del SL. Su cierre debe ser simultáneo o posterior. Si coinciden
  los dos cierres basta que ambos estén disponibles al decidir y que no exista
  colisión material. La apertura modelada es posterior. Nunca aprovechar una
  realineación anterior a la protección. Seguir observando mientras falte SL.
- C añade inicio del pullback en o después de la disponibilidad de la protección.
  Exigir tanto el primer corte protegido como la confirmación del pivote vigente
  utilizado. Los intentos que no cumplen ese orden se registran y no consumen
  una reserva. En B y C la primera realineación con SL y orden suficiente
  determina el examen TP-B. Sin TP válido la ruta termina.
- D mide geometría con el cierre M1 real al primer corte protegido aunque su
  cuerpo no esté alineado. Nunca crea reserva ni entrada. Las aperturas en la
  serie D proceden exclusivamente de las rutas intactas de A.
- Después de la primera señal seguir únicamente prefijos cerrados y contiguos.
  Conservar el M1 de V4 y todos sus intentos. Reutilizar su scan cuando coincida
  el ancla y perfil. Las ramas sin scan o con origen FVG distinto requieren
  extender el detector original desde el disparador. No usar intentos futuros.
  No reiniciar el detector en el corte de protección.
- Misma clasificación estricta M5 1/1 y mismo selector de supervivientes que V4.
  Verificar el lado frente al cierre M1 del corte, no frente a la señal perdida.
  Registrar la primera protección y conservar su invalidación por cierre M5
  estricto como límite durante la espera. Reevaluar el selector original a la
  nueva señal. Una distancia no positiva nunca autoriza geometría.
- Cancelar por consumo del objetivo de sesión, toma opuesta, invalidación del
  IFVG, pérdida de evidencia o identidad, inversión o conflicto del primer FVG
  de soporte seleccionado, o pérdida de la protección. Conservar la ausencia
  limpia y fijar la primera continuación elegible si aparece durante la espera.
  Mantener como veto separado el toque M1 del TP local original durante la espera,
  inclusive en el corte de decisión. Reevaluar TP-B intacto con el prefijo actual.
  Colisión material con señal o protección sin orden demostrable implica abstención.
  Expirar al límite exclusivo. No añadir umbrales, buffers ni tolerancias.
- Cruzar cada brazo con SC original (ScInvalidationUndefined), B1 y B2 según
  NasdaqScOrigin. Un veto hasta la primera realineación impide persistir. Un veto
  posterior cancela al observarse. Para una reserva, aplicar además el contraste
  de entrada PairedSlot a su apertura sin reasignación. IFVG conserva su origen
  independiente. Mantener el primer slot aunque se rechace por conflicto,
  expiración, invalidez o pérdida de geometría. Reutilizar NasdaqOptionalContinuation.Reserve,
  su modelo diferido y gestión de salidas. Máximo una posición por serie y fecha.

## Auditoría paralela de concepto, sin decisiones

Dentro de la espera registrar si un cuerpo alineado cierra más allá del último
pivote correctivo estricto M1 1/1 ya confirmado antes del cierre y perteneciente
al tramo correctivo del intento, sin recuperar el rango entero. Usar High en
BUY y Low en SELL. Este proxy no confirma la definición humana ni altera ninguna
señal. No convertir diferencias en operaciones.

## Medición

48 configuraciones, 75 filas diarias por configuración. Registrar clave y evento
M5, señal M1, soporte, pivote, disponibilidad, intentos nuevos, orden temporal,
cancelaciones, geometría, reserva, apertura y resultado. Separar asociaciones,
eventos por identidad de disparador, eventos M1 por instante y dirección y fechas.
Contar intentos observados y realineaciones elegibles por orden y protección.
Una señal simultánea cancelada no cuenta como válida. Separar reservas de
aperturas, emparejar operaciones por fecha, claves y hora. Medir frecuencia,
ganadoras, perdedoras, incompletas, R bruto, expectativa, R por sesión, PF y
drawdown con IntegratedEconomics. Sin ceros imputados ni R neto sin costes.
Atribuir 25 de agosto y ambos casos del 4 de septiembre. Exigir reproducción
UTF-8 LF en proceso separado, pruebas y regresión. No promover por rentabilidad.
