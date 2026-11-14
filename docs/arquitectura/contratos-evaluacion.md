# Contratos del módulo de Evaluación (M2)

Contratos que publica el módulo de Evaluación: los internos (puertos de `TestRH.Application`) y los REST hacia el frontend. Decisiones de fondo: [ADR 0006](../adr/0006-motor-de-evaluacion.md) y [ADR 0005](../adr/0005-arquitectura-en-capas-y-convenciones.md).

Estado, relevado sobre `dev` en `eea6ee4`:

| Contrato | Estado |
|---|---|
| C-6 interno (`IPerfilCalculadoLectura`) | **Provisorio** hasta EVA-06: lo implementa `PerfilCalculadoProvisorio` (`backend/src/TestRH.Infrastructure/IA/Provisorios.cs`). |
| C-6 REST (`GET /evaluaciones/{id}/perfil`) | **Propuesto** por el consumidor (Lautaro, EVA-08) y ajustado abajo por el proveedor. No existe en el backend: el frontend lo consume solo con `VITE_API_MOCKS=true`. |
| C-8 (`ICatalogoInstrumentos`) | **Real.** |
| C-10 (`IEstadoEvaluacionLectura`) | **Real.** |
| C-12 (importación JSON de instrumentos) | **Real.** |
| Validez del protocolo (REST) | **Real** (EVA-05). |

Proveedor: Franco (EVA-01 a EVA-06). Si una firma cambia, se actualiza este archivo y se avisa en la tarea del consumidor el mismo día (subpágina «Contratos entre módulos»).

Los REST siguen C-9: JWT Bearer, errores con ProblemDetails, fechas UTC ISO-8601, ids uuid, 404 para recursos de otra empresa o de otra postulación. Base: `/api`. Los campos salen del diccionario de datos (`docs/db/diccionario-psicometria.md`, `diccionario-gestion.md`).

Rutas abreviadas: `App/` = `backend/src/TestRH.Application/`, `Inf/` = `backend/src/TestRH.Infrastructure/`, `Api/` = `backend/src/TestRH.Api/`.

## 1. Contratos internos

Ningún contrato interno de Evaluación devuelve nombre, documento ni correo (ADR 0001).

### C-6 · `IPerfilCalculadoLectura` (proveedor: EVA-06; hoy provisorio)

Perfil ya calculado de una evaluación, para el módulo de IA. Firmas reales (`App/IA/PuertosIA.cs` y `App/IA/ContratosIA.cs`):

```csharp
namespace TestRH.Application.IA;

public interface IPerfilCalculadoLectura
{
    /// <summary>Null si la evaluación no existe.</summary>
    Task<PerfilCalculadoIA?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default);
}

public sealed record PerfilCalculadoIA(
    bool Corregida,
    IReadOnlyList<DimensionAnonimaIA> Dimensiones,
    IReadOnlyList<MarcaValidezIA> MarcasValidez);

public sealed record DimensionAnonimaIA(
    string Codigo,
    string Nombre,
    decimal ValorBruto,
    decimal? Percentil,
    string? Descriptor,
    decimal? RequeridoMinimo = null,
    decimal? RequeridoMaximo = null,
    string? Estado = null);

public sealed record MarcaValidezIA(string Detector, bool Superado);
```

- **Variante para el reporte devolutivo** (RF-11): `EntradaReporteIA.DesdePerfil(PerfilCalculadoIA)` copia solo código, nombre, valor bruto, percentil y descriptor (`DimensionReporteIA`). No lleva rango requerido, estado ni marcas.
- **Consumidor:** `ServicioAnalisisIA` (informe y reporte).
- **Implementación vigente (EVA-06):** `ServicioPerfil` (`App/Psicometria/ServicioPerfil.cs`), registrada en `Api/Program.cs`; completa rango requerido, estado y marcas de validez. Reemplazó al provisorio, ya retirado. Lo que sigue describe el provisorio anterior: Toma los puntajes de nivel dimensión de la evaluación y vuelve a buscar el descriptor en el baremo. Hoy:
  - `RequeridoMinimo`, `RequeridoMaximo` y `Estado` quedan en `null` (no hay contraste);
  - `MarcasValidez` va siempre vacía, aunque `ResultadoValidez` ya existe (EVA-05);
  - `Corregida` es `Estado == Corregida`.
