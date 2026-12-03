# Nasdaq Quantitative Validation Protocol V1

**Estado: `Prepared_PendingOwnerApproval`.** Propuesta `NASDAQ-QVP-V1`
para `EXP-NQ-CONSOLIDATED-RESEARCH-V1` v1.0.0, commit
`7ca22555ad604d83cae1bcebee8fc8d1368a81f7`, manifiesto SHA-256
`ca3f6236fa3956564cf16a59a547b6358a017de91f70392e43d3f93d0c9d1ccd`.
Completa el [protocolo del consolidado](nasdaq-consolidated-validation-protocol-v1.md).
El PASS operativo del 3 de diciembre y su reproducción acreditan adquisición
diagnóstica y reproducibilidad de los informes. La acreditación temporal,
la validación financiera y la habilitación de Demo tienen decisiones propias.

## Registro cronológico

| Partición | Fechas Bogotá | Tamaño planificado |
| --- | --- | ---: |
| Development congelado | Julio, agosto y octubre de 2026, fechas de los tres paquetes autorizados | 64 sesiones, 192 cortes de reloj |
| Validation propuesta | 2027-01-04 a 2027-12-31, lunes a viernes, inclusivos | 260 fechas |
| Embargo | 2028-01-01 a 2028-01-09 | Sin evaluación |
| HeldOut propuesto | 2028-01-10 a 2030-01-04, lunes a viernes, inclusivos | 520 fechas |

Antes de adquirir o leer precios, expandir las fechas, validar contra
`NasdaqRetrospectiveScope.IsProtected`, el registro de exposiciones y el
registro humano de exposición, y sellar el listado. Mantener intactos los
casos existentes del 25 y 30 de junio, los casos de revisión y mentor,
el 23 y 24 de noviembre y la captura del 3 de diciembre. Las fechas
futuras expuestas durante el proyecto se invalidan con trazabilidad y
permanecen en el registro. Conservar los cierres documentados como
`MarketClosed` y las faltas de cobertura como `DataUnavailable`. Las fechas
nominales no se reemplazan ni se extienden tras ver resultados. Una aprobación
posterior al inicio propuesto requiere una nueva versión con fechas futuras.

Congelar el corte de las 11:30 Bogotá, el rango previo necesario para cada
perfil, los paquetes, hashes, calendario US100 del servidor efectivo, esquema
de costes, evaluador y versión estadística. Para HeldOut, la historia de
calentamiento queda limitada al período posterior a Validation y a un
prefijo contiguo autorizado. Si el embargo no da cobertura H4 suficiente,
se registra la abstención. Los datos HeldOut quedan bajo custodia separada
y su llave de evaluación se libera tras publicar la selección de Validation.

## Tamaño, estimación y multiplicidad

**Estimando primario.** R neto medio por sesión US100 elegible de mercado,
por carril. Una abstención observable y una ausencia de setup valen cero;
la indisponibilidad no vale cero. El comparador es no operar. Umbral
propuesto `mu0 = +0.02 R/sesión`, equivalente a +0.20 R por intento
si ocurre uno en cada diez sesiones. Es una magnitud mínima de
investigación para penalizar una ventaja trivial y una cobertura escasa,
sin determinar tamaño, stop, capital ni órdenes. Diseñar con 80% de potencia
para distinguir `+0.04` de `+0.02 R/sesión`, alfa unilateral 0.05.

Para presupuestar fechas usar
`ceil((z(1-alpha*)+z(0.80))^2 * (sigma/0.02)^2 * D / q)`.
`sigma` es la desviación de R neto por sesión incluyendo ceros observables,
`D` la inflación de varianza por dependencia y `q` la fracción utilizable.
Sensibilidad de planificación con `D=1.25`, `q=0.95` y tres desviaciones
hipotéticas en R/sesión, no estimaciones del proveedor. Para un carril con
incidencia 10% y desviación de 1.5 R por intento, 0.475 es una aproximación
de la dispersión por sesión (omitiendo la contribución de la media).

| Sigma | HeldOut, una prueba | Validation, Bonferroni de planificación para 216 |
| ---: | ---: | ---: |
| 0.200 | 814 | 2 482 |
| 0.350 | 2 492 | 7 601 |
| 0.475 | 4 589 | 13 999 |

