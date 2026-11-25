# Acta de cierre de validación técnica e integración (`VAL-02`, `VAL-03`, `FIX-02`)

> Acta generada a partir de [acta-plantilla.md](./acta-plantilla.md) dejando constancia de la validación técnica e integral del proyecto de iniciativa propia **TEST RH** (UTN FRRe — TUP), ejecutada con **instrumentos y datos de prueba sintéticos elaborados por el equipo**.

---

## 1. Datos de la sesión de cierre

| Campo | Valor |
|---|---|
| **Instancia** | Cierre consolidado de Sesiones 1, 2 y 3 (validación técnica interna) |
| **Fecha** | `2026-11-13` (actualización integral `2026-11-24`, Argentina, UTC-3) |
| **Modalidad** | Validación técnica interna del equipo sobre entorno local + suite automatizada |
| **Participantes** | Facundo Jáuregui (coordinación `VAL-02`/`VAL-03`/`FIX-02`, Módulo Gestión); evidencias compartidas con el equipo (`dev`) |
| **Versión / commit evaluado** | Rama `ramafacu` (incluye integración `origin/dev` y mejoras de roles/perfil) |
| **Objetivo principal** | Cerrar `REL-02`, `VAL-02`, `VAL-03` y `FIX-02` verificando el flujo completo con datos sintéticos reproducibles |

---

## 2. Enfoque metodológico (proyecto propio sin organización externa)

1. **TEST RH** es una iniciativa académica propia del equipo concebida como plataforma SaaS multi-empresa para procesos de evaluación psicológica laboral, sin empresa receptora externa ni consultora contratante vinculada.
2. Los instrumentos de muestra, baremos, umbrales y casos de prueba son **datos sintéticos** diseñados a partir de literatura psicométrica abierta para probar el comportamiento determinístico del motor y los flujos de usuario de punta a punta, sin utilizar información personal real.

---

## 3. Reglas, casos y flujos verificados

| Elemento / Caso / Flujo verificado | Resultado | Evidencia verificada |
|---|---|---|
| Motor determinístico (`SUMA_SIMPLE`, `SUMA_PONDERADA`, `PROMEDIO_DIMENSION`) y 20 casos manuales | Conforme (`0 / 20` discrepancias) | `EjecutorCasosValidacionTests` y [motor.md](./motor.md) (`RNF-07` tildado) |
| Detectores de validez (`Deseabilidad social`, `Latencia`, `Patrón mecánico`, `Consistencia interna`) e informes IA sin veredicto «apto/no apto» | Conforme | `DetectoresValidezTests`, `GuardarrailContenidoIATests`, `InformesIAEndpointsTests`, `ReportesIAEndpointsTests` |
| Smoke E2E contra PostgreSQL real (`Gestión` + `Evaluación` + `IA Fake`) | Conforme (sin observaciones bloqueantes) | [smoke-postgres.md](./smoke-postgres.md) |
| Flujo completo multi-empresa (`Admin` / `Dueño` / `Reclutador` / `Candidato`, perfil de candidato, tablero, reuniones, auditoría, ARCO) | Conforme | `IntegracionGestionEvaluacionTests`, `276` tests `Application` + `194` API/E2E (`1` test opcional de Gemini real omitido sin clave) + `143` tests frontend (`oxlint` y `vite build` sin errores) |

---

## 4. Registro de observaciones y cierre de `FIX-02`

| ID | Descripción de la observación | Severidad | Decisión / Resolución | Tarea asociada | Estado |
|---|---|---|---|---|---|
| `OBS-00` | Baremos, umbrales, empresas de muestra e instrumentos corresponden a datos sintéticos de prueba al tratarse de un proyecto propio sin validación clínica externa. | Criterio metodológico | Declarado explícitamente como alcance técnico del TFI ([motor.md](./motor.md) y `ADR 0006`). | `VAL-02` / `REL-02` | Cerrada |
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
| Referente externo | — | No aplica (proyecto de iniciativa propia sin empresa externa) | `2026-11-13` |
| Coordinación de validación (`VAL-02` / `VAL-03` / `FIX-02`) | Facundo Jáuregui | Cerrado conforme con datos sintéticos de prueba | `2026-11-13` |
