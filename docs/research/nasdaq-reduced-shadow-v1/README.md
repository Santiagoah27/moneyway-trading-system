# Reduced BUY Only · Piloto prospectivo supervisado V1

**Preparación aislada de etapa B. Estado inactivo, pendiente de Santiago.**
[Paquete a revisar](approval.json) · [SHA-256](approval.sha256) ·
[Enmienda y criterios de cierre](governance.md) · [Censo y permisos propuestos](census.json).
La decisión a aprobar incluye el uso exploratorio, la visibilidad económica diaria,
los derechos de conservación, la salida de compromisos anónimos al testigo
externo y el perímetro exacto. La huella de este paquete identifica la propuesta.
Se requiere un acto de aprobación posterior y separado.

## Alcance técnico

Se preserva [Reduced BUY Only de diciembre de 2025](../nasdaq-reduced-buy-v1/model.json)
y su [precisión y contrato](../nasdaq-reduced-buy-v1/contract.md) en
`36aeaede36f4db7fab4335c60a37a0d1b8a0b871`. Sin modificación de los predictores,
soporte, margen, precisión o parámetros. Ningún entrenamiento ni evaluación con
precios reales. Reloj ET. En enero Bogotá y Nueva York coinciden.

- [Lector](../../../tools/research/reduced_shadow_v1/ReducedShadow.java.in) y
  [buzón](../../../tools/research/reduced_shadow_v1/inbox.py). Plantilla por
  fecha con minutos y huella específicos. Local Demo exclusivamente, suscripción
  existente, sin cambios de cuenta o suscripción. Un intento por día, 20
  solicitudes unitarias de contexto, recepción pasiva de 32 pares. Registro
  exclusivo y sincronizado. La pérdida del pulso del supervisor o un cambio
  de conexión bloquean la continuidad. Sin descargas de reparación.
- [Coordinador](../../../tools/research/reduced_shadow_v1/campaign.py).
  `rehearse` admite exclusivamente una fuente simulada. Un supervisor inyectado
  aporta reloj, estado, suspensiones, pulso y recepción delimitada. Se comprueban
  consentimiento, calendario, custodia privada, NTP, zona, conexión, suscripción,
  Demo local, identidad del lector, testigo y recursos antes de recibir datos.
  Se conservan los controles por pareja. Los registros están identificados como
  sintéticos. El código no lanza JForex, tareas ni conexiones externas.
- [Anterioridad](../../../tools/research/reduced_shadow_v1/timestamp.py).
  Generación y verificación local RFC 3161 con OpenSSL. El transporte se inyecta.
  Para las pruebas se usa una CA efímera local. El ensayo del mes usa un testigo
  de tiempo simulado para avanzar el reloj. Las pruebas de firma son independientes
  y no demuestran disponibilidad ni precisión del servicio público.
- [Ledger](../../../tools/research/reduced_shadow_v1/ledger.py).
  `replay` verifica las dos copias, recalcula desde el prefijo sellado y coteja
  el asiento sin reemitir decisiones. `reconcile` exige continuidad por orden
  de censo y detecta intentos omitidos. La ausencia de una sesión transcurrida
  se registra N/D. El último sello independiente es una entrada del verificador.

## Actuación futura condicionada a aprobación

1. Antes de 04/01/2027, cotejar con el propietario el SHA-256 externo, el
   perímetro y la [enmienda](governance.md). Registrar la aceptación y el
   responsable de verificación. Confirmar la tarifa cero, acceso privado y
   dos destinos de custodia. Compilar el lector fechado sin ofuscación en Demo
   local, comprobar el JFX contra la fuente y registrar la huella del binario.
2. Solo tras autorización, conectar el supervisor local y transporte HTTPS
   al núcleo ensayado, con una ruta de liberación distinta de `rehearse`.
   La preparación no instala esa ruta. Debe exigir la aprobación externa,
   SHA-256 de paquete, fuentes y binario, censo, usuario y fecha correctos.
   Cotejar el testigo, certificados y reloj con la única prueba inerte propuesta.
   Si falla, detenerse. No trasladar el estado de aprobación de otra prueba.
