# Manual de usuario — Roles Administrador y Empresa

> **Principio rector de TEST RH:** *El sistema evidencia y explica; decide el reclutador. Ninguna salida emite un veredicto «apto / no apto» ni recomienda contratar o descartar a una persona.*

---

## 1. Introducción y acceso al sistema

Este manual explica paso a paso cómo operar **TEST RH** desde los perfiles **Administrador** y **Empresa**. Todas las pantallas verifican los permisos en el servidor al iniciar sesión, garantizando que cada organización visualice únicamente su propia información.

### Datos ficticios de ejemplo utilizados en esta guía
Para ilustrar cada procedimiento se emplean datos de demostración inventados:
- **Administrador de plataforma:** `admin.demo@testrh.local`
- **Empresa cliente:** *Norte Logística S.R.L.* (CUIT `30-71122334-9`)
- **Reclutadora de la empresa:** *Lucía Fernández* (`lucia.fernandez@nortelogistica.example`)
- **Puesto vacante:** *Coordinador de Operaciones* (`Búsqueda Q4`)
- **Candidato de prueba:** *Matías Gómez* (`matias.gomez@correo.example`)

### Inicio de sesión
1. Ingresá a la pantalla `/login`.
2. Completá tu **correo electrónico** y **contraseña**.
3. Al confirmar, el sistema redirige a `/inicio`, donde verás accesos directos acordes a tu rol y la barra de navegación superior (`Tablero`, `Postulaciones`, `Cuestionarios`, `Baterías`, `Evaluaciones`, `Reuniones`, `Gestión`, y para administradores `Solicitudes` y `Auditoría`).

---

## 2. Guía para el rol Administrador

El **Administrador** es responsable de habilitar empresas clientes, administrar cuentas de reclutadores cuando se requiere soporte centralizado, atender solicitudes de derechos sobre datos personales y auditar la actividad del sistema.

### 2.1 Alta, edición y estado de Empresas
1. En la barra superior, seleccioná **Gestión** (`/gestion/empresas`).
2. Hacé clic en **Nueva empresa**.
3. Completá **Razón social** (por ejemplo, *Norte Logística S.R.L.*) y **CUIT** (`30-71122334-9`). De forma opcional podés completar **Correo de acceso empresa (opcional)** y **Contraseña inicial empresa (opcional)** para habilitar en el mismo paso una cuenta con rol `Empresa`, o dejarlos vacíos si solo vas a dar de alta la organización.
4. Para actualizar la razón social o el CUIT, utilizá el botón **Editar** en la fila correspondiente.
5. Para suspender o reactivar el acceso operativo de una empresa sin perder su historial, usá la acción **Dar de baja** / **Reactivar**. Marcá la casilla **Mostrar de baja** junto al buscador para listar empresas dadas de baja y poder reactivarlas.

> **Nota operativa:** Una empresa dada de baja conserva su historial de evaluaciones y auditoría, pero impide nuevas operaciones por parte de sus usuarios mientras permanezca inactiva.

### 2.2 Alta, gestión y vinculación de Reclutadores (vista global)
1. Ingresá a **Gestión** y seleccioná la pestaña **Reclutadores** (`/gestion/reclutadores`).
2. Hacé clic en **Nuevo reclutador**.
3. Elegí la **Empresa** asociada (por ejemplo, *Norte Logística S.R.L.*), ingresá el nombre completo, correo electrónico y contraseña inicial, y confirmá.
4. Desde la misma tabla podés buscar (`Buscar...`), incluir cuentas inactivas con **Mostrar de baja**, editar datos o ejecutar **Dar de baja** / **Reactivar** sobre cualquier reclutador.
5. Debajo del listado principal, el panel **Reclutadores independientes sin empresa** muestra a quienes se registraron por su cuenta; elegí una empresa activa en su fila y hacé clic en **Vincular a empresa** para asociarlos conservando sus candidatos y postulaciones previas.

### 2.3 Gestión de solicitudes de derechos sobre datos personales
Las personas candidatas pueden presentar solicitudes de acceso, rectificación o supresión/anonimización de sus datos personales desde su perfil.

1. En la barra superior, abrí **Solicitudes** (`/solicitudes-derechos`).
2. Filtrá por estado (**Pendiente**, **Resuelta**, **Rechazada**) para priorizar los pedidos recibidos.
3. Revisá el tipo de solicitud y el detalle enviado por la persona solicitante:
   - **Acceso o rectificación:** verificá los datos requeridos, ejecutá las correcciones pertinentes en la sección correspondiente y registrá la respuesta administrativa.
   - **Supresión / anonimización:** al resolver favorablemente una solicitud de supresión, el sistema ejecuta de forma atómica la anonimización irreversible de los datos identificatorios del candidato (nombre, apellido, documento, teléfono y credenciales de acceso), preservando intactos los registros psicométricos anonimizados y las métricas estadísticas históricas.
