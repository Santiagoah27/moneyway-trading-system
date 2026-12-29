# Recuperación técnica de la secuencia 67 · V3

Autorización de Santiago del 29/12/2026, sobre `2860c2f7c3356dd3c4912503b2b97e1a540c372d`. Sustituye únicamente la exigencia técnica de que una barra con volumen cero sea plana para poder custodiarla y permite la recuperación local del envío 67. Permanecen vigentes la [enmienda de cobertura](amendment.md), la [población y el contraste](../nasdaq-independent-directional-replication-v2/amendment.md). El [punto de reanudación en 8](README.md) es histórico. El lanzador de esa etapa ya no se debe usar.

## Evidencia y alcance

El lector V2 se detuvo en `67 PERSIST IOException` después de escribir el Bid del bloque 34. La consulta consumió presupuesto. No existe un resultado final del lector ni un acuse 67. El archivo local contiene los 25.920 minutos previstos y 17 filas de volumen cero con rango distinto de cero, el 20/07/2015 entre 09:16 y 09:32 UTC inclusive. Corresponden a 05:16–05:32 ET, antes de la apertura de las 09:30 ET. No tocan la apertura usada para clasificar ese día ni la usada como precedente para el siguiente, ni ningún cierre. La causa de esos valores sigue indeterminada.

El hash local de `67.part` es `1f1b16c6cb1111a56a886d3d935d2a206bd424adfa9cb0261b09cbac4a9c7e48`. El incidente privado tiene SHA-256 `e0b2afe3c6232a81745c72f8d95aa4ce10c7b8b10a5e1aa0e3e89333b2cd7146`. La evidencia acredita identidad entre las copias locales y trazabilidad desde el incidente. No acredita una firma del proveedor ni una huella de respuesta calculada por el lector original.

## Procedimiento y controles

[Implementación aislada](../../../tools/research/directional_replication_v3/recovery/). La estación privada `recovery-067` deriva el lector y el módulo de custodia de fuentes V2 selladas. Reutiliza el calendario, el evaluador, los límites de recursos y los 33 pares previos en su ubicación original. El único envío recuperable sin resultado del lector es el 67. Se cotejan el permiso, el envío, el error, el bloque precedente, los bytes conservados y la cuadrícula. El registro diferenciado `LocalRecoveryV3` enlaza el hash del par 33 y sirve como antecedente del envío 68. La copia de ese registro en el bloque 34 conserva el tipo y los campos de procedencia. No se crea ningún marcador de resultado o acuse 67. La verificación cruzada del par 34 requiere el Ask de la consulta 68.

Los controles conservan cronología, tamaño, valores finitos, precios positivos, OHLC, volumen no negativo, ausencia de cruces y concordancia con los solapamientos previos. La actividad bilateral positiva sigue siendo obligatoria para las dependencias económicas. Se registran los minutos indeterminados con variación en cada lado sin imputaciones. La elegibilidad se decide al terminar, con 95 % global y en cada ciclo de sesiones abiertas y publicación adicional del porcentaje nominal.

El saldo máximo es de 137 consultas, de 68 a 204. Solo se autoriza JForex4 Demo en Local Run sin Full Access. Una interrupción exige cotejar los marcadores antes de continuar. La evaluación sigue bloqueada si falla la integridad o la cobertura. La publicación de agregados requiere dos pases idénticos y revisión de las limitaciones de la estimación.

## Registro local y puesta en marcha

El 29/12/2026 se releyeron los 33 pares sellados, los 66 recibos de origen y los permisos, marcadores y enlaces de custodia. El registro privado de recuperación de 25.920 filas tiene SHA-256 `12daa668da38671d1ac9e61849ee8debd59708f5bf4dcc9dd339682fa2991a5e`. El archivo conservado en el buzón, la copia del incidente y el Bid del bloque 34 coinciden byte por byte. Los sellos anteriores y los archivos originales permanecen intactos.

Congelación técnica SHA-256 `550836b1499bc5172b7d2a6b431b5c4e8456ef037d9408f6106436f32b7cc7f7`. La validación sintética compiló el código del lector contra la biblioteca local con ECJ y ejercitó un IHistory simulado. La variante de prueba con rango y volumen cero produjo resultado, recibió acuse y solicitó el permiso siguiente. Se bloquearon modo live, modo remoto, secuencia 67 y timestamps duplicados. También se probaron cruces, valores no finitos, volumen negativo, orden OHLC, dependencia temporal y los seis controles de cobertura anteriores.

Para la ejecución única se compila `NQDirectionV3R.java` en JForex4 Demo con Obfuscate desmarcado, se abre `Iniciar-68.cmd` en la estación de recuperación y se espera la señal de monitor listo. Solo entonces se inicia NQDirectionV3R una vez. El monitor comprueba el contenedor y la huella del JFX local, enlaza la autorización con el registro de recuperación y verifica las guardas antes de conceder cada permiso. Un fallo no autoriza reintentar el envío.