3. Antes de las 09:00 comprobar zona, UTC/NTP con evidencia de desfase,
   calendario de ambos mercados, monitor único, suscripción y conexión,
   reservas de 10 GiB de disco, 3 GiB de RAM y 6 GiB de margen de compromiso.
   Vigilar las guardas durante la espera, con pulso de antigüedad inferior
   a 2,5 s. El pulso debe mantenerse separado del transporte del sello y
   de cualquier escritura bloqueante. Si el entorno no permite acreditar
   una guarda, no habilitar el día.
4. Entre 09:00 y 09:30 el supervisor habilitaría un único Local Run manual
   con lector fechado y sin Full Access. Conservar los avisos técnicos,
   comprobar los prefijos y admitir M1 desde su cierre hasta antes del siguiente.
   Entre 10:00 y antes de 10:01 inferir, guardar predicción, sellar el recibo y
   verificar el testigo externo. Sin aceptación en plazo, N/D definitivo.
5. Recibir la barra de 10:01 tras su cierre y la de 15:59 a las 16:00, también
   en ABSTAIN. Cerrar y verificar los asientos. Tras reinicio nunca repetir Start.
   Leer las copias con `interrupted=True` y última huella externa acreditada.
   Sin aceptación, N/D. Con BUY aceptada distinguir entrada desconocida y
   cierre censurado. Ante ABSTAIN, política cero aun con control desconocido.
   Cualquier fallo de integridad bloquea la liberación.
6. Entregar al propietario únicamente el informe conciliado, de forma diaria
   tras cierre. Cerrar la campaña el 29 de enero. Evaluar continuidad por
   separado, sin actualización automática del modelo ni apertura de reservas.

## Interpretación del ledger

`daily` registra estado técnico, puntualidad, decisión, pronóstico, estimación
de coste, Ask de entrada y Bid de cierre comparativos, extremos virtuales
cuando proceden, resultados y causas. `months` y `cumulative` contienen cobertura
hasta el corte, calendario restante, operaciones, resolución, incidencias,
ganadoras, perdedoras, empates, medias, frecuencia, PF y drawdown aditivo.
Cada cálculo empieza con el origen cero. El acumulado conserva todos los meses.
Con ausencias se marca como parcial y se desconoce el riesgo del trayecto M1.

Con E medio de entrada, resultado bilateral = `10000 × (Bid final − Ask inicial) / E`.
La diferencia con el retorno medio bruto concilia el cruce observado. El margen
de 2 pb solo afecta a la decisión. Las sensibilidades restan 1 o 2 pb adicionales
por operación resuelta. En esta ilustración 1 pb equivale a USD 1 sobre USD 10.000
constantes. Sin capitalización, apalancamiento, tamaño de lote, SL, TP o efectivo real.

El diferencial diario solo existe sobre pares conocidos. Al abstenerse, una pérdida
de AlwaysBuy es pérdida evitada y una ganancia es oportunidad sacrificada. El coste
ahorrado ya está dentro de esa diferencia. Las ausencias, censuras e incidencias
no se convierten en ceros ni se usan para elegir fechas favorables.

## Reproducción aislada

Desde la raíz, en una consola PowerShell separada de los procesos operativos.
Las pruebas locales opcionales usan Git OpenSSL, ECJ y la API 4.9.8 del SDK
ya instalado, con proxies Java, almacenamiento temporal y reloj simulado.

```powershell
$env:MW_SHADOW_OFFLINE = '1'
python -B -m unittest discover -s tests/tools -p test_reduced_shadow.py -v
```

[Pruebas Python](../../../tests/tools/test_reduced_shadow.py) y
[plataforma artificial](../../../tests/tools/ReducedShadowOffline.java).
La batería incluye enero completo con valores inventados para pruebas, identidad
de las 19 fuentes, copia rota, ausencias y rechazo de firma, nonce o huella
incompatibles. No interpretar las salidas artificiales como evidencia económica.
