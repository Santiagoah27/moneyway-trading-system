# Nasdaq Opening Range State & Subsequent Displacement V1

**Cerrar esta hipótesis por falta de estabilidad.** La diferencia de magnitud fue +0,684 pb después de la penalización. Cambió de signo en C4 y en las dos comprobaciones de concentración. El contraste direccional quedó descriptivo. No se justifica construir una estrategia ni seleccionar un lado por estos resultados.

28/12/2026 · Development expuesto · JForex Demo USATECH.IDX/USD · Base `1f1bcc13263ad8149e316c2ca7e28918e0210df5`. Hipótesis experimental de MoneyWay. El propietario aprobó D1–D5 y autorizó valorar un único secundario predefinido. [Mandato](../nasdaq-economic-feasibility-v1/README.md) · [Contrato previo](contract.md) · [Máscara por fecha](availability.tsv) · [48 desgloses](periods.tsv) · [Incertidumbre](uncertainty.tsv) · [Concentración](sensitivity.tsv) · [Huellas SHA-256](evidence.json).

## Medición y cobertura

A las 10:00 ET se clasificó la amplitud de la apertura de 09:30 a 10:00, normalizada por el primer Bid de apertura. El estado alto exige superar la amplitud relativa de la sesión de contado inmediatamente anterior. La referencia incluye la igualdad. Una apertura inválida no se sustituye. En Bogotá el estado se conoce a las 09:00 en EDT o a las 10:00 en EST, bajo disponibilidad al cierre del minuto.

Se midió la distancia absoluta entre el cierre Bid de 09:59 y el cierre Bid de 15:59 ET (12:59 en jornada breve), dividida por el primero y multiplicada por 10.000. Si el mercado sube y regresa al punto inicial, el desplazamiento es cero aunque el rango haya sido grande. No se usan excursiones ni se supone qué extremo se alcanzó primero.

| Ciclo dic–nov | Calendario | Cerradas | N/D | Alto | Referencia | Pares / calendario | Pares / abiertas |
|---|---:|---:|---:|---:|---:|---:|---:|
| C2 2018–19 | 260 | 10 | 3 | 114 | 133 | 247/260 · 95,00 % | 98,80 % |
| C3 2019–20 | 261 | 9 | 6 | 110 | 136 | 246/261 · 94,25 % | 97,62 % |
| C4 2020–21 | 261 | 9 | 0 | 119 | 133 | 252/261 · 96,55 % | 100,00 % |
| Total | 782 | 28 | 9 | 343 | 402 | 745/782 · 95,27 % | 98,81 % |

**Falla el 95 % formal por ciclo.** C3 necesitaba 248. La tasa sobre abiertas es descriptiva. De los nueve casos no evaluables, cuatro carecen de apertura completa y cinco de precedente válido. Se conservaron el 03/12/2018, el 25 y 28/01/2019 y el 9, 10, 12, 13, 16 y 17/03/2020. La falta de seis estados en un mes de estrés limita la extrapolación. Entre los 745 estados conocidos no faltó ningún cierre. Seis pares presentan huecos interiores posteriores que impiden acreditar trayectoria completa sin impedir medir los dos extremos.

## Magnitud y fricción

Medias en pb sobre el mismo Bid de las 10:00. D es desplazamiento absoluto. S es el máximo de los dos spreads de cierre Bid/Ask observados, expresado sobre esa base. Y = D − S conserva negativos. Δ compara alto menos referencia.

| Grupo | N | D | S | Y | Mediana Y |
|---|---:|---:|---:|---:|---:|
| Alto | 343 | 68,980 | 1,320 | 67,660 | 51,307 |
| Referencia | 402 | 68,312 | 1,336 | 66,976 | 46,356 |
| Δ de medias | | +0,667 | −0,016 | +0,684 | |

Se restó una penalización descriptiva por observación. Los extremos M1 no prueban sincronización de ticks, liquidez, precio ejecutable ni latencia. No se aplicaron costes de ejecución calibrados, sensibilidades adicionales ni tarifas de OANDA. Al tomar el valor absoluto se elimina la dirección de la pérdida o ganancia. **Y no constituye beneficio ni retorno neto.**

| Periodo | Y alto | Y referencia | Δ Y | Δ primer semestre | Δ segundo semestre |
|---|---:|---:|---:|---:|---:|
| C2 | 57,716 | 56,445 | +1,271 | −2,226 | +4,796 |
| C3 | 89,327 | 85,850 | +3,478 | −11,739 | +17,508 |
| C4 | 57,157 | 58,208 | −1,050 | −1,518 | −2,213 |

