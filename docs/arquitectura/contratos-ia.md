# Contratos del módulo de IA

Contratos que expone y consume el módulo de IA. Decisión de fondo: [ADR 0007](../adr/0007-integracion-ia.md). Estado: Propuesto. Si una firma cambia, se avisa en la tarea del consumidor y se actualiza este archivo y la subpágina «Contratos entre módulos» el mismo día.

## 1. Entrada que consume: C-6 (`IPerfilCalculadoLectura`, EVA-06)

El módulo de IA no define C-6; lo usa. De cada dimensión toma código, nombre, valor bruto, percentil, descriptor, rango requerido y estado, y además las marcas de validez por detector. La variante para el reporte no trae rango requerido ni estado. C-6 nunca devuelve identidad, puesto ni empresa. Hasta EVA-06 se usa un perfil FICTICIO fijo.

## 2. Puerto hacia el proveedor (Application, IA-01 e IA-02)

```csharp
public interface IClienteIA
{
    Task<RespuestaClienteIA> GenerarAsync(SolicitudAnonimaIA solicitud, CancellationToken ct);
}

public enum TipoSalidaIA { InformePerfil, ReporteDevolutivo }

public sealed record SolicitudAnonimaIA(
    TipoSalidaIA Tipo,
    string Instrucciones,                         // texto fijo del código (prompt de IA-03/IA-04), nunca de una persona
    IReadOnlyList<DimensionAnonimaIA> Dimensiones,
    IReadOnlyList<MarcaValidezIA> MarcasValidez);

public sealed record DimensionAnonimaIA(
    string Codigo,
    string Nombre,
    decimal ValorBruto,
    decimal? Percentil,
    string? Descriptor,
    decimal? RequeridoMinimo,                     // null en el reporte devolutivo
    decimal? RequeridoMaximo,                     // null en el reporte devolutivo
    string? Estado);                              // Coincide | Brecha | AProfundizar; null en el reporte

public sealed record MarcaValidezIA(string Detector, bool Superado);

public sealed record RespuestaClienteIA(string Texto, string ModeloVersion);

// Falla cerrada. IntentoId es el mismo id que queda en auditoría y en SolicitudIA. Motivo = "Detector=…; Campo=…", nunca el dato.
public sealed class EnvioIABloqueadoException(Guid intentoId, string motivo) : Exception;

// Contrato C-5 (GES-06), usado por el decorador para registrar el bloqueo.
public interface IAuditoriaRegistro
{
    Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default);
}
```

Registro en DI: `services.AgregarClienteIA<TAdaptador>()` (Infrastructure) registra `IClienteIA` → `ClienteIAAnonimizador`, que envuelve a `ClienteIAGemini` o a `ClienteIAFake` según `IA:Proveedor`. El adaptador no se registra: se construye adentro del decorador. Los adaptadores son `internal`. `ArquitecturaIATests` falla si una clase fuera de `TestRH.Infrastructure.IA` depende de un adaptador o si un registro lo expone.

Al bloquear, el decorador registra en C-5: acción `EnvioIABloqueado`, entidad `SolicitudIA`, id del intento y como detalle el motivo.

## 3. Lista blanca (RF-08)

Solo estos campos pueden llegar al proveedor. Cualquier otro tiene que agregarse acá primero, con revisión.

| Campo | Origen | Reporte devolutivo |
|---|---|---|
| `Tipo` | código | sí |
| `Instrucciones` | texto fijo del código | sí (otras instrucciones) |
| `Dimensiones[].Codigo`, `Nombre` | catálogo del instrumento (C-6) | sí |
| `Dimensiones[].ValorBruto`, `Percentil`, `Descriptor` | motor de corrección (C-6) | sí |
| `Dimensiones[].RequeridoMinimo`, `RequeridoMaximo`, `Estado` | contraste (C-6) | **no** (siempre null: el servicio arma el reporte desde `EntradaReporteIA`, que no tiene esos campos) |
| `MarcasValidez[].Detector`, `Superado` | detección de sesgo (C-6) | no |

**Nunca salen:** nombre, apellido, documento, correo, teléfono, ids de usuario, candidato, postulación o evaluación, título del puesto, empresa, reclutador ni fechas de la evaluación. Tampoco ningún texto libre escrito por una persona.

**Escáner** (falla cerrada, sobre todo texto que sale, `Instrucciones` incluido): correo electrónico, teléfono, secuencia de 7 o más dígitos (parecida a un documento) y nombre propio (dos o más palabras capitalizadas seguidas) en `Instrucciones`. En `Nombre` y `Descriptor` de dimensión las mayúsculas se permiten. Además, un reporte devolutivo con rango requerido, estado o marcas de validez se bloquea.

