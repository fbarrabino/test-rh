# Contratos del módulo de Gestión (ARQ-01)

Contratos internos (puertos de `TestRH.Application`) y contratos REST (C-9) que expone el módulo de **Gestión (M1)** al resto del sistema. Decisión de arquitectura asociada: [ADR 0005](../adr/0005-arquitectura-en-capas-y-convenciones.md).

Estado: **Propuesto, pendiente de validación**.

---

## 1. Contratos internos entre módulos (`TestRH.Application`)

Ningún contrato entrega datos personales identificatorios (nombre, apellido, documento, correo, teléfono) hacia los módulos de **Evaluación (M2)** o **IA (M3)**.

### C-1 · `ICurrentUser` (GES-01)

Expone la identidad de sesión y el alcance organizacional del usuario autenticado actual.

```csharp
namespace TestRH.Application.Auth;

public interface ICurrentUser
{
    Guid? UsuarioId { get; }
    string? Rol { get; }
    Guid? EmpresaId { get; }
    Guid? ReclutadorId { get; }
    Guid? CandidatoId { get; }
    bool EstaAutenticado { get; }
}
```

### C-2 · `IPostulacionLectura` (GES-03 y GES-04)

Consumido por Evaluación (`EVA-01`, `EVA-04`) e IA (`IA-02`) para verificar la pertenencia de una postulación o de un puesto a una empresa sin exponer datos personales del candidato.

```csharp
namespace TestRH.Application.Psicometria;

public interface IPostulacionLectura
{
    Task<PostulacionLecturaDto?> ObtenerAsync(Guid postulacionId, CancellationToken ct = default);
    Task<PuestoLecturaDto?> ObtenerPuestoAsync(Guid puestoId, CancellationToken ct = default);
}

public sealed record PostulacionLecturaDto(
    Guid PostulacionId,
    Guid PuestoId,
    Guid? EmpresaId,
    Guid CandidatoId,
    Guid ReclutadorId,
    string Estado);

public sealed record PuestoLecturaDto(
    Guid PuestoId,
    Guid EmpresaId,
    bool Activo);
```

### C-3 · `IPerfilRequeridoLectura` (GES-03)

Consumido por Evaluación (`EVA-06`) para calcular el contraste entre los puntajes obtenidos por dimensión y el rango esperado para el puesto.

```csharp
namespace TestRH.Application.Gestion;

public interface IPerfilRequeridoLectura
{
    Task<IReadOnlyList<RangoDimensionRequeridoDto>> ObtenerPorPuestoAsync(Guid puestoId, CancellationToken ct = default);
}

public sealed record RangoDimensionRequeridoDto(
    string InstrumentoCodigo,
    string DimensionCodigo,
    decimal ValorMin,
    decimal ValorMax);
```

### C-4 · `IConsentimientoVerificador` (GES-05)

Consumido por Evaluación (`EVA-04`) para impedir el inicio de una evaluación si el candidato no aceptó el tratamiento de datos personales y el aviso de uso de IA de la versión vigente del texto legal.

```csharp
namespace TestRH.Application.Gestion;

public interface IConsentimientoVerificador
{
    Task<bool> TieneConsentimientoVigenteAsync(Guid candidatoId, CancellationToken ct = default);
}
```

### C-5 · `IAuditoriaRegistro` (GES-06)

Consumido por los tres módulos para registrar acciones sobre datos sensibles en `auditoria.BitacoraAuditoria`. El `UsuarioId` se obtiene automáticamente de `ICurrentUser` (o queda `null` si es una acción de sistema) y `detalle` rechaza con falla cerrada cualquier texto que contenga correos, teléfonos o documentos.

```csharp
namespace TestRH.Application.Auditoria;

public interface IAuditoriaRegistro
{
    Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default);
}
```

---

## 2. Contratos REST de Gestión hacia el frontend (C-9)

Sigue la convención C-9 definida en el ADR 0005: recursos en plural bajo `/api`, JWT Bearer, errores con `ProblemDetails`, fechas UTC ISO-8601, IDs `uuid` y respuesta `404 Not Found` para recursos de otra empresa.

### Listados paginados

`GET /api/{recurso}?page=1&pageSize=10` devuelve:

```json
{
  "items": [],
  "total": 0,
  "page": 1,
  "pageSize": 10
}
```

### Rutas de ABMC y Gestión

