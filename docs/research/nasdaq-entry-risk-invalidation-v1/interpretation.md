# Lectura de evidencia y convenciones económicas

**Autoridad y estado**. El propietario autoriza investigación experimental
sobre el protocolo de esta carpeta. Las variantes implementadas son
`candidate` de MoneyWay. La semántica operativa de retest, precedencia
entre pivotes y cierre por invalidación sigue `unresolved`. Su promoción
requiere `human_validation_required`. El horizonte de datos está limitado
por el inventario y la primera discontinuidad. Las dos ventanas comparten
historia y nunca se suman como observaciones independientes.

## Qué puede observarse

Una vela M1 o M5 describe el intervalo terminado. Su hora nominal de
disponibilidad es el cierre. Ni el instante original de recepción ni la
latencia de ejecución están autenticados. Las series proyectadas +3 no
acreditan el reloj histórico. Se distinguen señal, elegibilidad, apertura
indicativa y disponibilidad documental. Las salidas G esperan una M1
completa después de perder la referencia. Solo se usa el open siguiente
si aún hay exposición y el precio sigue estrictamente dentro del bracket.
Ese precio se conoce en el registro al cierre de esa M1. Ante hueco al
abrir manda la protección ya vigente o el objetivo. El resultado ante
contactos incompatibles durante una M1 anterior queda censurado.

Para una compra la apertura ejecutable usa ask y el cierre bid. En una
venta se invierten los lados. [OANDA explica la diferencia entre precio
mostrado y ejecutable](https://help.oanda.com/bvi/en/faqs/trade-nonexecution-reasons.htm).
Su [documentación sobre spreads y saltos](https://help.oanda.com/bvi/en/faqs/market-conditions-spreads-impact.htm)
muestra por qué un OHLC nominal no basta para probar la activación ni el
precio de un fill. Costes conjuntos, deslizamiento y R neto quedan N/D.

El modelo de [Foucault (1999)](https://doi.org/10.1016/S1386-4181(98)00012-3)
estudia el intercambio entre mejora de precio, selección adversa y riesgo
de no ejecución de órdenes límite. Se consultó el [artículo](https://www.edegan.com/pdfs/Foucault%20%281999%29%20-%20Order%20Flow%20Composition%20and%20Trading%20Costs%20in%20a%20Dynamic%20Limit%20Order%20Market.pdf).
E2 contabiliza también los TP directos y las colisiones de orden
desconocido. No existe cola de órdenes observada.
[Kaminski y Lo (2014)](https://doi.org/10.1016/j.finmar.2013.07.001)
analizan el efecto de modificar exposición sobre retorno y volatilidad
([resumen de los autores](https://econpapers.repec.org/article/eeefinmar/v_3a18_3ay_3a2014_3ai_3ac_3ap_3a234-254.htm)).
Su ámbito es diferente. Aquí se comparan riesgo, puntos, pérdidas,
ganadoras sacrificadas y drawdown dentro de las mismas reservas. Ninguna
referencia externa define las reglas del mentor.

## Tablas de cada población

- `ablation` conserva las reservas, horas, claves, motivos y R por día.
  `steps` agrupa pasos de persistencia, pullback temprano, igualdad de cierre,
  veto de origen y objetivo. La rama sin veto se compara en paralelo.
  El primer salto V4 a persistencia también incluye el veto SC.
  Los deltas con distinta geometría comparan políticas completas.
- `candidates` contiene una fila por candidato y ventana, incluidos los
  bloqueados. La hora de toma corresponde a la disponibilidad del cruce.
  El ancla registra la apertura de la M5 decisiva. En E1 se usa la primera
  ruptura estricta del pivote 1/1 disponible en ese intento, antes del
  reclaim completo y dentro del prefijo de la ruta. Un precio indicativo
  solo se compara dentro del mismo intento. La selección del objetivo
  local y el SL se recalculan al cierre observado. La ventana de espera
  y el open indicativo pueden consumir el objetivo. Una marca E1 por sí
  sola nunca demuestra la superación del resto de vetos de la rama.
- `positions` detalla cada apertura TP-B, distancia firmada desde los
  cierres de toma y trigger, máxima excursión antes de abrir en puntos
  desde el trigger, retorno al borde, invalidaciones y disponibilidad.
  En E2 se informa del primer contacto. El retorno durante la vela de
  salida se clasifica por separado cuando no se conoce el orden.
  G2 cubre la pérdida de nuevas protecciones confirmadas en posición,
  sin identificarla con una inversión completa de escenario.
- `stops` conserva cada HL/LH confirmado al realinear, antecedente, vigencia
  hasta la apertura, candidato seleccionado y criterio de independencia.
  F2 mantiene el TP. El volumen teórico se multiplica por riesgo de control
  dividido por riesgo alternativo. R usa el denominador de cada posición
  fijado al abrir. Los puntos se expresan por unidad de instrumento.
- `exits` contiene aperturas y resultados. A1 y A2 son V5 TP-A y TP-B.
  En D el fill mostrado pertenece a la última fracción, los puntos y R
  incluyen ambas. El beneficio parcial acreditado se conserva aparte si
  falta el resultado de la posición. MFE y MAE firmadas son observaciones
  conservadoras en R sobre el recorrido de precio hasta la salida final.
  En su última M1 solo se usan apertura y fill documentado. Una fracción
  ya cerrada no vuelve a ganar ni perder. Las excursiones no son PnL de cartera.
- `pairs` y `paired` exigen identidad de entrada y objetivo. Los cambios
  de R y puntos solo usan pares resueltos. `lossReduced` retiene una pérdida
  menor. `lossAvoided` indica resultado no negativo. `fullLossSaved` cuenta
  mejoras desde una pérdida de al menos 1 R hasta una pérdida inferior o
  mejor. Esas categorías se solapan. `winLost` pierde el signo positivo
  y `sacrificed` mide toda la caída de R en ganadoras deterioradas.
- `metrics` conserva todas las fechas elegibles para frecuencia y todos
  los candidatos como segundo denominador. `knownRPerEligible` normaliza
  la suma conocida por fechas elegibles sin imputar resultados faltantes.
  `perSessionR` excluye las fechas con operación irresuelta. La expectativa
  usa solo cierres. PF es suma de ganancias dividida por valor absoluto
  de las pérdidas. El drawdown acumula solo resultados conocidos desde
  cero. Una censura rompe la racha. La sensibilidad excluye una vez el
  mejor resultado. Con suma positiva, el margen teórico constante de coste
  por operación resuelta en R es la media bruta. En puntos equivale a la
  suma de R dividida por la suma de los recíprocos de las distancias de
  riesgo. No hay presupuesto positivo de costes cuando la suma no es positiva.

Todas las fechas operativas usan Bogotá. Las marcas ISO llevan su desfase
explícito. Las tablas muestran ocho decimales salvo la atribución previa,
que muestra nueve. Los originales sellados usan los decimales de cada motor.
`ND` representa datos ausentes, censura o magnitud no aplicable.
