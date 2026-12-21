# Nasdaq H4 Scenario and Structural Validity V1

Estado `candidate`, diagnóstico experimental aislado. Adjudicación humana pendiente.
Base `2301abe781f14c02fa3015b0977ccbccbe340d67`. Especificación externa
`nasdaq-h4-scenario-structural-validity-v1-specification.md`, SHA-256
`62718926ae95e831816af5dd108300d43c2b2943839bcfb9fcf1e773a21cf951`.

## Autoridad y límite

La [especificación auditada](../strategies/nasdaq/strategy-specification.md) y los ADR 0019–0024
distinguen validación del par, precio estructural y extremo de protección. La excepción SELL
del ADR 0026 sigue circunscrita a su caso. El extremo geométrico de un pivote experimental
no identifica los miembros validados del cuerpo. Sin esos miembros, su cronología y
`StructuralPrice`, la lectura del mentor permanece en `human_validation_required`.
La separación de hipótesis se acoge al ADR 0027. No existe conexión con ejecución, admisión
canónica, estrategias activas ni la progresión de Integrated V2.

## Contrato de entrada

`NasdaqH4ScenarioValidity.Evaluate` consume un informe en memoria del
[control causal](nasdaq-causal-h4-directional-compatibility-v1.md) sin sonda.
Usar una llamada por dataset, día, procedencia fijada por hash, reloj, ventana y corte.
Conservar separadas preparación, ventana de diez velas y extensión por episodio continuo.
El consumidor debe suministrar el control original con sus identidades de fuente y la misma
instancia de cada vela. La función comprueba coherencia interna. La autenticidad del paquete
y la autorización de la población corresponden al lector de origen.

El informe conserva las fuentes, su apertura nativa, OHLC, cierre nominal, disponibilidad e ID.
La consulta no puede preceder al corte de evidencia. Para una sonda posterior se reutiliza el
contexto congelado y se filtra por disponibilidad de la sonda. El lado, resultado económico
y velas posteriores no intervienen en la elección de referencias. La hora de conocimiento
es el máximo de disponibilidades del prefijo hasta el cierre requerido. No autentica el reloj.
UTC+3 de Development conserva la hipótesis nominal. UTC+2 por recibos sigue siendo otro
control. No se introdujo una conversión UTC+0 en el contrato H4.

## Comparaciones independientes

- **B.** Conserva cada evento de `ContextEvents`, la puerta de escenario original, la antigüedad
  al corte y las secuencias de renovación y retorno de cada perfil. La referencia debe haber
  estado confirmada y disponible al abrir la vela original. La igualdad temporal es válida.
  El extremo provisional se conserva fuera del conjunto confirmado. El rechazo inmediato y
  el retorno posterior conservan tipos diferentes. Dos eventos pueden coexistir sin que se
  conozca su orden intravela. Se permite describir un cierre exterior aunque falten pares.
  El conjunto direccional permanece idéntico al control.
- **C.** Usa el resultado original de `AssessPreparation`, incluida su primera pérdida por
  cierre estricto desde la confirmación del par. Comprueba perfil, procedencia, intervalo,
  pivotes actuales y anteriores y testigo del cierre. Una pérdida retira únicamente el aporte
  histórico de esa identidad. La clasificación y el primer cierre adverso se conservan.
  Persistencia, alineación, Wickfill y escenario retenido quedan identificados por familia
  dentro del perfil. No se vuelven a sumar las rupturas de B. Un retorno no restituye
  por sí solo el mismo par y una pérdida no aporta automáticamente el lado opuesto.
- **Atribución.** Dos lados con evidencia independiente vigente mantienen el conflicto.
  Una oposición que desaparece al retirar estructura rota solo se atribuye a la agregación
  si queda soporte identificable sin dependencia incierta. Un extremo compartido con la
  protección, una selección no trazable o una ambigüedad conservan la incertidumbre.
  La comparación de conjuntos con una sonda visible se informa aparte. Sin cobertura
  se conserva el bloqueo y se detallan aperturas faltantes o duplicadas.

El [estudio direccional anterior](nasdaq-directional-models-v1.md) ya separaba expansión
y tendencia en su alternativa A. Aquí se conserva la unión original de aportes por perfil
y su procedencia. No se sustituye por el evento más reciente ni se incorporan los modelos
H1, M15, M5 o sin veto de aquel estudio.

## Protocolo de comparación de Fase II