- **EVA-06** la reemplaza registrando la implementación real antes de `services.AgregarIA(config)` (`Inf/DependencyInjection.cs`), porque `TryAdd` no pisa un registro previo.

### C-8 · `ICatalogoInstrumentos`

Catálogo de dimensiones vigentes, para Gestión. Firmas reales (`App/Psicometria/PuertosPsicometria.cs` y `PsicometriaDtos.cs`):

```csharp
namespace TestRH.Application.Psicometria;

public interface ICatalogoInstrumentos
{
    Task<IReadOnlyList<InstrumentoCatalogoDto>> ListarCatalogoVigenteAsync(CancellationToken ct = default);
    Task<bool> ExisteDimensionVigenteAsync(string instrumentoCodigo, string dimensionCodigo, CancellationToken ct = default);
}

public sealed record InstrumentoCatalogoDto(
    Guid Id,
    string Codigo,
    string Nombre,
    int Version,
    IReadOnlyList<DimensionCatalogoDto> Dimensiones);

public sealed record DimensionCatalogoDto(string Codigo, string Nombre);
```

- **Implementación:** `InstrumentoService` (sección «Contrato C-8»), registrada en `Api/Program.cs`.
- **Semántica:**
  - `ListarCatalogoVigenteAsync` devuelve, por cada código, la versión activa más alta, ordenada por código y con las dimensiones ordenadas por código.
  - `ExisteDimensionVigenteAsync` busca sobre ese catálogo, sin distinguir mayúsculas y con `Trim`.
- **Consumidor:** `GestionService` valida con `ExisteDimensionVigenteAsync` cada dimensión del perfil requerido de un puesto.
- **REST:** `GET /api/instrumentos/catalogo` → 200 `InstrumentoCatalogoDto[]`. Roles: Reclutador y Administrador (atributo de clase de `InstrumentosController`).

### C-10 · `IEstadoEvaluacionLectura`

Estado de las evaluaciones de una postulación, para Gestión e IA. Firmas reales (`App/Psicometria/PuertosPsicometria.cs` y `PsicometriaDtos.cs`):

```csharp
namespace TestRH.Application.Psicometria;

public interface IEstadoEvaluacionLectura
{
    Task<IReadOnlyList<EstadoEvaluacionPostulacionDto>> ObtenerPorPostulacionAsync(Guid postulacionId, CancellationToken ct = default);
    Task<Guid?> ObtenerPostulacionDeEvaluacionAsync(Guid evaluacionId, CancellationToken ct = default);
    Task<bool> EsAutodesbloqueadaAsync(Guid evaluacionId, CancellationToken ct = default) => Task.FromResult(false);
}

public sealed record EstadoEvaluacionPostulacionDto(
    Guid EvaluacionId,
    Guid PostulacionId,
    string Estado,
    DateTime FechaAsignacion,
    DateTime? FechaInicio,
    DateTime? FechaEnvio,
    DateTime? FechaCorreccion,
    bool TieneMarcasValidez);
```

- **Implementación:** `EvaluacionService`, registrada en `Api/Program.cs`.
- **`TieneMarcasValidez`:** `true` si la evaluación tiene algún `ResultadoValidez` con `Marcado` (EVA-05).
- **`EsAutodesbloqueadaAsync`:** devuelve `Evaluacion.Autodesbloqueada`. La implementación por defecto de la interfaz devuelve `false`.
- **Sin autorización propia:** es un puerto interno. Quien lo consume decide qué puede ver el usuario.
- **Consumidores:** `TableroService`, `DerechosDatosService` y `ServicioAnalisisIA` (acceso al informe).

### C-12 · Importación JSON de instrumentos

No tiene interfaz: es `InstrumentoService.ImportarJsonAsync`. Firmas reales (`App/Psicometria/InstrumentoService.cs` y `PsicometriaDtos.cs`):

