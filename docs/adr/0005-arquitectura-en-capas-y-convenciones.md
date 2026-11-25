# ADR 0005 — Arquitectura en capas, convenciones REST y modelo de Gestión

## Estado
Aceptado (DOC-01, 2026-11-13). Implementado y verificado en el código y en la migración `Inicial`; los datos de instrumentos de muestra son sintéticos elaborados por el equipo.

## Contexto
- RNF-06 compromete una arquitectura en cuatro capas (presentación, aplicación, dominio y datos) junto con los patrones Repository, Unit of Work, Specification, Observer, State, Strategy, Factory Method, Template Method, Decorator, Adapter, Facade, DTO con capa de mapeo e Inyección de dependencias.
- RNF-01 exige separar los datos de identidad (`gestion`) de los psicométricos (`psicometria`) y de los de análisis (`ia`), validar la autorización en el servidor en cada solicitud y aislar estrictamente la información entre empresas clientes.
- Los tres módulos del sistema (**Gestión M1**, **Evaluación M2** e **IA M3**) se desarrollan en paralelo y se comunican únicamente mediante contratos explícitos (`C-1` a `C-12`) sin exponer entidades de dominio ni cruzar datos identificatorios hacia `psicometria` o `ia`.

## Decisión

### 1. Capas y dirección de dependencias
La solución backend (`TestRH.slnx`) se divide en cuatro proyectos con dependencias estrictas hacia adentro:

```text
TestRH.Api  ──►  TestRH.Application  ──►  TestRH.Domain
   │                    ▲
   └──► TestRH.Infrastructure ──┘ (también referencia TestRH.Domain)
```

1. **`TestRH.Domain`**: entidades de negocio, objetos de valor, estados (`State`), especificaciones (`Specification`), motor de corrección (`Strategy`, `Template Method`, `Factory Method`), detectores de validez (`Chain of Responsibility`) y eventos/observadores de dominio (`Observer`). **No referencia ningún paquete NuGet ni depende de EF Core, HTTP o IA.**
2. **`TestRH.Application`**: casos de uso (servicios de aplicación), puertos (interfaces de repositorios, `IUnidadDeTrabajo`, `ICurrentUser` y contratos entre módulos `C-1` a `C-10`), DTOs y mapeadores. Referencia únicamente `TestRH.Domain`.
3. **`TestRH.Infrastructure`**: implementaciones de persistencia sobre PostgreSQL (`AppDbContext` con EF Core y ASP.NET Core Identity), repositorios, `UnidadDeTrabajo`, emisión de JWT, adaptadores HTTP de IA y notificadores de reuniones. Referencia `TestRH.Application` y `TestRH.Domain`.
4. **`TestRH.Api`**: controladores HTTP REST, configuración de autenticación/autorización, manejo de errores con `ProblemDetails` y punto de entrada (`Program.cs`). Nunca expone entidades del dominio ni consulta `AppDbContext` directamente.

Cada proyecto organiza sus tipos en carpetas por módulo: `Auth/`, `Gestion/`, `Psicometria/`, `IA/`, `Auditoria/` y `Persistencia/`.

### 2. Un único `AppDbContext` con separación física por esquemas
- Se utiliza un único `AppDbContext` que hereda de `IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>`.
- Cada entidad se asigna explícitamente a su esquema de PostgreSQL mediante `ToTable(nombreTabla, esquema)`:
  - `gestion`: identidad, empresas, reclutadores, candidatos, puestos, perfiles requeridos, postulaciones, reuniones, consentimientos y solicitudes de derechos.
  - `psicometria`: instrumentos, dimensiones, ítems, opciones, claves, baremos, umbrales, baterías, evaluaciones, respuestas, puntajes y resultados de validez.
  - `ia`: informes de perfil, solicitudes al proveedor y reportes devolutivos.
  - `auditoria`: bitácora de auditoría de solo inserción (`BitacoraAuditoria`).
- Esto permite que `UnidadDeTrabajo` ejecute transacciones atómicas que abarcan operaciones de negocio y su registro en `auditoria.BitacoraAuditoria` sobre la misma conexión.

### 3. Convención REST (Contrato C-9)
- **Rutas**: recursos en plural bajo el prefijo `/api` (`/api/empresas`, `/api/reclutadores`, `/api/puestos`, `/api/candidatos`, `/api/postulaciones`, `/api/evaluaciones`, `/api/instrumentos`, `/api/reuniones`, `/api/solicitudes-derechos`, `/api/auditoria`).
- **Identificadores y fechas**: todos los IDs son `uuid` (`Guid`); todas las fechas se almacenan y serializan en **UTC ISO-8601**.
- **DTO y capa de mapeo**: ningún endpoint recibe ni devuelve entidades de dominio; los servicios convierten entre entidades y `record` DTOs mediante mapeadores dedicados.
- **Paginación estándar**: los listados paginados reciben `?page=1&pageSize=10` y responden con `PaginadoDto<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)`.
- **Errores**: formato estándar `ProblemDetails` (RFC 9457), usando `400 Bad Request` para validaciones de negocio, `401 Unauthorized` para solicitudes sin token válido, `403 Forbidden` cuando el rol no tiene permiso sobre la operación, `404 Not Found` cuando el recurso no existe o pertenece a otra empresa, y `409 Conflict` para duplicados o estados incompatibles.
- **Bajas lógicas**: `PATCH /api/{recurso}/{id}/estado` con `{ activa: bool }` o `{ activo: bool }`. Nunca se eliminan físicamente empresas, reclutadores, puestos, instrumentos ni candidatos.

