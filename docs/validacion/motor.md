# Validación del motor de corrección (EVA-03)

> **Casos FICTICIOS calculados a mano por el equipo; aceptados por la cátedra como validación (datos ficticios autorizados el 13/11/2026).**

- **Fecha:** 12/11/2026 (`date`: `Thu Nov 12 17:02:48 -03 2026`).
- **Commit base:** `ce82a35` (rama `dev`, con EVA-02, DOC-01 y EVA-04 mergeados).
- **Motor validado:** `backend/src/TestRH.Domain/Psicometria/MotorCorreccion.cs`, sin cambios. Reglas vigentes en [ADR 0006](../adr/0006-motor-de-evaluacion.md).
- **Arnés:** `backend/tests/TestRH.Application.Tests/ValidacionMotor/`.

## Cómo está armado

| Pieza | Archivo | Qué hace |
|---|---|---|
| Instrumentos | `Instrumentos/FICT-SUMA-01.json`, `FICT-POND-01.json`, `FICT-PROM-01.json` | Uno por estrategia, en formato C-12 (`ImportarInstrumentoRequest`) con `"origen": "FICTICIO"`. Textos inventados; no usan el instrumento sembrado en migraciones, las plantillas ni tests comerciales. |
| Carga | `InstrumentosFicticios.cs` | Importa cada instrumento por el camino real, `InstrumentoService.ImportarJsonAsync`: misma validación y armado que en producción. El repositorio de prueba solo captura el instrumento creado. |
| Casos | `casos.json` | 20 casos con respuestas ítem por ítem, derivación manual paso a paso y esperado por ítem, dimensión (bruto, percentil y descriptor) y total, o el error esperado. |
| Ejecutor | `EjecutorCasosValidacionTests.cs` | `Theory` con un caso por ejecución y comparación exacta (`decimal ==`, sin tolerancia). Cada discrepancia informa caso, campo, esperado y obtenido. |

Controles adicionales del ejecutor:

- El archivo tiene exactamente 20 casos, todos con `origen` FICTICIO y con ids únicos.
- Cada caso tiene derivación y esperado completos. El percentil y el descriptor tienen que figurar siempre: `null` solo vale escrito de forma explícita. Si falta algo, el test falla y nombra el campo.
- Hay al menos 6 casos y un protocolo incompleto por estrategia.
- Cada instrumento es FICTICIO, empieza con `FICT-`, tiene de 3 a 4 dimensiones y de 6 a 12 ítems, y entra por la importación C-12.

### Instrumentos

| Código | Estrategia | Dimensiones | Ítems | Particularidades |
|---|---|---|---|---|
| FICT-SUMA-01 | SUMA_SIMPLE | 3 (ORG, COM, ADA) | 8 | Opciones de valor 1 a 5. Ítems 3, 5 y 8 invertidos. El ítem 6 tiene claves en COM y ADA. Tramos [3..6], [7..11], [12..15]. |
| FICT-POND-01 | SUMA_PONDERADA | 3 (LID, PLA, REL) | 9 | Opciones de orden 1 a 4 con valor 0 a 3, así que el orden no coincide con el valor. Pesos 2; 1,5; 1; 0,5; 2,5 y 3. Ítems 3 y 6 invertidos. Tramos con huecos de 0,5 y 1 (por ejemplo, entre 4 y 5). |
| FICT-PROM-01 | PROMEDIO_DIMENSION | 3 (EST, INI, COL) | 7 | Opciones de valor 1 a 4. Pesos 1, 3 y 7, que generan tercios, cuartos y octavos. Ítems 3 y 5 invertidos. Tramos [1..1,99], [2..2,99], [3..3,49], [3,5..4]. |

## Resultados

Los esperados se calcularon a mano antes de ejecutar el motor; ninguno se copió de su salida. La derivación de cada caso está en `casos.json`.