```csharp
public async Task<ResultadoOperacion<InstrumentoDetalleDto>> ImportarJsonAsync(ImportarInstrumentoRequest json, CancellationToken ct = default);

public sealed record ImportarInstrumentoRequest(
    string Origen,
    InstrumentoCabeceraJsonDto Instrumento,
    IReadOnlyList<DimensionJsonDto> Dimensiones,
    IReadOnlyList<ItemJsonDto> Items,
    IReadOnlyList<ClaveJsonDto>? Claves = null,
    IReadOnlyList<BaremoJsonDto>? Baremos = null,
    IReadOnlyList<UmbralValidezDto>? Umbrales = null);

public sealed record InstrumentoCabeceraJsonDto(string Codigo, string Nombre, string TipoCorreccion);
public sealed record DimensionJsonDto(string Codigo, string Nombre);
public sealed record ItemJsonDto(int Orden, string Enunciado, bool EsDeseabilidadSocial, IReadOnlyList<OpcionJsonDto> Opciones);
public sealed record OpcionJsonDto(int Orden, string Texto, decimal Valor);
public sealed record ClaveJsonDto(int ItemOrden, string DimensionCodigo, decimal Peso, bool Invertido);
public sealed record BaremoJsonDto(string DimensionCodigo, decimal PuntajeDesde, decimal PuntajeHasta, decimal Percentil, string Descriptor);
public sealed record UmbralValidezDto(string Tipo, decimal Valor);
```

- **`Origen`:** obligatorio; vale `FICTICIO` o `REAL` sin distinguir mayúsculas. Se valida pero **no se guarda**, porque `Instrumento` no tiene esa columna.
- **Armado:** los códigos de dimensión se pasan a mayúsculas, las claves se agrupan por `ItemOrden` y los baremos por `DimensionCodigo`.
- **Validación:** pasa por `CrearAsync`, con las mismas reglas que `POST /api/instrumentos`. Cada importación crea la versión siguiente del código (última versión + 1).
- **Umbrales:** `UmbralValidezDto.Tipo` se guarda en mayúsculas. Los códigos que leen los detectores están en `TiposUmbralValidez` (ADR 0006).
- **REST:** `POST /api/instrumentos/importar` → 201 `InstrumentoDetalleDto` · 400 `ValidationProblemDetails`. Roles hoy: Reclutador y Administrador. La restricción de escrituras al Administrador (D-07) está pendiente (ADR 0006, «Hallazgos de EVA-01»).
- **Ejemplos FICTICIOS:** `backend/tests/TestRH.Application.Tests/ValidacionMotor/Instrumentos/` (`FICT-SUMA-01`, `FICT-POND-01` y `FICT-PROM-01`).

## 2. Contratos REST hacia el frontend

### C-6 REST: perfil calculado vs. perfil requerido (RF-06)

Versión REST de C-6 para la pantalla del reclutador. El contraste se calcula en el servidor y no se guarda (RF-06); el frontend solo lo muestra. **Implementado en EVA-06** (`ServicioPerfil`, `GET /api/evaluaciones/{id}/perfil`).

| Método y ruta | Rol | Respuestas |
|---|---|---|
| `GET /evaluaciones/{evaluacionId}/perfil` | Reclutador (mismo filtro de visibilidad que la validez, ADR 0006), Administrador. **Empresa: a definir.** | 200 `PerfilEvaluacionDto` · 409 si la evaluación no está `Corregida` · 404 |

```ts
type EstadoDimension = 'Coincide' | 'Brecha' | 'AProfundizar'   // mismo vocabulario que usa el módulo de IA (ServicioAnalisisIA)

type PerfilEvaluacionDto = {
  evaluacionId: string
  fechaCorreccion: string
  dimensiones: {
    instrumentoCodigo: string          // PuestoDimension se vincula por código (ADR 0002)
    dimensionCodigo: string
    dimensionNombre: string
    valorBruto: number | null          // Puntaje.ValorBruto; null si el puesto requiere la dimensión y la batería no la evaluó
    percentil: number | null           // Puntaje.Percentil; null sin baremo o sin puntaje
    descriptor: string | null          // Baremo.Descriptor
    requeridoMinimo: number | null     // PuestoDimension.ValorMin; null si el puesto no define esa dimensión
    requeridoMaximo: number | null     // PuestoDimension.ValorMax
    estado: EstadoDimension | null     // null si no hay rango requerido o no hay percentil
  }[]
}
```

La validez **no** viaja en este DTO: la publica EVA-05 (ver abajo) y la pantalla la pide aparte.

#### Decisiones del proveedor

