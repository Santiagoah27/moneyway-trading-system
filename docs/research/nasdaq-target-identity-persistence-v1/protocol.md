# Protocolo I/J · identidad del objetivo y calidad de persistencia

26 de diciembre de 2026. Identificador `EXP-NQ-TARGET-IDENTITY-PERSISTENCE-V1`.
Base dev 7e4b525ecdf0abc3e6688c6c5488263516d67bbe. Hipótesis experimentales
de MoneyWay con estado `candidate`, derivadas de P1 ya expuesta. Definiciones
fijadas antes de calcular los nuevos contrastes. No autorizan integración,
promoción, admisión, señal operativa ni ejecución. Sin V6.

## Fuentes, controles y población

La [especificación Nasdaq §§16 y 17](../../strategies/nasdaq/strategy-specification.md#17-take-profit)
confirma el concepto de High importante para BUY y Low importante para
SELL, a su precio exacto. Preserva la prioridad de Asia y Londres relevantes,
su colapso a un nivel cuando coinciden y el alcance limitado del respaldo
estructural. No existe un algoritmo general confirmado de importancia.
La precedencia entre pivotes locales sigue `unresolved` y requiere
`human_validation_required`. Se aplica [ADR 0027](../../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md)
y la separación de la admisión canónica de los estudios anteriores.

La base conocida es [E/F/G](../nasdaq-entry-risk-invalidation-v1/README.md)
y [B/C/D](../nasdaq-contextual-tp-protection-v1/README.md). Primero reatar
las trece divergencias de TP, las diecinueve altas por persistencia, las
otras ocho altas y los cuatro vetos a sus slots originales. Las clases se
usan para atribuir diferencias después del replay. No alimentan el motor.
El inventario previo no registra todas las referencias descartadas ni
todos los prefijos durante la espera. Una reproducción nueva debe
completarlos con una autorización separada.

Development original de 75 fechas para verificar comportamiento. P1
condicional de 583 fechas 2022–2025 con los mismos prefijos, cinco cohortes
y 16 paquetes sellados. Verificar las seis filas R2, la gestión anterior
y el registro E/F/G por fecha. Dos pasadas, hashes encadenados por cohorte
e igualdad byte a byte. Las firmas previas no autorizan este Worker.
Sin P3, Validation, HeldOut, H-RETRO-04, población propuesta 2017–2020,
evidencia prospectiva como entrada, descargas ni relleno.

Conservar el reloj nominal +3 congelado de los controles y, por separado,
las ventanas [08:30,11:00) y [08:30,11:30) de Bogotá. Cada señal usa
únicamente cierres disponibles hasta el corte. Esperar la M1 completa de
control antes de la apertura diferida. No prolongar inventarios incompletos.
Los destinos del manifiesto solo reciben evidencia experimental.

## I · objetivo

- I0 reproduce V4 con objetivo de sesión B, V5 principal TP-A y TP-B,
  B1, B2, D50 y D+B1/D+B2. Control de H4 contextual y continuación
  opcional. No variar SC, soporte, stop, consumo, reserva ni apertura para
  mejorar la economía. La fila histórica V4 se conserva con su semántica.
- I1 contrasta la identidad exacta entre el objetivo local de V4 y TP-A
  sobre V5. Reutilizar NasdaqStructuralExit B y NasdaqTargetLifecycle.
  Verificar precio y todos los identificadores seleccionados en cada
  prefijo, incluso cuando varias referencias empatan. Conservar la más
  próxima entre las M5 favorables e intactas. B prioriza la primera HH
  BUY o LL SELL estricta intacta sin dualidad, con respaldo en A. Si I1
  es idéntica a A, publicar una sola serie económica para ambas. Una
  política que cambia la elegibilidad en la M1 de espera se compara por
  lifecycle, nunca trasladando el fill del otro brazo.
- I2 mide procedencia sin introducir una clasificación de importancia.
  Inventariar las identidades, temporalidad, formación, confirmación, apoyo
  estructural, dirección, primer contacto y vigencia de cada nivel. En las
  dos selecciones activas distinguir formación desde la apertura del ancla
  M5 decisiva, formación anterior y empates de procedencia mixta. Clasificar
  la identidad del objetivo de sesión ya adjudicado por su conjunto de IDs,
  vigencia y precio. Una coincidencia de precio entre marcos no transfiere
  el ID. Registrar si la referencia inicial del episodio continúa en la
  señal protegida. Contrastar A/B dentro de estos grupos solo como
  diagnóstico. Ni el origen temporal ni la coincidencia de nivel definen
  una precedencia universal. Mantener el control ante incertidumbre.
  No repetir el filtro de barrera C ni la selección de sesión C/D ya
  contrastada en [calidad de objetivos](../nasdaq-structural-target-quality-entry-economics-v1-protocol.md).
- I3 conservar sobre el ciclo completo las protecciones B1 directa y B2
  estructural, D50 y sus combinaciones congeladas. Exigir dos referencias
  distintas y legítimas para un parcial o BE intermedio. Un TP coincidente
  es una sola salida. Si solo B abre, no reintroducir A ni una fracción.
  Reproducir las piernas y su activación real con NasdaqProfitProtection.

## J · persistencia y diseño factorial acotado

- J1 reatar la toma, el ancla con su cadena de sustituciones, el disparador
  SC o la formación IFVG, el objetivo de sesión vigente y la protección
  en cada prefijo. Usar [persistencia](../nasdaq-causal-setup-persistence-first-executable-realignment-v1-protocol.md)
  y [sincronización](../nasdaq-causal-m1-m5-protection-timing-same-close-v1-protocol.md)
  sin timers nuevos. Conservar vetos existentes, continuidad, contacto
  del objetivo inicial, pérdida de protección, soporte y barrera de reserva.
  Identificar la primera pérdida por cierre SC-B1 y su contraste por
  penetración B2 en las cuatro bajas V4. No restaurar ninguna.
- J2 registrar primera realineación, primer SL vigente observado, cambio
  de pivote y primer nuevo intento elegible. Distinguir tiempo efectivo de
  formación, confirmación, disponibilidad y apertura. Medir recorrido
  favorable máximo desde el cierre de la primera señal hasta la nueva
  señal y, por separado, el de la espera de apertura. Diferenciar nuevo
  intento correctivo, nueva protección y cambio probado de escenario. La
  antigüedad o un objetivo local diferente no prueban por sí solos pérdida
  del escenario. Sin nuevo filtro por tiempo, tamaño o rentabilidad.
- J3 factor de persistencia con SC-B1 fijo × política A/B. Usar los
  siguientes cuatro estados, conservando el orden del contraste.
  `Off` es el primer intento de V4 con el veto B1 de V5 y sin rescate.
  `P0T0` exige que el nuevo pullback comience tras disponibilidad de
  protección y que esta preceda la realineación. `P1T0` admite el inicio
  anterior del nuevo pullback y mantiene confirmación previa. `P1T1`
  admite disponibilidad conjunta y es el principal de V5. Aplicar
  literalmente NasdaqProtectionTiming. No crear una señal desde un cierre
  descartado. Verificar el control A en todos los relojes. Calcular B por
  la misma primitiva de selección y reserva. Mantener separadas las ramas
  ante divergencia de elegibilidad. No sobreescribir un rechazo V5.
- Para aislar el efecto de gestión con persistencia solo se añaden
  D+B1 y D+B2 en Off frente a sus equivalentes P1T1. Mantener todas
  las oportunidades y documentar el coste de frecuencia de Off y los
  relojes restrictivos. Eliminar las altas a posteriori queda excluido.
  Ningún nuevo contraste se añadirá tras ver los resultados.

## Contabilidad y criterio de cierre

Unidad de frecuencia por fecha elegible y candidato. Señalar por año
las altas, bajas, ganadoras y perdedoras retiradas, cambios de entrada y
objetivo, ganadoras y extensiones favorables conservadas. Los deltas de
gestión requieren misma reserva, clave, lado, intento, tiempo, precio y SL.
Distinguir diferencias de sumas de las parejas resueltas. Usar R inicial
inmutable, puntos por unidad de instrumento, pesos de piernas que suman
uno y máximo una posición por fecha y ventana. Conservar intravela sin
orden, censuras y ausencias como N/D. El drawdown conocido comienza en
cero. Reportar PF cuando existe pérdida, expectativa por cierre, suma
conocida por sesión elegible, sensibilidad al retirar la mejor ganadora
y calendario anual. Cotizaciones indicativas, Bid/Ask, costes y ejecución
real son magnitudes distintas. R neto N/D. No se fabrican ticks ni fills.

Una mejora localizada que no compensa el deterioro agregado o depende de
una operación, sacrificio de frecuencia sin aprobar o censura no justifica
V6. Informar explícitamente las limitaciones y cerrar la familia en vez
de buscar el máximo en P1. Las ventanas se solapan y no se suman.
