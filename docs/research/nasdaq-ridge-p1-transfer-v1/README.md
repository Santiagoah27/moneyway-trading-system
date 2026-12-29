# Ridge V1 · Transferencia retrospectiva a 2022–2025

**Resultado descriptivo desfavorable.** El último ajuste congelado obtuvo −570,96 pb bilaterales en 978 sesiones conocidas, −0,584 pb por sesión y −0,974 pb por exposición resuelta. Acertó el 51,71 %. Ganó de media 79,79 pb cuando acertó y perdió 87,44 pb cuando falló. La pérdida media superó la compensación aportada por el acierto. La media antes del cruce bilateral ya era −0,115 pb por exposición. El cruce modelado añadió un coste medio de 0,859 pb. No se han estimado comisiones, deslizamiento o fills reales.

**Estabilidad.** Solo 2025 cerró positivo. Su primer semestre aportó 1.199,04 de 1.207,33 pb (99,31 %). El segundo aportó 8,29 pb y se volvió negativo con 1 pb adicional por operación. En los cuatro años, 3 de 8 semestres y 23 de 48 meses cerraron positivos. El mejor mes fue abril de 2025 (+929,88 pb) y el peor enero de 2022 (−1.195,03 pb). Sin el mejor mes el saldo sería −1.500,84 pb y sin la mejor operación −1.554,90 pb. Son descomposiciones contables con las decisiones intactas. La mediana por operación fue +2,86 pb. El drawdown aditivo alcanzó 2.383,18 pb entre cierres conocidos.

**Lectura.** La [muestra parcial de 2026](../nasdaq-ridge-recent-2026/README.md) de 66 sesiones conocidas con +13,840 pb por sesión queda separada. Los cuatro años no acreditan persistencia del ajuste. No se infiere ausencia universal de efecto. Conservar Ridge V1 congelado, sin promoción operativa, filtros retrospectivos ni cambios a RidgeDec30. Toda la lectura es Development expuesto y permanece CoverageBlocked.

## Selección y custodia

La [enmienda](amendment.md), el [inventario de fechas](eligibility.tsv) y el [manifiesto de consultas](requests.tsv) se sellaron antes del acceso. Los [hashes](integrity.json) enlazan la selección con el plan, el monitor, el JFX, la cadena de custodia y los hashes coincidentes del registro y del resumen en ambos pases. El primer pase corresponde a la evaluación y el segundo a la reproducción. Se preservaron las reglas y los documentos originales. Los resultados de esta transferencia no reescriben los históricos de P1.

| Origen | Nominales | Cierres | Protegidas | Sin decisión | Abstenciones | Operaciones | Conocidas |
|---|---:|---:|---:|---:|---:|---:|---:|
| P1 | 583 | 13 | 0 | 11 | 219 | 340 | 559 |
| Complemento | 460 | 27 | 5 | 9 | 173 | 246 | 419 |
| Total | 1.043 | 40 | 5 | 20 | 392 | 586 | 978 |

De 1.003 aperturas, 998 entran en el denominador autorizado tras preservar cinco prefijos. Cobertura de resultado 978/998 (98,00 %) y 978/1.003 (97,51 %) sobre el calendario íntegro. Se mantuvieron las diez sin contexto del 3 al 7 de enero de 2022 y el 1, 2, 3, 6 y 7 de octubre de 2025. Diez más carecen de actividad bilateral acreditada en alguna marca requerida, el 02/03 y 30/03 de 2022, 27–29/11 de 2023, 09/04 y 13/08 de 2024, 07/07, 08/07 y 27/08 de 2025. Ninguna censura de salida. Se resolvieron 357 BUY y 229 SELL. Nueve trayectorias carecen de MAE completa. La abstención fue 392/978 (40,08 %).

En JForex4 Demo se completaron 2.028 consultas sin duplicados para 988 sesiones y 26 minutos adicionales. Se reconciliaron 383.726 pares M1 y 767.452 barras, 47.291.975 bytes CSV en 956,014 segundos entre primer envío y última respuesta. Se conservaron como indeterminados 172 pares sin actividad bilateral positiva. Sin imputación. Archivos privados en `%LOCALAPPDATA%\MoneyWay-Ridge-Extended-68b7711e\archive`. Ningún precio se publica. Gasto adicional USD 0. Mínimos observados de disco, RAM y margen de compromiso de 18,39 / 4,13 / 9,58 GiB. El cuarto contador en el registro de integridad es el máximo de memoria privada de JForex.