Δ Y fue positiva en 17 de 36 meses y 2 de 6 semestres. Las 738 jornadas ordinarias observables dieron +0,366 pb. Las siete breves dieron +45,650 pb sobre cuatro y tres observaciones. No se seleccionó ningún segmento. Las diferencias de grupos se calculan antes de redondear.

| Diagnóstico previo | Contribución al Δ original | Alto / referencia restantes | Δ Y recalculada |
|---|---:|---:|---:|
| Sin 28/02/2020 | +1,032 pb | 342 / 402 | −0,153 pb |
| Sin octubre de 2020 | +1,940 pb | 331 / 392 | −0,599 pb |

Cada retirada afecta solo al resumen. Los estados de las fechas posteriores permanecen intactos. El resultado agregado depende de unas pocas observaciones y la inversión en C4 ya basta para vetar su estabilidad.

## Incertidumbre y único contraste direccional

| Bloques | Límite inferior unilateral 95 % Δ Y | Superior unilateral 95 % Δ Y | Intervalo bilateral 95 % de diferencia de alzas |
|---|---:|---:|---:|
| 5 fechas | −7,420 pb | +8,168 pb | [−1,389, +12,539] pp |
| 10 fechas | −7,929 pb | +8,088 pb | [−1,042, +12,214] pp |

Dos límites unilaterales del primario, por separado. Método básico sobre 49.999 réplicas por longitud con las 782 filas, estados y máscaras fijos. Ninguna réplica indefinida. Los límites superiores positivos impiden concluir que se demostró ausencia de efecto. El dictamen `StabilityVeto` aplica la condición de estabilidad previamente exigida.

El secundario preguntaba si el mismo estado diferenciaba la probabilidad de terminar por encima del Bid de las 10:00. No hubo empates. El estado alto registró 199/343 alzas (58,02 %) y la referencia 211/402 (52,49 %), diferencia +5,530 puntos porcentuales. C2, C3 y C4 dieron +2,506, +2,299 y +11,720 pp. Los dos intervalos abarcan cero. Bajo la secuencia jerárquica del contrato, el veto primario bloquea inferencia secundaria (`DescriptiveOnly`). Ningún lado queda seleccionado. La diferencia de frecuencias tampoco informa del tamaño relativo de ganancias y pérdidas.

**Decisión de investigación.** Archivar este estado como criterio de selección para la hipótesis evaluada. Mantener los datos y la plataforma. No iniciar variantes, modelos predictivos ni simulación de operaciones. El calendario sigue siendo exploratorio, sin abrir poblaciones independientes ni cambiar la Demo o la elegibilidad anterior.

## Integridad y reproducción

- Contrato UTF-8 LF sellado antes de leer precios con `ab5fac1d9695786cfb11249da2faa87c0e2e11af1a35bb0053df6c7df25835c1`. [Evaluador](../../../tools/research/nasdaq_opening_range_state.py) aislado, comparaciones de precios racionales exactas, sin selección de parámetros. Se reutilizó la verificación de los 428 archivos, 61 pares y 3.154.680 barras y el calendario de Full Session.
- Dos pasadas separadas de 15,278 y 15,087 segundos verificaron los mismos cinco TSV normalizados a LF y `evidence.json` con SHA-256 `db206739dbed46814cb0884ab1d11defd74eebb25d2cb2e8e87f7f9f51f5704e`. El detalle derivado por fecha queda privado en `C:/MoneyWay/session/nq-opening-range-state-v1-1f1bcc13/private.tsv`. Las fechas públicas llevan clave de traza por estudio y día, reloj, máscara, estado y motivo. Sin publicación de precios.
- 275 comprobaciones de recursos por pasada. Mínimos observados conjuntos de 18,831 GiB libres, 3,977 GiB de RAM disponible y 9,636 GiB de margen de compromiso. Revisión del contrato y pruebas antes de medir, y revisión final dentro del presupuesto.
- [10 pruebas sintéticas nuevas](../../../tests/tools/test_nasdaq_opening_range_state.py) y 9 de Full Session. Reconciliación aritmética separada de las 782 filas, los 48 desgloses, los dos recortes y los hashes usando solo tablas derivadas. Desde la estación autorizada con NumPy 2.5.5 local y archivo sellado, cada invocación del evaluador verifica los resultados existentes sin sobrescribirlos.

```powershell
$env:OPENBLAS_NUM_THREADS='1'
$env:OMP_NUM_THREADS='1'
$env:MKL_NUM_THREADS='1'
python -B -m unittest discover -s tests/tools -p test_nasdaq_opening_range_state.py
python -B -m unittest discover -s tests/tools -p test_nasdaq_full_session.py
python -B tools/research/nasdaq_opening_range_state.py
```
