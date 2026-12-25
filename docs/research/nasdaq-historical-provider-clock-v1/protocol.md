# US100 · Protocolo de autenticación histórica y alineación V1

24 de diciembre de 2026. EXP-NQ-HISTORICAL-PROVIDER-CLOCK-AUTHENTICATION-V1.
Decisión expresa del propietario sobre el histórico expuesto de 2022–2025.
Base e7c1da3bf6fda87e50bf6c451dd819ec54f6822f. Ya se conocen los saldos de R2
y la sensibilidad preliminar de 317 fechas. Es una auditoría posterior a la
exposición. El calendario se fija antes de cualquier cruce nuevo con el ledger.

## Fuentes y jerarquía

1. Contrastar la identidad OANDA Global Markets Limited, OANDA_Global-Demo-1,
   US100, Demo, la versión del adaptador, los dos planes, las 16 adquisiciones
   y las referencias a 64 matrices con los manifiestos fijados por
   [R2](../nasdaq-integrated-v5-exposed-benchmark-v1-revision-2.json).
   Usar solo metadatos, cantidades e intervalos. No leer matrices ni paquetes de precios.
2. [MetaQuotes Python](https://www.mql5.com/en/docs/python_metatrader5/mt5copyratesrange_py)
   documenta UTC para los parámetros y la respuesta de copy_rates_range.
   [OANDA Global Markets](https://help.oanda.com/bvi/en/faqs/mt5-user-guide-bvi.htm)
   describe el cierre diario a las 17 h del este con servidor +2/+3.
   [OANDA en 2022](https://www.oanda.com/bvi-ft/lab-education/info/20220628-2/)
   vincula el gráfico con medianoche al cierre de Nueva York.
   [OANDA Local Time](https://www.oanda.com/bvi-ft/lab-education/original_indicator/oanda-local-time/)
   vincula el horario de servidor al verano estadounidense. Son dominios
   distintos. Registrar la incompatibilidad aparente sin imponer igualdad.
3. Comparar las etiquetas con [horarios ordinarios](https://www.oanda.com/bvi-en/cfds/hours-of-operation/)
   y [excepciones fechadas de OANDA](https://www.oanda.com/bvi-en/cfds/holiday-trading-hours/).
   Distinguir referencias a futuros de índices de las de índices. Sin
   aplicar retroactivamente una ficha actual ni suponer precisión de minuto.
4. Autenticar solo con correspondencia fechada entre entero retornado y UTC
   de la misma barra del mismo servidor, símbolo, ruta de adquisición y
   periodo de vigencia. Requerir semántica acreditada de la API utilizada,
   historial de cambios, anclas independientes, tratamiento de huecos y
   conflictos. Una coincidencia con el gráfico o un silencio corroboran
   sin autenticar. Nunca inferir recepción histórica del cierre nominal.

## Escenarios fijos

- A, resta única de 3 h. Control económico archivado R2.
- B, resta única de 2 h. Diagnóstico de representación.
- C-US y C-EU, sensibilidad de malla, sin autorización de valoración.
  El escenario US cambia en los instantes legales de Nueva York, segundo
  domingo de marzo a las 07 UTC y primero de noviembre a las 06 UTC según
  [NIST](https://www.nist.gov/pml/time-and-frequency-division/popular-links/daylight-saving-time-dst).
  El escenario EU cambia el último domingo de marzo y octubre a las 01 UTC
  según la [Comisión Europea](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:52021XC0427%2801%29).
  En cada caso usar +3 durante el verano y +2 durante el resto del año.
  Son referencias civiles de sensibilidad. No se atribuye al proveedor
  el instante de cambio del domingo. Calendario propio desconocido, N/D.
- D, UTC directo. Conservar el entero sin restar nada.
- Aplicar cada interpretación al dato intacto. Rechazar una segunda
  conversión, una hora local sin inversa o con dos inversas. No trasladar
  velas H4 ni ajustar una hora por conveniencia de cobertura.

## Unidad, prefijos y controles

Calendario de Bogotá fijo UTC−5 en estos años. Seguir [ADR 0028](../../decisions/0028-define-candidate-nasdaq-session-windows.md),
[ADR 0029](../../decisions/0029-permit-modeled-nasdaq-retrospective-development.md)
y [el protocolo expuesto](../nasdaq-integrated-v5-exposed-benchmark-v1-protocol.md).
Conservar 1.043 fechas de lunes a viernes. Cinco son solo prefijo.
Mantener los cinco límites de cohorte y sus tramos originales. No completar
barras ni inferir cierres del proveedor a partir de huecos.

A las 08:00 exigir H1 de Asia desde las 17:00 de la víspera hasta las
02:00 y de Londres hasta las 08:00. M1 y M5 desde las 02:00, con cierre
estrictamente anterior al corte respectivo de 11:00 y 11:30. Entrada
desde las 08:30. Conservar el orden de exclusión de R2 por alcance de 40 h,
H1, M5 y M1. Medir por separado el último cierre nominal H4 al preparar
y su continuidad. La restricción de alcance no exige diez velas contiguas.
Para C solo comparar cobertura intradía y alcance. Confirmar que el offset
se mantiene durante el tramo evaluado. Marcar los prefijos que cruzan una
transición. No tratar el historial H4 anterior como un bloque de offset fijo.
La gestión termina al primer hueco M1, límite de cohorte o medianoche.
Las máscaras completas son controles ex post, no señales de disponibilidad
prospectiva. Verificar cada uno de los 30 calendarios estáticos originales.

## Separación y límite de ejecución

Sellar protocolo, lector e inventario sin utilizar PnL. Solo después cruzar
fechas con los resultados ya emitidos del resumen cuyo SHA-256 es
19232458ddf68bb69c6f7ffb8bc27ab66d7964d244628a8186f73f0c488e278e.
Conservar las dos ventanas, todas las fechas, incompletas, divergencias y
conversiones. Informar la intersección por calendario. Una misma fecha no
garantiza la misma barra, estado ni operación. No comparar saldos de muestras
distintas. Sin una serie autenticada o una nueva hipótesis económica autorizada
y firmada, Δ económico, operaciones corregidas y pares corregidos quedan N/D.

No se emite un permiso de ejecución. Una futura réplica exige el
[contrato de custodia](../nasdaq-controlled-retrospective-adapter-v1.md)
y un nuevo registro firmado sobre datos, calendario, binarios, operador y
destinos exactos. Ninguna transferencia de la firma R2. Ninguna lectura de
precios protegidos, lotes independientes, Validation o HeldOut. Sin NetR,
cambios estratégicos, promoción, admisión canónica ni ejecución de broker.