260/520 son límites de adquisición para una primera evaluación; **no
garantizan 80% de potencia en estos escenarios**. Publicar el efecto
detectable y la potencia de diseño antes de acceder a datos reservados.
Usar evidencia de dispersión/cobertura de Development o calibración no
reservada sin clasificar carriles por P&L. Antes de abrir HeldOut, permitir
también una proyección de potencia usando la varianza de Validation,
con la diferencia objetivo fija y sin cambiar las fechas. Aumentar la
muestra requiere otra cohorte futura preregistrada. La estimación normal
es una aproximación de presupuesto; la inferencia usa sesiones en bloques.

**Familia de selección.** FVG opcional, seis brazos H4 (tres direccionales
y tres de escenario), dos modelos de entrada y 18 carriles SL/TP por
brazo y modelo (6 congelados, 6 SL activo, 3 TP estructural, 3 intocados):
**216 pruebas** máximas. Asignar `p=1` a carriles no elegibles y retener
todos en el denominador. Holm unilateral al 5% sobre los valores p primarios
de Validation, válido con dependencia si los valores p marginales son
válidos. El control H1 y FVG obligatorio son comparadores descriptivos.
Fijar el reloj principal por evidencia de reloj externa a los retornos
antes de leer Validation. Los otros relojes son sensibilidad separada.
Sin reloj principal acreditado, el análisis de hipótesis es descriptivo.
No unir relojes, modelos o brazos, ni multiplicar observaciones por setups
solapados. HeldOut confirma como máximo un carril preseleccionado.

