# Ledger interno de paper trading V1

Cada cuenta tiene un identificador explícito y un único ámbito inmutable de candidato, versión y clase de evidencia. `ConditionalOhlc` representa investigación OHLC condicional y `QualifiedSimulation` representa una simulación previamente calificada por su flujo de origen. Registrar su procedencia conserva la clasificación declarada y su trazabilidad. La cuenta no concede calificación temporal, admisión canónica ni capacidad de ejecución en broker. Lifecycle V2 y V3 requieren cuentas separadas.

El saldo se reconstruye como la suma de la apertura y todos los movimientos persistidos. PostgreSQL almacena USD en `numeric(19,4)` y la aplicación rechaza importes que requieran redondeo. La apertura positiva y la cuenta se insertan en una transacción. Cada instrucción debe conservar su identificador en los reintentos. Reutilizarlo con otro contenido produce conflicto. Una corrección se registra con un movimiento compensatorio vinculado al original y, si corresponde, una nueva valoración con identidad propia. Las fechas UTC de contabilización registran cuándo se creó el movimiento, sin certificar el instante de la evidencia de origen.

El puerto interno `IPaperLedger` recibe valoraciones monetarias explícitas de un consumidor de confianza. Exige importe, cuenta, moneda y ámbito compatibles, además de fuente, referencia y SHA-256. El digest identifica la evidencia que el consumidor debe haber verificado. El ledger carece de acceso a los artefactos de valoración y conserva su procedencia declarada. Sin importe respaldado no hay movimiento. El saldo incluye capital inicial y ajustes contables y no sustituye patrimonio, exposición ni P&L neto. La automatización del enlace entre resultados simulados y valoración monetaria queda pendiente.

## Preparación local y apertura

Usa una base PostgreSQL 18 dedicada a DEV, con copia de seguridad según el entorno. El esquema `paper_ledger` agrega tablas de cuentas y movimientos, restricciones y funciones de protección de registros. Aplica la migración explícitamente con `dotnet-ef` 10.0.10 y una conexión de DEV proporcionada por el operador. La API no aplica migraciones al arrancar.

```powershell
dotnet ef database update --connection $env:ConnectionStrings__PaperLedger --context PaperLedgerDbContext --project src/backend/MoneyWay.Infrastructure --startup-project src/backend/MoneyWay.Infrastructure
$env:PaperLedger__Enabled = 'true'
dotnet run --project src/backend/MoneyWay.Api --launch-profile http -- --urls http://127.0.0.1:5081
```

Mantén la API del ledger en loopback, sin un proxy que exponga estas rutas. Usa los identificadores del ejemplo como referencia y genera los tuyos una sola vez para la solicitud que conservarás. El SHA-256 debe obtenerse de la autorización de capital correspondiente. Envía el siguiente JSON a `POST /api/paper-accounts` como `application/json`. Configura el candidato, versión y clase de evidencia concretos para esa cuenta.

```json
{
  "id": "395dac61-7117-4c22-8c69-3d090e9b4f65",
  "openingId": "0db22b43-7f34-42a1-a9a8-3576a983ef65",
  "currency": "USD",
  "scope": {
    "candidate": "example-paper-lifecycle",
    "version": "2",
    "evidenceClass": "ConditionalOhlc"
  },
  "initialCapital": 10000,
  "provenance": {
    "source": "owner-capital-approval",
    "reference": "example-only",
    "sha256": "<SHA-256 de la autorización, en minúsculas>"
  }
}
```

`GET /api/paper-accounts/{id}` devuelve apertura, saldo reconciliado, clasificación y movimientos con su procedencia. Las rutas existen únicamente en Development con `PaperLedger:Enabled=true` y están restringidas a clientes loopback. El alta y la consulta son las únicas operaciones HTTP. No se inicializan cuentas ni se importan resultados al iniciar. Capital & Risk y Performance Analytics conservan sus estados de datos no disponibles donde falta evidencia.

Para la prueba de integración, establece `MONEYWAY_PAPER_LEDGER_TEST_CONNECTION` con una base desechable llamada `moneyway_paper_ledger_test` accesible por `127.0.0.1`. La prueba aplica allí la migración y usa exclusivamente importes sintéticos.