## 4. Lenguaje prohibido (guardarraíl, IA-03 e IA-04)

Se compara en minúsculas, sin tildes, por palabra completa y también en plural (`GuardarrailContenidoIA`). Se revisa todo el texto redactado: resumen, nombres y descripciones de dimensión, listas y guía de entrevista; en el reporte, fortalezas, estilo de trabajo y roles afines.

Esta es la **base fija** (`GuardarrailContenidoIA.TerminosBase` y `TerminosBaseReporte`): siempre está activa.

- **Veredictos:** apto, apta, no apto, no apta, inapto, inapta, idóneo, idónea, no idóneo, aprobado, desaprobado, reprobado, descalificado, «el mejor candidato», «candidato ideal», «perfil ideal».
- **Recomendación de contratar o descartar:** «recomendamos contratar», «se recomienda contratar», «recomendamos su contratación», «se recomienda descartar», «descartar al candidato», «rechazar al candidato», «no contratar», «debería ser contratado», «debería ser seleccionado».
- **Diagnóstico clínico:** diagnóstico, trastorno, patología, patológico, psicopatía, psicopatológico, TDAH, DSM, CIE-10, CIE-11, «depresión clínica», «ansiedad clínica», bipolar, esquizofrenia.
- **Solo en el reporte devolutivo** (además de lo anterior, filtro anti-fuga): puesto, vacante, requerido, brecha, coincidencia, «resultado del proceso», «proceso de selección», selección, seleccionado, seleccionada, descartado, descartada, descarte, «siguiente etapa», «próxima etapa», candidato, candidata, postulación, «otros postulantes».

**Configuración (lista configurable, IA-04).** La sección `IA:Guardarrail` de `appsettings.json` (o variables de entorno, por ejemplo `IA__Guardarrail__TerminosProhibidosReporte__0`) **agrega** a la base; no puede quitar ni vaciar la base:

| Clave | Vale para | Formato |
|---|---|---|
| `TerminosProhibidosInforme` | informe y reporte | término o frase; mismas reglas que la base (minúsculas, sin tildes, palabra completa, plural) |
| `TerminosProhibidosReporte` | solo reporte | ídem |
| `PatronesProhibidosInforme` | informe y reporte | expresión regular .NET, aplicada al texto ya normalizado (minúsculas y sin tildes) |
| `PatronesProhibidosReporte` | solo reporte | ídem |

Los valores vacíos se ignoran. Un patrón inválido impide arrancar la API (validación al inicio, el error nombra la clave). Cada patrón tiene 250 ms por texto; si se agota, la salida se trata como prohibida (falla cerrada).

Si hay coincidencia, se regenera `IA:MaxRegeneraciones` veces (1 por defecto) agregando al prompt `RefuerzoGuardarrail`. Cada llamada al proveedor es una `SolicitudIA` propia: la rechazada queda `RechazadaGuardarrail`. Si persiste, el texto no se guarda y el informe (o el reporte) queda `NoDisponible`; del reporte, el candidato no ve nada.

## 5. C-7: REST de IA hacia el frontend (IA-02 a IA-04 → IA-07)

Sigue C-9: JWT Bearer, errores con ProblemDetails, fechas UTC ISO-8601, ids uuid, 404 para recursos de otra empresa o de otro candidato. Base: `/api`.

| Método y ruta | Rol | Respuestas |
|---|---|---|
| `POST /evaluaciones/{evaluacionId}/informe` | Reclutador, Empresa, Administrador | 200 `InformeDto` en `Generado` · 409 si la evaluación no está `Corregida` · 503 ProblemDetails si la IA no está disponible · 404 |
| `GET /evaluaciones/{evaluacionId}/informe` | Reclutador, Empresa, Administrador | 200 `InformeDto` (cualquier estado) · 404 |
| `POST /evaluaciones/{evaluacionId}/reporte` | Administrador | 200 `ReporteRevisionDto` · 409 · 503 · 404 |
| `GET /evaluaciones/{evaluacionId}/reporte` | Administrador | 200 `ReporteRevisionDto` · 404 |
| `PUT /evaluaciones/{evaluacionId}/reporte/revision` | Administrador | 204 · 409 si no hay reporte generado · 404 |
| `GET /mis-evaluaciones/{evaluacionId}/reporte` | Candidato (solo lo suyo) | 200 `ReporteCandidatoDto` · 404 si no es suya, si no hay reporte o si todavía no fue revisado |
| `GET /mis-evaluaciones/{evaluacionId}/reporte/descarga` | Candidato (solo lo suyo) | 200 `text/plain; charset=utf-8` como adjunto `reporte-devolutivo-AAAAMMDD.txt` (contenido, fecha y aviso de IA) · 404 con las mismas reglas |
| `GET /ia/solicitudes?desde=&hasta=&resultado=&page=&pageSize=` | Administrador | 200 `SolicitudesIAPaginaDto` · 400 ProblemDetails si un parámetro no es válido · 401 sin token · 403 cualquier otro rol |

