# H-RETRO-04 · decisión de custodia y exposición V1

24 de diciembre de 2026, Bogotá. Base `4401fb03a9d7fcb3d58804b14c11f4c00e360ea2`.
El propietario aprobó condicionalmente la adquisición por el hash de la
[petición](nasdaq-integrated-v5-independent-economics-v1-custody-request.json).
**Bloqueada antes de consultar al proveedor. Cero fechas admisibles como
independientes en este alcance.** Se conserva el original sin firmas añadidas.
La [decisión](nasdaq-h-retro-04-custody-v1-decision.json) tiene SHA-256
`c23176b4a62bc82d98c596cb05025e78fa2186bafb36fb2c0b3db9c893286210`
en UTF-8 LF incluido el salto final. Es un registro de exclusión. No sirve
para autorizar la adquisición ni para abrir datos.

## Corrección de evidencia

La conclusión de disyunción del [informe previo](nasdaq-integrated-v5-independent-economics-v1-qualification.md)
y del [inventario](nasdaq-integrated-v5-independent-economics-v1-inventory.json)
solo cubría el registro restringido de Development y las reservas identificadas.
Queda superada para el juicio de independencia. El control V4 de calendario
no enumera el [registro de cohortes retrospectivas](nasdaq-controlled-retrospective-cohorts-v1.json).
El [contrato de Stage 2](nasdaq-controlled-retrospective-adapter-v1.md)
declara expuestas sus fechas para diseños posteriores. La configuración previa
es distinta de V5. La exposición del periodo precede al freeze y se conserva
aunque cambien el candidato, el terminal, el archivo, el operador o la carpeta.
No se infiere que se viera cada precio ni que hubiera optimización deliberada.

Se verificaron el hash de la petición, sus 23 dependencias y el protocolo.
Se cotejó por separado el [registro de metadatos](nasdaq-h-retro-04-custody-v1-exposure.json)
contra los planes locales anteriores, las referencias de alcance y los
siguientes elementos sin abrir originales, paquetes de precios, informes de
resultados ni checkpoints de sesión.

- 16 manifiestos de adquisición de 2022–2025 y referencias a 64 originales
  en los cuatro marcos. Se compararon los hashes registrados con Stage 1,
  los metadatos de adquisición y el registro en Git. No se recalcularon los
  hashes del contenido de mercado.
- Manifiesto de ejecución anterior, digest del registro de aprobación,
  cinco vinculaciones de ejecución, 54 entradas de acceso con cursores y
  referencias a los originales. Los nombres de archivo de 1.038 fechas
  coinciden con los calendarios autorizados anteriormente. Los registros
  documentan intención y avance. No se certificó la firma antigua, el
  contenido de los checkpoints ni una custodia humana independiente.
- Las cinco fechas nominales restantes, 24, 25, 26, 29 y 30 de septiembre
  de 2025, intersectan el tramo usado como prefijo de octubre desde el
  24 a las 05:00 nativas. No se afirma que fueran puntuadas. El contrato
  excluye intervalos crudos y proyectados, incluido el calentamiento.
- El rango anterior de los 16 lotes va desde 1 ene 2022 05:00 hasta
  31 dic 2025 19:30 exclusivo. Faltan extremos del alcance solicitado,
  que requería 27 dic 2021 00:00 a 1 ene 2026 08:00 exclusivo. También se
  cruza la solicitud adyacente de enero de 2026 entre 05:00 y 08:00.
  No se atribuyen barras a ese cruce. La primera M1 declarada de ese lote
  es del 2 de enero. Los extremos no forman una cohorte independiente.

## Disponibilidad documentada de OANDA_Global-Demo-1 · US100 Demo

Conteos de barras declarados por lote anual y fechas del cribado anterior.

| Año | M1 | M5 | H1 | H4 | Fechas Stage 2 | Sin bloqueos antiguos a +3 | Independientes admisibles |
|---|---:|---:|---:|---:|---:|---:|---:|
| 2022 | 348.629 | 69.840 | 5.837 | 1.529 | 260 | 188 | 0 |
| 2023 | 343.851 | 70.606 | 5.891 | 1.540 | 260 | 134 | 0 |
| 2024 | 354.503 | 70.989 | 5.922 | 1.547 | 262 | 195 | 0 |
| 2025 | 351.292 | 70.287 | 5.870 | 1.538 | 256 | 176 | 0 |

En total, 693 de 1.038 fechas sin bloqueadores bajo la hipótesis +3 anterior.
Los escenarios 0 y +2 no registran fechas libres de bloqueos en esa misma
malla. No seleccionar offset por éxito del cribado. Los registros usaban
18 H1, 114 M5, 570 M1 y condiciones H4 propias. No equivalen a los cortes,
cobertura contextual y gestión V5. La disponibilidad real al instante de una
decisión histórica sigue sin autenticar. No se acreditó hoy la retención
actual del servidor. Los tramos contienen huecos sin clasificar, en particular
en M1 de 2023. No imputar festivos, pérdidas de conexión ni ceros. Los
manifiestos no reportan duplicados, desorden o barras fuera del rango.

