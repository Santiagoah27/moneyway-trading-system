# Réplica direccional Nasdaq V1 · enmienda previa al acceso

28/12/2026 · EXP · JForex4 Demo · USATECH.IDX/USD · sin autoridad operativa.

Santiago autorizó condicionalmente la estimación histórica y aceptó su potencia limitada en la instrucción «Nasdaq Independent Directional Replication V1». Vinculación a [la propuesta](../nasdaq-opening-range-directional-replication-v1/README.md) de `9d2e47d3c973bf16ee5f9aadc948fbadd0dfa7ea`, SHA-256 UTF-8 LF de [approval.json](../nasdaq-opening-range-directional-replication-v1/approval.json) `c57cc9ba3053cd2209d1adec2ae6790316f71a8f7f63c4f9cd4d5d3c273d049b`. El sello original se conserva. El GO está sujeto a las condiciones de acceso de esa propuesta.

## Sustitución puntual del apartado 3.7

El propietario retira la unanimidad anual como veto. Cada ciclo contiene solo 251 a 253 sesiones posibles. La exigencia de siete signos positivos confunde heterogeneidad estimada y precisión de siete submuestras con el contraste único de toda la población. No se sustituye por una votación.

Publicar los siete ciclos completos. Para cada uno informar tamaños, medias, medianas, frecuencias, Δ anual, contribución al Δ global (suma de R High / n High global menos suma de R Reference / n Reference global) y Δ recalculada sin ese ciclo. Comprobar que las siete contribuciones suman Δ. Mostrar rango, dispersión muestral y número de signos positivos, nulos y negativos. Informar si retirar un solo ciclo cambia el signo. Estos diagnósticos carecen de poder de veto, sin selección de años, pruebas añadidas ni cambio de ponderación.

## Controles conservados y clasificación

Aplicar íntegramente los demás puntos del [plan](../nasdaq-opening-range-directional-replication-v1/plan.json) y la propuesta. Un solo Δ en pb de retorno firmado Bid, High menos Reference, sobre las mismas fechas observables. Misma apertura relativa estricta frente a la apertura de contado inmediata anterior. Mismos cierres M1 de 09:59 y 15:59 ET (12:59 en sesión breve). Referencia incondicional en idéntica intersección. Sin recalcular Development. Sin imputar retornos.

1. **Bloqueado** para acceso o liberación por independencia, custodia, permisos, integridad, recursos o datos inadmisibles. Conservar 1.827 fechas, incluido C1. Exigir 1.736 pares y el 95 % nominal por ciclo antes de medir, detener ante imposibilidad aritmética. La cobertura insuficiente deja la pregunta económica sin resolver.
2. **Inconcluso** por incertidumbre ante grupos vacíos, faltantes materialmente sesgados, inferencia indefinida o imprecisión sin concordancia de los límites unilaterales entre los dos tamaños de bloque. Ninguna ausencia se registra como cero.
3. Con estimación válida, **desfavorable** para la asociación positiva si ambos límites superiores unilaterales son ≤ 0. Publicar si ambos quedan por debajo de los 10 pb de planificación, sin convertirlos en mínimo económico.
4. **Favorable** solo si ambos límites inferiores unilaterales son > 0 y pasan todos los vetos conservados. Para los demás casos con inferencia válida, distinguir el veredicto estadístico de la decisión de avance. Si falla un veto, avance desfavorable incluso ante asociación positiva o imprecisa. Si los intervalos no resuelven el signo, asociación inconclusa.

Se exige Δ positiva en ambas mitades de 42 meses (corte 01/06/2015) y tras las retiradas independientes del mayor contribuyente diario y mensual positivo con desempate cronológico. Recalcular denominadores sin reclasificar estados. Exigir R − S y proxy medios High positivos globalmente y en cada mitad, y proxy High superior a su incondicional global. El proxy cruza Ask inicial a Bid final, sin segundo cargo por spread. Rentabilidad neta ejecutable N/D.

Mantener contraste unilateral al 5 %, bloques móviles no circulares de 5 y 10 fechas nominales con sus máscaras, PCG64 reiniciado en 20261203, 49.999 réplicas por longitud y límites básicos de la propuesta. Una medición y una reproducción idéntica tras admisión. Sin cambios condicionados a resultados. Ni el GO ni el signo del efecto habilitan negociación, promoción o acceso a reservas.