4. Guardá la resolución indicando una observación clara para el solicitante. Toda resolución queda registrada automáticamente en la bitácora.

### 2.4 Consulta de la bitácora de Auditoría
1. Ingresá a **Auditoría** (`/auditoria`) desde el menú superior.
2. Utilizá los filtros disponibles:
   - **Rango de fechas** (desde / hasta).
   - **Empresa** (opcional).
   - **Usuario** o **acción ejecutada**.
3. Consultá la tabla cronológica con fecha/hora UTC, actor, rol, tipo de evento y detalle del cambio, sin datos personales expuestos innecesariamente.

---

## 3. Guía para el rol Empresa

El rol **Empresa** administra su propio equipo de reclutadores, define puestos de trabajo con sus perfiles dimensionales esperados y supervisa el avance general de sus procesos de selección.

### 3.1 Gestión de reclutadores propios
1. Ingresá a **Gestión** → **Reclutadores** (`/gestion/reclutadores`).
2. Hacé clic en **Nuevo reclutador** (la empresa queda asignada automáticamente según tu sesión).
3. Completá los datos de la persona reclutadora (por ejemplo, *Lucía Fernández*, `lucia.fernandez@nortelogistica.example`) y confirmá.
4. Podés editar información, consultar bajas previas con **Mostrar de baja** o dar de baja/reactivar cuentas cuando un miembro entre o salga del equipo.

### 3.2 Alta y administración de Puestos
1. Ingresá a **Gestión** → **Puestos** (`/gestion/puestos`).
2. Hacé clic en **Nuevo puesto**.
3. Ingresá el **Título del puesto** (ej. *Coordinador de Operaciones*), descripción resumida y confirmá (nace activo).
4. Desde el listado podés editar el puesto, usar **Mostrar de baja** para consultar puestos previos o ejecutar **Dar de baja** / **Reactivar**.

### 3.3 Configuración del perfil requerido del puesto
Cada puesto define los niveles esperados por dimensión psicológica para contrastar los resultados obtenidos por las personas evaluadas:

1. En **Gestión** → **Puestos**, localizá el puesto deseado y hacé clic en **Perfil del puesto** (`/gestion/puestos/:id/perfil`).
2. Para cada dimensión evaluada por los instrumentos de la empresa, asigná:
   - **Percentil mínimo esperado** (valor de `1` a `99`, calculado según el baremo vigente del instrumento).
   - **Peso o relevancia** de la dimensión en la lectura comparativa del puesto.
3. Guardá la configuración. Este perfil servirá como referencia visual en el tablero y en el análisis explicativo posterior, sin generar nunca automatismos de aceptación o rechazo.

### 3.4 Supervisión del Tablero, Postulaciones y Reuniones
- **Tablero comparativo (`/tablero`):** permite filtrar por puesto, candidato o etapa de postulación para consultar puntajes obtenidos, percentiles alcanzados respecto del perfil requerido e indicadores de revisión de protocolo.
- **Postulaciones (`/postulaciones`):** muestra a cada candidato vinculado a un puesto junto con su estado actual (`Registrada`, `EnEvaluacion`, `Evaluada`, `EnEntrevista`, `Cerrada`) y el acceso al envío de evaluaciones.
- **Reuniones (`/reuniones`):** permite coordinar instancias de devolución o entrevista con candidatos y reclutadores; cada programación o reprogramación dispara notificaciones automáticas a las partes involucradas.

---

## 4. Solución de errores frecuentes

| Mensaje o código HTTP | Causa habitual | Cómo resolverlo |
|---|---|---|
| **400 — Datos inválidos o campo obligatorio faltante** | CUIT con formato inválido, correo mal escrito, percentil fuera de rango (`1–99`) o texto faltante al resolver una solicitud. | Revisá los mensajes junto a cada campo y verificá que los valores numéricos estén dentro de los límites indicados. |
| **401 — Sesión expirada o credenciales incorrectas** | El token de acceso venció o la contraseña ingresada no coincide. | Cerrá sesión o volvé a ingresar tus credenciales en `/login`. |
| **403 — Sin permisos para esta operación** | Intentaste acceder a una pantalla exclusiva de Administrador (como Empresas, Auditoría o Solicitudes) desde una cuenta Empresa, o viceversa. | Utilizá una cuenta con el rol correspondiente o solicitá al Administrador el alta necesaria. |
| **404 — Recurso no encontrado** | El registro no existe o pertenece a otra empresa cliente (por aislamiento de datos el servidor oculta recursos ajenos). | Actualizá el listado principal y verificá que estés operando sobre un registro de tu propia organización. |
| **409 — Conflicto de negocio** | Correo electrónico ya registrado, empresa con CUIT duplicado, o transición de estado no permitida (por ejemplo, resolver dos veces la misma solicitud). | Buscá el registro existente en el listado o verificá su estado actual antes de reintentar la acción. |