| Id | Instrumento | Estrategia | Qué prueba | Resultado |
|---|---|---|---|---|
| S01 | FICT-SUMA-01 | SUMA_SIMPLE | Todas las respuestas en el mínimo; ítems invertidos | Coincide |
| S02 | FICT-SUMA-01 | SUMA_SIMPLE | Todas en el máximo; límite superior de tramo (11) | Coincide |
| S03 | FICT-SUMA-01 | SUMA_SIMPLE | Límites: mínimo absoluto (3), máximo absoluto (15) e inicio de Alto (12) | Coincide |
| S04 | FICT-SUMA-01 | SUMA_SIMPLE | Tramos contiguos: 6 (fin de Bajo) y 7 (inicio de Medio) | Coincide |
| S05 | FICT-SUMA-01 | SUMA_SIMPLE | Ítem con claves en 2 dimensiones: total vigente 31, contra 26 si se sumaran los ítems | Coincide |
| S06 | FICT-SUMA-01 | SUMA_SIMPLE | Respuestas mixtas con invertidos en valores intermedios | Coincide |
| S07 | FICT-SUMA-01 | SUMA_SIMPLE | Protocolo incompleto: ítem 5 omitido (error esperado) | Coincide |
| P01 | FICT-POND-01 | SUMA_PONDERADA | Todas en el mínimo; pesos distintos e invertidos | Coincide |
| P02 | FICT-POND-01 | SUMA_PONDERADA | Todas en el máximo; límite superior absoluto (15) | Coincide |
| P03 | FICT-POND-01 | SUMA_PONDERADA | Valores entre tramos (4,5 y 3,5): percentil y descriptor null | Coincide |
| P04 | FICT-POND-01 | SUMA_PONDERADA | Límite superior de tramo en las tres dimensiones (9, 8 y 5) | Coincide |
| P05 | FICT-POND-01 | SUMA_PONDERADA | Límite inferior con decimales (9,5 y 8,5) y entero (11) | Coincide |
| P06 | FICT-POND-01 | SUMA_PONDERADA | Pesos distintos, respuestas mixtas, total decimal (21,5) | Coincide |
| P07 | FICT-POND-01 | SUMA_PONDERADA | Protocolo incompleto: ítem 7 con opción nula (error esperado) | Coincide |
| M01 | FICT-PROM-01 | PROMEDIO_DIMENSION | Todas en el mínimo; invertido con peso 3 | Coincide |
| M02 | FICT-PROM-01 | PROMEDIO_DIMENSION | Todas en el máximo; límite superior absoluto (4) e inicio de tramo (3) | Coincide |
| M03 | FICT-PROM-01 | PROMEDIO_DIMENSION | Promedio periódico redondeado hacia abajo (7/3 → 2,33) | Coincide |
| M04 | FICT-PROM-01 | PROMEDIO_DIMENSION | Redondeo en el punto medio (17/8 = 2,125 → 2,13) y total con dimensiones redondeadas (6,55, no 6,54) | Coincide |
| M05 | FICT-PROM-01 | PROMEDIO_DIMENSION | Límite inferior decimal (3,5) y punto medio (25/8 = 3,125 → 3,13) | Coincide |
| M06 | FICT-PROM-01 | PROMEDIO_DIMENSION | Protocolo incompleto: primer ítem omitido (error esperado) | Coincide |

**Resultado: 20 de 20 coinciden, sin discrepancias.** No se ajustó ningún esperado ni se modificó el motor.

### Prueba del ejecutor ante discrepancias

Para comprobar que el ejecutor falla, se alteró `casos.json` de forma temporal y después se revirtió con `git checkout`:

| Alteración | Salida del ejecutor |
|---|---|
| M04: COL esperado 2,12 (como con redondeo bancario) | `dimension COL.bruto: esperado 2.12, obtenido 2.13` |
| S05: total esperado 26 (suma de ítems) | `total: esperado 26, obtenido 31` |
| P03: se borró el `percentil` null de LID | `Caso P03 mal definido: dimensión LID: falta 'percentil' (número o null explícito)` |

Resultado de esa corrida: `Failed: 4, Passed: 22`. Fallaron los tres casos alterados y el control de estructura.

## Conclusión

