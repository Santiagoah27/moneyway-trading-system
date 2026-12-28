# EXP-NQ-INTERNAL-PIVOT-RECLAIM-V1 · Contrato previo a resultados

28/12/2026 · 1.0.0 · `candidate` experimental de MoneyWay · Development exclusivamente. Base `c067a9cd9f371ab4362653907f0509f9fd9b09de`. La decisión explícita del propietario «Nasdaq Internal Pivot Reclaim V1» autoriza esta comparación. La [pregunta LH/HL M1](../nasdaq-m1-internal-realignment-v1.md) sigue `unresolved` y queda fuera de la hipótesis. Sin atribución al mentor.

## Una diferencia respecto al control

Conservar [Structural Resumption](../nasdaq-structural-resumption-economic-v1/README.md), [Discovery V1 §§3–5](../nasdaq-strategic-discovery-v1/README.md) y [el alcance exploratorio](../nasdaq-interruption-aware-eligibility-v1/exploration.md). La única variación es la primera confirmación admisible del único intento M1 tras la confirmación del cuarto pivote M5. Sin cambios de TP, SL, contacto, vencimiento, cobertura, invalidez, presupuesto o gestión.

1. Tras comprobar continuidad y prioridad de contactos, congelar el rango con el primer cuerpo alineado. Un cierre alineado estrictamente más allá del rango conserva la identidad original incluso si también rompe el nivel interno.
2. Solo si sigue pendiente, consultar [Reclaim](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqEntryRisk.cs#L150) con el prefijo cerrado contiguo desde el ancla M5 y el mismo sentido, intento y ventana. Aplica [SwingOnly](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqPersistenceGeometry.cs#L97) sin cambios. Último máximo BUY o mínimo SELL estricto 1/1 con extremo dentro del tramo correctivo, confirmado antes del cierre evaluado. Si es dual, no buscar otro. Exigir ruptura estricta por cierre alineado. Sin referencia o ruptura válida, continuar el control. La igualdad con el extremo interno no lo rompe.
3. El primer cierre válido reserva una vez. Esperar un minuto, apertura anterior a 11:00 Bogotá y evidencia al cierre de esa M1. Se conservan las cancelaciones del control y el tratamiento de N/D, sin recuperar una reserva fallida ni anticipar la apertura. Reloj UTC−5, confirmación desde 08:30 inclusive, fin exclusivo 11:00, gestión hasta medianoche.

## Ejecución y decisión

Dos pasadas idénticas del único candidato con el cursor canónico y el simulador del control. Sin reejecutar el control. Contrastar las dos trazas privadas originales con SHA-256 `b8b1f835ae824e22b4f648f66457b7ce31dc18a03def100075acbec8fe0562f0`. Sellar antes del cálculo contrato, fuentes, ejecutables, guardas, calendario, máscara, entradas y salidas. Verificar trazas completas, igualdad sin señal interna y prefijo común hasta la primera divergencia. Detener ante discrepancia. Sin lecturas económicas parciales.

- USATECH.IDX/USD JForex. Bruto Bid, actividad bilateral. 782 fechas C2–C4 (738 principales y 44 en anexo), marzo de 2020 incluido. Sin precios publicados. Sin consultas externas, Validation, HeldOut ni ajustes.
- Comparar por fecha, sentido y cuatro referencias M5. Separar conservadas, adelantadas, retrasadas, nuevas, suprimidas, sustituciones de estructura e indeterminadas. Desglosar cambios de tiempo dentro de operaciones comunes. Un cierre conocido y una abstención demostrada pueden compararse por fecha. La abstención solo aporta cero al retorno por fecha. No asignar cero a resultados desconocidos ni calcular retorno alternativo de operaciones ausentes.
- Bootstrap original sobre calendario íntegro y mismas máscaras, 49.999 réplicas por longitud 5 y 10, PCG64 reiniciado en 20261203. Incluir diferencia emparejada por fecha conocida. Mantener criterios originales de cobertura, suficiencia, incertidumbre, costes y estabilidad. Sin calibración, base y estrés N/D. Sensibilidades aritméticas separadas de 0,05 y 0,10 R por cierre. Sin filtro de ratio.
- Sin mejora material reproducible, recomendar cierre. Si la expectativa sigue negativa, ningún avance. El requisito formal de cobertura del 95 % sigue incumplido. Sin promoción ni operativa.