Las dos rutas de reporte para el Administrador (generar y leer para revisar) no estaban en la subpágina de contratos: se agregan porque la revisión profesional (D-07, D-16) necesita leer el reporte antes de marcarlo.

### Consulta de solicitudes al proveedor (IA-05, RF-10)

Una sola ruta devuelve la página y el resumen, los dos sobre el mismo filtro. Solo metadatos: nunca el prompt, la respuesta ni datos del candidato.

| Parámetro | Por defecto | Regla |
|---|---|---|
| `desde` | sin límite | UTC ISO-8601 (por ejemplo `2026-11-01T00:00:00Z`), **inclusive**. |
| `hasta` | sin límite | UTC ISO-8601, **exclusiva**: para incluir todo el 12/11 se pasa `2026-11-13T00:00:00Z`. No puede ser anterior a `desde`. |
| `resultado` | todos | `Exitosa`, `Error`, `Timeout`, `ProveedorNoDisponible`, `BloqueadaAnonimizacion` o `RechazadaGuardarrail` (sin distinguir mayúsculas). |
| `page` | 1 | 1 o mayor. |
| `pageSize` | 20 | Entre 1 y 100. |

Orden: de la solicitud más reciente a la más antigua.

```ts
type SolicitudesIAPaginaDto = {
  items: {
    id: string                 // id del intento (el mismo de la auditoría si lo bloqueó el decorador)
    evaluacionId: string
    tipo: 'InformePerfil' | 'ReporteDevolutivo'
    fechaHora: string
    resultado: string
    modeloVersion: string      // 'sin-respuesta' si el proveedor no respondió
    duracionMs: number
  }[]
  page: number
  pageSize: number
  total: number                // = resumen.cantidad
  resumen: {
    cantidad: number
    duracionPromedioMs: number // redondeado al entero
    tasaError: number          // 0 a 1, cuatro decimales: solicitudes cuyo resultado no es Exitosa / cantidad
    porResultado: Record<string, number> // siempre los seis resultados, con 0 si no hubo
  }
}
```

Con el filtro vacío, el resumen queda en cero. Si el registro de una solicitud no se puede guardar, el informe sigue su curso: `SolicitudIARepositorio` no lanza, quita la fila del seguimiento de EF y deja una advertencia en el log con el id del intento y el resultado.

### Estados

| Estado | Informe | Reporte del candidato |
|---|---|---|
| `Generado` | Hay un informe guardado; viene con contenido. | No hay estados: 200 solo si el reporte más reciente está generado **y** revisado. |
| `Pendiente` | Todavía no se generó. Sin contenido. | No se usa: si no existe o está en revisión, 404. |
| `NoDisponible` | El último intento falló (proveedor caído, tiempo agotado o guardarraíl) y no hay informe previo. Sin contenido; la UI ofrece reintentar. | No se usa: 404. |

Para el candidato, el 404 no distingue "no es tuyo" de "todavía no está": la UI muestra que el reporte aún no está disponible. Cada 200 de `…/reporte` y de `…/reporte/descarga` queda en auditoría (C-5): acciones `ReporteDevolutivoConsultado` y `ReporteDevolutivoDescargado`, entidad `ReporteDevolutivo`, id del reporte, sin datos personales en el detalle.

Si ya hay un informe y un intento posterior falla, se sigue devolviendo el anterior en `Generado`.

### DTO

```ts
type EstadoIA = 'Generado' | 'Pendiente' | 'NoDisponible'

type InformeDto = {
  evaluacionId: string
  estado: EstadoIA
  contenido: {
    resumen: string
    dimensiones: { codigo: string; nombre: string; descripcion: string }[]
    coincidencias: string[]
    brechas: string[]
    aspectosAProfundizar: string[]
  } | null
  guiaEntrevista: string[] | null              // preguntas sugeridas
  fechaGeneracion: string | null
  modeloVersion: string | null
}

type ReporteRevisionDto = {
  evaluacionId: string
  estado: 'Generado' | 'Pendiente' | 'NoDisponible'
  contenido: ContenidoReporte | null
  revisadoPorProfesional: boolean
  fechaGeneracion: string | null
}

type ReporteCandidatoDto = {                   // solo existe si está revisado (si no, 404)
  evaluacionId: string
  contenido: ContenidoReporte
  fechaGeneracion: string
  avisoIA: string                              // texto fijo (ServicioAnalisisIA.AvisoUsoIA): la UI lo muestra siempre junto al reporte
}

type ContenidoReporte = {
  fortalezas: string[]
  estiloDeTrabajo: string
  rolesAfines: string[]
}
```

