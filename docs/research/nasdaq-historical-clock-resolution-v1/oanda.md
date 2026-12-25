# Consulta técnica para OANDA Global Markets

Borrador sin enviar. [Canal oficial de atención](https://help.oanda.com/bvi/es/faqs/contact-customer-support.htm).

**Asunto — Representación del tiempo de US100 en OANDA_Global-Demo-1 y pausas históricas de negociación**

Hola, equipo de soporte técnico de OANDA Global Markets Limited.

Estamos auditando la alineación temporal de barras históricas de US100 CFD
en el servidor de demostración OANDA_Global-Demo-1. Necesitamos confirmar
qué instante físico representa el entero `time` recibido en Python, incluidos
los intervalos sin negociación. ¿Podrían remitir la consulta al equipo que
gestiona el histórico de MetaTrader 5 de este servidor?

- Histórico solicitado de 2022 a 2025, recuperado en diciembre de 2026
  mediante el terminal MT5 build 6246 y el paquete Python MetaTrader5
  5.0.6231, función `copy_rates_range`. Marcos M1, M5, H1 y H4.
  No consta la versión exacta del intérprete Python de la extracción inicial.
- Comprobación actual con build 6411, Python 3.13.7 y MetaTrader5 5.0.6231.
  El 24 de diciembre de 2026 las tres aperturas M1 que MQL5 identifica como
  20:10, 20:11 y 20:12 coinciden en OHLC y enteros con las devueltas al
  consultar desde Python 1798143000, 1798143060 y 1798143120.
  Consultar dos horas antes devuelve otras barras.

1. Para ese servidor y cada build, ¿los enteros representan segundos Unix UTC
   reales o la etiqueta de la hora de servidor codificada como si fuese UTC?
   ¿Se tratan igual los argumentos de consulta y las aperturas devueltas?
   ¿Se convierte o vuelve a fechar el histórico al actualizar el terminal?
2. ¿Pueden proporcionar la tabla de offsets, fechas efectivas e instantes
   de cambio en UTC para 2022–2025, incluida la convención de H4? Solicitamos
   ejemplos de una misma barra con entero Python, etiqueta de MT5 y UTC
   independiente a ambos lados de los cambios de marzo y noviembre. Son
   especialmente útiles el 17 y el 25 de marzo de 2025.
3. ¿Cuál era el horario de negociación de US100 CFD en cada periodo, incluidos
   el cierre diario, reaperturas, festivos y cambios del minuto 00 al 01?
   ¿Estaba prevista la ausencia de barras en la hora nativa 00:00–01:00,
   incluidos los lunes? ¿Puede empezar una H4 a las 00:00 con negociación
   efectiva solo desde la 01:00?
4. Los días 25 de noviembre y 2 de diciembre de 2024 figura únicamente la
   M1 de las 00:02 dentro de la H1 de medianoche. ¿Corresponde a una cotización
   negociable, indicativa o de mantenimiento? ¿Constan anomalías de histórico?
   El 17 de enero de 2022 y el 3 de febrero de 2025 la primera M1 fue a las
   01:03 y 01:40 respectivamente. ¿Hubo excepciones esas fechas?

Agradecemos la referencia técnica fechada, con entidad, servidor, vigencia y
cualquier cambio conocido durante esos años. No necesitamos credenciales,
datos de cuentas ni un nuevo fichero de precios.
