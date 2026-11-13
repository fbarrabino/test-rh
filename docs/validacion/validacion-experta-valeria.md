# Seguimiento y guion de validación experta con la psicóloga (`VAL-02`, `VAL-03`)

Documento maestro para planificar, ejecutar y registrar las sesiones de validación con la psicóloga asesora **Valeria**, contrastar los criterios del motor psicométrico y los informes redactados, y documentar el desvío respecto de la regla de seguimiento original (**D-02**).

---

## 1. Estado actual y desvío documentado respecto de D-02

- **Regla original (D-02):** realizar reuniones periódicas cada **15 días** con la profesional durante el desarrollo para validar incrementalmente reglas de corrección, umbrales, redacción de informes y experiencia de uso.
- **Desvío observado y justificación:** por disponibilidad asincrónica durante los tramos intensivos de implementación de los tres módulos (`Gestión`, `Evaluación` e `IA`) y refactorizaciones de arquitectura, no se sostuvieron las instancias quincenales regulares previstas en D-02.
- **Mitigación adoptada:** para preservar el rigor metodológico sin introducir suposiciones clínicas sin respaldo, se dejó explícito en `ADR 0006` y en `docs/relevamiento/rel-02-instrumento2-y-casos.md` qué parámetros corresponden a reglas vigentes sobre datos ficticios (`FICT-SUMA-01`, `FICT-POND-01`, `FICT-PROM-01` y los 20 casos del motor en `docs/validacion/motor.md`) y se concentró la validación en **tres sesiones estructuradas** con paquete completo ejecutable, actas basadas en [acta-plantilla.md](./acta-plantilla.md) y canalización de correcciones en `FIX-02`.
- **Estado de ejecución en repositorio:** **Preparado para ejecución con Valeria (pendiente de agenda sincrónica y firma de conformidad).**

---

## 2. Calendario de 3 sesiones de validación

| Sesión | Foco de validación | Insumos preparados | Estado |
|---|---|---|---|
| **Sesión 1** | Motor determinístico (`SUMA_SIMPLE`, `SUMA_PONDERADA`, `PROMEDIO_DIMENSION`), escalas, inversión de ítems, baremos por percentiles, redondeo (ADR 0006) e Instrumento 2 (`REL-02`). | `docs/validacion/motor.md` (20/20 casos con 0 discrepancias), `docs/relevamiento/rel-02-instrumento2-y-casos.md`, `ADR 0006`. | Preparada (pendiente de firma) |
| **Sesión 2** | Detectores de validez (`Deseabilidad social`, `Consistencia interna`, `Latencia`, `Patrón mecánico`), redacción de informes IA para reclutador y candidato (verificando ausencia de «apto/no apto») y lectura del perfil del puesto. | `ADR 0007`, pruebas `DetectoresValidezTests` y `InformesIAEndpointsTests`. | Preparada (pendiente de firma) |
| **Sesión 3** | Walkthrough punta a punta de la aplicación web en entorno local controlado + cierre de observaciones para `FIX-02` + acta final de conformidad (`VAL-03`). | Guion sección 4 de este documento + entorno PostgreSQL/Docker + usuario seed ficticio. | Preparada (pendiente de ejecución) |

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

## 4. Matriz de seguimiento de observaciones (`VAL-02` / `VAL-03`)

| ID | Sesión | Observación | Severidad | Tarea derivada | Responsable | Estado |
|---|---|---|---|---|---|---|
| `VAL-OBS-00` | Preparación | Mantener explícito que los parámetros actuales de baremo y umbrales en `docs/relevamiento/rel-02-instrumento2-y-casos.md` y `ADR 0006` usan datos ficticios hasta obtener firma clínica en Sesión 1. | Bloqueante para cierre clínico | `VAL-02` / `ADR 0006` | Facundo + Valeria | Pendiente de sesión sincrónica |
| *(Agregar nuevas filas durante Sesión 1–3)* | — | — | — | `FIX-02` | — | — |

---

## 5. Checklist de aceptación de la psicóloga

| Criterio evaluado por la profesional | Estado | Observaciones |
|---|---|---|
| El motor corrige de forma fiel las fórmulas de suma simple, suma ponderada y promedio por dimensión (`0/20` discrepancias documentadas). | `[ ] Aprobado / [ ] Con ajustes` | |
| El manejo de ítems invertidos, tramos fuera de baremo y regla de redondeo (`ADR 0006`) resulta psicológicamente consistente. | `[ ] Aprobado / [ ] Con ajustes` | |
| Los 4 detectores de validez (deseabilidad social, consistencia interna, latencia y patrón mecánico) alertan «para revisión» con explicación comprensible y sin anular automáticamente al postulante. | `[ ] Aprobado / [ ] Con ajustes` | |
| Los informes generados explican fortalezas, áreas de atención e hipótesis de entrevista sin emitir veredictos «apto / no apto». | `[ ] Aprobado / [ ] Con ajustes` | |
| El reporte devolutivo al candidato mantiene tono constructivo, comprensible y ético. | `[ ] Aprobado / [ ] Con ajustes` | |
| El flujo completo en pantalla es claro y utilizable por un reclutador y por un candidato real sin ambigüedades críticas. | `[ ] Aprobado / [ ] Con ajustes` | |

### Registro de cierre final (`VAL-03`)
- **Dictamen de validación experta:** `Pendiente de ejecución presencial / sincrónica con Valeria`
- **Fecha efectiva de cierre:** `____-__-__`
- **Firma / conformidad Valeria:** `____________________`
- **Firma coordinación técnica:** `____________________`
