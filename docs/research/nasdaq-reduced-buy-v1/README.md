# Reduced BUY Only · Consolidación experimental V1

30 de diciembre de 2026. **Etapa A completada**. El candidato está preparado
para solicitar una evaluación prospectiva. Se conserva `CoverageBlocked`.
La [etapa B](prospective.md) sigue sin autorización y sin fechas asignadas.
El candidato carece de admisión económica y de autorización para Demo 1.1.
No se ejecutó ningún ajuste, adquisición ni backtest económico.

## Qué se congeló

[Modelo](model.json) `EXP-NQ-REDUCED-BUY-ONLY-202512-V1`, SHA-256
`21ab31b1c58e4409010be7c921c8815c23e9eaf0e2b75bdfe6e59a7323dcac1d`.
[Contrato y diagnóstico](contract.md), [manifiesto](manifest.json),
[huella del paquete](manifest.sha256) y [prueba agregada](parity.json).
El código de inferencia fija y de sellado sintético solo usa la biblioteca
estándar. El [verificador histórico](../../../tools/research/reduced_buy_v1/parity.py)
está separado y requiere el entorno de investigación existente.

El ajuste de diciembre de 2025 tiene 2.909 etiquetas anteriores al corte.
En su único ciclo asignado, 88 de 251 abiertas conocidas, **31 BUY y 57 ABSTAIN**.
Las 450 compras de los diez ajustes corresponden al procedimiento histórico.
La consolidación no permite adjudicar su rendimiento al candidato estático.

## Prueba de identidad

Se cotejaron ambas copias privadas de Ridge V1, Ridge anual V2 y el control
de [aprendizaje enfocado a la decisión](../nasdaq-decision-focused-learning-v1/models.tsv)
contra los índices publicados. Conciliación con los [periodos BUY Only](../nasdaq-buy-participation-v1/periods.tsv).
El verificador comprueba los dos archivos originales (102 y 61 bloques,
incluida la recuperación 67) y las dos transferencias admitidas por V2.
Conserva las exclusiones de perímetro y la corrección documentada de
[agrupación mensual](../nasdaq-ridge-annual-v2/README.md). La comprobación de la
huella anterior de V2 cambia una expresión en memoria sin ejecutar esa versión.

Por fecha se cotejan calendario, ordinales, marcas M1 admitidas, actividad,
seis columnas, spread, máscara, corte y tamaño de entrenamiento. Para cada
decisión conocida se comprueban parámetros publicados, normalización, aritmética
vectorial original, coste, umbral y proyección BUY. Se verifica solo la
presencia de etiqueta de mercado. El verificador no produce rendimientos.
La cadena `inferenceChain` se inicia con la huella del modelo y encadena
por fecha el hash anterior, fecha, ciclo, entradas y salida en JSON canónico.
Solo se publica la raíz final y los agregados.

- **2.286/2.286 decisiones idénticas**, incluidas las 88/88 del candidato.
  Residuo absoluto máximo de variables 5,00 × 10⁻¹⁰ pb, normalización
  3,98 × 10⁻¹¹, pronóstico 5,76 × 10⁻⁹ pb y coste 7,12 × 10⁻¹⁰ pb.
  Distancia histórica mínima al umbral 0,003388112 pb. Ningún cambio de lado.
- La paridad acredita identidad de decisiones con el prefijo histórico.
  La recepción real dentro de plazo queda por observar. El simulador comprueba
  rechazos temporales, integridad e invariancia en escenarios sintéticos.

## Cobertura conservada

Ciclos diciembre–noviembre. [Conciliación original y causas](../nasdaq-economic-information-sufficiency-v1.md).

| Muestra | Nominales | Abiertas | Contextos | Etiquetas | BUY | ABSTAIN | Política conocida |
|---|---:|---:|---:|---:|---:|---:|---:|
| Formación inicial 2013–16 | 783 | 756 | 718 | 715 | — | — | — |
| Evaluación original 2016–21 | 1.304 | 1.258 | 1.242 | 1.240 | 113 | 1.129 | 1.242 |
| Evaluación reciente 2021–26 | 1.304 | 1.254 | 1.044 | 1.042 | 337 | 707 | 1.044 |
| Dentro de reciente, ciclo 2025 | 261 | 251 | 88 | 88 | 31 | 57 | 88 |

- **Formación 94,58 %**. Faltan 4 para 719. Cinco aperturas sin prefijo inicial,
  33 contextos incompletos y tres cierres ausentes con contexto. Los 21 casos con
  predictores reducidos y etiqueta que carecen del resto del soporte siguen fuera.
  Ninguna recuperación demostrada con los datos actuales.
- **Original 98,73 %**. Faltan 16 decisiones. Full registró 1.241 resultados
  conocidos por una compra censurada el 03/07/2017. Reduced se abstuvo ese día
  y el 02/02/2018. También el 24/11/2023 y el 03/07/2025 en reciente. En esas
  cuatro fechas el cierre no permite etiquetar AlwaysBuy. Quedan 2.282 etiquetas
  comparables y 2.286 resultados de política conocidos.
- **Reciente 83,25 %**. Faltan 210 decisiones. 178 sin adquisición, cinco prefijos
  protegidos en septiembre de 2025, 17 contextos denegados y diez faltas de
  actividad. Las 1.071 abiertas autorizadas no sustituyen las 1.254 abiertas.
  El mínimo global es 1.192. Para cumplir además cada ciclo faltarían al menos
  17, 1 y 151 resultados en los ciclos 2021, 2024 y 2025 respectivamente.
  Los demás ciclos recientes alcanzan el 95 %. El perímetro del último permite
  como máximo 95 de 239 requeridas. Las dependencias de diciembre de 2021 y
  enero de 2022, las exclusiones de septiembre y octubre de 2025 y el tramo
  parcial de 2026 se mantienen. Sin ampliación de permisos ni campaña de datos.

## Reproducción local

Desde la raíz en el checkout revisado, cotejar `manifest.sha256` con el hash
publicado por separado. Los sellos de fuentes versionadas usan UTF-8 y LF.
Los pares privados y registros de prueba se contrastan por bytes exactos.
La integridad local no acredita anterioridad ni independencia organizativa.

```powershell
python -B -m unittest discover -s tests/tools -p test_nasdaq_reduced_buy.py -v
```

Esta modalidad omite expresamente la prueba privada. Solo en la estación
autorizada, con la custodia local preexistente y NumPy 2.5.5 del laboratorio,
ejecutar en una consola aislada la suite completa, incluida la comparación
automática del resultado con `parity.json`.

```powershell
$env:OPENBLAS_NUM_THREADS = '1'
$env:OMP_NUM_THREADS = '1'
$env:MONEYWAY_REDUCED_PARITY = '1'
python -B -m unittest discover -s tests/tools -p test_nasdaq_reduced_buy.py -v
```

Las [pruebas](../../../tests/tools/test_nasdaq_reduced_buy.py) usan carpetas
temporales para las simulaciones. La comprobación privada emplea las guardas
del monitor de investigación y lee únicamente los expedientes identificados.
Si falla una huella, el alcance, la disponibilidad o una guarda, detenerse y
conservar el diagnóstico. Nunca regenerar el valor esperado para resolver
una discrepancia. La serie histórica sigue siendo Development ya expuesto.
