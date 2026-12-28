# EXP-NQ-RANGE-BREAKOUT-CONTINUATION-V1 · protocolo 1.0.0

Congelación previa a los resultados de C. Base dev `04a9c0da92f013cd1236bdfab07af52828a259f1`. Hipótesis propia de MoneyWay, estado candidate bajo ADR 0027–0030. Investigación aislada, sin interpretación del mentor, adjudicación humana, señal, orden, admisión canónica ni promoción.

## Pregunta y precedentes

¿Una ruptura confirmada del rango de Londres permite acercarse a una apertura por sesión con ventaja bruta, antes de costes y sin selección adicional? La revisión del repositorio encuentra un [detector de cruces](../nasdaq-observable-liquidity-crossing-v1.md), [modelos de dirección](../nasdaq-directional-models-v1.md) y un estudio de [retorno](../nasdaq-liquidity-sweep-rejection-baseline-v1/protocol.md). Ninguno evalúa de forma autónoma la continuación siguiente.

- Holmberg, Lönnbark y Lundström, [Finance Research Letters 10, 27–33 (2013)](https://doi.org/10.1016/j.frl.2012.09.001), [texto en Umeå](https://www.usbe.umu.se/digitalAssets/195/195397_ues948.pdf#page=31). El ORB estudiado define umbrales respecto a la apertura y evalúa precios intradía con datos OHLC. Aquí la referencia es un extremo observado de una sesión de seis horas anterior a la entrada.
- Gao, Han, Li y Zhou, [JFE 129, 394–414 (2018)](https://doi.org/10.1016/j.jfineco.2018.05.009). Relacionan la rentabilidad inicial desde el cierre previo con la última media hora en ETF. Nuestra señal exige un cruce nuevo y un cierre exterior.
- Lundström, [Umeå Economic Studies 861](https://www.usbe.umu.se/enheter/econ/ues/ues861/index.html), [copia institucional](https://umu.diva-portal.org/smash/get/diva2%3A732318/FULLTEXT02.pdf). La heterogeneidad del ORB por volatilidad en futuros de petróleo y S&P 500 motiva registrar la amplitud disponible al decidir.

Estas fuentes motivan la pregunta. Se excluyen sus horarios, parámetros y estimaciones. No acreditan una ventaja para US100 ni para MoneyWay.

## Población, cortes y controles

Las mismas [64 fechas](../nasdaq-integrated-development-v1.json) y [11 adicionales](../nasdaq-extended-development-h4-policy-replication-v1-protocol.json) de Development, cinco paquetes de V5Sessions, horas de salida idénticas por fecha. OANDA_Global-Demo-1 US100, UTC+3 nominal condicional, primera disponibilidad modelada al cierre. Sin fuentes nuevas, P1, Validation, HeldOut ni reserva independiente.

- A conserva V5 ventana auditada Session-B/SC-B1/P1T1/SL-A/TP-B. [Registro A](../nasdaq-integrated-v5-causal-lifecycle-v1.ndjson) SHA-256 LF `dd9f3acad5060aa3bb4de15481de8fa143db01df6bde56e20c279af62abbc595`.
- B queda archivado como control negativo de alta frecuencia, excluido de integración. [Registro B](../nasdaq-liquidity-sweep-rejection-baseline-v1/development.ndjson) SHA-256 LF `73f345c3b77c5d31d5d777186a6b170cf6128f7e947cb935c5329da0d1098188`. Sus decisiones, precios y resultados nunca entran en C.

## C · recorrido único por fecha

1. A las 08:00 Bogotá fijar los cuatro extremos H1 de Asia [17:00 anterior,02:00) y Londres [02:00,08:00). Verificar las 15 H1 y la historia continua M1 y M5 desde las 02:00. Durante [08:30,11:00) considerar solo evidencia cerrada visible en StrategyReplayContext.AsOfUtc. Último cierre M5 admisible 10:55. Mantener los identificadores, fecha operativa y huella de paquete.
2. Examinar M5 en orden. Exigir en esa misma vela un cruce M1 demostrado por NasdaqObservableLiquidityCrossingCandidate (NewCrossing o ReturnAndNewCrossing) y cierre M5 estrictamente exterior por el mismo lado. LH → BUY, LL → SELL. La última M1 puede demostrar cruce y cierre conjuntamente, sin inferir orden interno. Conservar el primer cruce compatible de la vela. Sin arrastre de cruces de otra M5, permanencias ni excesos previos. Un intento sin cierre exterior no reserva. Si ambos lados tienen cruce demostrado en la primera vela que califica, abstención por ambigüedad. El primer evento confirmado agota la búsqueda aunque falten SL o TP. Identidad por fecha, referencia, M1 y M5.
3. Al cierre fijar SL-A según [stop activo](../nasdaq-active-structural-stop-v1.md). Usar StrictConfirmedPivots 1/1, Classify, Latest y FirstAdverseClose desde las 02:00. Última relación confirmada superviviente, HL en BUY o LH en SELL. Excluir por cierre M5 estrictamente adverso desde la confirmación. Conservar mecha exacta, identidad y predecesor, exigir lado protector estricto y rechazar ambigüedad. Se reutiliza la selección estructural sin simular una realineación M1.
4. Usar una vez la [política D](../nasdaq-session-target-v1-protocol.md) de NasdaqSessionObjective como destino final al confirmar. Extremo favorable de sesión intacto más próximo, con vetos de consumo e identidad. Respaldo estructural por proximidad entre H1 de preparación y H4 cerradas del paquete. Borde de cuerpo de pivote 1/1, sin pivotes duales ni huecos de vigilancia M1 desde el origen. Empates compatibles conservan todos sus ID. Esta aplicación a TP es experimental. Sin reemplazo, buffers, ratios, retest obligatorio ni umbrales. Sin geometría estricta queda solo diagnóstico.
5. Una reserva con SL y TP al cierre. NasdaqResearchTradeSimulation, espera de un minuto completo, apertura de la M1 siguiente a señal + 1 minuto, conocida al cierre de esa M1. Contacto previo con SL o TP o apertura fuera del intervalo cancela. Sin nueva reserva. ResolveOutcome y excursiones hasta primer desenlace o corte de A. Conservar gaps y ambigüedad del simulador. Sin reentrada, BE ni liquidación inventada. Resultado incompleto o ambiguo N/D.
6. Registrar sin filtrar al confirmar. H4 de NasdaqIntegratedComparisonV3 con sonda en dirección C, última estructura M5, FVG GeometryOnly formado en la vela de confirmación, cuerpos contrarios M1 estrictamente después del minuto del cruce hasta confirmar, excesos previos, amplitudes de Londres y de la vela de ruptura en puntos como indicadores de variación observada. No utilizar volatilidad posterior ni constituir regímenes retrospectivos.

## Contraste

Unión documental por fecha de FirstRealignment en la línea de A, retorno no ambiguo en B y cierre de ruptura no ambiguo en C. Las etapas tienen semánticas diferentes. Medir por separado unión de fechas con apertura, coincidencias y exclusivas sin asignar capital, prioridad ni R combinado. Calcular por brazo frecuencia por 20 y meses observados, ganadoras, pérdidas, incompletos, R bruto conocido, media por resuelta, PF, drawdown de cierres conocidos, medias condicionales, límites MFE/MAE incluidos incompletos y sensibilidad sin la mejor ganadora. Reutilizar el cálculo del control B. Neto N/D sin costes acreditados.

Exigir evidencia favorable tanto en frecuencia como en expectativa, sensibilidad y riesgo para considerar una evaluación posterior. Ante evidencia insuficiente archivar C sin ajustes. El estudio es exploratorio en una población ya expuesta y no decide la promoción.