Con estos 20 casos ficticios, el motor aplica las reglas vigentes del ADR 0006 sin discrepancias en las tres estrategias:

- ítem invertido como (máx + mín) − elegido, solo dentro de la dimensión;
- puntaje de ítem igual al valor elegido;
- pesos;
- promedio ponderado;
- redondeo a 2 decimales hacia afuera en el punto medio;
- tramos cerrados en ambos extremos;
- percentil y descriptor null fuera de tramo;
- total como suma de dimensiones ya redondeadas;
- error explícito ante un protocolo incompleto.

Esto muestra que el motor hace lo que el equipo entiende que debe hacer. **No muestra que esas reglas sean las correctas para los instrumentos reales.**

## Limitaciones

- **Casos y esperados del equipo:** son ficticios y los calculó el mismo equipo que escribió el motor y el ADR 0006. Si el equipo malinterpretó una regla, el motor y los esperados comparten el error y el arnés no lo detecta.
- **Instrumentos inventados:** no se probó con los instrumentos reales que provee la psicóloga (T1.1), que pueden traer escalas, inversiones o baremos distintos.
- **Huecos de baremo limitados por la importación:** C-12 rechaza huecos mayores que 1, así que solo se probaron valores entre tramos con decimales. Un valor por encima del último tramo o por debajo del primero sigue cubierto solo por `MotorCorreccionTests`.
- **Solo el motor:** el arnés llama al motor directamente. No cubre el flujo completo de envío (EVA-04), que tiene sus propios tests.
- **RNF-07, tildado por criterio de cátedra:** «20 casos manuales sin discrepancias» se da por cumplido con estos 20 casos FICTICIOS calculados a mano (20 de 20), porque la cátedra autorizó datos ficticios el 13/11/2026. La casilla se tildó en `docs/requerimientos.md` en el mismo commit que este cambio.

## Cobertura (medida el 12/11/2026)

Comando: `dotnet test tests/TestRH.Application.Tests --collect:"XPlat Code Coverage" --results-directory /tmp/cov`. Los reportes no se guardan en el repo.

| Alcance | Líneas | Ramas |
|---|---|---|
| Total medido | 54,19 % | 52,55 % |
| `TestRH.Application` | 47,60 % | 50,75 % |
| `TestRH.Domain` | 76,86 % | 57,56 % |
| `CorrectorInstrumentoBase` (`MotorCorreccion.cs`) | 97,53 % | 95,00 % |

Este comando corre solo `TestRH.Application.Tests`. El 78,39 % de `TestRH.Application` citado en [estado-implementacion.md](../estado-implementacion.md) se midió con `TestRH.Api.Tests`, que ejercita los servicios por la API.

## Preguntas abiertas para la psicóloga (ADR 0006)

1. **Inversión en el puntaje de ítem:** ¿el puntaje de nivel ítem debe mostrar el valor invertido o el elegido?
2. **Inversión con escalas no equidistantes:** con opciones 1, 2 y 4, invertir 2 da 3, que no es ningún valor de la escala. ¿Es correcto?
3. **Total:** ¿suma de dimensiones (un ítem en dos dimensiones cuenta dos veces), suma de ítems u otro criterio? Con promedios, ¿tiene sentido sumar promedios, o el total debería ser otra cosa o no existir?
4. **Borde de baremo:** ¿los tramos son cerrados en ambos extremos? ¿Qué paso usan entre tramos (1 punto, 0,01)?
5. **Redondeo:** ¿2 decimales con redondeo «hacia afuera» (2,125 → 2,13) en ítem, dimensión, total y percentil, o otro criterio?
6. **Huecos de baremo:** ¿un puntaje sin tramo debe quedar sin percentil, como hoy, o hay que exigir baremos sin huecos?
7. **Dimensión sin ítems asignados:** hoy vale 0. ¿Debe permitirse?

Cuando lleguen los casos corregidos a mano por la profesional, se cargan en este mismo arnés con `"origen": "REAL"`, y el control de origen FICTICIO se ajusta para distinguir ambos conjuntos.