Fijado antes de ejecutar las pruebas. Población V1 LF SHA-256
`80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38`.
64 días, 136 claves de directional-models-v1-paired, sin filtrar por resultado.
A es el control original de diez velas y, por separado, el de episodio. B y C
se comparan por separado con cada A según el contrato anterior. Reloj nominal +3.
Usar el prefijo a preparación y cada corte registrado en observations. La sonda
se incorpora desde Cross. Comparación primaria por candidato en Cross y por sesión
en preparación, incluyendo la fecha sin candidato. Desglosar cortes posteriores
por clave y etapa, sin sumarlos como candidatos. Cobertura por presencia en algún
perfil. Separar ruptura del último cierre de contexto previo. Identificar eventos
por paquete, vela, clase, dirección y referencia, e incidencias además por perfil.
Contar retiros por perfil y distinguir cambio de conjunto, conflicto y contradicción
con sonda. Conservar brazos previos como columnas por clave sin reinterpretarlos.
Reproducir la salida en orden de protocolo con LF. Sin cálculo de retornos.

## Evidencia emparejada

Preinscripción del documento de Fase I con el protocolo anterior antes de restore,
SHA-256 de los bytes locales `6d42941f50c2fa969efb70fea48d4ded604d544010d854bb59afd3c0fb006961`.
[Salida LF](nasdaq-h4-scenario-structural-validity-v1.ndjson) de 517901 bytes, SHA-256
`98dd7e7b0dbb82ed728a7fd30c5a0c5b66d018c7f818295d67844121336f3cf4`.
Cada fila contiene día, paquete, preparación sin sonda, contextos por último cierre H4
en orden ventana y episodio, y comparaciones por candidato, etapa y hora UTC. El lado
del candidato en metadatos sirve para emparejar. Se excluye de la evaluación en preparación.
En estos datos los 385 cortes por candidato comparten el último cierre H4 de su día.
El 20 de agosto solo tiene preparación. No se usó la sesión prospectiva del 21 de diciembre.

### Cobertura

Cada celda indica sesiones en preparación / candidatos en Cross. Las categorías se
solapan. Classified incluye pares mixtos. La tendencia cuenta solo Bullish o Bearish.
Evento visible exige ausencia de exclusión y conserva la incertidumbre intravela.

| Medida | Diez velas | Episodio |
|---|---:|---:|
| MissingH4Slots | 13 / 27 | 13 / 27 |
| Classified en algún perfil | 14 / 29 | 38 / 84 |
| Tendencia geométrica en algún perfil | 6 / 12 | 24 / 56 |
| Aporte Wickfill o escenario retenido en A | 6 / 7 | 14 / 19 |
| Algún evento visible en B | 44 / 91 | 50 / 106 |
| Evento del último cierre | 21 / 36 | 21 / 36 |
| Ruptura del último cierre | 13 / 15 | 13 / 15 |
| Ruptura con pares insuficientes en ese perfil | 10 / 11 | 6 / 6 |
| La anterior sin Classified en ningún perfil | 5 / 6 | 0 / 0 |
| Ruptura sin tendencia alcista ni bajista en ningún perfil | 10 / 11 | 6 / 6 |
| Protección rota y retiro en C | 0 / 0 | 8 / 21 |
| Cambio de conjunto en C | 0 / 0 | 7 / 17 |
| Conflicto A → C | 0 → 0 / 0 → 0 | 7 → 2 / 16 → 6 |

B expone eventos ya registrados por el control, sin inventar rupturas adicionales.
Seis sesiones y seis candidatos tienen alguna ruptura del último cierre con orden
incierto en cada horizonte. Sin duplicar cortes ni perfiles, hay 92 eventos en ventana
(44 rupturas, 41 rechazos inmediatos, 7 retornos posteriores) y 134 en episodio
(61, 53, 20). Por perfil son 124 y 200 incidencias. La referencia se identifica por
apertura del extremo, tipo y precio dentro del paquete. No sumar los dos horizontes.

### Conjuntos y sonda

En preparación, para ventana A/B/C hay 9 fechas unidireccionales, 42 sin dirección,
0 conflictivas y 13 sin cobertura. En episodio A/B hay 23, 21, 7 y 13, respectivamente.
C da 26, 23, 2 y 13. Se retiraron 10 aportes por fecha y perfil, repetidos 27 veces
por candidato y perfil. El 6 de agosto y el 22 de octubre se pierde el único lado.

| Cross, 136 claves | Soporte | Contradicción | Indeterminado | Conflicto | Falta historia |
|---|---:|---:|---:|---:|---:|
| Ventana A/B/C | 6 | 9 | 94 | 0 | 27 |
| Episodio A/B | 20 | 26 | 47 | 16 | 27 |
| Episodio C | 20 | 29 | 54 | 6 | 27 |

Los 17 cambios corresponden a conflicto → soporte (4), conflicto → contradicción (6),
soporte → indeterminado (4) y contradicción → indeterminado (3). El total estable de
soporte oculta sustituciones. Con al menos una sonda por día, la contradicción afecta
6 fechas en ventana y 18 → 20 en episodio. Soporte y contradicción pueden coexistir
en una fecha por sondas distintas. En C quedan aportes con independencia incierta en
3 fechas con candidato / 5 claves en ventana y 8 / 11 en episodio.