Se verificaron los 1.014 intervalos con el reloj de Nueva York, incluidas nueve salidas tempranas. Siete pruebas sintéticas comprobaron permisos del lector, ámbito, contexto, causalidad, cierre anticipado, economía e integridad. Se cotejaron secuencia, sellos, marcas, ajuste publicado, decisiones, cruces, excursiones y agregados mediante un cálculo separado. La reproducción requiere la custodia privada y los componentes identificados por hash. El control de aislamiento verificó la identidad del paquete y del JFX prospectivos sin activarlos.

## Resultados por periodo

El [TSV completo](periods.tsv) usa fracciones para tasas y puntos básicos para resultados. En las tablas, conocidas/abiertas es la cobertura autorizada, G/P son ganadoras/perdedoras y el acierto se calcula sobre operaciones resueltas. PF divide ganancias por pérdidas absolutas. Op y sesión muestran expectativas. Saldo suma pb sin capitalizar. DD y MAE son magnitudes adversas en pb, con DD reiniciado por periodo y MAE media solo para trayectorias completas. Las últimas columnas descuentan 1 y 2 pb adicionales por operación y muestran la nueva expectativa por sesión conocida. ND indica dato no disponible. Sin anualización.

### Total y años

| Periodo | Cobertura | Ops | G/P | % | PF | Op | Sesión | Saldo | DD | MAE | +1 | +2 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| All | 978/998 | 586 | 303/283 | 51,7 | 0,977 | -0,97 | -0,58 | -570,96 | 2383,18 | 78,28 | -1,18 | -1,78 |
| 2022 | 244/251 | 190 | 92/98 | 48,4 | 0,874 | -8,25 | -6,43 | -1567,99 | 1856,40 | 110,16 | -7,20 | -7,98 |
| 2023 | 247/250 | 136 | 75/61 | 55,1 | 0,976 | -0,87 | -0,48 | -118,11 | 1055,64 | 66,07 | -1,03 | -1,58 |
| 2024 | 250/252 | 131 | 69/62 | 52,7 | 0,973 | -0,70 | -0,37 | -92,19 | 589,93 | 55,23 | -0,89 | -1,42 |
| 2025 | 237/245 | 129 | 67/62 | 51,9 | 1,304 | 9,36 | 5,09 | 1207,33 | 689,74 | 67,29 | 4,55 | 4,01 |

### Semestres

| Periodo | Cobertura | Ops | G/P | % | PF | Op | Sesión | Saldo | DD | MAE | +1 | +2 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 2022H1 | 117/124 | 101 | 50/51 | 49,5 | 0,927 | -5,25 | -4,53 | -529,95 | 1856,40 | 116,80 | -5,39 | -6,26 |
| 2022H2 | 127/127 | 89 | 42/47 | 47,2 | 0,803 | -11,66 | -8,17 | -1038,04 | 1131,00 | 102,62 | -8,87 | -9,58 |
| 2023H1 | 124/124 | 74 | 42/32 | 56,8 | 0,994 | -0,27 | -0,16 | -19,72 | 1055,64 | 74,42 | -0,76 | -1,35 |
| 2023H2 | 123/126 | 62 | 33/29 | 53,2 | 0,945 | -1,59 | -0,80 | -98,39 | 559,82 | 55,91 | -1,30 | -1,81 |
| 2024H1 | 123/124 | 53 | 28/25 | 52,8 | 0,860 | -3,34 | -1,44 | -176,97 | 535,03 | 51,75 | -1,87 | -2,30 |
| 2024H2 | 127/128 | 78 | 41/37 | 52,6 | 1,039 | 1,09 | 0,67 | 84,79 | 348,70 | 57,58 | 0,05 | -0,56 |
| 2025H1 | 122/122 | 81 | 41/40 | 50,6 | 1,466 | 14,80 | 9,83 | 1199,04 | 671,93 | 72,55 | 9,16 | 8,50 |
| 2025H2 | 115/123 | 48 | 26/22 | 54,2 | 1,006 | 0,17 | 0,07 | 8,29 | 689,74 | 58,64 | -0,35 | -0,76 |

### Meses

