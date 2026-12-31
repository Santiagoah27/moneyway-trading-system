# MW-REDUCED-SHADOW-202701-V1 · Enmienda C1 propuesta

Estado **PENDIENTE DE APROBACIÓN EXPRESA**. Sin efecto sobre los permisos actuales.
Referencia externa de aprobación de la campaña
`f5c0b808afa392503b8c24a9aa483c24db185249da993b976c4c15f93ebc2bbd`.
Aplicaría exclusivamente a las 19 aperturas del 4 al 29 de enero de 2027.

## Única excepción propuesta

Sustituir el requisito de copia en un segundo disco o respaldo cifrado independiente
por dos copias locales comprobadas en C: y un índice administrado por otra cuenta
de Windows. Santiago acepta expresamente, solo si aprueba esta enmienda, que
un fallo o pérdida del disco puede destruir **las dos copias y el índice**.
La separación de cuentas mitiga alteraciones accidentales. No acredita independencia
física u organizativa, inmutabilidad ni recuperación ante pérdida del equipo.
Ningún servicio nuevo, cuenta externa, transferencia de precios ni gasto.

## Controles que deben funcionar antes del primer preflight

1. Mantener el primario privado confirmado en
   `%LOCALAPPDATA%\MoneyWay-Shadow-202701\custody` del usuario de captura.
   Bajo `C:\ProgramData\MoneyWay-Shadow-202701` proponer tres directorios privados.
   El padre debe impedir que el monitor pueda sustituirlos, renombrarlos o borrarlos.
2. En `mirror` duplicar cada asiento en exclusiva, sincronizar, releer y
   comparar bytes y cadena de hashes. El monitor sin elevar solo puede escribir
   en el espacio de captura asignado. Conservar las rutas y los recibos ante fallo.
3. Tras el cierre, el rol de custodia MoneyWayOwner copia los asientos comprobados
   a `vault`, sin permisos de modificación para el monitor. En `index` mantiene
   versiones sucesivas de fecha, autorización, terminal SHA-256, estado de
   interrupción y registro de accesos, responsables y revelaciones. Conceder a
   captura solo lectura de los índices necesarios para verificar continuidad.
   Verificar propietario y permisos efectivos del archivo y de sus antecesores,
   incluidos creación, sustitución, eliminación y cambio de permisos.
   Conservar por separado una referencia manual del hash terminal sin precios,
   por ejemplo en papel disponible. Sirve para contrastar integridad, no para restaurar datos.
4. Antes de habilitar, exigir prueba negativa de escritura y sustitución desde el
   usuario del monitor, positiva desde custodia, restauración sintética en ruta
   vacía y reproducción exacta de asientos desde ambas copias. Repetir la
   conciliación tras cada cierre en función verificadora separada y sin red.
   Toda discrepancia suspende el piloto y bloquea la publicación de resultados.
5. Conservar hasta la revisión conjunta posterior al cierre, sin eliminación
   automática. La revisión decidirá el destino posterior dentro de los derechos aplicables.
   Si la estación no acredita estos controles, mantener el bloqueo.

No autoriza alterar permisos globales, usar privilegios elevados para la captura,
modificar el perfil de firma, cambiar el candidato, habilitar órdenes, consumir
datos adicionales, repetir la prueba inerte, extender el censo o recuperar
decisiones retrospectivamente. Las demás condiciones de la autorización continúan
íntegras. Se requiere validación técnica posterior a la decisión y autorización
fechada antes de cada inicio. Si falta preparación al primer preflight, detener
la campaña para decisión expresa del propietario.
