# Acta de cierre de validación en escenario ficticio (`VAL-02`, `VAL-03`, `FIX-02`)

> Acta generada a partir de [acta-plantilla.md](./acta-plantilla.md) dejando constancia formal del cierre con **empresa y datos FICTICIOS autorizados por la cátedra el 13/11/2026**, ante la imposibilidad de retomar contacto con la empresa/profesional asesora externa originalmente prevista.

---

## 1. Datos de la sesión de cierre

| Campo | Valor |
|---|---|
| **Instancia** | Cierre consolidado de Sesiones 1, 2 y 3 (escenario ficticio) |
| **Fecha** | `2026-11-13` (Argentina, UTC-3) |
| **Modalidad** | Validación técnica interna del equipo sobre entorno local + suite automatizada |
| **Participantes** | Facundo Jáuregui (coordinación `VAL-02`/`VAL-03`/`FIX-02`, Módulo Gestión); evidencias compartidas con el equipo (`dev`) |
| **Versión / commit evaluado** | Rama `ramafacu` · Commit base `4559bf6` (incluye `origin/dev` con PR #27, #28, #29 y #30) |
| **Objetivo principal** | Cerrar `REL-02`, `VAL-02`, `VAL-03` y `FIX-02` aplicando el criterio de cátedra de trabajar integralmente con datos ficticios |

---

## 2. Desvío documentado (`D-02` y contacto externo)

1. Durante el desarrollo intensivo en paralelo de los tres módulos (`Gestión`, `Evaluación` e `IA`), no se sostuvieron reuniones quincenales con la psicóloga asesora (**D-02**).
2. Hacia el cierre del proyecto no se logró retomar contacto con la organización y profesional externa.
3. El `13/11/2026`, la cátedra autorizó utilizar datos e instrumentos **FICTICIOS** para la validación del sistema (ya reflejado en [motor.md](./motor.md) y [requerimientos.md](../requerimientos.md) commit `6011819`). En consecuencia, todas las empresas, puestos, candidatos, cuestionarios y casos de prueba de este documento y del sistema son **explícitamente ficticios** y no se consigna ninguna firma de terceros.

---

## 3. Reglas, casos y flujos verificados

| Elemento / Caso / Flujo verificado | Resultado | Evidencia verificada |
|---|---|---|
| Motor determinístico (`SUMA_SIMPLE`, `SUMA_PONDERADA`, `PROMEDIO_DIMENSION`) y 20 casos manuales | Conforme (`0 / 20` discrepancias) | `EjecutorCasosValidacionTests` y [motor.md](./motor.md) (`RNF-07` tildado) |
| Detectores de validez (`Deseabilidad social`, `Latencia`, `Patrón mecánico`, `Consistencia interna`) e informes IA sin veredicto «apto/no apto» | Conforme | `DetectoresValidezTests`, `GuardarrailContenidoIATests`, `InformesIAEndpointsTests`, `ReportesIAEndpointsTests` |
| Smoke E2E contra PostgreSQL real (`Gestión` + `Evaluación` + `IA Fake`) | Conforme (sin observaciones bloqueantes) | [smoke-postgres.md](./smoke-postgres.md) |
| Flujo completo `Admin → Empresa → Reclutador → Candidato → Reclutador` (multi-tenancy, tablero, reuniones, auditoría, ARCO) | Conforme | `IntegracionGestionEvaluacionTests`, 264 tests `Application` + 155 API/E2E (`1` test opcional de Gemini real omitido sin clave) + 117 tests frontend (`oxlint` y `vite build` sin errores) |

---

## 4. Registro de observaciones y cierre de `FIX-02`

| ID | Descripción de la observación | Severidad | Decisión / Resolución | Tarea asociada | Estado |
|---|---|---|---|---|---|
| `OBS-00` | Datos de baremos, umbrales y empresa corresponden a escenario **FICTICIO** al no haber contacto externo. | Criterio metodológico | Documentado explícitamente según autorización de cátedra del `13/11/2026`. | `VAL-02` / `REL-02` | Cerrada |
| `OBS-01` | Evaluaciones autodesbloqueadas y vínculo explícito con `PostulacionId` no visibles o desalineados para el reclutador en tablero sin empresa. | Bloqueante | Corregido `Evaluacion.Autodesbloqueada`, `PorReclutadorSinEmpresaSpecification` y acceso directo desde tablero (`a6d1cff`, `530804d`, `d1d1a5d`, `3e13781`). | `INT-03` / `FIX-02` | Cerrada |
| `OBS-02` | El campo `Tipo de documento` admitía texto libre en lugar de opciones acotadas. | Deseable | Convertido a selector (`Sin especificar`, `DNI`, `CUIL`) con validación de par tipo/número (`7b35641`, `72a39e1`). | `FIX-02` | Cerrada |

---

## 5. Decisiones y verificación del principio rector

- **Validación del principio rector:** *Se confirma que ninguna pantalla, contraste ni informe emite veredicto automático «apto / no apto»; el sistema evidencia y explica para decisión del reclutador.* **Sí.**
- **Estado de `FIX-02`:** Sin defectos críticos abiertos en Gestión ni en la integración con Evaluación e IA.

---

## 6. Conformidad de cierre

| Rol | Responsable | Estado | Fecha |
|---|---|---|---|
| Profesional asesora externa | — | No aplica (sin contacto externo; cerrado con escenario ficticio avalado por la cátedra el `13/11/2026`) | `2026-11-13` |
| Coordinación de validación (`VAL-02` / `VAL-03` / `FIX-02`) | Facundo Jáuregui | Cerrado conforme con datos ficticios | `2026-11-13` |
