# Informe final individual — Franco Barrabino (`DOC-07`)

**Proyecto:** TEST RH — plataforma de evaluación psicológica asistida por IA para selección de personal (TFI UTN)
**Autor:** Franco Barrabino · **Módulo a cargo:** M2, motor de evaluación (Evaluación/Psicometría)
**Principio rector:** *el sistema evidencia y explica; decide el reclutador. Ninguna salida es un veredicto «apto / no apto».*
**Formato de entrega:** A4, Calibri 11, márgenes 2,5 / 2 / 2,5 / 2 cm.

> **Estado de la estructura.** La plantilla oficial del Informe Final todavía no fue entregada por la docente (Ing. Vargas). Este borrador sigue la estructura del informe individual ya presentado (`docs/informes/informe-final-facundo-jauregui.md`) y la consigna de DOC-07. Cuando llegue la plantilla se reubican las secciones, sin cambiar el contenido. No se inventaron secciones propias de la cátedra.

---

## 1. Problema y solución

**Problema.** En numerosos procesos de selección de personal, los equipos de RR. HH. y reclutadores evalúan candidatos con cuestionarios psicométricos corregidos a mano o en planillas. La corrección tarda, varía según quien la hace y no deja rastro de cómo se llegó a cada número. Además, un resultado sin explicación empuja a decidir por el puntaje.

**Solución.** TEST RH separa tres cosas. El **Módulo 1 (Gestión)** maneja empresas, puestos, candidatos y postulaciones. El **Módulo 2 (Evaluación)** corrige de forma determinística y detecta sesgos de respuesta. El **Módulo 3 (IA)** redacta informes en lenguaje natural sobre datos anonimizados. El motor no usa servicios externos ni IA (regla no negociable 1), así que el mismo protocolo da siempre el mismo resultado y se puede auditar.

## 2. Mi parte: Módulo 2, motor de evaluación

Tuve a cargo los requerimientos RF-02 a RF-07 y RF-15 (dueño: Barrabino en `docs/requerimientos.md`) y sus tareas EVA-01 a EVA-06.

| Frente | Qué hice | Requisito / tarea |
|---|---|---|
| Instrumentos y baterías | Alta, edición, desactivación e importación de instrumentos (formato C-12) con baremos, claves de corrección y baterías | RF-02 · EVA-01 |
| Motor de corrección | Corrección por ítem, dimensión y total con tres estrategias, baremo con percentil y descriptor, aritmética `decimal` | RF-04 · EVA-02 |
| Ciclo de la evaluación | Asignación, respuesta, envío definitivo atómico, aislamiento por empresa | RF-03 · EVA-04 |
| Validación del motor | 20 casos ficticios calculados a mano y ejecutor con comparación exacta | RNF-07 · EVA-03 |
| Detección de sesgo | Cadena de detectores de validez (deseabilidad social, latencia, patrón mecánico, consistencia interna) | RF-07 · EVA-05 |
| Contraste con el puesto | Perfil obtenido vs. perfil requerido por dimensión | RF-06 · EVA-06 |
| Transversales | Seguridad (SEG-01), integración (INT-01), relevamiento (REL-01), diseño de BD y manual del reclutador (DOC-01, DOC-04) | — |

## 3. Decisiones de diseño y patrones aplicados

Las decisiones están en el [ADR 0006](../adr/0006-motor-de-evaluacion.md) y en los ADR 0001 a 0004 de base de datos.

- **Strategy** (`ICorrectorStrategy`). Hay una estrategia por tipo de corrección: `SUMA_SIMPLE`, `SUMA_PONDERADA` y `PROMEDIO_DIMENSION`. El tipo es configurable por instrumento (ADR 0003). Para sumar un cuarto tipo hay que agregar una clase, no tocar las existentes.
- **Template Method** (`CorrectorInstrumentoBase.Corregir`). El esqueleto es fijo: validar, puntuar ítems, puntuar dimensiones y calcular el total. La única parte variable es el hook `CalcularValorDimension`. Así las tres estrategias comparten validación, inversión de ítems y baremo.
- **Factory Method** (`CorrectorFactory.Resolver`). Elige la estrategia según el tipo del instrumento, normaliza la clave (mayúsculas, guiones, alias) y rechaza claves vacías o desconocidas. Los instrumentos se arman con el mismo criterio al importarlos.
- **State** (`Evaluacion`). Los estados son `Asignada → EnCurso → Completada → Corregida`. Cada estado es una clase que acepta o rechaza `Iniciar`, `RegistrarRespuesta`, `MarcarCompletada` y `RegistrarCorreccion`. Una operación inválida lanza `TransicionEstadoInvalidaException`; no hay `if` sobre cadenas dispersos.
- **Chain of Responsibility** (`DetectoresValidez`). Cada detector marca el protocolo si corresponde y pasa al siguiente. Los umbrales viven en la base (`UmbralValidez`), no en el código. El resultado **marca para revisión profesional; nunca invalida ni descarta** el protocolo.
- **Unit of Work** (`IUnidadDeTrabajo`). El envío definitivo corrige, cierra la evaluación, guarda los puntajes, pasa la postulación a `Evaluada` y audita, todo en una transacción.
- **DTO.** La API no expone entidades de dominio (regla 4).

Decisiones de reglas, todas documentadas en el ADR:
- Los dos límites del tramo del baremo son inclusivos, y los solapes se rechazan al configurar.
- Si ningún tramo cubre el puntaje, el percentil queda **nulo**. Nunca se inventa un percentil.
- Todo el cálculo usa `decimal` y `Math.Round(x, 2, AwayFromZero)`. Ejemplo: 17 / 8 = 2,125 → 2,13.
- No hay corrección parcial: un protocolo incompleto es un error 400 y no se persiste nada.

