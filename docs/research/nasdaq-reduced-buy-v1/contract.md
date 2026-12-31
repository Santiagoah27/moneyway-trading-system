# Contrato de inferencia fija y evidencia · 1.0.0

La autorización de Santiago del 30 de diciembre de 2026 cubre la etapa A de la
[propuesta](../nasdaq-economic-information-sufficiency-v1.md) en
`87930a51a843a7b25de4bb4df7f2ab6b9ceeeaaa`. Estado `candidate` de MoneyWay,
`CoverageBlocked`. [ADR 0034](../../decisions/0034-adopt-economic-decision-system-mandate.md).
La implementación hereda el [soporte de Ridge](../nasdaq-conditional-expectation-v1/contract.md),
el [corte anual](../nasdaq-ridge-annual-v2/contract.md) y la
[proyección BUY Only](../nasdaq-buy-participation-v1/contract.md).

## Identidad

`EXP-NQ-REDUCED-BUY-ONLY-202512-V1`. Solo el último ajuste publicado, sobre
2.909 etiquetas previas al 01/12/2025 ET, de 3.017 abiertas. Objetivo histórico
bruto `10000 × (M final − M entrada) / M entrada`, Ridge λ = 1, intercepto sin
penalizar. Se reutilizan los valores de `reduced_*`, `center_*`, `scale_*`,
`intercept` y `spreadExit` del [ciclo 2025](../nasdaq-ridge-annual-v2/models.tsv).
El [modelo](model.json) conserva las cadenas decimales exactas. Ninguna interfaz
de entrenamiento, actualización anual ni selección de modelo está disponible
en la [inferencia fija](../../../tools/research/reduced_buy_v1/inference.py).

## Marcas mínimas y reloj

JForex `USATECH.IDX/USD`, M1 por apertura UTC en milisegundos, lado BID y ASK
del mismo minuto. M es el promedio de los lados del mismo extremo. O es la
apertura de 09:30, C el cierre de la última M1 regular y T el cierre de la M1
de 09:59. Las horas son de Nueva York. En el periodo cubierto la apertura es
13:30 UTC desde el segundo domingo de marzo hasta antes del primer domingo de
noviembre, 14:30 UTC el resto. El calendario suministrado debe explicitar cada
día hábil civil, con 0, 210 o 390 minutos de contado. Un día sin información
impide deducir los ordinales. Solo se saltan cierres acreditados y fines de semana.

| Dependencia | Pares M1 | Uso |
|---|---:|---|
| O de t−5 y C de t−2 | 2 | Contexto de cuatro sesiones |
| O de t−1 y cierres horarios desde 10:00 hasta C inclusive | 8 o 5 | Contexto y cierre previo |
| 09:30–09:59 de t, completas | 30 | Apertura, trayectoria y spread T |
| 10:01 y 15:59 o 12:59 de t | 2 adicionales | Solo medición posterior |

La sesión **anterior** determina si hacen falta 40 o 37 pares a la decisión.
La sesión **actual** determina el cierre de las 16:00 o las 13:00. Mantener los
cinco ordinales aunque alguno tenga datos ausentes, incluso entre archivos.
Conservar la máscara de suspensiones de contado y las incidencias del proveedor.
Sin precios imputados. No se exige el resto del camino intradía.

## Cálculo y decisión

Definir `R(a,b) = 10000 ln(b/a)` y RV como raíz de la suma de cuadrados de R
entre marcas sucesivas, sin anualizar. Todas las columnas deben estar presentes.

| Columna | Cálculo | Función |
|---|---|---|
| previous | R(O de t−1, C de t−1) | Admisión |
| fourPrior | R(O de t−5, C de t−2) | Admisión |
| previousRV | RV de O y cierres horarios de t−1 hasta C | Admisión |
| gap | R(C de t−1, O) | Puntuación |
| opening | R(O, T) | Puntuación |
| openingRV | RV desde O por los 30 cierres M1 de apertura | Puntuación |
| spreadT | 10000 × (Ask T − Bid T) / M T | Coste |

Referencia CPython 3.13.7 x64, binary64, exportación de nueve decimales.
`R` puntual usa el logaritmo del cociente. Para RV se restan logaritmos,
se multiplica por 10000 y se acumulan los cuadrados con `math.fsum`.
Por columna puntuada en el orden de la tabla, `z = (x − media) / escala`
poblacional congelada. Sean a, b y c los productos de z por sus pendientes.