**Procedimiento de inferencia.** Una fila por fecha y carril, ordenada por
Bogotá, agrupando los eventos causales por identidad mercado/símbolo,
sesión, realineación y lado. Preservar la primera reserva existente y sus
empates. Usar bootstrap móvil no circular con 49 999 réplicas, bloques
contiguos de 5 fechas de mercado, y 10 como sensibilidad. Conservar las
máscaras de falta de datos y usar los mismos índices por partición para
los carriles y escenarios comparados. Muestrear inicios válidos con
reemplazo, concatenar hasta cubrir la longitud y truncar al tamaño inicial.
Fijar NumPy PCG64 semilla `20261203` y versión en el registro técnico.
Para la media, calcular diferencias réplica menos estimación. El límite
inferior básico usa el percentil empírico 95 de esas diferencias y el p
unilateral usa `(1 + # diferencias >= media - mu0)/(B+1)`. Publicar
intervalos bilaterales del 95% y límites unilaterales del 95% usando
cuantiles de rango entero superior (rango `ceil(B*p)`, base uno).
Réplicas sin denominador o distribuciones degeneradas quedan informadas.
Una conclusión sin estabilidad entre bloques de 5 y 10 es inconclusa.
El bootstrap supone dependencia manejable a esa escala y puede ser
inestable con eventos raros o cambios de régimen. Informar resultados por
primer/segundo tramo cronológico y mes, con cobertura y concentración.
[Künsch, bootstrap para observaciones dependientes](https://doi.org/10.1214/aos/1176347265).

**Investigación previa.** Sellar un inventario de experimentos, revisiones
y abandonos con fechas, universos y grupos correlacionados; marcar los
ensayos sin trazabilidad. Los ensayos históricos en Development impiden
usar sus resultados para certificación y no se suman como si fueran
pruebas de Validation fresca. El DSR corrige selección y no normalidad
del Sharpe; aquí solo sería diagnóstico con series sincronizadas,
momentos estables e inventario que permita acotar el número efectivo de
ensayos. PBO/CSCV puede diagnosticar inestabilidad de ranking con suficientes
bloques comparables y configuraciones completas en datos de investigación.
Sus combinaciones no reproducen la dirección del tiempo de esta validación.
La escasez de operaciones, los solapamientos y un historial incompleto de
ensayos impiden usarlos como criterios de aceptación.
[DSR, Bailey y López de Prado](https://davidhbailey.com/dhbpapers/deflated-sharpe.pdf) ·
[PBO, Bailey et al.](https://www.davidhbailey.com/dhbpapers/backtest-prob.pdf) ·
[Backtest Overfitting in Financial Markets](https://escholarship.org/content/qt4hn4t174/qt4hn4t174.pdf).

## Costes, datos y resultados

- Exigir identidad OANDA Global Markets, `OANDA_Global-Demo-1` y símbolo
  nativo `US100`. Registrar grupo tarifario efectivo, moneda, comisiones
  y método de cobro por lado, financiación/ajustes aplicables, conversión
  FX, tamaño de contrato, tick size y tick value ambos lados, digits,
  lotes mínimo/paso, reglas de llenado, distancia mínima y freeze level.
  Preservar bid/ask originales con orden y hora de observación, cotizaciones
  ejecutables al tamaño estudiado y evidencia independiente de latencia y
  deslizamiento si el reclamo abarca fills. La documentación pública
  confirma spreads variables; una tarifa genérica de MT5 no acredita ese
  grupo, símbolo o cuenta.
  [OANDA Global Markets, índices](https://help.oanda.com/bvi/en/faqs/index-cfds.htm) ·
  [Grupos tarifarios](https://help.oanda.com/bvi/en/faqs/spreads-commission.htm) ·
  [Propiedades MT5](https://www.mql5.com/en/docs/constants/environment_state/marketinfoconstants).
- **Escenarios predeclarados:** bruto OHLC sin costes, solo referencia;
  base con bid/ask observado, tarifa verificada y latencia/deslizamiento
  adverso P50; estrés con P90 de latencia y deslizamiento adverso, más un
  piso de spread P90 de la misma franja. Conservar el spread real si es
  mayor que el piso. Calibrar fuera de Validation/HeldOut con al menos
  15 fechas completas y 100 observaciones por lado y franja de 30 minutos
  entre 08:30 y 11:30 Bogotá. Los cuantiles son de rango superior, con
  fechas y muestras publicadas. No imputar una franja que no califica.
  Para spread, tomar la última cotización válida de cada minuto completo;
  no rellenar minutos ausentes. Para slippage, usar el residuo adverso
  observable respecto de la cotización ejecutable tras la latencia. Sin
  registros de fill apropiados, mostrar replay de cotizaciones como
  proxy y dejar la confirmación financiera neta pendiente. Este protocolo
  no autoriza generar órdenes para adquirir dichos registros.
- Modelar BUY sobre ask de entrada y bid de salida; SELL a la inversa.
  Aplicar el orden causal del modelo elegido y conservar los brackets
  originales. Registrar rechazo si el precio es ilegal por tick o distancia
  del broker. Evitar contar dos veces el spread de bid/ask. El R neto es
  el P&L monetario simulado menos cargos, dividido por el riesgo
  monetario positivo del bracket original a la entrada de referencia.
  Desglosar por perfil la media por intento resuelto, win rate, PF
  (ganancias netas positivas / pérdidas absolutas; indefinido sin pérdidas),
  y drawdown máximo de R acumulado por cierre, con punto inicial cero.
  El drawdown de cierre se reporta separado de la excursión intraposición.
  Usar bloques para intervalos de media, PF y drawdown; informar réplicas
  indefinidas. No extrapolar capacidad ni fijar un límite de riesgo.
- Conservar `Rejected`, `Resolved`, `Incomplete`, `Ambiguous` y
  `DataUnavailable` con sus denominadores. El empate SL/TP requiere ticks
  ordenados o límites documentados de los caminos factibles. Sin salida
  acreditada al corte, conservar incompleto, sin liquidación imaginada.
  Publicar media condicional observada y sensibilidad con límites adverso
  y favorable solo cuando sean verificables. Para un PASS financiero,
  incluso el límite adverso de las observaciones faltantes con efecto
  material debe sostener la conclusión. Sin un límite verificable, la
  conclusión financiera queda inconclusa.

**Adquisición estimada.** Hasta 780 fechas evaluables nominales, más
calibración, embargo y arranques de episodios de calentamiento. Como
presupuesto a 24 horas por fecha, 4 680 H4, 18 720 H1, 224 640 M5 y
1 123 200 M1 antes de ajustes por horarios, calentamiento y aperturas
dominicales. Cotizaciones durante la ventana y cualquier intervalo necesario
para establecer continuidad de referencias. Una ventana de 3 horas por
fecha equivale a 8 424 000 segundos; a 1/10 ticks por segundo, el orden
de magnitud sería 8.4/84.2 millones de ticks. Medir tasa, retención y
coste real con una adquisición piloto separada y autorizada.

## Selección y decisiones

1. **Validation.** Antes de comparar desempeño, exigir 100% de integridad
   y causalidad en datos consumidos; al menos 95% de las fechas de mercado
   con evaluación completa, 90% de entradas resueltas, 60 desenlaces
   resueltos y 30 bloques no solapados de cinco fechas con al menos un
   desenlace resuelto por carril. Son pisos para evitar inferencias con
   pocos eventos o concentración en pocas semanas, subordinados al
   cálculo de potencia. Si se afirma concordancia humana, usar etiquetas
   congeladas independientes y exigir límite inferior Wilson 95% ≥0.80
   para acuerdo exacto por clase en al menos 30 casos por clase evaluada.
   Contar una vez cada caso independiente, publicar cobertura por clase
   y acuerdos esperados por prevalencia. El acuerdo escaso o sin etiquetas
   deja inconclusa esa afirmación.
2. Elegir entre carriles que satisfagan los pisos, pasen Holm, tengan
   expectativa bajo estrés con límite unilateral >0 y mantengan la
   clasificación con ambos tamaños de bloque. Ordenar por p ajustado
   ascendente, luego por límite inferior bajo estrés descendente y
   finalmente por identificador ordinal completo. Publicar los descartes
   y congelar un solo carril antes de abrir HeldOut. Sin carril elegible
   o con una proyección de potencia HeldOut inferior al 80%, preservar
   HeldOut cerrado y registrar `INCONCLUSIVE`.
3. **HeldOut.** `PASS` si el carril fijado supera los pisos, alcanza
   80% de potencia de diseño con la varianza preestimada, da límite
   inferior unilateral >+0.02 R/sesión neto base y >0 bajo estrés,
   y resiste el segundo tamaño de bloque y los límites por datos faltantes.
   `FAIL` si se incumple integridad/aislamiento o, con evidencia suficiente,
   el límite superior base es ≤+0.02 o el superior bajo estrés es ≤0,
   con el mismo resultado bajo sensibilidad y usando el límite favorable
   verificable ante datos faltantes. `INCONCLUSIVE` para
   intervalos que cruzan los límites, baja potencia, insuficiencia de
   costes/orden/cobertura, falta de etiquetas en reclamos humanos o
   sensibilidad contradictoria. No probar un sustituto con el mismo HeldOut.

## Gates y aprobación

| Gate | Requisito para decidir |
| --- | --- |
| Validación de investigación | Integridad, aislamiento y prescripción estadística antes de leer, más PASS específico para el reclamo. La disponibilidad nominal retrospectiva solo acredita el ejercicio modelado. |
| Paper prospectivo de solo observación | Autorización técnica separada, fuente Demo, corte verificado, identidad y disponibilidad contemporánea, estimación causal de reloj con incertidumbre, cobertura y abstención ante huecos. Puede documentar niveles y resultados sombra con validación financiera pendiente. Cero órdenes. |
| Futura Demo supervisada | Aprobación independiente de versión y alcance, evidencia financiera suficiente, acreditación temporal aplicable, costes y reglas de ejecución verificados, revisión independiente, límites de riesgo aprobados y calificación operativa de recuperación. Este protocolo no la habilita. |

Lista de aprobación previa del propietario:

- [ ] Aprobar las 260/520 fechas y el embargo, con conciencia de la potencia
      limitada, o pedir una nueva versión con muestra mayor antes de acceso.
- [ ] Aprobar magnitud mínima, familia Holm, pisos de cobertura, regla
      de selección única y tratamiento de resultados inconclusos.
- [ ] Aprobar adquisición/calibración de solo lectura, presupuesto, fuentes,
      custodia, reloj principal acreditado y revisión independiente.
- [ ] Tras validar herramientas estadísticas con fixtures sintéticos, firmar
      versión de implementación, semillas y hashes del registro, costes y
      datos. Autorizar por separado la apertura de cada partición.

Pendientes: reloj de mercado acreditado, evidencia exacta de costes y
fills, evaluador estadístico verificado, fechas selladas y aprobación.
`CanonicalAdmissionPermitted=false`. `OperationalSignal=false`.