### 4. Autenticación, autorización y aislamiento entre empresas (RNF-01)
- **Autenticación**: JWT Bearer firmado con HMAC-SHA256 (`Jwt:Key` provista por `user-secrets` o variables de entorno, nunca en código).
- **Cuatro roles**: `Administrador`, `Empresa`, `Reclutador` y `Candidato` (almacenados en `IdentityRole<Guid>`, sin duplicar columna en `Usuario`).
- **Contrato C-1 (`ICurrentUser`)**: expone en la capa de aplicación `UsuarioId`, `Rol`, `EmpresaId`, `ReclutadorId` y `CandidatoId` resueltos a partir de los claims del token y el contexto actual.
- **Regla de aislamiento 404**: cuando un usuario con rol `Empresa` o `Reclutador` solicita o intenta modificar un recurso (`Puesto`, `Reclutador`, `Postulacion`, `Evaluacion`, `Reunion`) que pertenece a otra empresa, el servidor responde **`404 Not Found`** (y no `403 Forbidden`), evitando revelar la existencia del recurso ajeno.
- **Patrón Specification**: las reglas de visibilidad por empresa y los filtros de consulta se encapsulan en objetos `ISpecification<T>` componibles (`And`, `Or`, `Not`).

### 5. Decisiones de Gestión (D-04, D-05 y D-06)
- **D-04 (`Empresa.UsuarioId`)**: `Empresa` mantiene `UsuarioId` opcional (único cuando no es nulo) para asociar una cuenta con rol `Empresa` que gestiona sus propios reclutadores y puestos.
- **D-05 (Cadena de alta de cuentas)**:
  - El `Administrador` crea y administra `Empresas` (pudiendo crear también la cuenta de acceso de rol `Empresa`), `Reclutadores` y `Puestos`.
  - El rol `Empresa` crea y administra los `Reclutadores` y `Puestos` de su propia organización.
  - El `Reclutador` da de alta `Candidatos` vinculados a una postulación de su empresa (además del flujo de autogestión por código para demostraciones).
  - El usuario `Administrador` inicial puede sembrarse al arranque desde configuración (`AdminInicial:Email` y `AdminInicial:Password` en `user-secrets` o variables de entorno), sin contraseñas en el código.
- **D-06 (Visibilidad del candidato)**: `Candidato` no pertenece a una única empresa. Un reclutador solo visualiza los candidatos que poseen al menos una `Postulacion` en un puesto de su empresa. Si al dar de alta un candidato su documento (`TipoDocumento` + `NumeroDocumento`) o correo ya existe en el sistema, se vincula a la nueva postulación de la empresa sin exponer procesos ni postulaciones de otras organizaciones.

### 6. Catálogo de valores de Gestión (D-13, definitivos)
Valores implementados en el dominio:

| Entidad.Campo | Valores admitidos | Reglas / Transiciones |
|---|---|---|
| `Postulacion.Estado` | `Registrada`, `EnEvaluacion`, `Evaluada`, `EnEntrevista`, `Cerrada` | `Registrada` → `EnEvaluacion` \| `Evaluada` \| `Cerrada`; `EnEvaluacion` → `Evaluada` \| `EnEntrevista` \| `Cerrada`; `Evaluada` → `EnEntrevista` \| `Cerrada`; `EnEntrevista` → `Cerrada`. `Cerrada` es estado final. |
| `Reunion.Estado` | `Programada`, `Reprogramada`, `Realizada`, `Cancelada` | Al crearse nace `Programada`; editar fecha/modalidad pasa a `Reprogramada`; cancelar pasa a `Cancelada` (final). |
| `Reunion.Modalidad` | `Virtual`, `Presencial` | Obligatorio al crear o modificar la reunión. |
| `SolicitudDerechos.Tipo` | `Acceso`, `Rectificacion`, `Supresion` | Según arts. 14 y 16 de la Ley 25.326. |
| `SolicitudDerechos.Estado` | `Pendiente`, `EnRevision`, `Resuelta`, `Rechazada` | `Pendiente` → `EnRevision` \| `Resuelta` \| `Rechazada`; `EnRevision` → `Resuelta` \| `Rechazada`. |
| `BitacoraAuditoria.Accion` | `Creacion`, `Modificacion`, `Consulta`, `BajaLogica`, `Anonimizacion`, `ConsentimientoRegistrado`, `EvaluacionEnviadaYCorregida`, `EnvioIABloqueado`, `EnvioIA` | Solo inserción; `Detalle` validado con guardia anti-PII (falla cerrada). |

## Consecuencias
- Los tres módulos pueden probarse de manera aislada con dobles de prueba sobre los puertos `C-1` a `C-10`.
- Ningún controlador ni servicio de `psicometria` o `ia` necesita conocer la estructura interna de `Empresa`, `Reclutador` o `Candidato`.
- Toda operación sobre datos sensibles queda trazada en `auditoria.BitacoraAuditoria` dentro de la misma unidad de trabajo.

## Requerimientos
RF-01, RF-02, RF-12, RF-13, RF-14, RF-15, RNF-01, RNF-02, RNF-06, RNF-08, RNF-09, RNF-10.