- Pronóstico bruto en pb = `2.157575713 + ((a + b) + c)`.
- Coste previsto en pb = `(spreadT + 1.717674129) / 2`.
- `BUY` solo con pronóstico estrictamente mayor que coste previsto + 2 pb.
  Igualdad, valores inferiores y antiguos SELL válidos dan `ABSTAIN`.
  Sin redondeos intermedios, tolerancia ni banda adicional en la decisión.
  Se prueban también los dos flotantes contiguos al límite.

La referencia fija para el futuro es esta precisión publicada. Los residuos
históricos por redondeo solo se usan para verificar la exportación. Por fila,
para e = 0,5 × 10⁻⁹, se limita el error de puntuación a
`2e + Σ(e|z| + (|β|+e)e(1+|z|)/(escala−e)) + 10⁻¹¹` pb. El coste admite
hasta 1,001 × 10⁻⁹ pb. Exigir además una suma de residuos menor que la distancia
publicada al umbral y clasificación idéntica en todas las filas. No se atribuye
identidad binaria con parámetros internos sin redondear.

## Protocolo sintético y diagnóstico

[proof.py](../../../tools/research/reduced_buy_v1/proof.py) acepta un reloj
inyectado y objetos locales. Cada prueba se identifica como `SyntheticOnly`.
Primero verificar la huella externa de la versión. Después reservar en exclusiva
la carpeta de candidato y fecha. Un intento interrumpido queda bloqueado.

1. Admitir solo las parejas requeridas. Verificar instrumento, periodo, minuto,
   lados, OHLC finitos positivos y coherentes, Bid ≤ Ask por campo, actividad
   positiva en ambos lados y ausencia de suspensión. Volumen nulo es indeterminado.
   No se infiere corrupción ni cierre. La simulación conserva las ventanas técnicas
   del monitor fechado para el contexto recibido entre las 09:00 inclusive y 09:30
   exclusiva, y para cada M1 de la sesión desde su cierre hasta antes del siguiente.
   Ninguna recepción puede ser posterior al instante simulado de lectura.
2. A las 10:00, tras completar la apertura, escribir `prediction.json` con identidad,
   calendario utilizado, horas, huellas de los OHLCV por lado, recepción, variables,
   z, pronóstico, coste y decisión provisional o incidencia. `receipt.json` enlaza
   sus bytes. Ambos se crean sin sobrescribir, se sincronizan y se releen.
3. `status.json` registra la verificación del recibo. Solo `Accepted` y reloj
   no decreciente con verificación estrictamente anterior a 10:01 admiten decisión.
   Un borrador tardío queda sin valor de predicción. El SHA-256 del estado es la
   referencia para el verificador. `replay` exige el mismo paquete, prefijo externo
   y sellos. Nunca escribe, completa lagunas ni sustituye una decisión.
4. `settle_fixture` comprueba exclusivamente aritmética sintética y enlaza el sello.
   Lee los extremos aparte y conserva el control incluso al abstenerse. Las marcas
   posteriores no se pasan a la puntuación. Ver [contrato pendiente](prospective.md).

| Estado o incidente | Tratamiento |
|---|---|
| SessionClosed | Fuera del denominador de abiertas, con constancia |
| CalendarUnavailable, ContextIncomplete, OpeningIncomplete | N/D, conservar dependencia fallida |
| IncompletePair, InvalidBarIdentity, InvalidBidAsk, SuspendedMinute, ActivityIndeterminate | N/D sobre una entrada requerida, sin sustitución |
| TemporalIncident, LateReceipt, OutsideWindow, LateSeal | N/D, conservar hora e incidencia |
| Waiting | Aún falta un extremo dentro de plazo |
| EntryUnknown, Censored | Falta entrada o cierre respectivamente. Compra N/D, control N/D |
| ABSTAIN acreditada | Política cero. Comparador N/D si falta algún extremo |
| DuplicateAttempt, fallo de integridad o escritura incompleta | Detener, preservar evidencia, sin reintento ni resultado inferido |

Para diagnosticar, cotejar primero la versión del repositorio y el manifiesto,
luego la cadena estado → recibo → predicción, calendario, marcas y recepción,
y finalmente los cálculos. Ante discrepancia aislar el intento y pedir revisión.
Una huella local acredita correspondencia de bytes. La anterioridad real y
la custodia independiente siguen pendientes.
