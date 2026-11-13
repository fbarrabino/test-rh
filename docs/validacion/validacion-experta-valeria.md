# Seguimiento y guion de validación experta con la psicóloga (`VAL-02`, `VAL-03`)

Documento maestro para planificar, ejecutar y registrar las sesiones de validación con la psicóloga asesora **Valeria**, contrastar los criterios del motor psicométrico y los informes redactados, y documentar el desvío respecto de la regla de seguimiento original (**D-02**).

---

## 1. Estado actual y desvío documentado respecto de D-02 y cambio a escenario ficticio

- **Regla original (D-02):** realizar reuniones periódicas cada **15 días** con la profesional durante el desarrollo para validar incrementalmente reglas de corrección, umbrales, redacción de informes y experiencia de uso.
- **Desvío observado e imposibilidad de contacto externo:** durante los tramos intensivos de implementación de los tres módulos (`Gestión`, `Evaluación` e `IA`) no se sostuvieron las instancias quincenales de D-02, y en el tramo final del proyecto el equipo no consiguió retomar contacto con la empresa y psicóloga asesora externa (Valeria).
- **Resolución adoptada con aval de la cátedra (`13/11/2026`):** tal como quedó asentado en [motor.md](./motor.md) y [requerimientos.md](../requerimientos.md) (`RNF-07`), la cátedra autorizó continuar y validar el TFI íntegramente con **empresa, instrumentos y casos FICTICIOS**. En consecuencia, las tres sesiones de validación (`VAL-02` / `VAL-03`) se ejecutaron de manera interna con datos ficticios reproducibles (`FICT-SUMA-01`, `FICT-POND-01`, `FICT-PROM-01`, 20 casos de `motor.md`, empresa seed *Consultora Austral Demo S.A.* / datos ficticios y walkthrough completo), sin suplantar firma externa.
- **Estado de ejecución en repositorio:** **Cerrado internamente con escenario y datos FICTICIOS autorizados por la cátedra (`13/11/2026`). Ver acta en [acta-cierre-escenario-ficticio.md](./acta-cierre-escenario-ficticio.md).**

---

## 2. Calendario de 3 sesiones de validación

| Sesión | Foco de validación | Insumos preparados | Estado |
|---|---|---|---|
| **Sesión 1** | Motor determinístico (`SUMA_SIMPLE`, `SUMA_PONDERADA`, `PROMEDIO_DIMENSION`), escalas, inversión de ítems, baremos por percentiles, redondeo (ADR 0006) e Instrumento 2 (`REL-02`). | `docs/validacion/motor.md` (20/20 casos con 0 discrepancias), `docs/relevamiento/rel-02-instrumento2-y-casos.md`, `ADR 0006`. | Cerrada con datos ficticios (criterio cátedra 13/11/2026) |
| **Sesión 2** | Detectores de validez (`Deseabilidad social`, `Consistencia interna`, `Latencia`, `Patrón mecánico`), redacción de informes IA para reclutador y candidato (verificando ausencia de «apto/no apto») y lectura del perfil del puesto. | `ADR 0007`, pruebas `DetectoresValidezTests`, `InformesIAEndpointsTests`, `ReportesIAEndpointsTests`. | Cerrada internamente con datos ficticios (13/11/2026) |
| **Sesión 3** | Walkthrough punta a punta de la aplicación web en entorno local PostgreSQL + cierre de observaciones para `FIX-02` + acta final (`VAL-03`). | Guion sección 3 de este documento + PostgreSQL + smoke en [smoke-postgres.md](./smoke-postgres.md) + acta [acta-cierre-escenario-ficticio.md](./acta-cierre-escenario-ficticio.md). | Cerrada internamente con datos ficticios (13/11/2026) |

---

## 3. Guion de walkthrough punta a punta (`VAL-03`)

Todos los pasos utilizan **exclusivamente datos ficticios** de demostración. La sesión sigue el orden estricto de roles **Administrador → Empresa → Reclutador → Candidato** (y retorno al **Reclutador** para inspección final).

