# US100 · Protocolo de resolución condicional V1

25 de diciembre de 2026. Base `5f667a50b97898683a7a2281b8ee38f87e4938cb`.
Autorización expresa del propietario para investigar el reloj, construir poblaciones
y comparar resultados expuestos. Alcance `candidate / human_validation_required`.
Los resultados de R2 y el inventario horario anterior son conocidos. Este
protocolo fija la comparación antes de calcular saldos de los subconjuntos.

## Reglas de inclusión independientes del resultado

Usar [el sello temporal](../nasdaq-historical-provider-clock-v1/freeze.json)
y solo las cinco cohortes expuestas. Conservar 1.043 fechas, 16 tramos,
cinco fechas de prefijo y los dos cortes por separado. Aplicar los calendarios
A y C-US [ya definidos](../nasdaq-historical-provider-clock-v1/protocol.md).
La representación C-US constituye una hipótesis corroborada. Ninguna fecha
adquiere UTC autenticado ni recepción histórica por esta decisión.

- P0 incluye todas las fechas cubiertas del control A por corte.
- P2 conserva la cobertura estricta nominal de C-US, incluso una H1 parcial.
- P1 exige P0 y P2, coincidencia de offset, identidad de los intervalos
  H1/M5/M1, horizonte de gestión y mismo conjunto de H4 consumibles desde
  preparación hasta el cierre exclusivo. Si falla una comprobación se
  excluye la fecha. Las H4 anteriores a la ventana de diez ranuras solo
  amplían el episodio cuando son consecutivas. Verificar el límite anterior
  con ambas proyecciones, incluso cuando el calentamiento cruza un domingo.
  Registrar aparte diferencias del prefijo remoto de cohorte. Solo la
  igualdad del estado que consume el ciclo permite reutilizar una fila R2.
- P3 inventaría las fechas de P0 que pierden cobertura en C-US por la hora
  de medianoche. Mantener separados candidatos y admisiones efectivas.
- P4 exige autenticación histórica de la API y el calendario. Sin fechas
  acreditadas, permanece vacío.

## Diagnóstico de cobertura aislado

Comprobar en el tramo solicitado la hora nativa 00:00–01:00, Asia
01:00–09:00 restante y Londres 09:00–15:00 bajo +2. Conservar las
fronteras estratégicas Bogotá, Asia desde 17:00 del día anterior, Londres
desde 02:00, preparación a las 08:00 y entrada a partir de las 08:30.
Conforme al [horario de US Nas 100](https://www.oanda.com/bvi-en/cfds/hours-of-operation/)
y al [aviso de 2021](https://www.oanda.com/bvi-ft/lab-education/info/20210628-1/),
contrastar la hora cerrada 16:00–17:00 de Chicago y el borde de 17:00/17:01.
Los minutos de borde pueden cambiar. Para un lunes la hora anterior a
la reapertura forma parte del fin de semana.

1. `AcquisitionBoundaryTruncation` si el intervalo obligatorio cae fuera
   del tramo autorizado. No concluir nada acerca del mercado fuera del tramo.
2. `TemporalMappingUnresolved` si no se puede asignar la hora sin ambigüedad,
   hay contradicción entre marcos o una barra inesperada dentro del cierre.
   Una H1 con una única M1 no acredita la hora.
3. `ExpectedProviderClosure` solo como clasificación condicional de la hora
   vacía compatible con la pausa bajo C-US, si el tramo contiene la hora,
   faltan M1, M5 y H1 a la vez y hay H4 de medianoche y siguiente H1.
   Registrar aparte reaperturas después de la 01:01. La primera barra visible
   no determina por sí sola el instante de reapertura efectiva.
4. `MissingRequiredMarketData` si faltan barras exigidas fuera de la pausa.
   Registrar por separado alcance H4, inventario H1 activo, cobertura M5 y
   M1 de estrategia y densidad de Asia. Una ranura M1 vacía no basta para
   atribuir la causa a una avería del collector.

Para levantar una exclusión exigir vigencia fechada del cierre, referencias
completas y disponibles causalmente, equivalencia de los controles y una
ruta compatible con los motores congelados. No se habilita ninguna excepción
en los evaluadores. El recuento del resto de inventarios mide sensibilidad.
Sin rellenar velas, reagrupar H4 ni inventar horarios. La selección ex post
no puede alimentar una entrada ni una señal.

## Comparación autorizada

Sellar la política, las herramientas de clasificación y la pertenencia antes
de cruzar resultados. Reagregar exclusivamente el resumen R2 emitido,
SHA-256 `19232458ddf68bb69c6f7ffb8bc27ab66d7964d244628a8186f73f0c488e278e`,
con el mismo alcance documental de la [atribución anterior](../nasdaq-integrated-v5-negative-economic-attribution-v1.md).
Comprobar el control íntegro y filtrar las filas de P1 por fecha común en
ambas ventanas. Publicar todas las fechas de P2 sin adjudicar a una fila
desplazada el resultado original. No extrapolar saldos a P2, P3 o P4.
No calcular un delta de reloj por diferencia entre poblaciones. Solo la
misma fecha con entradas equivalentes en todos los prefijos permite una
comparación por identidad. No se trata de dos ejecuciones de precios.

Publicar por brazo y año frecuencia por sesión cubierta, posiciones,
resueltas, incompletas, expectativa por cierre, R bruto por sesión observable,
PF, DD desde cero, racha de pérdidas y dependencia de las mejores. Mantener
el orden y los cortes de racha de R2. No introducir ceros para posiciones
sin resolver, exclusiones o divergencias. En pares de sesión informar la
intersección observable, las divergencias de TP se separan y preservan sus
resultados individuales. La atribución de salida solo procede con entrada
idéntica y ambas posiciones resueltas. Distinguir objetivo idéntico, extensión,
SL tras TP-A, dos SL, censura y B unilateral. Sin sumar ventanas ni calcular
NetR. Conservar casos, claves, eventos de salida y tiempos originales.
Las alternativas B, C y D quedan fuera de esta ejecución.

Ningún permiso sobre paquetes de precios. No se reutiliza la firma de R2,
no se emiten binarios de replay ni destinos de ejecución. Un nuevo motor
o evaluación sobre precios exigiría su propio registro de autorización
según el [contrato](../nasdaq-controlled-retrospective-adapter-v1.md).
Excluir Validation, HeldOut y la propuesta 2017–2020. Sin admisión canónica,
órdenes, cambios estratégicos ni promoción.
