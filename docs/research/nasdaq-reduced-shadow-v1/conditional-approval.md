# Enero 2027 · Registro separado de consentimiento y preparación

**GO condicionado registrado el 30/12/2026 Bogotá. Sin activación anticipada.**
Base de dev `0badf806814cc5907365708bf1f2f4afadfdcc3e`.
La instrucción expresa de Santiago para MW-REDUCED-SHADOW-202701-V1 tiene
SHA-256 local `7706d03d83aa8aaa79f5f247f93aaead47a563ef6d6d09090b8f314cf610d78c`.
Aprueba la [propuesta sellada](approval.json) de huella
`f5c0b808afa392503b8c24a9aa483c24db185249da993b976c4c15f93ebc2bbd`.
Se conserva el expediente anterior en su estado histórico. Este registro
documenta la decisión posterior, sin habilitar una sesión.

## Autoridad y reservas

Santiago aprueba la [enmienda de gobernanza](governance.md) para las 19 fechas
del [censo](census.json). Únicamente observación virtual supervisada de
EXP-NQ-REDUCED-BUY-ONLY-202512-V1. El propietario acepta visibilidad económica
diaria posterior a cierre, conciliación y verificación. Sustituye el aplazamiento
hasta corte de etapa A solo para esta campaña. Custodia y revisión funcionalmente
separadas, sin independencia organizativa. Registrar cada acceso, destinatario,
fecha, contenido y desarrollos influidos. Las fechas consumidas pierden
independencia para esos desarrollos. Ninguna incorporación automática al entrenamiento.

Las cinco aperturas del 1 al 5 de febrero podrían depender respectivamente de
5, 4, 3, 2 y 1 aperturas de enero en su contexto precedente. No consultar ni
reasignar febrero. Resto de P-VAL-01, embargo, HeldOut y demás reservas intactos.
Sin acceso a archivos ni permisos de RidgeDec31. Cero promoción o cambios
operativos. CoverageBlocked permanece. Las 19 fechas no satisfacen las exigencias
de resolución muestral y potencia para acreditar una ventaja pequeña.

## Verificaciones previas

- Modelo `21ab31b1c58e4409010be7c921c8815c23e9eaf0e2b75bdfe6e59a7323dcac1d`.
  Censo `2cd1ea33544e4fe777c30678fa59a2996df72b64758f1ab526fc12c3df1162df`.
  Se verificaron los paquetes A y B y las 19 fuentes renderizadas.
  Máximo 798 pares, 1.596 lados, 711 minutos únicos, 380 consultas unitarias y
  608 eventos bilaterales. Cero consumidos en preparación.
- El 4 de enero solo se autorizan las marcas de contexto del 24 y 28–31 de
  diciembre que constan en el censo. Sin backfill ni sustituciones.
  Fuente del 04/01 `c1df572c43d65564b122082eabab52cb050dd51363ac11bff0266bcfbf9d3166`.
  Santiago confirmó compilación sin inicio, suscripción vigente y condiciones
  generales de Demo sin restricciones adicionales comunicadas. JFX de 8.053 bytes
  `bfc5d8b285fe80a2945840d09048103a63549b844231871ef362048d4230e4f1`.
  Se cotejaron cronología, nombre, envoltura, longitud y hash. La asociación
  al fuente descansa además en la compilación supervisada. Sin prueba en vivo.