| Método y ruta | Roles autorizados | Cuerpo | Respuesta |
|---|---|---|---|
| `GET /api/empresas` | Administrador | — | `PaginadoDto<EmpresaDto>` |
| `POST /api/empresas` | Administrador | `{ razonSocial, cuit, emailCuenta?, passwordCuenta? }` | `201 EmpresaDto` |
| `PUT /api/empresas/{id}` | Administrador | `{ razonSocial, cuit }` | `200 EmpresaDto` |
| `PATCH /api/empresas/{id}/estado` | Administrador | `{ activa }` | `200 EmpresaDto` |
| `GET /api/reclutadores` | Administrador, Empresa | — | `PaginadoDto<ReclutadorDto>` |
| `POST /api/reclutadores` | Administrador, Empresa | `{ empresaId?, nombre, apellido, email, password }` | `201 ReclutadorDto` |
| `PUT /api/reclutadores/{id}` | Administrador, Empresa | `{ nombre, apellido }` | `200 ReclutadorDto` |
| `PATCH /api/reclutadores/{id}/estado` | Administrador, Empresa | `{ activo }` | `200 ReclutadorDto` |
| `GET /api/puestos` | Administrador, Empresa, Reclutador | — | `PaginadoDto<PuestoDto>` |
| `POST /api/puestos` | Administrador, Empresa | `{ empresaId?, titulo, descripcion }` | `201 PuestoDto` |
| `PUT /api/puestos/{id}` | Administrador, Empresa | `{ titulo, descripcion }` | `200 PuestoDto` |
| `PATCH /api/puestos/{id}/estado` | Administrador, Empresa | `{ activo }` | `200 PuestoDto` |
| `GET /api/puestos/{id}/perfil` | Administrador, Empresa, Reclutador | — | `200 PuestoDimensionDto[]` |
| `PUT /api/puestos/{id}/perfil` | Administrador, Empresa | `PuestoDimensionDto[]` | `200 PuestoDimensionDto[]` |
| `GET /api/candidatos` | Administrador, Reclutador | `?page&pageSize` (paginado) o sin `page` (lista asignable) | `PaginadoDto<CandidatoDto>` o `CandidatoAsignableDto[]` |
| `POST /api/candidatos` | Administrador, Reclutador | `{ nombre, apellido, email, password?, tipoDocumento, numeroDocumento, telefono?, puestoId }` | `201 CandidatoConPostulacionDto` |
| `PUT /api/candidatos/{id}` | Administrador, Reclutador | `{ nombre, apellido, tipoDocumento, numeroDocumento, telefono }` | `200 CandidatoDto` |
| `GET /api/postulaciones` | Administrador, Empresa, Reclutador, Candidato | `?page&pageSize&puestoId&candidatoId&estado` | `PaginadoDto<PostulacionDto>` |
| `POST /api/postulaciones` | Administrador, Reclutador | `{ puestoId, candidatoId }` | `201 PostulacionDto` |
| `PATCH /api/postulaciones/{id}/estado` | Administrador, Reclutador | `{ estado }` | `200 PostulacionDto` |
| `GET /api/tablero` | Empresa, Reclutador | `?page&pageSize&puestoId&candidato&etapa` | `PaginadoDto<FilaTableroDto>` |
| `GET /api/consentimiento/vigente` | Candidato | — | `200 EstadoConsentimientoDto` |
| `POST /api/consentimiento` | Candidato | `{ aceptaTratamientoDatos, aceptaUsoIA }` | `200 EstadoConsentimientoDto` |
| `GET /api/solicitudes-derechos` | Administrador, Candidato | `?page&pageSize&estado&tipo` | `PaginadoDto<SolicitudDerechosDto>` |
| `POST /api/solicitudes-derechos` | Candidato | `{ tipo, observaciones, rectificacion? }` | `201 SolicitudDerechosDto` |
| `PATCH /api/solicitudes-derechos/{id}` | Administrador | `{ estado, observaciones, rectificacion? }` | `200 SolicitudDerechosDto` |
| `GET /api/mis-datos/exportar` | Candidato | — | `200 ExportacionDatosCandidatoDto` |
| `GET /api/reuniones` | Administrador, Reclutador, Candidato | `?postulacionId` | `200 ReunionDto[]` |
| `POST /api/reuniones` | Reclutador | `{ postulacionId, fechaHora, modalidad }` | `201 ReunionDto` |
| `PUT /api/reuniones/{id}` | Reclutador | `{ fechaHora, modalidad }` | `200 ReunionDto` |
| `DELETE /api/reuniones/{id}` | Reclutador | — | `200 ReunionDto` (estado `Cancelada`) |
| `GET /api/auditoria` | Administrador | `?page&pageSize&entidad&usuarioId&desde&hasta` | `PaginadoDto<EntradaAuditoriaDto>` |

---

## 3. Ejemplos de respuesta (FICTICIOS)

### `EmpresaDto`
```json
{
  "id": "11111111-1111-1111-1111-111111111111",
  "razonSocial": "FICTICIO Consultora Austral S.A.",
  "cuit": "30-71234567-9",
  "activa": true,
  "fechaAlta": "2026-10-20T12:00:00Z"
}
```

### `PuestoDimensionDto[]`
```json
[
  {
    "instrumentoCodigo": "CPS-FICT",
    "dimensionCodigo": "ORG",
    "valorMin": 40,
    "valorMax": 85
  }
]
```