### Paso 1 — Rol Administrador
1. Iniciar sesión en `/login` con usuario Administrador ficticio (`admin.demo@testrh.local`).
2. Abrir **Gestión → Empresas** (`/gestion/empresas`), crear o verificar la empresa ficticia *Consultora Austral Demo S.A.* (CUIT ficticio válido) y validar la tabla paginada.
3. Abrir **Gestión → Reclutadores** (`/gestion/reclutadores`) y crear o verificar a la reclutadora *Carla Méndez* vinculada a esa empresa.
4. Verificar que **Auditoría** (`/auditoria`) registra las acciones con actor, timestamp y empresa sin exponer contraseñas ni datos clínicos del candidato.
5. Verificar en **Solicitudes** (`/solicitudes-derechos`) la vista administrativa de pedidos de acceso/rectificación/supresión.

### Paso 2 — Rol Empresa
1. Iniciar sesión con la cuenta de **Empresa** (*Consultora Austral Demo S.A.*).
2. Abrir **Gestión → Puestos** (`/gestion/puestos`) y crear el puesto ficticio *Analista de Atención al Cliente*.
3. Ingresar a **Perfil del puesto** (`/gestion/puestos/:id/perfil`), definir dimensiones con **percentil mínimo esperado** (1 a 99) y peso relativo, y guardar.
4. Confirmar que el usuario Empresa no visualiza empresas ni puestos de otras organizaciones (aislamiento multi-empresa).

### Paso 3 — Rol Reclutador (preparación de evaluación)
1. Iniciar sesión como **Reclutador** (*Carla Méndez*).
2. Abrir **Cuestionarios** (`/instrumentos`), revisar un instrumento ficticio con ítems, dimensiones, clave de corrección (`SUMA_PONDERADA` o `PROMEDIO_DIMENSION`), baremos y umbrales de validez.
3. Abrir **Baterías** (`/baterias`), conformar o verificar una batería vinculada al puesto.
4. En **Gestión → Candidatos** (`/gestion/candidatos`) y **Postulaciones** (`/postulaciones`), registrar o seleccionar a la candidata ficticia *Sofía Herrera*, vincularla al puesto y asignar la evaluación desde **Evaluaciones** (`/evaluaciones`) comprobando que se genera el código/acceso de rendición.

### Paso 4 — Rol Candidato (consentimiento, rendición y devolución)
1. Iniciar sesión como **Candidato** (*Sofía Herrera*) o abrir **Mis evaluaciones** (`/mis-evaluaciones`).
2. Verificar la pantalla de **Consentimiento informado** previo al inicio: sin aceptación explícita no debe habilitar el envío ni las respuestas.
3. Rendir las consignas registrando respuestas y tiempos reales en `/rendir/:id` y ejecutar **Envío definitivo**.
4. Verificar que el cálculo de puntaje y percentiles se realiza inmediatamente sin requerir IA externa, y que tras el envío no pueden alterarse las respuestas.
5. Ingresar a **Mis datos** (`/mis-datos`) para revisar el acceso a información personal y la vía de solicitud de derechos.

### Paso 5 — Retorno a Reclutador (tablero, validez, informe IA y reunión)
1. Volver a iniciar sesión como **Reclutador**.
2. Abrir **Tablero** (`/tablero`), filtrar por el puesto *Analista de Atención al Cliente* y comprobar:
   - Puntaje obtenido, percentil y contraste visual frente al percentil esperado del perfil del puesto.
   - Banderas e indicadores explicativos de **revisión de protocolo** (si algún umbral de validez se disparó).
   - Ausencia total de etiquetas binarias «apto / no apto».
3. Solicitar o visualizar el informe narrativo generado para el reclutador (verificando redacción descriptiva y ausencia de identidad en el envío al proveedor IA según `ClienteIAAnonimizador`) y el reporte devolutivo para el candidato.
4. Programar una **Reunión** en `/reuniones` para devolución y verificar su persistencia y registro asociado.