En los originales anteriores se midieron 102.596.644 bytes lógicos mediante
metadatos de directorio. Asignación estimada de 102.719.488 bytes redondeando
por archivo al clúster NTFS observado de 4.096 bytes, sin incluir cachés ni
derivados. Cero bytes nuevos de histórico. La reserva integral sigue siendo
6 GiB. Aplican 16 GiB iniciales, 3.584 MiB disponibles y 6,5 GiB de margen
iniciales, y los mínimos sostenidos 10 GiB, 3.072 MiB y 6 GiB. A las 02:58:40
había 25.531.744.256 bytes libres, 4.116 MiB y 11.338.858.496 bytes de margen.
KB5143899 inició instalación el 23 a las 17:31. CBS y Windows Update indican
reinicio pendiente. Horas activas 00:00–18:00 sin garantía de continuidad.
No hubo intervención ni cambio de configuración.

No hay evidencia suficiente por operación de Bid/Ask, camino del spread,
comisiones, contratos, financiación, fills y deslizamiento. NetR N/D.
Se conservan solo las sensibilidades hipotéticas predeclaradas. No se
consultaron ticks. No se demostró una insuficiencia de retención de OANDA
que active la alternativa. Dukascopy requeriría otro alcance de transferencia
y auditoría de exposición por fechas, sin mezclar fuentes.

## Protocolo y clasificación fijados antes de cualquier apertura V5

Se ratifica técnicamente el [protocolo sin cambios](nasdaq-integrated-v5-independent-economics-v1-protocol.md)
según la instrucción del propietario. SHA-256
`50ae82962e65d557ffdd35abb8ea7a2cf85d8fed626d06a6973fa5e08856c85d`.
La decisión técnica no sustituye la firma separada ni cambia el estado
histórico de la petición. Permanecen los 4 controles V4 y las 24
configuraciones V5, las cinco hipótesis, los dos horarios, los bloques 5/10,
49.999 réplicas, Bonferroni y la censura sin imputación. No se amplía
esta población ni se ejecuta V5 en ella.

Una cohorte realmente inédita podría servir para replicación independiente
exploratoria aunque no alcance la potencia de diseño del 80 %. La inferencia
confirmatoria conservaría sus pisos de información, costes y potencia.
Aquí la exposición previa limita cualquier eventual uso a retrospectiva
controlada ya expuesta, con otra autorización. No se clasifica como prueba
independiente ni fuera de muestra. El motivo decisivo es la exposición.

## Custodia práctica para un alcance futuro

El [ADR 0033](../decisions/0033-propose-isolated-nasdaq-independent-evaluation.md)
sigue propuesto. La petición incorpora sus guardas. El custodio puede ser
un responsable técnico interno autorizado, ajeno al diseño, desarrollo y
selección de estrategias. No necesita conocimientos de trading. Santiago
puede aprobar administrativamente el alcance y supervisar los metadatos.
Como desarrollador con acceso administrativo local, no acredita por sí
solo el control exclusivo de los originales.

La solución más sencilla es un equipo Windows local administrado por ese
custodio, separado del terminal operativo y fuera del control de Development.
Un entorno en el mismo equipo solo sería admisible demostrando separación
efectiva, incluida administración, claves, copias, caché y registros. Un
segundo usuario o una carpeta por sí solos son insuficientes. El perfil
actual pertenece directamente a Administradores. No se creó destino, usuario,
clave o permiso. No existe exportador aprobado para esta solicitud. El
script de julio solo es referencia para Development.

Para otro intervalo, el custodio debe contrastar primero exportaciones,
registros externos y revisión humana, acotar los prefijos y devolver solo
metadatos de disyunción. Antes de una consulta, exigir instrumento firmado
con identidad, permisos, destino exclusivo, exportador revisado por hash,
bloques, cuotas y divulgación de metadatos. Solo el custodio podrá adquirir
en cuarentena, verificar la integridad y atestar el inventario. El propietario
no tiene que evaluar señales. Una adquisición nueva no rehabilita este bloque.

## Reproducción

```powershell
python -B tools/research/audit_nasdaq_h_retro_04.py
python -B tests/tools/test_nasdaq_h_retro_04.py -v
```

El [control](../../tools/research/audit_nasdaq_h_retro_04.py) reproduce la
decisión desde seis documentos locales fijados por hash y su propia identidad.
No vuelve a consultar el registro externo. La salida correcta es una decisión
de bloqueo. No instala un lector ni modifica los motores. Las
[pruebas](../../tests/tools/test_nasdaq_h_retro_04.py) cubren la reproducción,
los límites exclusivos, la proyección del prefijo, la falta de evidencia y
el rechazo de sustituciones.
