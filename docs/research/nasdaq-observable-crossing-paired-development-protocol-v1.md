# Protocolo emparejado de cruces Nasdaq V1

Protocolo fijado antes de inspeccionar resultados comparativos. Candidato de base `EXP-NQ-OBSERVABLE-LIQUIDITY-CROSSING-V1` en `73fcb42b05bd68684625bb83f465027d2bdf6991`. Se comparan exclusivamente los resultados por referencia de A (penetración E2), B (cruce demostrado) y C (B con exclusión del exceso previo observado).

| Población completa registrada | Sesiones | SHA-256 del paquete |
|---|---:|---|
| Julio 2026 | 21 | `1dbe9031fbb500957ed6b6e213be5f66f0f2159096ebdad81d855490a5ce9811` |
| Agosto 2026 | 21 | `f74feac2cc7e02c0d5cfd627c77dde7dab99cfc3ad54894d40e3f104d09f59c1` |
| Octubre 2026 | 22 | `6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b` |

Se usa la membresía exacta del registro Development, con los mismos originales OANDA_Global-Demo-1 / US100. La proyección reutiliza las hipótesis nativas UTC+0, UTC+2 y UTC+3 y las presenta por separado. En cada sesión se congelan Asia High/Low y London High/Low a las 08:00 Bogotá con el cálculo existente `CompleteH1Inventory`, que requiere Asia [17:00, 02:00) y Londres [02:00, 08:00). Si falta la cobertura H1 de cualquiera de las dos sesiones, se conservan cuatro filas nominales como no evaluables. No hay dispensa por cierre. El contexto M1/M5 empieza a las 02:00. La ventana común es [08:30, 11:30) y el corte retrospectivo se fija a las 11:30. El candidato excluye eventos cuya vela cierra en el límite exclusivo.

Los paquetes solo acreditan coordenadas de mercado y pertenencia al prefijo. La disponibilidad usada para el diagnóstico es el cierre nominal de cada vela. La primera disponibilidad contemporánea y la acreditación temporal permanecen desconocidas. Los hechos de exceso previo se limitan al prefijo observado. No se admiten ticks retrospectivos, velas formándose, extensiones posteriores al corte ni ajustes de mapeo por resultados.

Se reportan 64 sesiones por hipótesis, 256 referencias nominales y, por separado, referencias con inventario y cobertura emparejada. Faltantes y discrepancias M1/M5 permanecen en el denominador nominal, pero se excluyen del denominador de acuerdo A/B/C. A se informa también como diagnóstico descriptivo si falta cobertura baja. Por referencia se guardan el primer exceso previo, lado de apertura, número de intervalos de continuación, cruces demostrados, orden irresuelto, exclusión C, primera vela relevante y cierre nominal. Etiquetas de continuación y ambigüedad pueden coexistir con un cruce demostrado en otro intervalo. Los cruces repetidos cuentan intervalos, no setups.

Se cuentan por mes, lado y sesión Asia/Londres las selecciones A/B/C y los acuerdos y desacuerdos binarios de selección entre pares. Se publican también las distribuciones de estados, para distinguir una ambigüedad de la ausencia de señal. Para ilustrar diferencias se elige el primer caso en orden fecha, offset y referencia de cada contraste no vacío. Sin simulación, métricas financieras, arbitraje ni progresión estratégica. Los casos del 15 y 16 de diciembre se reservan como regresiones diagnósticas. Se reportan fixtures mentor aparte solo si ya contienen referencias y prefijos compatibles y tienen permiso para esta evaluación. Se mantiene protegido el holdout.
