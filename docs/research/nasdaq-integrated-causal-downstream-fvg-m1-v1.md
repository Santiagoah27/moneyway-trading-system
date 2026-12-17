# Nasdaq · Continuación FVG y realineación M1 causal V1

`EXP-NQ-INTEGRATED-CAUSAL-DOWNSTREAM-FVG-M1-V1` extiende [el ciclo experimental](nasdaq-integrated-causal-experimental-lifecycle-v1.md) de de95f31. Hipótesis MoneyWay sujeta a revisión humana. La autorización estratégica, la entrada y la admisión canónica son falsas en todos los informes.

## Contrato

NasdaqIntegratedDownstream.Run recibe la traza hasta el primer cierre confirmado, su categoría, los prefijos desde ese mismo recibo inclusive y el límite UTC. La traza conserva la configuración, identidad, cruce, anclas, objetivo, contexto H4 y bloqueos originales. Se reutilizan los grupos del arbitraje. Varias afirmaciones del mismo evento y referencia comparten rama. Distintas referencias o zonas conservan ramas diagnósticas independientes. Solo una rama ya resuelta por el ciclo puede aportar FirstDocumentaryReadyUtc.

Cada corte registra procedencia, evidencia nueva, disponibilidad y diagnósticos. Las velas visibles requieren cierre y disponibilidad anteriores o iguales al corte. Se verifica continuidad de M1 y M5 desde la confirmación e inmutabilidad de la evidencia observada. La ventana experimental termina a las 11:30 exclusivas de Bogotá. El primer corte documental se expresa en tiempo de recepción. Los tiempos de vela se conservan para el orden de mercado. La autenticación temporal sigue pendiente.

- Se usa EvaluateM5FvgCandidateUseCase con MiddleCloseConfirmation y el criterio compartido de M5ContextualSequence, FormationSequenceAfterConfirmation. C1 debe empezar al cierre de la confirmación o después. La dirección debe coincidir y se excluye el origen invertido. Se conserva el primer FVG compatible. Una inversión posterior de la continuación se informa como ContinuationInverted y se retiene la progresión para revisión.
- En IFVG se sigue el ciclo de la zona original. En SC se conserva la referencia congelada con ScInvalidationUndefined. El objetivo se hereda y el contacto incluye igualdad. También se comprueba la penetración estricta del lado opuesto. Una cancelación simultánea con la primera realineación conserva MaterialEventsAtSameCut.
- La evaluación solicitada es FvgAnchored. EvaluateM1RealignmentCandidateUseCase.Scan empieza al cierre del FVG y usa PullbackRangeReclaim. El cuerpo contrario inicia el retroceso y el cierre alineado debe superar estrictamente el rango en la dirección correspondiente. El perfil opcional anclado al disparador pertenece a otra comparación. La preparación documental experimental carece de autoridad operativa.

## London High del 17 de diciembre de 2026

Cruce 09:31–09:32 de 26785.6 en 18512. Ancla 09:30–09:35 y ocho sustituciones hasta 10:10–10:15, máximo 27117.9. Objetivo London Low 26527.3. La IFVG bajista de origen 27049.6–27069.7 se confirma a 27040.7 y se recibe a las 10:40:07.881610 en 18580. SingleBranch.

El cierre M5 de 10:45 supera 27069.7 e invalida la inversión. El primer patrón completo de tres velas M5 posteriores solo podía cerrarse desde las 10:55. Las observaciones siguientes documentan el estado terminal. Ningún corte establece continuación compatible, retroceso M1 elegible, realineación o contacto con el objetivo. No hay corte de preparación documental posterior. H4/Preparation/DirectionIndeterminate sigue siendo el primer bloqueo estratégico. Persisten la indeterminación de ventana y episodio, validación humana H4, independencia de cruces repetidos, validez del candidato, autenticación temporal y cierre H1 condicional.

Los FVG de 10:55, 11:15 y 11:20 son alcistas y reciben DirectionMismatch en 18595, 18615 y 18620. La rama SELL ya estaba invalidada desde 18585. El mínimo M1 posterior a la confirmación fue 27021.4.

### Cortes originales posteriores a 18580

Hora de recepción en Bogotá. Precios a un decimal. Los mínimos M1 permiten auditar el contacto con el objetivo. El recibo 18630 de las 11:30:06.290882 verifica el límite y queda excluido.