## 4. Dificultades, soluciones y aprendizajes

| Dificultad | Solución | Aprendizaje |
|---|---|---|
| Un puntaje que no caía en ningún tramo del baremo bloqueaba el envío | Percentil nulo en vez de excepción (`2712f38`, EVA-02). Con eso el envío y la corrección pudieron quedar en una sola operación atómica | Un caso borde necesita una regla escrita; arreglarlo en el motor sin documentarlo habría escondido el problema |
| Evaluación `Completada` sin puntajes si fallaba algo a mitad del envío | Unidad de trabajo con transacción y rollback (`fcf3f8c`); el reintento queda habilitado porque la evaluación sigue `EnCurso` | Los tests con EF Core InMemory ignoran las transacciones: la atomicidad real se probó contra PostgreSQL (`smoke-postgres.md`) |
| Fuga entre empresas: un reclutador veía o asignaba evaluaciones de otra empresa | Aislamiento por empresa y por reclutador en el servidor (`0157d23`, `1cf50d6`) y matriz rol × endpoint, con IDOR, en SEG-01 (`b032d47`) | La autorización va siempre en el servidor; la pantalla oculta pero no protege |
| Endpoints abiertos por omisión | Política de autorización por defecto y test que falla si aparece uno abierto (`2402444`, FIX-01) | Cerrar por defecto es más seguro que acordarse de cerrar cada endpoint |
| Detectores sin umbrales en las plantillas informaban «Sin umbral» | Se definieron `LATENCIA_*` y `PATRON_*` en las plantillas (`7018f7f`) y el acta VAL-04 de contraste y sesgo | Un detector sin configuración parece funcionar y no dice nada: conviene que el vacío sea visible |
| Sin psicóloga para validar los criterios | Casos ficticios calculados a mano, con derivación paso a paso y comparación exacta (`24c7bfb`, `56a56af`) | Escribir primero el resultado esperado a mano encuentra errores que el código no muestra |
| Mantener ADR, requerimientos y código alineados | Se actualizó el ADR 0006 y se tildó cada requerimiento solo con verificación (`396acee`, `6011819`) | La documentación atrasada confunde más que su ausencia |

## 5. Alcance técnico de la validación psicométrica (datos de muestra)

- **Criterio de proyecto:** TEST RH se desarrolló como **idea propia del equipo** en el marco de la cátedra (UTN FRRe), sin una empresa cliente receptora externa ni profesional psicólogo asignado para validar criterios clínicos reales.
- **Implicancia para mi módulo:** preguntas clínicas abiertas del ADR 0006 (por ejemplo, definición empírica de consistencia interna o umbrales de latencia por instrumento real) quedaron resueltas con criterios **de prueba / muestra**, documentados como tales en el ADR y basados en literatura abierta.
- **Validación ejecutada:** el motor determinístico se verificó contra **20 casos de cálculo manual** con `0 / 20` discrepancias (`docs/validacion/motor.md`, RNF-07), el contraste y sesgo en `acta-val-04-contraste-y-sesgo.md`, y el cierre técnico en `acta-cierre-escenario-ficticio.md`.
- **Límite que declaro:** la validación es técnica y de software. **Ninguna regla fue validada clínicamente por un profesional de psicología.** Al desplegarse en una organización real, el equipo adoptante debe cargar o calibrar sus instrumentos y umbrales validados.

## 6. Aportes

- **A la formación profesional:** diseñé y apliqué cinco patrones del catálogo del proyecto sobre un problema real y no solo en ejemplos. Trabajé con ADR, contratos entre módulos, commits convencionales por requerimiento y verificación antes de tildar. También aprendí a decidir y documentar con información incompleta.
- **A las organizaciones adoptantes (equipos de RR. HH. y reclutadores):** corrección reproducible y auditable, con detección de sesgos de respuesta que *marca* sin decidir. Cada puntaje se puede rastrear hasta la respuesta y la regla que lo produjo. El reclutador conserva la decisión.
- **A la comunidad:** el sistema no emite veredictos, no mezcla identidad con datos psicométricos y no envía datos personales a la IA. La persona evaluada no queda reducida a un número.

## 7. Evidencia

Repositorio: <https://github.com/fbarrabino/test-rh>. Todo el material usa datos ficticios, sin datos personales.

| Evidencia | Detalle |
|---|---|
| Commits propios | 105 de la rama `dev`, por ejemplo: `fcf3f8c` (envío atómico), `145671f` (cadena de detectores), `24c7bfb` y `56a56af` (casos de validación), `8bf83d5` (consistencia interna), `938a7a9` (contraste), `b032d47` (matriz de seguridad), `5b1cb51` (migración inicial y semilla), `bfa56f7` (manual del reclutador) |
| Pull requests | #34 (EVA-06), #37 (REL-01), #38 (SEG-01), #46 (DOC-01), #47 (DOC-04); `git log --merges` lista el resto |
| Issues | #39 a #43 (FIX-SEG-01a a e), originados en el informe de seguridad |
| ADR | `docs/adr/0006-motor-de-evaluacion.md` y ADR 0001 a 0004 |
| Contratos | `docs/arquitectura/contratos-evaluacion.md` |
| Validación | `docs/validacion/motor.md`, `acta-val-04-contraste-y-sesgo.md`, `acta-cierre-escenario-ficticio.md`, `validacion-experta-valeria.md` |
| Seguridad | `docs/seguridad/informe.md` |
| Base de datos | `docs/db/` (DER, diccionarios y documento final) |
| Manual | `docs/manuales/manual-reclutador.md` |
| Estado real | `docs/estado-implementacion.md` |

**Pendientes de este informe:** (1) plantilla oficial de la docente; (2) revisión de un compañero; (3) exportación a .docx con el formato A4 / Calibri 11 / márgenes indicados.
