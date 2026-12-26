# Custodia del experimento E/F/G

**Alcance**. Una autorización nueva para `nasdaq-entry-risk`, limitada
a US100 Demo y a las fechas y prefijos del [manifiesto](manifest.json).
Conserva las 583 fechas de P1 expuesta y condicional, las cinco cohortes
y los 16 paquetes del benchmark. Sin admisión canónica, señal operativa,
órdenes, adquisición nueva, promoción o cambio de las versiones activas.

La autorización de B/C/D se verificó únicamente como antecedente.
Su registro `815a3446b8838d30d703f1d237b23d4653d5b7e85d28ff5d5bb3986d60c597f7`
está vinculado al manifiesto
`7938cde42bf67712f5113f554503e6c4873376314302b6904efe4ab7b87f2f2d`
y a sus propios binarios y destinos. No admite el Worker de esta prueba.
El informe agregado y las trazas que ya fueron liberadas permiten
[atribuir las diferencias](phase-1.md) antes de abrir cotizaciones.
La suma anterior de Program.cs sigue referida al commit a62718c39dd6.

## Paquete único

Carpeta de sesión `C:/MoneyWay/session/nasdaq-entry-risk-v1-a62718c39dd6`.
La ruta de ejecución es `bin/MoneyWay.Worker.dll` con el único argumento
`nasdaq-entry-risk`. La verificación de firma, ejecutable, operador,
manifiesto y seis destinos precede a la lectura de la autorización de
origen. Sin redirección de archivos por argumentos.

| Objeto | SHA-256 |
|---|---|
| Registro para firma owner-approval.json | `791e3365bab38261b7ce64359769a698e695d1de6c24710946ccb2649d99b5a9` |
| manifest.json | `0556a5e24133a5bbd1442849fd379ff17ee61f461f063759268a781d1deefcb7` |
| protocol.md | `ebdc9b9a1b4cb2534e98573845ec861206e301be5e1c9f7e6dd895d9e8adbd6e` |
| phase-1.md | `036df5f80238ff50b18413537fa0a397069686106e3a9c0b8631a3b952ae9707` |
| bin-sha256.json, 45 archivos | `52c4c0f31f73e11a3f4d90d8d8d47140ed543b55fc01cc5076f9b11f11e3eb7e` |
| MoneyWay.Worker.dll | `8a4591fa4669ae28b1f4f76f71d54bd14f8cc90ad04da5185c57f17e904a868a` |
| MoneyWay.Application.dll | `71c886a1a55b06c8e96c87488aec98e6bd7ead0ffeea0819751e288126bf9046` |
| MoneyWay.Domain.dll | `7481fba8d7405f76d6ca8254bc128a8ec7a4cd52049cc179bcd939e9b268dffe` |

El operador verifica el inventario completo antes de iniciar. La firma
separada cubre el registro exacto con las tres DLL, manifiesto, SID
del operador y destinos. El hash publicado corresponde a los bytes de
ese registro, sin reformatear el JSON. El perfil privado del propietario
firma tras revisar el paquete. En la carpeta de intercambio
`MoneyWay-ER-791e3365bab3` se entrega solo la firma separada en
`submissions/owner-approval.sig`. Antes de utilizarla se contrasta con
la clave pública de confianza y se verifica la identidad del archivo.

## Entradas y salidas

- Origen relativo a `C:/MoneyWay/session` en
  `nasdaq-controlled-retrospective-stage1-r3-b4f3ef35ad7d/sealed`.
  La autorización original `execution-manifest.json` identifica cada
  original y su metadata, así como el paquete y las cuatro temporalidades.
  SHA-256 `99099ddc7e387a2c204fd350bd99a2adfdd1ecdaa9700f982798beff79cac217`.
  Se comprueba la procedencia antes de proyectar. Los paquetes físicos
  contienen otras fechas. La selección estratégica solo admite los
  días P1 del manifiesto y las barras de sus inventarios necesarios.
- El reloj se vincula a
  `492b001deec5bc5597dfa7251fc2c776f77bcfb77cb7ccd5130d0ac6a797b466`.
  El archivo freeze de V5 se vincula a
  `6cc2744dad2a32a007ed7b37d15d2ba893b939dd9c47e6eab0da71dac6faad77`.
  Se mantienen separados Development y P1. Quedan fuera P3, Validation,
  HeldOut, H-RETRO-04 y las propuestas de 2017–2020.
- Destinos exclusivos en `results` del paquete para `2022`, `2023`,
  `2024`, `jan-sep-2025`, `oct-dec-2025` y `summary`. Cada pasada registra
  el acceso previsto y conserva una cadena de hashes por cohorte. Una
  fecha debe reproducir tanto las filas R2 como el hash completo previo
  de gestión antes del cálculo E/F/G. Los archivos de evidencia no se
  sobrescriben. Se exige igualdad de las dos pasadas para completar.
- El análisis de P1 exige el registro de finalización, la cadena y la
  igualdad byte a byte. Se ejecuta sobre resultados mediante
  `python -B -m tools.research.compare_nasdaq_entry_risk p1`.
  El modificador `--write` solo permite crear tablas que aún no existen.
  Los hashes por sí solos no acreditan la firma ni un resultado P1.
