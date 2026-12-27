# Custodia I/J y verificación técnica

Paquete único de `nasdaq-target-identity` en
`C:/MoneyWay/session/nasdaq-target-identity-v1-7e4b525ecdf0`.
US100 Demo, P1 expuesta condicional, cinco cohortes con 16 paquetes,
583 fechas, dos ventanas, dos pasadas. Resultados en seis destinos
cerrados bajo `results`. Las cohortes son 2022, 2023, 2024,
jan-sep-2025 y oct-dec-2025. El sexto destino es summary.
La revisión del perfil propietario recibe el paquete
`MoneyWay-IJ-3ac675ed32ee`. El archivo de intercambio
admitido es `submissions/owner-approval.sig`. Solo se usa la clave
pública de confianza para verificar la firma separada.

| Objeto | SHA-256 |
|---|---|
| owner-approval.json | `3ac675ed32ee8d3f8b3573f5dabb6c8c375ff1da89f738c8afaba115ecc9a445` |
| manifest.json | `35e551bc5e2f82f4e6e9d39874edf4ab6bd7465de84c66df65dd60274295d23e` |
| protocol.md | `071e40db37944400ff88cc5d4aaaf96c4ce6ccb6ca086339078033bb433c8d36` |
| baseline.tsv | `bd95f72a7619e1558f677c923f6eab7adc74cfb92b3448f1f33c92c804b6783d` |
| bin-sha256.json, 45 archivos | `e0d88b5543bc93424dada8b2b63f4ff25c5fc2387f4e3adcb5767ae524584fee` |
| MoneyWay.Worker.dll | `b9696d632d111e8311f3cfe0dc88014ca7f0332e51ee07d84555b7ff03e5767b` |
| MoneyWay.Application.dll | `3afcc9eeae13d2ff0988764d4506b998afa1a0362e29cf986f7f4c53ee8ce4df` |
| MoneyWay.Domain.dll | `792c439b984cbff1d7ee20ad1abd3c616c69e91c6cac0d5c038eb60bb89222a5` |

Se verificaron el registro de E/F/G con SHA-256
`791e3365bab38261b7ce64359769a698e695d1de6c24710946ccb2649d99b5a9`,
su firma y su reproducción
`72c862689cd94e6948059722d01215219b665af5509203cabae375fa4c2f85e3`
como antecedentes. La autorización E/F/G se limita a sus propios
archivos y destinos. El hash de Program.cs del registro anterior se
verifica en el commit correspondiente antes de incorporar el nuevo
comando aislado. No se reemplazan binarios de Demo.

## Validación previa al acceso I/J

Build secuencial de MoneyWay.sln sin advertencias ni errores.
84 pruebas unitarias .NET focalizadas, siete pruebas de integración
en cada una de dos pasadas y cinco pruebas Python focalizadas aprobadas.
El [informe de Development](development.md) identifica los dos registros
idénticos y los resultados por fecha. Las cifras focalizadas no se suman
a la regresión completa.

| Regresión completa | Aprobadas | Fallidas | Omitidas |
|---|---:|---:|---:|
| Domain | 228 | 0 | 0 |
| Application | 3.640 | 0 | 0 |
| Integración | 1.289 | 0 | 17 |
| Backtesting | 45 | 0 | 0 |
| Python, tests/tools | 103 | 0 | 0 |

Las omisiones corresponden a condiciones locales de integración,
incluidos los escenarios de mentor, PostgreSQL, exportación y otras
pruebas de evidencia externa. Se mantienen las restricciones del entorno.
Los mínimos muestreados durante la regresión .NET fueron 21.973 MiB de
disco, 3.368 MiB de RAM disponible y 9.236 MiB de margen de compromiso.
En la doble reproducción de Development fueron 22.015, 3.798 y
9.610 MiB respectivamente. Los mínimos son por recurso y pueden
corresponder a instantes distintos.
