# Fase I · Atribución previa a E, F y G

US100 de OANDA Global Markets Demo. Base a62718c39dd638d484ce4bdad6968c266d160e32.
Se verificaron su padre 77de25a534465952b42849e1ccb4da240635e2d7, el sello
temporal 492b001deec5bc5597dfa7251fc2c776f77bcfb77cb7ccd5130d0ac6a797b466,
la firma previa, sus seis destinos y el manifiesto de B/C/D.
Esta fase lee los registros liberados. No requiere abrir los históricos.
Reproducir con `python -B -m tools.research.audit_nasdaq_entry_mechanisms`.
[Por fecha](attribution.tsv) · [por mecanismo](mechanisms.tsv) ·
[pasos intermedios de Development](development-clocks.tsv).

## Matriz previa

Se contrasta sesión B con el mismo corte y los mismos paquetes. Las
coincidencias exigen reserva, claves, convergencia, señal, dirección,
realineación, apertura, precio, pivote, stop y disponibilidad de apertura.
Los impactos de altas y bajas miden contribución al total observado. En
esas fechas la diferencia de gestión emparejada permanece N/D.

| Cambio V4 → V5 TP-B a las 11:00 | Estado | Fechas | Δ frecuencia | Contribución R | Evidencia y límite |
|---|---|---:|---:|---:|---|
| Igual apertura, SL y TP | Descartado como causa | 23 | 0 | 0 en 21 resueltas | Dos censuradas sin R |
| Misma entrada y SL, objetivo local más lejano | Demostrada | 13 | 0 | −7,699485 | A1 reproduce V4 y aísla el cambio a B |
| Persistencia con protección posterior, también abre A | Demostrada como familia | 19 | +19 | −4,003519 | V4 sin geometría, A1 aporta −4,775938 |
| Persistencia más veto de A consumido durante la espera | Demostrada en conjunto | 2 | +2 | +3,102375 | No repartir entre dos causas necesarias |
| V4 con reserva idéntica y objetivo cercano consumido | Demostrada | 6 | +6 | +1,190235 | B seguía intacto |
| Pérdida del extremo de origen SC antes de abrir | Demostrada | 4 | −4 | −2,234694 | Se conserva reserva y clave. Tres SL y un TP de +5,234694 en V4 |
| Cambio de hora, precio o SL de aperturas compartidas | Descartada | 0 | 0 | 0 | Sin sustitución en las fechas comunes |
| Subtipo de persistencia P0, inicio anticipado P1 o igualdad T1 | Irresuelta por fecha P1 en el archivo anterior | — | N/D | N/D | Reproducir controles intermedios y conservar el primer slot |
| Coste del rango completo, origen histórico del SL y pérdida posterior de tesis | Hipótesis plausibles, causalidad económica irresuelta | — | N/D | N/D | Requieren prefijos, también en ganadoras |

Hay 36 entradas comunes, 27 altas reales y 4 bajas. El neto es +23.
Las 13 diferencias de TP explican −7,699485 R de −9,645088 R. Las altas
suman +0,289090 R. No cabe atribuir la pérdida total al aumento de frecuencia.
Con A1 persisten las cuatro bajas y las 19 altas. A las 11:30 hay 37 comunes
(24 idénticas y 13 con otro TP), 20 altas por persistencia compartidas
con A, 3 mixtas, 6 solo por objetivo y 4 bajas. Las altas suman −1,710910 R.
No hay soporte para declarar que cada entrada adicional es perjudicial.
Las bajas fueron 11 de abril y 25 de junio de 2024, 25 de abril y 28 de
octubre de 2025. Sin la ganadora de abril ni siquiera V4 conserva R positivo.

## Fundamento de las atribuciones

- [IntegratedV5](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqIntegratedV5.cs)
  delega la adquisición a V4. No cambian el contexto H4 sin veto obligatorio,
  la toma, el arbitraje SC/IFVG, la continuación opcional, el ancla M1,
  PullbackRangeReclaim ni el límite estratégico. La ventana se contrasta
  externamente. No se atribuye el deterioro a cambios inexistentes.
- [ProtectionTiming](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqProtectionTiming.cs)
  solo recupera la primera señal sin SL activo. Persiste el mismo disparador
  hasta la primera nueva realineación elegible con HL/LH vigente. Conserva
  bloqueos, consumo de objetivo, inversión, toma contraria y barrera de reserva.
  P1 admite un pullback iniciado antes de la protección. T1 admite su
  disponibilidad conjunta al cierre. Sigue prohibido rescatar un cierre anterior.
- [TargetLifecycle](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqTargetLifecycle.cs)
  reconstruye la geometría desde la señal y mantiene la reserva única aun si
  se rechaza la apertura diferida. A selecciona el M5 intacto más cercano,
  B prioriza extensión HH/LL y revierte a A en su ausencia. El TP de V4
  etiquetado B en la investigación anterior corresponde aquí a A1.
  [ScOrigin.PairedSlot](../../../src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqScOrigin.cs)
  explica el veto Invalidated en una reserva SC idéntica. IFVG ya tenía
  seguimiento propio. No hay reentrada por veto o cierre.
- La matriz congelada de [V5](../nasdaq-integrated-v5-causal-lifecycle-v1-manifest.md)
  y las pruebas IntegratedV5Development, ProfitProtectionDevelopment y
  NasdaqExposedBenchmarkTests documentan identidad de señales, control y
  divergencias. En Development, el 11 de agosto basta persistencia, el
  22 de julio y el 25 de agosto P1 adelanta la apertura de A en 11 y
  19 minutos. El 7 de octubre T1 adelanta 2 minutos. El 4 de septiembre
  el control sin veto SC abre a las 10:59 y B1 lo bloquea. Esos cambios
  no prueban por sí mismos un efecto similar en las 583 fechas.
- La gestión anterior deja D+B1 en −3,180776 y D+B2 en −3,334308 R.
  Sus diferencias frente a TP-B son +5,117066 y +4,963533 en los pares
  resueltos. Las 24 pérdidas comunes a ambos TP siguen en −1 R.
  No atribuir a la gestión las ocho divergencias de elegibilidad.

## Veredicto anterior a la implementación

Priorizar G1 sobre las posiciones ya reservadas, sin trasladar un veto de
entrada de manera automática. F necesita distinguir pertenencia y vigencia
de precedencia. Contrastar una protección disponible en el disparador solo
como sensibilidad identificada. E1 requiere conocer si había una estructura
correctiva confirmada antes del primer reclaim, fuera del tramo ya estudiado.
E2 carece de contrato de ejecución y G2 de una definición suficiente para
reemplazar la tesis. Mantener ambos como diagnósticos. No promover V6.