| Cortes posteriores | Claves | Ruptura sin pares ventana / episodio | Cambio de conjunto en episodio | Conflicto episodio A → C |
|---|---:|---:|---:|---:|
| Confirmation | 74 | 7 / 4 | 9 | 8 → 2 |
| Fvg | 27 | 3 / 1 | 3 | 2 → 0 |
| Realignment | 11 | 2 / 1 | 1 | 1 → 0 |
| Decision | 1 | 1 / 1 | 0 | 0 → 0 |

Para comparar con directional-models-v1 únicamente, agrupar conflicto con indeterminación
y mapear falta de cobertura a Unavailable. Diferencias en Cross frente a H4, Episode,
A, B1, B15, C, D y E anteriores, en ese orden, de 136 claves cada uno.

- Ventana A/B/C — 0, 39, 28, 78, 85, 42, 55, 136.
- Episodio A/B — 39, 0, 25, 90, 96, 73, 82, 136.
- Episodio C — 38, 17, 16, 94, 97, 76, 87, 136.

E anterior siempre devuelve Bypass. Las diferencias son descriptivas y las letras de
ese estudio no designan las hipótesis de este protocolo.

### Atribución y controles

- 3 de julio conserva ambigüedad en el límite del paquete. El 26 de agosto mantiene
  estructura provisional aun extendiendo memoria. El 7 de agosto hay ruptura alcista
  con estructura mixta 2/2.
- El 2 de octubre, 30944,8 sobre 30922,2 es observable en 1/1 sin pares completos
  en ventana. En episodio 2/2 conserva estructura alcista.
- El 7 de octubre, 31043,5 bajo 31094 deja el HH/HL histórico 1/1 y retira su
  aporte alcista. El escenario residual comparte protección. La atribución sigue
  irresuelta, como el 16 y 22 de julio y el 30 de octubre (4 fechas, 6 claves en total).
  El día 30 existe además alineación cuya independencia no está demostrada.
- El 29 de julio sobreviven persistencias 1/1 BUY y 3/3 SELL. El 10 de julio
  coexisten escenario retenido BUY y estructura persistente SELL tras el retiro
  1/1. Son dos conflictos concurrentes, seis claves.
- Solo el 23 de octubre (cuatro claves) se atribuye la oposición a la agregación
  experimental. El 3/3 BUY roto deja de competir con el 1/1 SELL intacto.
  No se deduce una reversión ni un defecto de Demo.

La distinción aporta información diagnóstica. La identidad de los miembros del cuerpo,
StructuralPrice, relevancia de zona y precedencia siguen requiriendo adjudicación humana.
No se estimaron retornos ni entradas recuperadas.

## Reproducción y validación

En dev, SDK .NET 10, definir `DOTNET_PROCESSOR_COUNT=1`, `DOTNET_CLI_USE_MSBUILD_SERVER=0`,
`MONEYWAY_BINDING_DEVELOPMENT_ROOT=C:/MoneyWay/session` y `MONEYWAY_STUDY_PROTOCOL`
con la ruta absoluta de nasdaq-integrated-development-v1.json. En la raíz del repositorio,
ejecutar secuencialmente y detenerse si falla una etapa.

```powershell
dotnet restore MoneyWay.sln --disable-parallel -m:1
dotnet build MoneyWay.sln --no-restore -m:1 -p:UseSharedCompilation=false
dotnet test tests/unit/MoneyWay.Application.UnitTests --no-build -m:1 --filter FullyQualifiedName~H4
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqIntegratedPairedDevelopmentTests
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build -m:1 --filter FullyQualifiedName~NasdaqH4ScenarioValidityDevelopmentTests
dotnet test MoneyWay.sln --no-build -m:1
```

La generación inicial usó MONEYWAY_H4_EXPORT=1 y creación exclusiva. Para verificar,
dejar esa variable sin definir. El lector valida el hash LF del inventario anterior,
los paquetes autorizados y los pines H4. La integración compara el texto completo LF.
La primera compilación señaló dos xUnit2031. Solo se trasladaron los predicados a
Assert.Single. Compilación final limpia. Pasaron 259 unitarias H4, seis controles en
una prueba histórica, reproducción V1/V2 y generación y verificación de la comparación.
Regresión completa del 21 de diciembre de 2026, 4962 aprobadas (228 dominio, 3470
aplicación, 1219 integración, 45 backtesting), cero fallos, 17 omisiones condicionadas
(13 de evidencia local, tres de PostgreSQL aislado, una de exportación opcional V1).
