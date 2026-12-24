# Nasdaq Integrated V5 · protocolo retrospectivo ampliado V1

24 de diciembre de 2026. Decisión expresa del propietario para
`ExposedHistoricalRetrospectiveBenchmark` sobre datos OANDA ya expuestos.
Base `80d46c836dfc2e83ca2b32cb7b6617e477922360`.
Vigentes la [exclusión de H-RETRO-04](nasdaq-h-retro-04-custody-v1.md),
el [freeze V5](nasdaq-integrated-v5-causal-lifecycle-v1-freeze.json) y
el [contrato de acceso](nasdaq-controlled-retrospective-adapter-v1.md).
La aprobación de preparación permite revisar los metadatos y preparar
el registro. Solo la firma separada del propietario sobre el nuevo registro
vincula manifiesto, tres ensamblados, SID y destinos para ejecutar. La
firma anterior no se traslada. Investigación bruta descriptiva únicamente.
Sin cambios al [protocolo independiente](nasdaq-integrated-v5-independent-economics-v1-protocol.md)
ni a sus posibles poblaciones. Sin selección, ajustes ni promoción.

## Universo y cortes

OANDA_Global-Demo-1, US100 CFD. Reutilizar los originales y paquetes ya
sellados de las primeras cinco [cohortes](nasdaq-controlled-retrospective-cohorts-v1.json).
2022, 2023 y 2024 completos, enero a 23 septiembre y octubre a diciembre de
2025. Conservar sus 1.038 fechas y sus 16 tramos exactos. Las otras cinco
fechas laborables de septiembre quedan sin puntuar, solo como prefijo
del lote de octubre. Informar las 1.043 fechas en orden. No usar 2026,
Validation, HeldOut, expedientes de ejecución anterior ni ventanas de otra
cohorte. Continuidad entre trimestres dentro de cada cohorte. Un solo
registro por fecha, ventana y configuración, incluso en días sin entrada.

Usar coordenada original entera y una sola resta. Calcular cobertura bajo
0, +2 y +3. Solo +3 tiene representación nominal estricta en los motores
congelados. Es el escenario contrafactual predeclarado, no una afirmación
sobre el reloj real de 2022–2025 ni una elección por recuento. El perfil
+2 de diciembre exige recibos reales. No equipararlo a un histórico.
La [guía regional](https://help.oanda.com/bvi/en/faqs/mt5-user-guide-bvi.htm)
describe cambios de servidor +2/+3. Sin calendario histórico autenticado
de cambios, DST, festivos, pausas y cierres especiales, no unir offsets
ni clasificar silencios como cierres. Conservar toda ausencia como tal.
Disponibilidad modelada al cierre nominal, nunca recibo observado.

- Bogotá, preparación 08:00. H1 completo desde 17:00 de la víspera,
  Asia hasta 02:00 y Londres desde allí hasta la preparación. M1 y M5
  desde 02:00. Exigir todos los cierres estrictamente anteriores a cada
  corte, 539/107 o 569/113 respectivamente. H4 nativo en múltiplos de
  cuatro horas desde el comienzo de cohorte. Exigir 40 h de alcance
  autorizado antes de preparar. Gaps y falta de evidencia direccional H4
  conservan su tratamiento contextual. Sin completar precios.
- Ventana principal [08:30,11:00), contraste [08:30,11:30). Gestión hasta
  el primer minuto ausente, fin del paquete o medianoche local. Si falta
  la última vela que cierra en el corte, conservar el corte como instante
  de evaluación con el prefijo visible únicamente, sin sustituir la vela.
  Los minutos posteriores a un hueco no resuelven posiciones. Una exclusión
  de ventana no invalida automáticamente la otra.
- Emitir primero el cribado por metadatos, con motivos excluyentes en orden
  de prioridad, H4 fuera de alcance, H1, M5, M1. Al ejecutar cotejar el
  calendario de cobertura contra los bytes sellados. Detener en divergencia.

## Evaluación

A = V4 objetivo B. B y C = V5 objetivo de sesión B, SC B1, P1-T1, SL-A,
TP-A y TP-B estáticos respectivamente. Ningún control adicional puntuado.
Reutilizar NasdaqV5Economics y el contrato de identidad y liquidación V4.
Contrastes B−A, C−A y C−B en cada ventana sobre su intersección observable.
Aislar C−B con idéntica entrada, clave, dirección, pivote, SL y riesgo.
No agregar brazos, relojes ni ventanas como una cuenta.

Frecuencia entre sesiones cubiertas. Abstención observable y rechazo sin
posición valen cero solo por sesión. Excluidas, ambiguas e incompletas no
aportan retorno. Posiciones resueltas por orden cronológico, drawdown
desde cero. Atribuir resultados al día de apertura. Curva de R realizado
por cierre, MAE/MFE y minutos según el recorrido visible incluso parcial.
Informar meses positivos, negativos, planos y sin cierres por separado.
Concentración sobre suma firmada positiva y sensibilidad a la retirada de
la mejor y de las dos mejores. Distribución anual, mensual, rachas y
descomposición pareada. Incertidumbre descriptiva de la media por sesión
con bloques móviles comunes de 5 y 10, 49.999 réplicas, semilla 20261203,
intervalos básicos bilaterales 95 %. Remuestrear el calendario conjunto
sin imputar retornos desconocidos. Los cambios de cohorte y la exposición
limitan la interpretación. Sin inferencia confirmatoria ni margen de promoción.

El [preparador](../../tools/research/prepare_nasdaq_controlled_retrospective.py)
normaliza OHLC y volumen de ticks. La columna spread de un rate no
reconstruye Bid/Ask a cada activación. Sin contrato histórico por fecha,
cotizaciones ejecutables, conversión, fills, deslizamiento y flujos
conciliados, NetR queda N/D. Sensibilidad de 0,05 y 0,10 R por cierre
deducidos una sola vez. Coste constante de equilibrio por resuelta igual
a la media bruta, sin margen para costes positivos si no supera cero.
Sin órdenes, ejecución, admisión, señales ni despliegue.

## Propuesta ciega para otro expediente

Antes de cualquier resultado se propone el intervalo 2017–2020, 1.044
lunes a viernes. Prefijo nativo desde 26 dic 2016 00:00 y fin exclusivo
1 ene 2021 08:00. Dejar 2021 de separación para evitar conflicto con
los prefijos de diciembre de 2021. No se amplía el benchmark. En el registro
de cohortes, el de Development y los índices documentales consultados no
se identificó un intervalo coincidente. Retención, acceso histórico humano
o por terceros, exportaciones anteriores, calendarios, mentor, cobertura,
costes y custodia siguen sin acreditar. Ninguna fecha calificada.
Un custodio independiente debe revisar primero los registros externos,
incluidas proyecciones y solapes del prefijo y gestión. Antes de consultar
exigir destino aislado exclusivo, identidad, controles de acceso, exportador,
cuotas y alcance firmado. Sin descargas ni permisos implícitos.