1. **Escala: percentil de 0 a 100** (REL-02 §1.1). Se compara `Puntaje.Percentil` con `PuestoDimension.ValorMin` y `ValorMax`, porque los puntajes brutos no son comparables entre instrumentos. El rango cumple 0 ≤ `ValorMin` ≤ `ValorMax` ≤ 100. Hoy el backend solo valida `ValorMin` ≤ `ValorMax` (`GestionService`); el rango 0 a 100 lo exige solo el frontend (`PerfilPuestoPage.tsx`).
2. **Estados: `Coincide`, `Brecha` y `AProfundizar`**, el mismo vocabulario que `ServicioAnalisisIA` y `ClienteIAFake`.
   - `Coincide`: el percentil cae dentro del rango, límites incluidos (REL-02 §3, gráfico de EVA-08).
   - `Brecha`: el percentil queda fuera del rango. El prompt del informe le pide a la IA que diga si queda por debajo o por encima.
   - `AProfundizar`: **regla fijada en EVA-06**: percentil por encima del máximo (excedente a indagar en entrevista, REL-02 §3). Por debajo del mínimo es `Brecha`. Antes había que conciliar dos lecturas: REL-02 §3 lee «por encima del máximo» como «excedente a indagar en entrevista», y el prompt del informe trata tanto «por debajo» como «por encima» como `Brecha`. El frontend no recalcula el estado.
   - `null`: sin rango requerido o sin percentil.
3. **Rol Empresa: sin acceso por ahora (403), como en la validez.** Hoy Empresa recibe 403 en `GET /api/evaluaciones` y en la validez, pero accede al informe de IA de las postulaciones de su empresa (`ServicioAnalisisIA`). Se decide junto con SEG-01.
4. **Sin identidad:** el DTO no trae candidato, puesto ni empresa (ADR 0001). La pantalla los toma del listado de evaluaciones.
5. **Dimensiones requeridas no evaluadas** (propuesta del consumidor, se confirma en EVA-06): filas con `valorBruto`, `percentil` y `estado` en `null` y el rango requerido presente.

#### Cómo lo presenta EVA-08

- **Posición** de cada dimensión, derivada en el frontend del percentil y el rango (la misma comparación que dibuja el gráfico, límites incluidos): `Coincide`, `Por debajo`, `Por encima` o `No evaluada` (sin percentil o sin rango). Se muestra siempre con texto e ícono, nunca solo por color.
- **Brecha:** distancia en puntos de percentil al límite más cercano del rango (0 dentro del rango).
- **Aspectos a profundizar:** primero las dimensiones fuera del rango, de mayor a menor brecha; luego las que el servidor marca `AProfundizar` dentro del rango; al final las requeridas que no se pudieron contrastar.

### Validez del protocolo (RF-07): contrato real de EVA-05

Publicado por EVA-05 (ADR 0006). EVA-08 lo consume tal cual.

| Método y ruta | Rol | Respuestas |
|---|---|---|
| `GET /evaluaciones/{evaluacionId}/validez` | Reclutador (filtro de visibilidad del ADR 0006), Administrador | 200 `ValidezEvaluacionDto` (lista vacía antes del envío) · 404 · 403 Empresa y Candidato |

```ts
type ValidezEvaluacionDto = {
  evaluacionId: string
  estado: string
  tieneMarcasValidez: boolean          // algún resultado con marcado = true
  aviso: string                        // texto fijo del servidor: no es un veredicto, decide el reclutador
  resultados: {                        // uno por detector y por instrumento
    detector: string                   // código: DESEABILIDAD_SOCIAL, LATENCIA, PATRON_MECANICO, CONSISTENCIA_INTERNA
    valor: number
    umbral: number
    marcado: boolean                   // true: superó el umbral (protocolo para revisión profesional)
    detalle: string                    // «Instrumento <Código> v<Versión>. …»; «No evaluable: …» si no se pudo calcular
  }[]
}
```

Ejemplos FICTICIOS: `frontend/src/api/mocks/perfilFicticio.ts`, con tres escenarios (coincide, con brechas y con dimensiones no evaluadas) elegidos por id de evaluación. Los sirven las rutas falsas `GET /api/evaluaciones/:id/perfil` y `GET /api/evaluaciones/:id/validez` con `VITE_API_MOCKS=true`, y se quitan en la integración (INT-02).