- Se mantiene la [interpretación privada acotada](../nasdaq-raw-archive-v1/execution.md)
  de [escritura local](https://wiki.dukascopy.com/en/development/strategy-api/practices/write-bars-in-file)
  con la [API de Demo](https://wiki.dukascopy.com/en/development/strategy-api/historical-data/overview-historical-data).
  La procedencia de los datos de Demo en tiempo real puede diferir de la histórica.
  Sin scraping, redistribución, derechos comerciales ni retención indefinida inferidos.
  Antes de cada apertura comprobar que el acceso y los permisos siguen vigentes,
  incluidos calendario del CFD, sesión de contado y uso privado. Sin garantía de
  disponibilidad bilateral anticipada. Conservar hasta revisión conjunta posterior
  al cierre, sin eliminación automática.
- [FreeTSA](https://freetsa.org/index_en.php) y [política](https://freetsa.org/freetsa.html).
  Una prueba inerte HTTPS, SHA-512 de compromiso aleatorio sin información de
  mercado, nonce, respuesta HTTP 200 en 670 ms, verificación local a 1.045 ms
  desde el registro. Intervalo firmado UTC en milisegundos
  [1798682517213, 1798682518214], dentro del minuto artificial del ensayo.
  Se comprobó la cadena, firma, desafío, impronta y CRL firmada del 22/12/2026
  con próxima actualización el 22/12/2027. El servicio no garantiza latencia.
  Prueba inerte agotada. Ningún sello de enero consumido. Sin reintentos.
  Evidencia inerte SHA-256 `ca55423214f11b19875ae6c02eebc7f34737a8d0a8cc1f4d4aaf889f92043025`.
  Expediente privado local en `%LOCALAPPDATA%\MoneyWay-Shadow-202701\preparation`.
- El propietario confirmó el primario y la ausencia de respaldo independiente.
  Santiago aprobó expresamente la [enmienda C1](custody-C1-proposal.md)
  `5213d48e6242e4937826ce0fe5a3f720988e5aebf42096ca241afef4650ae654`.
  El texto sellado mantiene su estado de propuesta a efectos históricos.
  La decisión posterior sustituye únicamente la exigencia de respaldo externo
  para enero de 2027. Ambas copias, bóveda e índice residen en C:. Una pérdida
  completa del disco puede destruir todo el expediente. Se acepta ese riesgo
  sin atribuir independencia física, organizativa o recuperación ante esa pérdida.

## Custodia verificada y separación de funciones

**PREPARED para preflight. ACTIVE = false.** USD 0. Sin autorización diaria emitida.
El 30/12 a las 21:38:40 Bogotá se comprobó la restauración con datos generados.
La identidad local de custodia creó las carpetas y el índice inicial. No se
modificaron los permisos de las carpetas padre ni la política de Windows.

| Área | Control verificado |
|---|---|
| Primario privado en `%LOCALAPPDATA%\MoneyWay-Shadow-202701\custody` | Captura con lectura para custodia |
| `C:\ProgramData\MoneyWay-Shadow-202701\mirror` | Segunda escritura exclusiva y cotejo de bytes |
| `vault` bajo la misma raíz | MoneyWayOwner conserva expedientes y registro de acceso. Captura no puede cambiar el directorio ni las restauraciones |
| `index` bajo la misma raíz | MoneyWayOwner propietario. Monitor sin elevar con lectura, sin creación, reemplazo, borrado, cambios de ACL ni de propietario |

Se probaron permisos efectivos mediante solicitudes individuales de acceso de
Windows sin truncar archivos. Se verificó la protección de los antecesores
frente a sustitución, incluida la eliminación de hijos. La cuenta administradora
elevada y SYSTEM son de confianza. La prueba acredita separación para el
monitor sin elevar. No demuestra inmutabilidad ante un administrador.

Se generaron ocho asientos sintéticos en `synthetic-C1`, fuera de los intentos
reales. MoneyWayOwner cotejó ambas cadenas, copió los asientos a la bóveda
y restauró cada origen en su propia carpeta vacía. Una segunda lectura aislada
restauró y reprodujo el mismo ledger desde ambas copias. El índice de campaña
permanece vacío y no se consumieron sesiones. Se rechazaron cambios simulados
del pin de restauración y del índice.

| Evidencia local | SHA-256 |
|---|---|
| Terminal sintético | `a8ed1cdcf525ca5c751c3da6a2e0a1b307487182da547a9c25fb2ef4cbd0bbf8` |
| `index/000.json` | `ca3d163bab055381827226140568f3bef7eaac187cebd76878e0b63e9e442356` |
| `index/restore.json` | `22111adb33e41c2ed4d19c98c92c0ff2686af70d17925b9c3af27598a3e656d1` |

## Ruta manual y verificaciones diarias

[Estación manual](../../../tools/research/reduced_shadow_v1/station.py),
[flujo](../../../tools/research/reduced_shadow_v1/flight.py) y
[testigo](../../../tools/research/reduced_shadow_v1/witness.py).
La estación exige el [control de custodia C1](../../../tools/research/reduced_shadow_v1/custody_c1.py).
Solo admite autorización
privada por día con hash externo, comprobantes locales de las guardas, reloj
externo con cota y vigencia, calendario, permisos, huellas, JFX, índice anterior
y restauración verificada. Los campos de declaración son responsabilidad del
supervisor humano. No se ha emitido autorización fechada ni programado ejecución.

1. El 4 de enero a las 08:45 Bogotá, antes de las 09:00, cotejar expediente, custodia,
   calendario, reloj y preflight. Si queda una condición pendiente al primer
   preflight, detener el piloto para nueva decisión. Sin aplazar a otra fecha.
2. Solo tras liberación verificada y mensaje de monitor listo entre las 09:00 y
   09:30, seleccionar ReducedShadow fechado en JForex4 Demo, Local Run, Start
   una sola vez sin Full Access. Mantener la consola y conexión. Si hay error
   conservar el mensaje y no repetir. Nunca iniciar RidgeDec31 para este piloto.
3. Decisión 10:00, sello completo y verificado antes de 10:01, exposición
   virtual a las 10:01 si corresponde. Medir el control también en abstenciones.
   Cierre 16:00. Sin órdenes, lotes, capitalización ni SL/TP. Reproducir prefijo y
   ledger contra el índice externo antes de liberar el parte acumulado. Sin
   reconstrucción retrospectiva. Censuras y ausencias permanecen desconocidas.
4. Cierre fijo el 29 de enero. Sin cambios al modelo, nuevas fechas o promoción.

Para el responsable técnico, verificar el SHA-256 del permiso diario y su
anexo privado `.evidence`. Exigir `amendment` igual a C1, `functionalCustody=true`,
`independentBackup=false`, `restorationPin` del comprobante, `backup` igual a
`mirror` y el archivo numerado de índice con su huella externa. No volver a
ejecutar `setup`. La ruta manual es `station.run` y devuelve solo el terminal.
Conservar también la huella diaria fuera del control del monitor, por ejemplo
en papel. Ante interrupción, conservar el prefijo y acreditar su última huella
antes de cualquier informe. Nunca reconstruir una predicción perdida.

Después de cada cierre, bajo MoneyWayOwner, verificar la copia local del
código contra el checkpoint publicado y usar [archive.archive](../../../tools/research/reduced_shadow_v1/archive.py)
con fecha, pin anterior, pin del permiso y terminal acreditado. Conservar
la copia de bóveda y la versión siguiente del índice en exclusiva. La función
verificadora separada debe ejecutar `flight.reconcile` sin transporte con el
índice protegido y la hora UTC comprobada. Antes de entregar el parte, registrar
en bóveda la revisión, accesos, destinatario, fecha, contenido e investigaciones
influidas. Toda discrepancia bloquea la entrega. Sin eliminación automática.

Pruebas aisladas en PowerShell desde la raíz, sin transporte externo ni JForex real.

```powershell
$env:MW_SHADOW_OFFLINE = '1'
$env:MONEYWAY_REDUCED_PARITY = '0'
python -B -m unittest discover -s tests/tools -p 'test_*reduced*.py' -v
```

51 pruebas satisfactorias y una omitida de paridad con históricos privados.
Las pruebas aisladas usaron raíces temporales. El ensayo adicional en las
rutas reales utilizó solo asientos sintéticos. La recepción futura y la
verificación temporal de cada sesión requieren sus propias evidencias.