| Periodo | Cobertura | Ops | G/P | % | PF | Op | Sesión | Saldo | DD | MAE | +1 | +2 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 2022-01 | 15/20 | 13 | 4/9 | 30,8 | 0,310 | -91,93 | -79,67 | -1195,03 | 1417,72 | 160,88 | -80,54 | -81,40 |
| 2022-02 | 19/19 | 18 | 7/11 | 38,9 | 0,820 | -14,60 | -13,84 | -262,89 | 680,33 | 131,81 | -14,78 | -15,73 |
| 2022-03 | 21/23 | 16 | 7/9 | 43,8 | 0,863 | -7,31 | -5,57 | -117,04 | 485,55 | 89,06 | -6,34 | -7,10 |
| 2022-04 | 20/20 | 17 | 11/6 | 64,7 | 1,791 | 45,67 | 38,82 | 776,37 | 597,13 | 94,15 | 37,97 | 37,12 |
| 2022-05 | 21/21 | 18 | 9/9 | 50,0 | 1,237 | 13,34 | 11,44 | 240,14 | 435,39 | 124,05 | 10,58 | 9,72 |
| 2022-06 | 21/21 | 19 | 12/7 | 63,2 | 1,024 | 1,50 | 1,36 | 28,51 | 490,68 | 111,48 | 0,45 | -0,45 |
| 2022-07 | 20/20 | 15 | 6/9 | 40,0 | 0,611 | -30,57 | -22,92 | -458,48 | 591,06 | 121,82 | -23,67 | -24,42 |
| 2022-08 | 23/23 | 14 | 6/8 | 42,9 | 1,433 | 16,84 | 10,25 | 235,70 | 233,23 | 70,12 | 9,64 | 9,03 |
| 2022-09 | 21/21 | 13 | 6/7 | 46,2 | 0,868 | -6,71 | -4,16 | -87,28 | 403,02 | 93,53 | -4,78 | -5,39 |
| 2022-10 | 21/21 | 16 | 8/8 | 50,0 | 0,923 | -5,00 | -3,81 | -80,04 | 574,85 | 118,60 | -4,57 | -5,34 |
| 2022-11 | 21/21 | 15 | 7/8 | 46,7 | 0,864 | -8,52 | -6,09 | -127,80 | 572,73 | 109,97 | -6,80 | -7,51 |
| 2022-12 | 21/21 | 16 | 9/7 | 56,2 | 0,425 | -32,51 | -24,77 | -520,14 | 547,37 | 98,55 | -25,53 | -26,29 |
| 2023-01 | 20/20 | 13 | 7/6 | 53,8 | 1,190 | 10,43 | 6,78 | 135,63 | 492,27 | 82,23 | 6,13 | 5,48 |
| 2023-02 | 19/19 | 15 | 7/8 | 46,7 | 0,945 | -2,55 | -2,01 | -38,20 | 251,70 | 100,95 | -2,80 | -3,59 |
| 2023-03 | 23/23 | 15 | 8/7 | 53,3 | 0,454 | -35,74 | -23,31 | -536,05 | 780,47 | 100,30 | -23,96 | -24,61 |
| 2023-04 | 19/19 | 10 | 5/5 | 50,0 | 0,892 | -4,23 | -2,23 | -42,33 | 219,12 | 52,63 | -2,75 | -3,28 |
| 2023-05 | 22/22 | 12 | 8/4 | 66,7 | 1,283 | 5,66 | 3,09 | 67,94 | 107,86 | 44,24 | 2,54 | 2,00 |
| 2023-06 | 21/21 | 9 | 7/2 | 77,8 | 6,387 | 43,70 | 18,73 | 393,28 | 37,21 | 43,17 | 18,30 | 17,87 |
| 2023-07 | 20/20 | 9 | 5/4 | 55,6 | 0,662 | -11,39 | -5,12 | -102,50 | 197,49 | 56,01 | -5,57 | -6,02 |
| 2023-08 | 23/23 | 13 | 7/6 | 53,8 | 0,916 | -2,84 | -1,60 | -36,87 | 366,36 | 63,17 | -2,17 | -2,73 |
| 2023-09 | 20/20 | 10 | 7/3 | 70,0 | 2,482 | 16,90 | 8,45 | 168,99 | 101,85 | 38,30 | 7,95 | 7,45 |
| 2023-10 | 22/22 | 17 | 7/10 | 41,2 | 0,593 | -19,73 | -15,25 | -335,41 | 559,82 | 78,80 | -16,02 | -16,79 |
| 2023-11 | 18/21 | 8 | 5/3 | 62,5 | 4,484 | 20,45 | 9,09 | 163,62 | 46,27 | 36,21 | 8,65 | 8,20 |
| 2023-12 | 20/20 | 5 | 2/3 | 40,0 | 1,674 | 8,76 | 2,19 | 43,78 | 47,86 | 31,80 | 1,94 | 1,69 |
| 2024-01 | 21/21 | 10 | 5/5 | 50,0 | 0,495 | -15,03 | -7,16 | -150,31 | 253,91 | 52,90 | -7,63 | -8,11 |
| 2024-02 | 20/20 | 8 | 5/3 | 62,5 | 12,052 | 28,50 | 11,40 | 228,00 | 11,27 | 30,25 | 11,00 | 10,60 |
| 2024-03 | 20/20 | 10 | 7/3 | 70,0 | 1,504 | 8,55 | 4,27 | 85,47 | 169,45 | 39,92 | 3,77 | 3,27 |
| 2024-04 | 21/22 | 11 | 4/7 | 36,4 | 0,290 | -35,06 | -18,36 | -385,64 | 385,64 | 75,83 | -18,89 | -19,41 |
| 2024-05 | 22/22 | 8 | 5/3 | 62,5 | 1,357 | 6,99 | 2,54 | 55,94 | 138,90 | 60,18 | 2,18 | 1,82 |
| 2024-06 | 19/19 | 6 | 2/4 | 33,3 | 0,857 | -1,74 | -0,55 | -10,45 | 51,51 | 40,90 | -0,87 | -1,18 |
| 2024-07 | 22/22 | 13 | 8/5 | 61,5 | 1,844 | 17,13 | 10,12 | 222,63 | 157,20 | 52,28 | 9,53 | 8,94 |
| 2024-08 | 21/22 | 15 | 7/8 | 46,7 | 0,505 | -23,12 | -16,51 | -346,78 | 348,70 | 103,07 | -17,23 | -17,94 |
| 2024-09 | 20/20 | 12 | 6/6 | 50,0 | 1,300 | 8,32 | 4,99 | 99,83 | 298,84 | 60,04 | 4,39 | 3,79 |
| 2024-10 | 23/23 | 14 | 8/6 | 57,1 | 1,578 | 11,65 | 7,09 | 163,09 | 138,47 | 35,52 | 6,48 | 5,87 |
| 2024-11 | 20/20 | 11 | 7/4 | 63,6 | 1,086 | 1,66 | 0,91 | 18,26 | 178,12 | 40,66 | 0,36 | -0,19 |
| 2024-12 | 21/21 | 13 | 5/8 | 38,5 | 0,797 | -5,56 | -3,44 | -72,25 | 111,49 | 45,82 | -4,06 | -4,68 |
| 2025-01 | 20/20 | 13 | 6/7 | 46,2 | 0,715 | -6,48 | -4,21 | -84,27 | 151,31 | 71,93 | -4,86 | -5,51 |
| 2025-02 | 19/19 | 11 | 3/8 | 27,3 | 0,309 | -34,35 | -19,89 | -377,82 | 520,62 | 73,25 | -20,46 | -21,04 |
| 2025-03 | 21/21 | 15 | 9/6 | 60,0 | 2,956 | 42,25 | 30,18 | 633,70 | 170,04 | 76,38 | 29,46 | 28,75 |
| 2025-04 | 21/21 | 17 | 9/8 | 52,9 | 2,068 | 54,70 | 44,28 | 929,88 | 373,39 | 102,11 | 43,47 | 42,66 |
| 2025-05 | 21/21 | 15 | 8/7 | 53,3 | 1,046 | 1,14 | 0,82 | 17,16 | 202,18 | 55,99 | 0,10 | -0,61 |
| 2025-06 | 20/20 | 10 | 6/4 | 60,0 | 1,491 | 8,04 | 4,02 | 80,38 | 97,00 | 44,76 | 3,52 | 3,02 |
| 2025-07 | 20/22 | 7 | 3/4 | 42,9 | 0,579 | -13,55 | -4,74 | -94,83 | 149,28 | 51,55 | -5,09 | -5,44 |
| 2025-08 | 20/21 | 7 | 7/0 | 100,0 | ND | 46,00 | 16,10 | 322,03 | 0,00 | 25,14 | 15,75 | 15,40 |
| 2025-09 | 16/16 | 4 | 2/2 | 50,0 | 2,613 | 9,17 | 2,29 | 36,67 | 19,88 | 14,80 | 2,04 | 1,79 |
| 2025-10 | 18/23 | 10 | 5/5 | 50,0 | 0,870 | -3,43 | -1,91 | -34,33 | 221,80 | 68,15 | -2,46 | -3,02 |
| 2025-11 | 19/19 | 12 | 7/5 | 58,3 | 0,753 | -13,52 | -8,54 | -162,20 | 526,56 | 87,71 | -9,17 | -9,80 |
| 2025-12 | 22/22 | 8 | 2/6 | 25,0 | 0,736 | -7,38 | -2,68 | -59,04 | 204,31 | 60,62 | -3,05 | -3,41 |