En la base, `InformeIA.Contenido` guarda el JSON de `contenido` y `GuiaEntrevista` el de `guiaEntrevista`. El proveedor devuelve ese mismo JSON por salida estructurada (`responseSchema`).

### Ejemplo (FICTICIO)

```json
{
  "evaluacionId": "00000000-0000-0000-0000-0000000000a1",
  "estado": "Generado",
  "contenido": {
    "resumen": "Perfil FICTICIO con puntajes medios a altos en organización y comunicación.",
    "dimensiones": [
      { "codigo": "D1", "nombre": "Organización", "descripcion": "Percentil 70: planifica y sostiene rutinas de trabajo." }
    ],
    "coincidencias": ["Organización dentro del rango requerido."],
    "brechas": ["Tolerancia a la presión por debajo del mínimo definido."],
    "aspectosAProfundizar": ["Cómo prioriza tareas con plazos simultáneos."]
  },
  "guiaEntrevista": ["Contame una situación con dos entregas el mismo día: ¿qué hiciste?"],
  "fechaGeneracion": "2026-11-02T14:00:00Z",
  "modeloVersion": "FICTICIO-modelo-1"
}
```

Mientras tanto, el frontend trabaja con rutas falsas en `frontend/src/api/mocks/rutas.ts` (INF-02), cubriendo los estados Generado, Pendiente, NoDisponible, error 503 y reporte sin revisar.

### Estado de la implementación

- **IA-02:** `POST` y `GET /evaluaciones/{evaluacionId}/informe` ya responden (`InformesIAController` → `IAnalisisIA`).
- **IA-03:** prompt definitivo (`ServicioAnalisisIA.InstruccionesInforme`), guardarraíl con regeneración y `InformeIA` persistido con EF en `ia.InformeIA` (una fila por generación; vale la más reciente). La FK a `psicometria.Evaluacion` llega con las demás claves entre esquemas en INT-01.
- **IA-05:** cada llamada al proveedor (y cada intento bloqueado por el decorador) queda en `ia.SolicitudIA` con tipo (`InformePerfil` o `ReporteDevolutivo`, agregado en IA-04), fecha y hora, resultado, versión del modelo y duración; el `Id` es el del intento, el mismo de la auditoría. El `GET` devuelve `NoDisponible` si no hay texto guardado y la solicitud más reciente **de ese tipo** no fue `Exitosa`. Mismo criterio de FK que IA-03. La duración se mide con el `TimeProvider` inyectado. El Administrador consulta las solicitudes en `GET /api/ia/solicitudes` (`SolicitudesIAController` → `IConsultaSolicitudesIA`; cada ítem trae también `tipo`); un fallo al guardar el registro no rompe la generación del informe ni del reporte.
- **IA-04:** las cinco rutas del reporte responden (`ReportesIAController` → `IAnalisisIA`, siempre por el decorador de anonimización). Prompt `ServicioAnalisisIA.InstruccionesReporte`; el servicio arma la variante de C-6 (`EntradaReporteIA`, sin rango requerido, estado ni marcas) antes de enviar, y el guardarraíl aplica la base del reporte más lo configurado en `IA:Guardarrail` (filtro anti-fuga). Cada generación agrega una fila en `ia.ReporteDevolutivo` sin revisar; `PUT …/reporte/revision` (sin cuerpo) marca la más reciente y queda en auditoría (C-5, acción `ReporteDevolutivoRevisado`). El candidato ve y descarga solo la más reciente y solo si está revisada (si no, 404); cada consulta y descarga queda en auditoría. `ReporteCandidatoDto.avisoIA` lleva el aviso de uso de IA.
- **Contratos provisorios** (`TestRH.Infrastructure/IA/Provisorios.cs`, registrados con `TryAdd` para que la implementación real los reemplace):
  - C-6: puntajes por dimensión de la evaluación corregida, sin rango requerido ni marcas de validez (EVA-05 y EVA-06).
  - C-2: la postulación existente, sin empresa (GES-03). Por eso el reclutador accede solo a sus propias postulaciones y el rol Empresa todavía no accede.
  - C-5: la auditoría va al log.
  - C-1: el candidato del usuario autenticado sale de la tabla `Candidato` existente (`ICandidatoDelUsuarioLectura`) hasta GES-01.
