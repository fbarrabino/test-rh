# Contratos REST de Gestión hacia el frontend

Estado: **Propuesto** por el consumidor (Lautaro, GES-11) para trabajar contra mocks. El proveedor (Facundo, GES-01 a GES-04) lo confirma o lo ajusta y actualiza este archivo; si cambia, se avisa en la tarea del consumidor el mismo día (subpágina «Contratos entre módulos»).

Sigue C-9: recursos en plural, JWT Bearer, errores con ProblemDetails (validación: `errors` por campo), fechas UTC ISO-8601, ids uuid y 404 para recursos de otra empresa. Base: `/api`. Los campos salen de `docs/db/diccionario-gestion.md`. La autorización por rol y por empresa la decide siempre el servidor con C-1; el frontend solo oculta lo que el rol no puede usar.

## Listados paginados (C-9)

`GET /{recurso}?page=1&pageSize=10&q=texto` → `{ items: T[], total: number, page: number, pageSize: number }`. Empresa y Reclutador reciben solo lo de su empresa. `q` es opcional: filtra por los campos de texto del recurso sin distinguir mayúsculas, y `total` cuenta solo lo filtrado.

## Bajas

Bajas lógicas con `PATCH /{recurso}/{id}/estado`, igual que `PATCH /instrumentos/{id}/estado`. Responden 200 con el DTO actualizado. Candidato no tiene baja acá: se suprime por anonimización (RF-15, ADR 0004).

## Rutas

| Método y ruta | Roles | Cuerpo | Respuesta |
|---|---|---|---|
| `GET /empresas` | Administrador | — | Paginado de `EmpresaDto` |
| `POST /empresas` | Administrador | `{ razonSocial, cuit }` | 201 `EmpresaDto` |
| `PUT /empresas/{id}` | Administrador | `{ razonSocial, cuit }` | 200 `EmpresaDto` |
| `PATCH /empresas/{id}/estado` | Administrador | `{ activa }` | 200 `EmpresaDto` |
| `GET /reclutadores` | Administrador, Empresa | — | Paginado de `ReclutadorDto` |
| `POST /reclutadores` | Administrador, Empresa | `{ empresaId?, nombre, apellido, email, password }` | 201 `ReclutadorDto` |
| `PUT /reclutadores/{id}` | Administrador, Empresa | `{ nombre, apellido }` | 200 `ReclutadorDto` |
| `PATCH /reclutadores/{id}/estado` | Administrador, Empresa | `{ activo }` | 200 `ReclutadorDto` |
| `GET /puestos` | Administrador, Empresa | — | Paginado de `PuestoDto` |
| `POST /puestos` | Administrador, Empresa | `{ empresaId?, titulo, descripcion }` | 201 `PuestoDto` |
| `PUT /puestos/{id}` | Administrador, Empresa | `{ titulo, descripcion }` | 200 `PuestoDto` |
| `PATCH /puestos/{id}/estado` | Administrador, Empresa | `{ activo }` | 200 `PuestoDto` |
| `GET /puestos/{id}/perfil` | Administrador, Empresa | — | `PuestoDimensionDto[]` |
| `PUT /puestos/{id}/perfil` | Administrador, Empresa | `PuestoDimensionDto[]` (reemplaza el perfil completo) | 200 `PuestoDimensionDto[]` |
| `GET /candidatos?page&pageSize` | Administrador, Reclutador | — | Paginado de `CandidatoDto` |
| `PUT /candidatos/{id}` | Administrador | `{ nombre, apellido, tipoDocumento, numeroDocumento, telefono }` | 200 `CandidatoDto` |

`empresaId` en los altas solo lo manda el Administrador; para el rol Empresa la toma el servidor de C-1.

**Alta de reclutador:** crea la cuenta (rol Reclutador) con una contraseña inicial que define quien da el alta. Es la alternativa al registro público con rol Reclutador que hoy acepta `POST /auth/registro` (hallazgo de seguridad a resolver en GES-01).

**Perfil del puesto (RF-02, RF-06):** `instrumentoCodigo` y `dimensionCodigo` se validan contra C-8 (`ICatalogoInstrumentos`); `valorMin <= valorMax`. El editor toma las opciones de `GET /instrumentos/catalogo` (C-8) y valida en el cliente rango 0 a 100, mínimo no mayor que máximo y dimensión no repetida (PK compuesta); los errores del servidor con clave `perfil[i]` se muestran en la fila `i`. La escala es la misma que use el contraste de EVA-06 (propuesta: percentil 0 a 100, ver `contratos-evaluacion.md`).

```ts
type Paginado<T> = { items: T[]; total: number; page: number; pageSize: number }

type EmpresaDto = { id: string; razonSocial: string; cuit: string; activa: boolean; fechaAlta: string }
type ReclutadorDto = { id: string; empresaId: string; empresaRazonSocial: string; nombre: string; apellido: string; email: string; activo: boolean }
type PuestoDto = { id: string; empresaId: string; empresaRazonSocial: string; titulo: string; descripcion: string; activo: boolean; dimensionesPerfil: number }
type PuestoDimensionDto = { instrumentoCodigo: string; dimensionCodigo: string; valorMin: number; valorMax: number }
type CandidatoDto = {
  id: string; usuarioId: string; email: string
  nombre: string | null; apellido: string | null
  tipoDocumento: string | null; numeroDocumento: string | null; telefono: string | null
  anonimizado: boolean
}
```

### Para acordar con el proveedor

1. **`GET /candidatos` ya existe** (asignación de evaluaciones, Facundo) y devuelve un arreglo sin paginar de `CandidatoAsignableDto`. La propuesta pagina el recurso según C-9; hay que acordar si la asignación pasa a `GET /candidatos/asignables` o si consume la versión paginada. Mientras tanto, la ruta falsa responde paginado solo cuando el pedido trae `page`.
2. `ReclutadorDto.email` y `CandidatoDto.email` salen del `Usuario` asociado.
3. `PuestoDto.dimensionesPerfil` (cantidad de filas de `PuestoDimension`) es un campo calculado para la grilla.
4. `GET /instrumentos/catalogo` hoy solo admite Reclutador y Administrador; el rol Empresa, que edita el perfil del puesto, recibiría 403. Hay que sumarlo a ese endpoint o exponer el catálogo desde Gestión.
5. Las claves de `errors` en ProblemDetails deben coincidir con el nombre del campo del cuerpo (se comparan sin distinguir mayúsculas) para que el frontend las muestre junto al control; las que no coinciden van al aviso general.

Datos FICTICIOS y rutas falsas: `frontend/src/api/mocks/gestionFicticia.ts` (incluye un catálogo C-8 ficticio), activas con `VITE_API_MOCKS=true`. Se quitan en la integración (INT-03).