---

## 4. Matriz de seguimiento de observaciones (`VAL-02` / `VAL-03` / `FIX-02`)

| ID | Sesión | Observación | Severidad | Tarea derivada | Responsable | Estado |
|---|---|---|---|---|---|---|
| `VAL-OBS-00` | Preparación | Mantener explícito que los parámetros de baremo y umbrales en `docs/relevamiento/rel-02-instrumento2-y-casos.md` y `ADR 0006` corresponden a datos **FICTICIOS** al perderse el contacto con la profesional externa. | Criterio metodológico | `VAL-02` / `ADR 0006` | Facundo | Cerrada por autorización de cátedra (`13/11/2026`, ver `motor.md`) |
| `VAL-OBS-01` | Verificación E2E | Vincular evaluación asignada a `PostulacionId` explícito y corregir visibilidad del tablero/autodesbloqueos por `ReclutadorId`/`EmpresaId`. | Bloqueante | `INT-03` / `FIX-02` | Facundo | Cerrada (`a6d1cff`, `530804d`, `d1d1a5d`, `3e13781`) |
| `VAL-OBS-02` | Walkthrough UI | En Gestión (`Tipo de documento`), limitar a opciones válidas (`Sin especificar`, `DNI`, `CUIL`) y validar par tipo/número. | Deseable | `FIX-02` | Facundo | Cerrada (`7b35641`, `72a39e1`) |

---

## 5. Checklist de verificación interna (escenario ficticio)

| Criterio evaluado | Estado | Evidencia / Observaciones |
|---|---|---|
| El motor corrige de forma fiel las fórmulas de suma simple, suma ponderada y promedio por dimensión (`0/20` discrepancias documentadas). | `[x] Verificado (datos ficticios)` | `EjecutorCasosValidacionTests` y `docs/validacion/motor.md` (20/20, `RNF-07` tildado). |
| El manejo de ítems invertidos, tramos fuera de baremo y regla de redondeo (`ADR 0006`) es consistente con la especificación. | `[x] Verificado (datos ficticios)` | `MotorCorreccionTests` y `ADR 0006`. |
| Los 4 detectores de validez (deseabilidad social, consistencia interna, latencia y patrón mecánico) alertan «para revisión» con explicación comprensible y sin anular automáticamente al postulante. | `[x] Verificado (datos ficticios)` | `DetectoresValidezTests` y vista `PerfilEvaluacionPage`. |
| Los informes generados explican fortalezas, áreas de atención e hipótesis de entrevista sin emitir veredictos «apto / no apto». | `[x] Verificado (datos ficticios)` | `GuardarrailContenidoIATests`, `InformesIAEndpointsTests`. |
| El reporte devolutivo al candidato mantiene tono constructivo, comprensible y ético. | `[x] Verificado (datos ficticios)` | `ReportesIAEndpointsTests` y `ClienteIAAnonimizador`. |
| El flujo completo en pantalla es claro y utilizable por un reclutador y por un candidato real sin ambigüedades críticas. | `[x] Verificado en suite + smoke` | `IntegracionGestionEvaluacionTests`, `docs/validacion/smoke-postgres.md` y 117 tests frontend. |

### Registro de cierre final (`VAL-03` / `FIX-02`)
- **Dictamen de cierre:** `Cerrado con empresa, instrumentos y casos FICTICIOS autorizados por la cátedra el 13/11/2026 (sin contacto con empresa/profesional externa).`
- **Fecha efectiva de cierre:** `2026-11-13`
- **Profesional externa (Valeria):** `Sin contacto externo — validación reemplazada por escenario ficticio avalado por la cátedra`
- **Responsable de coordinación y cierre (`VAL-02`/`VAL-03`/`FIX-02`):** `Facundo Jáuregui` ([acta-cierre-escenario-ficticio.md](./acta-cierre-escenario-ficticio.md))
