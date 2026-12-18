# Nasdaq · Resultado experimental integrado V1

`EXP-NQ-INTEGRATED-CAUSAL-TRADE-OUTCOME-V1` conecta la [geometría documental](nasdaq-integrated-causal-entry-structural-protection-v1.md) de 30fa258 con la [simulación existente](nasdaq-trade-outcome-simulation-v1.md). Hipótesis de MoneyWay bajo [ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md). El resultado es contrafactual. No acredita ejecución, rentabilidad ni correspondencia con la intención del mentor.

## Reproducción

En cada corte UTC, entregar a `NasdaqIntegratedTradeOutcome.Evaluate` todas las decisiones observadas hasta entonces para una sesión, instrumento y configuración, incluidas las rechazadas. Conservar la primera decisión al aparecer la geometría. La llamada es pura y no mantiene un registro entre invocaciones. Omitir decisiones tempranas cambiaría la reserva. Adjuntar el prefijo M1/M5 de la misma fuente con disponibilidad e identificador por vela. La traza anidada conserva cruce, sustituciones de ancla, confirmación, rama, realineación, objetivo de sesión, invalidaciones, geometría y bloqueos.

1. `NasdaqResearchTradeSimulation.SessionReservation` reserva la primera disponibilidad de geometría en [08:30, 11:30) Bogotá. Se agrupa por dirección y cierre UTC de realineación. Copias idénticas mantienen un intento. Evidencias incompatibles o eventos distintos empatados impiden simular. La [prohibición de reentrada](../strategies/nasdaq/strategy-specification.md) se conserva. Agotar la reserva incluso ante rechazo o incertidumbre es una hipótesis experimental.
2. `EXP-NQ-M1-DELAYED-OPEN-BRACKET-V1` 1.0.0 exige geometría observable al cierre T. No desplazar ni redondear decisiones tardías. La vela de espera debe estar disponible en T+1 min. Controlar objetivo de sesión y toma opuesta. `EvaluateLane` rechaza contactos previos con SL o TP y aperturas fuera del intervalo estricto. La apertura en T+1 debe preceder a las 11:30. Solo se informa una vez disponible la vela que cierra en T+2. La cotización ejecutable sigue ausente.
3. Se conserva el pivote activo M5 1/1 y el swing confirmado más cercano sin tocar. Se comprueban cobertura, vigencia del pivote, zona de origen IFVG y continuación en un nuevo cierre M5 hasta la apertura. Las distancias deben seguir siendo positivas al precio modelado. El objetivo de sesión es independiente del TP. Sin reselección posterior.
4. `ReadClosedMinutes` usa el cursor canónico. Desde la vela de entrada, `ResolveOutcome` procesa M1 cerradas y visibles hasta el corte del conjunto dentro del mismo día de Bogotá. No hay liquidación a las 11:30 ni a las 12:00. Una apertura adversa posterior usa su precio, una favorable más allá del TP se limita al TP. Con apertura interior y doble contacto se desconoce el orden. Huecos y fin sin salida quedan incompletos. Solo una salida resuelta tiene R bruto, variación direccional dividida por distancia de apertura a SL. Sin costes, gestión, contabilidad ni autorización.

## Evidencia

`NasdaqIntegratedCausalLifecycleTests` refleja la misma secuencia sintética en ambos sentidos. Señal 08:53, apertura 08:54 observable a las 08:55. Las variantes de las 08:56 modifican únicamente la evidencia posterior. El cociente documental es 1. El riesgo modelado es 14 puntos.

| Caso | Referencia | Apertura | SL | TP | Salida TP | Salida SL |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| BUY | 117 | 118 | 104 | 130 | +12/14 R | −1 R |
| SELL | 83 | 82 | 96 | 70 | +12/14 R | −1 R |

La espera invalidada, apertura ausente, doble contacto, hueco y posición sin salida carecen de R. También se cubren retrasos, duplicación, empate, intento posterior y apertura a las 11:30.

Los cinco casos Development de la etapa anterior se detienen antes de la geometría. La regresión `LondonHighFollowUp` del 17 de diciembre usa `MONEYWAY_BINDING_DEVELOPMENT_ROOT` con los recibos autorizados. Cruce London High 09:31–09:32, ocho sustituciones e IFVG bajista 10:40 invalidada a las 10:45 por el recibo 18585. Sin continuación compatible, realineación elegible, geometría, reserva ni resultado. V2/V3 conservan su abstención.

## Límites

Antes del estudio de 64 sesiones expuestas, fijar manifiesto y hashes, reloj y disponibilidad, cobertura H1, perfiles H4, vigencia, independencia de cruces, arbitraje SC/IFVG, continuación y M1, ventana, reserva, protección, apertura, horizonte, tratamiento de huecos y ambigüedad, denominadores y métricas. Publicar también todas las abstenciones. No elegir perfiles por resultado. Quedan pendientes autenticación temporal, definiciones estratégicas incluida invalidación SC, corrección versionada de ventana, cotizaciones ejecutables, evidencia independiente y aprobación humana. No se accede a la reserva independiente.