| Recibo | Disponible | Cierre M1 | Mínimo M1 | Cierre M5 | Estado |
| ---: | --- | ---: | ---: | ---: | --- |
| 18581 | 10:41:06.581393 | 27036.5 | 27021.4 | — | Espera FVG |
| 18582 | 10:42:08.460542 | 27064.7 | 27031.5 | — | Espera FVG |
| 18583 | 10:43:07.490227 | 27054.0 | 27041.6 | — | Espera FVG |
| 18584 | 10:44:07.023377 | 27054.7 | 27042.1 | — | Espera FVG |
| 18585 | 10:45:08.582718 | 27075.0 | 27050.0 | 27075.0 | Invalidación IFVG |
| 18586 | 10:46:07.319804 | 27070.0 | 27064.0 | — | Invalidada |
| 18587 | 10:47:09.275060 | 27079.1 | 27065.1 | — | Invalidada |
| 18588 | 10:48:08.165670 | 27081.7 | 27074.5 | — | Invalidada |
| 18589 | 10:49:06.851466 | 27091.2 | 27079.9 | — | Invalidada |
| 18590 | 10:50:09.170239 | 27113.0 | 27091.9 | 27113.0 | Invalidada |
| 18591 | 10:51:07.681584 | 27097.9 | 27097.9 | — | Invalidada |
| 18592 | 10:52:06.261616 | 27094.7 | 27088.4 | — | Invalidada |
| 18593 | 10:53:07.757081 | 27090.1 | 27082.0 | — | Invalidada |
| 18594 | 10:54:08.681792 | 27094.2 | 27081.0 | — | Invalidada |
| 18595 | 10:55:06.596292 | 27096.2 | 27083.5 | 27096.2 | Invalidada |
| 18596 | 10:56:08.030763 | 27086.4 | 27080.5 | — | Invalidada |
| 18597 | 10:57:07.804448 | 27081.0 | 27073.0 | — | Invalidada |
| 18598 | 10:58:06.482806 | 27073.7 | 27067.0 | — | Invalidada |
| 18599 | 10:59:08.662349 | 27080.7 | 27066.9 | — | Invalidada |
| 18600 | 11:00:07.369742 | 27079.4 | 27069.7 | 27079.4 | Invalidada |
| 18601 | 11:01:08.168887 | 27084.7 | 27066.9 | — | Invalidada |
| 18602 | 11:02:06.925398 | 27095.1 | 27083.2 | — | Invalidada |
| 18603 | 11:03:08.463025 | 27073.2 | 27069.5 | — | Invalidada |
| 18604 | 11:04:06.931995 | 27084.2 | 27073.7 | — | Invalidada |
| 18605 | 11:05:08.056480 | 27101.5 | 27080.0 | 27101.5 | Invalidada |
| 18606 | 11:06:07.035693 | 27107.5 | 27099.0 | — | Invalidada |
| 18607 | 11:07:09.183423 | 27101.0 | 27091.5 | — | Invalidada |
| 18608 | 11:08:07.315274 | 27109.5 | 27098.1 | — | Invalidada |
| 18609 | 11:09:09.113375 | 27105.6 | 27099.2 | — | Invalidada |
| 18610 | 11:10:07.822282 | 27125.5 | 27104.0 | 27125.5 | Invalidada |
| 18611 | 11:11:06.637906 | 27119.7 | 27109.0 | — | Invalidada |
| 18612 | 11:12:08.419603 | 27123.5 | 27118.2 | — | Invalidada |
| 18613 | 11:13:09.184645 | 27150.2 | 27118.5 | — | Invalidada |
| 18614 | 11:14:07.633670 | 27154.1 | 27142.9 | — | Invalidada |
| 18615 | 11:15:09.245823 | 27164.2 | 27147.6 | 27164.2 | Invalidada |
| 18616 | 11:16:06.886570 | 27174.4 | 27158.1 | — | Invalidada |
| 18617 | 11:17:07.742735 | 27169.0 | 27161.1 | — | Invalidada |
| 18618 | 11:18:06.178940 | 27152.4 | 27151.2 | — | Invalidada |
| 18619 | 11:19:07.426564 | 27158.4 | 27143.7 | — | Invalidada |
| 18620 | 11:20:08.669201 | 27162.0 | 27157.2 | 27162.0 | Invalidada |
| 18621 | 11:21:07.306071 | 27165.7 | 27157.7 | — | Invalidada |
| 18622 | 11:22:06.607889 | 27185.9 | 27162.6 | — | Invalidada |
| 18623 | 11:23:07.174934 | 27196.2 | 27182.6 | — | Invalidada |
| 18624 | 11:24:06.663112 | 27195.5 | 27193.2 | — | Invalidada |
| 18625 | 11:25:09.057698 | 27181.0 | 27181.0 | 27181.0 | Invalidada |
| 18626 | 11:26:08.012201 | 27197.5 | 27177.4 | — | Invalidada |
| 18627 | 11:27:06.741406 | 27203.4 | 27194.0 | — | Invalidada |
| 18628 | 11:28:08.818588 | 27201.1 | 27196.7 | — | Invalidada |
| 18629 | 11:29:07.226085 | 27200.0 | 27189.7 | — | Invalidada |

### Reproducción

NasdaqConditionalH1CoverageTests.LondonHighFollowUp utiliza MONEYWAY_BINDING_DEVELOPMENT_ROOT y fija los hashes de las publicaciones, verifica manifiestos, diario por prefijo, registros y sondas. V2/V3 conservan UnresolvedTakeTriggerOrder. NasdaqIntegratedCausalLifecycleTests cubre además una secuencia sintética completa, referencias simultáneas, orden, contacto, evidencia tardía, huecos y límite temporal. No se modelan posiciones ni resultados económicos.
