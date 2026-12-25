# US100 · Gestión de objetivos y protección estructural V1

Investigación experimental MoneyWay sobre la base
`77de25a534465952b42849e1ccb4da240635e2d7`. Estado `candidate`,
`human_validation_required`. Sin señales, admisión canónica, ejecución ni
promoción. La pregunta final del encargo queda truncada tras «una futura».
Se trata como aptitud para una posible investigación o integración ulterior.

**Resultado principal.** En 583 fechas condicionales, B1 evita 7 de 7
conversiones a pérdida y conserva 4 de 5 extensiones. B2 evita 3 de 7 y
conserva 5 de 5. La combinación D+B2 cierra en −3,3343 R hasta las 11:00
y −4,6979 R hasta las 11:30. Ninguna gestión de V5 supera a TP-A en las
entradas comunes resueltas. [Resultados y atribución](#resultado-de-la-gestión-en-p1).

## Diseño y autoridad

[Protocolo previo](protocol.md) SHA-256
`e80a56a1b3fc7f5e1008a61fbd2e1484b09eb83ac4dc276fbb572d452d186c94`.
[Manifiesto](manifest.json) SHA-256
`7938cde42bf67712f5113f554503e6c4873376314302b6904efe4ab7b87f2f2d`.
Vincula el protocolo, la lista de fechas, las seis filas diarias de R2,
las dos ventanas, los controles Development y los sellos de origen.
La [resolución del reloj](../nasdaq-historical-clock-resolution-v1/README.md)
rige la población expuesta P1. Las 583 fechas muestran equivalencia
condicional bajo las representaciones comparadas. El reloj real del
proveedor sigue sin autenticar. Las dos ventanas se solapan. Ninguna
de las dos constituye evidencia independiente. La selección y los casos
problemáticos eran conocidos antes del diseño.

Las reglas de gestión propuestas no tienen autoridad de mentor. El replay
conserva el objetivo de sesión B, SC B1, temporización P1T1 y SL-A de V5.
Se reconstituye la apertura con el motor original. Se contrasta la igualdad
de reserva, claves, hora, identidad, dirección, precio, stop y pivote.
El rechazo de A durante la espera deja B individual si R2 demuestra la
divergencia. El cupo de B nunca vuelve a estar libre para una nueva
entrada. Así, repetir la gestión sobre la reserva fija equivale a continuar
ese lifecycle sin realimentar las salidas a la entrada. No se simula un
motor que pueda buscar otra entrada después de cerrar.

## Controles reproducidos y alternativa parcial sin BE

Las [trayectorias publicadas](archive-paths.tsv) y las [parejas](archive-pairs.tsv)
proceden de dos registros idénticos de R2 por fecha, con verificación
del hash del contenido y la identidad del registro de autorización.
La [tabla anual](archive-metrics.tsv) y la [atribución por entrada común](archive-paired.tsv)
permiten comprobar la parte que solo requiere los resultados publicados.
La realización fija D se deduce algebraicamente de A y B. Los ocho o nueve
casos exclusivos de B permanecen íntegros en D. Los dos pares sin cierre
en cada ventana conservan R indeterminado.

| Corte Bogotá | Brazo | Posiciones | G/P/BE | Incompletas | R bruto | R por cierre | PF | DD en R | Sin mejor R |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 11:00 | V4 | 40 | 22/16/0 | 2 | +1,3472 | +0,0355 | 1,084 | 8,212 | −3,8874 |
| 11:00 | A1 | 55 | 29/24/0 | 2 | −5,6634 | −0,1069 | 0,764 | 11,604 | −7,5659 |
| 11:00 | A2 | 63 | 28/33/0 | 2 | −8,2978 | −0,1360 | 0,749 | 14,044 | −11,9908 |
| 11:00 | D25 | 63 | 28/33/0 | 2 | −6,5661 | −0,1076 | 0,781 | 12,289 | −9,6279 |
| 11:00 | D50 | 63 | 30/31/0 | 2 | −4,8343 | −0,0793 | 0,824 | 10,686 | −7,2650 |
| 11:00 | D75 | 63 | 33/28/0 | 2 | −3,1025 | −0,0509 | 0,882 | 9,376 | −5,0967 |
| 11:30 | V4 | 41 | 23/16/0 | 2 | +1,9836 | +0,0509 | 1,124 | 7,576 | −3,2511 |
| 11:30 | A1 | 57 | 30/25/0 | 2 | −6,0270 | −0,1096 | 0,759 | 11,968 | −7,9296 |
| 11:30 | A2 | 66 | 29/35/0 | 2 | −9,6615 | −0,1510 | 0,724 | 15,256 | −13,3544 |
| 11:30 | D25 | 66 | 29/35/0 | 2 | −7,9297 | −0,1239 | 0,752 | 13,502 | −10,9915 |
| 11:30 | D50 | 66 | 31/33/0 | 2 | −6,1979 | −0,0968 | 0,789 | 11,899 | −8,6287 |
| 11:30 | D75 | 66 | 34/30/0 | 2 | −4,4662 | −0,0698 | 0,842 | 10,588 | −6,4603 |

En 53 entradas idénticas resueltas hasta las 11:00, 17 ganan igual,
5 extensiones aportan +5,375246 R, 7 conversiones pierden 12,302312 R
frente a A y 24 pierden en ambos. Diferencia emparejada −6,927066 R.
B acumula −12,590451 R en el grupo común y +4,292610 R en las ocho
entradas exclusivas. Hasta las 11:30 hay 55 pares resueltos, con
18 ganadoras iguales, las mismas 5 extensiones y 7 conversiones,
25 pérdidas comunes y 9 entradas exclusivas de B. No se asigna un
contrafactual de A a las divergencias.

Si el volumen inicial es Q, el precio de entrada E, el SL inicial S y la
dirección s igual a +1 o −1, el riesgo en puntos por volumen es Q |E−S|.
Con salidas X e Y, el resultado es
`[fQ s(X−E) + (1−f)Q s(Y−E)] / [Q |E−S|] = f R_A + (1−f) R_B`.
La suma sobre parejas idénticas conserva esa identidad. Al tocar S antes
de A, ambos tramos valen −1 R salvo gap. Un cierre parcial no aumenta Q
ni el número de posiciones. Si el segundo tramo no se resuelve, se
muestra el R parcial realizado y el total queda N/D.

D50 recupera 6,151156 R de las conversiones y cede 2,687623 R de las
extensiones. Reduce las siete pérdidas completas, pero solo el 25 de marzo
y el 27 de junio de 2025 terminan por encima de cero. Retiene la mitad del
incremento de las cinco extensiones. Su R en pares es −9,126918 frente a
−5,663385 de A y −12,590451 de B. La desviación muestral por cierre del
lifecycle principal baja de 1,1131 a 0,9706 R frente a B. La diferencia
de media es descriptiva. La interpolación no crea una ventaja propia.

El 16 de agosto de 2024 la entrada fue a las 10:47 Bogotá y ambos objetivos
se registraron al cierre M1 de las 11:11. Los límites pasivos preasignados
dan +0,336192 y +0,351630 R. El promedio es +0,343911 R. No puede
demostrarse un intervalo para modificar la posición entre contactos.
La ordenación intraminuto es N/D. Un SL competitivo dentro de una M1
sin precedencia demostrada censura el tramo afectado. Su intervalo nominal
es [−1, recompensa] o [0, recompensa] si ya regía BE, con apertura
procesada primero. Los límites de los dos tramos son cotas, sin garantizar
que todos los valores intermedios sean realizables.

## Por qué difieren V4 y V5

[Desglose agregado](archive-attribution.tsv) y [motivos por fecha](archive-lifecycle.tsv).
El identificador de entrada excluye el TP, incluye riesgo e identidad y
exige la misma reserva. Las entradas exclusivas se muestran por separado.

- Hasta las 11:00, V4 y A1 comparten 36 aperturas, 34 resueltas, con
  idéntico resultado. Las 19 exclusivas de A1 suman −4,775938 R y las
  cuatro de V4 +2,234694 R. La diferencia de −7,010632 R existe aun
  conservando el objetivo cercano.
- V4 y A2 comparten 36. En 23 el objetivo coincide, con dos incompletas.
  En las otras 13 cambiar el TP aporta −7,699485 R. Las 27 nuevas suman
  +0,289090 R. Las cuatro perdidas por V5 restan 2,234694 R al comparar.
  El deterioro total es −9,645088 R.
- Hasta las 11:30 hay 37 comunes, las mismas 13 con distinto objetivo
  en A2, y las cuatro exclusivas de V4. Las 20 exclusivas de A1 suman
  −5,775938 R y las 29 exclusivas de A2 −1,710910 R. La ampliación
  no confirma una ventaja. No se identifica causalmente un filtro aislado
  como responsable de las diferencias de lifecycle.

## Evidencia, ejecución y lectura de las tablas

El contacto corresponde al intervalo M1 y se conoce a su cierre nominal.
La modificación por BE entra en vigor como pronto al abrir el siguiente
intervalo. Una apertura adversa puede cruzar el stop y arrojar una pérdida
incluso con BE. La M5 solo aporta swings confirmados en el prefijo
contiguo. La proyección al futuro de MFE, MAE o extremos terminales está
prohibida. Se separan la excursión comprobable hasta la salida y la
envolvente de la barra final. El conteo de nuevos extremos y cuerpos
contrarios posteriores a A es descriptivo de M1. No sustituye una
confirmación estructural M5.

Según [OANDA sobre ejecución](https://help.oanda.com/bvi/en/faqs/trade-nonexecution-reasons.htm),
una compra se abre en ask y cierra en bid, y una venta hace el recorrido
inverso. [OANDA sobre spreads](https://help.oanda.com/bvi/en/faqs/market-conditions-spreads-impact.htm)
explica el efecto de la liquidez, la volatilidad y los gaps en los
disparadores. El OHLC indicativo no reconstruye ambas cotizaciones,
el orden de ticks, fill, latencia, spread aplicable, comisión o slippage.
[MetaQuotes](https://www.mql5.com/en/docs/standardlibrary/tradeclasses/ctrade/ctradepositionclosepartial)
documenta el cierre parcial de cuentas hedging y exige verificar el
resultado del servidor. No se afirma que la cuenta histórica permitiera
la división ni se invoca una interfaz de ejecución. BE y R son brutos.
El neto sigue N/D.

Los TSV usan punto decimal, hora de Bogotá y ND para ausencias. El
horizonte M1 termina al primer hueco. La frecuencia usa fechas cubiertas.
R por sesión excluye desconocidas y conserva fechas cubiertas sin entrada.
PF es la suma positiva dividida por pérdidas absolutas. El DD se calcula
sobre cierres conocidos desde cero, sin suponer cómo habrían terminado
las posiciones censuradas. La censura interrumpe una racha. Desviación y
error estándar descriptivo s/√n no ajustan autocorrelación ni selección.
El margen unitario medio para absorber costes solo se informa con media
positiva. Retirar la mejor operación vuelve negativo incluso V4. Con
cinco extensiones y siete conversiones, un solo caso cambia las
proporciones en 20 y 14,3 puntos porcentuales respectivamente.

## Verificación en Development

Dos pasadas idénticas de las 75 fechas, SHA-256 local de cada registro
`d64d7fb2a310865c66225f17b9da297a6734d33fb3bc36e1a4827545a844c85d`.
Los dos cortes producen las mismas cifras en esta población, con 152
candidatos cada uno. [Métricas](development-metrics.tsv), [pares](development-pairs.tsv),
[contexto de señal](development-context.tsv), [gestión](development-management.tsv),
[pivotes](development-pivots.tsv) y [atribución](development-attribution.tsv).

| Brazo | Posiciones | G/P/BE | Abiertas al corte | R bruto conocido |
|---|---:|---:|---:|---:|
| V4 | 5 | 4/1/0 | 0 | +0,979031 |
| A1 | 9 | 7/2/0 | 0 | +3,003433 |
| A2 y C | 9 | 6/2/0 | 1 | +6,698221 |
| B1 y B2 | 9 | 6/2/1 | 0 | +6,698221 |
| D25 | 9 | 6/2/0 | 1 | +5,657956 |
| D50 | 9 | 6/2/0 | 1 | +4,617692 |
| D75 | 9 | 6/2/0 | 1 | +3,577427 |
| D+B1 y D+B2 | 9 | 7/2/0 | 0 | +4,850827 |

Cada cifra agrupada se aplica a cada brazo individualmente. No hay
conversiones en estas nueve entradas. Ambas protecciones retienen las
cuatro extensiones. B1 se activa cuatro veces, B2 una. El 25 de agosto,
con entrada a las 09:53 y A a las 10:29, B1 se activa a las 10:29 y sale
a las 10:48. B2 espera hasta las 11:20 y sale a las 12:06. Los dos BE
brutos están documentados. El B original queda incompleto a las 16:00,
sin atribuirle 0 R. Las mitades protegidas dejan +0,233135 R total en esa
fecha. No cabe una diferencia emparejada con un B censurado.
El selector C no encuentra una barrera habilitante en ninguna apertura.
Estas fechas verifican comportamiento y no justifican reajustar la hipótesis.

## Reproducción y custodia

Desde la raíz y con las fuentes locales autorizadas, ejecutar en serie.
El sello usa UTF-8 con LF. El análisis vuelve a generar y verificar el
manifiesto en memoria. Por defecto compara los TSV con los ya escritos.
La opción `--write` solo crea los ausentes. Las trazas completas con datos
de entrada y referencias se conservan localmente bajo
`C:/MoneyWay/session/nasdaq-contextual-tp-v1-77de25a53446`. Los resúmenes no contienen paquetes de barras,
SID, certificado, firma ni rutas de acceso a cuentas.

```powershell
python -B -m tools.research.seal_nasdaq_profit_protection
python -B -m tools.research.audit_nasdaq_profit_protection archive
python -B -m tools.research.audit_nasdaq_profit_protection development
```

Para reproducir Development, `MONEYWAY_BINDING_DEVELOPMENT_ROOT` identifica
la carpeta de sesión. La prueba de integración `ProfitProtectionDevelopment`
con `MONEYWAY_TP_DEV_EXPORT` igual a 1 y después 2 verifica las 450
identidades de control contra el registro previo, con las dos ventanas
separadas. Cualquier diferencia en un archivo local preexistente bloquea
su reutilización. La validación exige binarios de Debug net10.0 y las
versiones del repositorio referidas en el protocolo.

El registro de autorización nuevo tiene SHA-256
`815a3446b8838d30d703f1d237b23d4653d5b7e85d28ff5d5bb3986d60c597f7`. El inventario de 45 archivos de ejecución tiene
SHA-256 `b3cb3f27f839245550cf39c71eebaa5af25e3d60bd0f515e1947e8448782c390`. La firma separada vincula el manifiesto,
las tres bibliotecas, el operador y seis destinos. Ninguna firma R2
habilita los nuevos accesos. El ejecutable verifica los paquetes antes
de proyectar las coordenadas. Un cambio de binario, manifiesto o destino
requiere autorización correspondiente. Nunca se distribuyen claves.

## Pruebas y guardas locales

- Compilación secuencial de MoneyWay.sln sin restore adicional, sin
  compilación compartida, 0 errores y 0 advertencias. La validación
  inicial detectó visibilidad interna en las pruebas de integración.
  Se corrigieron para cotejar las trazas serializadas y se repitieron.
- 28 pruebas focalizadas unitarias y 7 de integración por pasada.
  Incluyen BUY/SELL, frontera de cierre, huecos, precedencia, ambigüedad,
  identidad, riesgo, fraccionamiento, censura, no reentrada, independencia
  del sufijo, conservación del SL, permisos y destinos.
- Regresión `dotnet test MoneyWay.sln --no-build -m:1 --tl:off` con
  `DOTNET_PROCESSOR_COUNT=1` y `DOTNET_GCConserveMemory=6`.
  Pasaron 228 de Domain, 3.625 de Application, 1.275 de integración y
  45 de backtesting. 17 de integración omitidas por sus requisitos
  locales de capturas, replays o PostgreSQL. Total 5.173 aprobadas,
  0 fallos. Las omitidas no acreditan sus respectivos escenarios.
- `python -B -m unittest discover -s tests/tools -p 'test_*.py'` pasó
  las 85 pruebas previas y las 88 finales. Tres comprobaciones adicionales
  verifican los totales, las ponderaciones y la disponibilidad causal
  en los TSV sin acceder a las barras protegidas.
- Muestreo cada cuatro segundos en las pasadas de Development y la
  regresión. Mínimos por columna durante la regresión .NET de 23.062 MiB
  libres, 3.112 MiB de RAM disponible y 9.288 MiB de margen de compromiso.
  Se respetaron 10 GiB, 3 GiB y 6 GiB respectivamente. El margen mínimo de
  RAM fue de 40 MiB sobre la guarda.

## Separación temporal en las doce parejas críticas

Hora de disponibilidad nominal del cierre M1 en Bogotá. La ventana rige
la entrada, no el fin de la gestión. Por eso algunos objetivos y stops se
observan después de las 11:30. Las fechas y resultados coinciden en ambos
cortes. Los minutos se cuentan desde el cierre que acredita A hasta la
salida estática de B. La última columna es el contraste algebraico D50.

| Fecha | A | B | Minutos | Motivo B | R de A | R de B | R D50 |
|---|---|---|---:|---|---:|---:|---:|
| 2022-10-11 | 09:42 | 10:49 | 67 | TP | 1,1685 | 3,6929 | 2,4307 |
| 2023-09-13 | 09:06 | 09:08 | 2 | TP | 0,0661 | 0,3405 | 0,2033 |
| 2024-05-17 | 09:25 | 11:46 | 141 | SL | 0,8368 | −1 | −0,0816 |
| 2024-08-16 | 11:11 | 11:11 | 0 | TP | 0,3362 | 0,3516 | 0,3439 |
| 2024-10-22 | 11:43 | 12:33 | 50 | SL | 0,4685 | −1 | −0,2658 |
| 2025-03-17 | 10:35 | 12:26 | 111 | SL | 0,1824 | −1 | −0,4088 |
| 2025-03-25 | 12:30 | 14:49 | 139 | SL | 1,4207 | −1 | 0,2103 |
| 2025-03-31 | 10:01 | 10:26 | 25 | TP | 1,2611 | 2,6498 | 1,9555 |
| 2025-06-27 | 09:53 | 10:41 | 48 | SL | 1,7322 | −1 | 0,3661 |
| 2025-10-08 | 09:51 | 10:26 | 35 | SL | 0,5808 | −1 | −0,2096 |
| 2025-10-09 | 10:50 | 10:59 | 9 | TP | 0,1692 | 1,3415 | 0,7554 |
| 2025-10-17 | 09:57 | 11:10 | 73 | SL | 0,0809 | −1 | −0,4596 |

Las siete conversiones dejan entre 35 y 141 minutos para evaluar la
protección tras A. Esa separación demuestra oportunidad temporal nominal
para B1. No basta para acreditar el precio de la siguiente apertura,
el primer retorno a entrada o un HL/LH apto. El 13 de septiembre de
2023 solo pasan dos minutos entre 09:06 y 09:08. No hay cierre M5
estrictamente posterior a A antes de B. El mismo impedimento se da
el 16 de agosto de 2024.

## Resultado de la gestión en P1

**B1 protege las siete conversiones, con una salida prematura decisiva.
B2 protege tres y conserva las cinco extensiones.** Ninguna gestión de V5
logra un resultado bruto positivo en la población completa de ninguna
ventana. Los siguientes resultados proceden de dos pasadas idénticas.
No se modificaron hipótesis tras consultar P1.

| Corte | Brazo | G/P/BE | R bruto | R por cierre | R por sesión observable | PF | DD en R | R sin la mejor |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| 11:00 | B1 | 27/26/8 | −4,9908 | −0,0818 | −0,00859 | 0,808 | 12,098 | −7,6406 |
| 11:00 | B2 | 28/30/3 | −5,2978 | −0,0868 | −0,00912 | 0,823 | 11,044 | −8,9908 |
| 11:00 | C | 28/33/0 | −8,2978 | −0,1360 | −0,01428 | 0,749 | 14,044 | −11,9908 |
| 11:00 | D+B1 | 35/26/0 | −3,1808 | −0,0521 | −0,00547 | 0,878 | 10,163 | −5,1749 |
| 11:00 | D+B2 | 31/30/0 | −3,3343 | −0,0547 | −0,00574 | 0,878 | 9,186 | −5,7650 |
| 11:30 | B1 | 28/28/8 | −6,3544 | −0,0993 | −0,01094 | 0,773 | 13,311 | −9,0042 |
| 11:30 | B2 | 29/32/3 | −6,6615 | −0,1041 | −0,01147 | 0,792 | 12,256 | −10,3544 |
| 11:30 | C | 29/35/0 | −9,6615 | −0,1510 | −0,01663 | 0,724 | 15,256 | −13,3544 |
| 11:30 | D+B1 | 36/28/0 | −4,5444 | −0,0710 | −0,00782 | 0,838 | 11,376 | −6,5385 |
| 11:30 | D+B2 | 32/32/0 | −4,6979 | −0,0734 | −0,00809 | 0,840 | 10,399 | −7,1287 |

Cada corte cubre 583 fechas. A las 11:00 se registran 1.342 candidatos,
63 posiciones de A2 y sus alternativas (10,81 %) y 61 resueltas.
A las 11:30 hay 1.387 candidatos, 66 posiciones (11,32 %) y 64 resueltas.
Las dos censuradas en ambos cortes son 13 de julio de 2022 a las 16:00
y 19 de junio de 2025 a las 11:59. El prefijo M1 termina antes de resolver
el bracket. No se detectó un hueco en el prefijo M5 necesario para
gestionar las posiciones observadas. No hubo SL y TP competitivos sin
orden resoluble en los tramos estudiados. Permanecen 581 sesiones con
resultado observable por corte. Las cinco alternativas de la tabla
tienen racha máxima de cinco pérdidas. No hay margen bruto medio positivo
para absorber costes en estos brazos.

[Resultados anuales y sensibilidad](p1-metrics.tsv) ·
[Entradas emparejadas](p1-pairs.tsv) · [Diferencias de gestión](p1-paired.tsv) ·
[Trayectorias de los tres controles](p1-paths.tsv) ·
[Desglose V4/V5](p1-attribution.tsv) · [Reservas y motivos](p1-lifecycle.tsv).

### Activación y desenlace por fecha

Horas de Bogotá. Cada celda B muestra la disponibilidad de la modificación
y el cierre de evidencia de la salida bajo esa protección. Sin activación
se conserva el bracket original. Los niveles y las horas tienen precisión
nominal de barra. Un BE es bruto y no acredita una ejecución real.

| Fecha | A | B1 activa → salida | B2 activa → salida | D+B1 R | D+B2 R |
|---|---|---|---|---:|---:|
| 2022-10-11 | 09:42 | 09:42 → 09:59 BE | 10:35 → 10:49 TP | +0,5842 | +2,4307 |
| 2023-09-13 | 09:06 | 09:06 → 09:08 TP | Sin activar · TP | +0,2033 | +0,2033 |
| 2024-05-17 | 09:25 | 09:25 → 10:05 BE | 09:45 → 10:05 BE | +0,4184 | +0,4184 |
| 2024-08-16 | 11:11 | Sin activar · TP | Sin activar · TP | +0,3439 | +0,3439 |
| 2024-10-22 | 11:43 | 11:43 → 11:49 BE | Sin activar · SL | +0,2342 | −0,2658 |
| 2025-03-17 | 10:35 | 10:35 → 10:37 BE | Sin activar · SL | +0,0912 | −0,4088 |
| 2025-03-25 | 12:30 | 12:30 → 13:21 BE | 13:05 → 13:21 BE | +0,7103 | +0,7103 |
| 2025-03-31 | 10:01 | 10:01 → 10:26 TP | 10:25 → 10:26 TP | +1,9555 | +1,9555 |
| 2025-06-27 | 09:53 | 09:53 → 10:31 BE | 10:20 → 10:31 BE | +0,8661 | +0,8661 |
| 2025-10-08 | 09:51 | 09:51 → 10:01 BE | Sin activar · SL | +0,2904 | −0,2096 |
| 2025-10-09 | 10:50 | 10:50 → 10:59 TP | Sin activar · TP | +0,7554 | +0,7554 |
| 2025-10-17 | 09:57 | 09:57 → 10:02 BE | Sin activar · SL | +0,0404 | −0,4596 |

B1 se activa 11 veces por ventana, mediana de 8 minutos desde entrada.
Recupera 7 R de las conversiones y pierde 3,692935 R por anticipar la
salida del 11 de octubre de 2022. El mercado regresó a entrada a las 09:59
y el recorrido estático alcanzó B cincuenta minutos después. B2 todavía
no estaba activa al retornar. Su HL del intervalo que abre a las 10:25 se
confirmó a las 10:35. La compra conservó el volumen completo hasta B.

B2 se activa cinco veces. La mediana desde entrada es 42 minutos y desde A
es 27. Su protección evita tres pérdidas completas, recupera 3 R y no
sacrifica extensiones. En las cuatro conversiones restantes el retorno
a entrada tarda 6, 2, 10 y 5 minutos respectivamente. Ningún HL/LH
nuevo superó todos los criterios durante esas cuatro posiciones antes
del SL. El resto de las activaciones y las identidades de las referencias
están en [gestión por tramo](p1-management.tsv) y [pivotes M5](p1-pivots.tsv).
El identificador del pivote conserva UTC. Los resúmenes de hora usan Bogotá.

### Qué explica la diferencia de resultados

En las 53 parejas resueltas hasta las 11:00, las diferencias frente a
A1 y A2 aisladas de la elegibilidad son las siguientes. Se repiten hasta
las 11:30 en las 55 parejas resueltas. El número de extensiones retenidas
cuenta los resultados estrictamente superiores a A en las cinco fechas
que extendieron. Una ganadora parcial puede perder la extensión y seguir
siendo positiva. El coste frente a B incluye la porción de volumen que
sale antes, además de cualquier cierre por BE.

| Brazo | Δ frente A1 | Δ frente A2 | Conversiones sin pérdida | Extensiones por encima de A | Coste sobre las 5 frente a B |
|---|---:|---:|---:|---:|---:|
| A1 | 0 | +6,9271 | 7 | 0 | 5,3752 |
| A2 y C | −6,9271 | 0 | 0 | 5 | 0 |
| B1 | −3,6200 | +3,3071 | 7 | 4 | 3,6929 |
| B2 | −3,9271 | +3,0000 | 3 | 5 | 0 |
| D25 | −5,1953 | +1,7318 | 0 | 5 | 1,3438 |
| D50 | −3,4635 | +3,4635 | 2 | 5 | 2,6876 |
| D75 | −1,7318 | +5,1953 | 5 | 5 | 4,0314 |
| D+B1 | −1,8100 | +5,1171 | 7 | 4 | 4,5341 |
| D+B2 | −1,9635 | +4,9635 | 3 | 5 | 2,6876 |

D+B1 y D+B2 conservan las 22 ganadoras comunes de B de la ventana
principal y realizan 4,151731 R en las 12 primeras mitades ganadoras.
Ese importe ya forma parte del resultado de posición. B1 y B2 sobre
medio volumen aportan respectivamente 1,653533 y 1,500000 R frente a D50.
La espera estructural conserva 1,846467 R de la mitad restante el
11 de octubre de 2022, pero deja perder cuatro medias unidades que B1
evitaba. Diferencia D+B2 menos D+B1 de −0,153533 R. D+B2 reduce el DD
frente a D+B1, con más pérdidas y menor R acumulado.

Las ocho entradas exclusivas de B, nueve en la ventana ampliada, proceden
de un contacto de A antes de la apertura modelada. Sus resultados
individuales suman +4,292610 y +3,292610 R. No se fabricó A. En 11:00
D+B2 parece superar a A1 por 2,329077 R en el total, pero al quitar las
entradas exclusivas pasa de −3,334308 a −7,626918 R frente a −5,663385
de A1. No hay superioridad emparejada. La mejora de 4,963533 R sobre A2
deja aún una brecha de 4,681555 R frente a V4. En 2022 D+B2 aporta
+0,8352 R y en 2023, 2024 y 2025 aporta −0,1472, −3,8663 y −0,1560 R.
No es estable entre años. Las pérdidas directas comunes siguen intactas.

### ¿Aporta información el contexto de entrada?

El único selector congelado prefirió A el 8 de abril de 2025 en una
venta con referencia H1L intacta entre los dos niveles. Ambos brackets
perdieron 1 R. C conserva así los resultados de A2 en ambas ventanas.
La decisión usa solo el inventario disponible en la señal y el veto de
apertura. H4 se registra en el cruce, sin veto adicional. Ni las
excursiones ni el resultado de la vela de salida intervienen en C.

[Contexto individual](p1-context.tsv) · [Descriptivos](p1-descriptive.tsv).
En 11:00 las medianas de recompensa planificada en R se calculan con
el cierre de señal y el stop conocido. Las distancias en puntos desde
la entrada modelada son diagnósticas. La edad del stop cuenta minutos
desde confirmación hasta señal. Las referencias M5 se cuentan en [A,B).

| Grupo | n | Compra | SC | FVG | R plan A/B | Puntos entrada a A/B | Separación | M5 | Edad del stop |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Extensión | 5 | 4 | 4 | 1 | 0,490 / 1,245 | 19,6 / 43,6 | 38,1 | 1 | 4 |
| Conversión | 7 | 1 | 4 | 0 | 0,662 / 2,219 | 16,4 / 95,8 | 69,8 | 2 | 5 |
| Pérdida común | 24 | 13 | 19 | 1 | 0,600 / 1,450 | 23,7 / 40,75 | 12,3 | 1 | 8 |
| Censura | 2 | 2 | 1 | 0 | 0,892 / 0,892 | 100,05 / 100,05 | 0 | 0 | 56,5 |

Los otros triggers son IFVG. Las extensiones ocurren entre 09:05 y 10:47
y las conversiones entre 09:17 y 10:42. El H4 de las extensiones cubre
cinco estados distintos, incluido uno sin cobertura. En las conversiones
hay cuatro indeterminados, dos contrarios y uno sin cobertura.
Las extensiones consumen dos AL, dos LL y un LH. Las conversiones
consumen tres AH, tres LH y un AL. La dirección y el lado de liquidez
están relacionados. Las distancias y el número de obstáculos muestran
diferencias descriptivas con solapamiento. No hay evidencia para derivar
de estas doce observaciones un umbral, un veto o un predictor de objetivo.

### Custodia, reproducción y veredicto

La firma específica del propietario se verificó antes de abrir los
paquetes. Se comprobaron operador, 45 archivos de ejecución, tres
bibliotecas vinculadas, seis destinos y los 16 paquetes físicos de las
cinco cohortes. Solo se puntuaron fechas P1. El ledger de cada fecha se
comparó con las seis filas fijadas en el manifiesto. Las dos pasadas
produjeron 583 pares de archivos idénticos byte a byte, con cadena por
cohorte y digest conjunto de los hashes de sesión
`5f04bc70a636f119a3715c71c0afd1f24202c91a5677036cc39647e714b6924b`.
El [registro de reproducción](p1-reproduction.json) conserva los sellos.
Los digests de listas usan el array JSON compacto de SHA-256 hexadecimales
en orden de fecha. La huella del archivo completo y la del contenido de
sesión se registran por separado. [SHA256SUMS](SHA256SUMS) usa LF.

Se ejecutó una vez el Worker firmado con el argumento `nasdaq-contextual-tp`,
que efectúa internamente las dos pasadas. Para cotejar los resultados
locales sin volver a abrir los paquetes de barras, usar
`python -B -m tools.research.audit_nasdaq_profit_protection p1`.
La verificación de las tablas no confiere permisos para nuevos replays.
Se cotejaron 1.032 trazas de variante y ventana sobre 129 aperturas
contadas por corte. Esas 129 observaciones se solapan. No se sumaron
los resultados de las ventanas. Los controles, las trayectorias y la
atribución V4/V5 coinciden con los archivos derivados de R2.
P3, Validation, HeldOut, H-RETRO-04 y los conjuntos independientes
quedaron fuera del estudio.

El proceso de P1 se vigiló cada segundo. Mínimos por columna de
23.090 MiB libres, 3.182 MiB de RAM disponible y 9.635 MiB de margen de
compromiso. Se preservaron las identidades de MT5 y la Demo, el recibo
25636 y la publicación de la séptima sesión. El último recibo continuó
fechado el 24 de diciembre. No se acredita conectividad continua con un
recibo antiguo. Sin reinicios ni acciones sobre Windows Update.

**Veredicto de investigación.** La contabilidad de una reserva con riesgo
inicial único, los controles de disponibilidad y las salidas causales
B1/B2 tienen fundamento técnico para seguir como componentes de
investigación. La espera estructural sí evita un cierre prematuro, a
cambio de proteger menos conversiones. No hay evidencia económica para
incorporar automáticamente una política a una versión activa. La
diferencia entre entradas de V4 y V5 merece revisión de trazas antes de
proponer otros filtros. No se ha optimizado el reparto ni cambiado la
geometría para corregir resultados históricos.
