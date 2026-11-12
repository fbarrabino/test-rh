# ADR 0006 — Motor de evaluación

## Estado
Propuesto, pendiente de validación. Las reglas marcadas como «regla vigente» describen lo que el código hace hoy y están pendientes de validación con la psicóloga.

## Contexto
- RF-05 exige corregir con las claves del profesional, sin servicios externos y aunque la IA no esté disponible (RNF-04).
- RNF-06 compromete Strategy, Factory Method y Template Method; ADR 0003 fija que `Instrumento.TipoCorreccion` resuelve la estrategia.
- ADR 0002 exige que los resultados ya calculados sean reproducibles.
- Antes de este ADR, un puntaje que no caía en ningún tramo del baremo lanzaba una excepción. Como el envío y la corrección van en el mismo pedido (`EvaluacionService.EnviarYCorregirAsync`), el candidato recibía un 400 y no podía enviar.

## Decisión

### Ubicación y dependencias
- El motor vive en `backend/src/TestRH.Domain/Psicometria/MotorCorreccion.cs`. El proyecto `TestRH.Domain` no referencia paquetes: el motor no depende de EF Core, HTTP ni IA.
- No lee el reloj del sistema: la fecha de cálculo entra por parámetro (`fechaCalculo`).
- Las estrategias y la fábrica se registran como singletons en `Infrastructure/DependencyInjection.cs`.

### Patrones
- **Strategy**: `ICorrectorStrategy` (`string TipoCorreccion { get; }` y `ResultadoCorreccion Corregir(Guid evaluacionId, Instrumento instrumento, IReadOnlyCollection<RespuestaEntrada> respuestas, DateTime fechaCalculo)`).
- **Template Method**: `CorrectorInstrumentoBase.Corregir` fija el esqueleto; la única operación variable es el hook `protected abstract decimal CalcularValorDimension(IReadOnlyList<(decimal ValorItem, decimal Peso)> aportes)`.
- **Factory Method**: `CorrectorFactory.Resolver(string tipoCorreccion)`, construida con las estrategias registradas (`CorrectorFactory.PorDefecto()` arma las tres). Normaliza la clave con `TiposCorreccion.Normalizar`: recorta, pasa guiones y espacios a `_`, pasa a mayúsculas y acepta los alias `SUMASIMPLE`, `SUMAPONDERADA`, `PROMEDIODIMENSION` y `PROMEDIO_POR_DIMENSION`. Una clave vacía o desconocida lanza `InvalidOperationException` (ADR 0003).

### Esqueleto de `CorrectorInstrumentoBase.Corregir`
1. **Validar** (`ValidarInstrumentoYRespuestas`).
2. **Puntaje por ítem**, en orden de `Item.Orden`.
3. **Puntaje por dimensión**, en orden ordinal de `Dimension.Codigo`: junta los aportes de las claves, llama al hook y aplica el baremo.
4. **Puntaje total**.

Devuelve `ResultadoCorreccion(Guid InstrumentoId, IReadOnlyList<Puntaje> Puntajes, IReadOnlyDictionary<Guid, string?> DescriptoresPorDimension)`.

### Estrategias
Notación, por dimensión: para cada ítem con una `ClaveCorreccion` hacia la dimensión, `vᵢ` es el valor de la opción elegida y `pᵢ` el `Peso` de la clave. Si la clave es `Invertido`, `vᵢ = (máx + mín) − elegido`, con máximo y mínimo sobre los valores de las opciones de ese ítem.

| `TipoCorreccion` | Clase | Valor de la dimensión |
|---|---|---|
| `SUMA_SIMPLE` | `CorrectorSumaSimpleStrategy` | Σ vᵢ (ignora el peso) |
| `SUMA_PONDERADA` | `CorrectorSumaPonderadaStrategy` | Σ vᵢ · pᵢ |
| `PROMEDIO_DIMENSION` | `CorrectorPromedioDimensionStrategy` | Σ vᵢ · pᵢ / Σ pᵢ; si Σ pᵢ ≤ 0, 0 |

Una dimensión sin claves vale 0 con las tres estrategias.

### Aritmética y redondeo
- Todo el cálculo es `decimal`.
- `Math.Round(x, 2, MidpointRounding.AwayFromZero)` se aplica al puntaje de ítem, al bruto de dimensión (antes de buscar el tramo), al total y al percentil del tramo. Ejemplo: 17 / 8 = 2,125 → 2,13.
- En la base, `ValorBruto` y `Percentil` de `Puntaje` son `numeric(10,2)`.

### Baremo
- **Borde**: los dos límites del tramo son inclusivos (`PuntajeDesde <= bruto <= PuntajeHasta`).
- **Sin baremo**: si la dimensión no tiene tramos, `Percentil` y descriptor quedan nulos.
- **Sin tramo (decisión de este ADR)**: si ningún tramo cubre el bruto (hueco, debajo del primero o arriba del último), `Percentil` y descriptor quedan nulos y **no** se lanza excepción. Nunca se inventa un percentil. `Puntaje.Percentil` ya admite nulos en la entidad y en la migración `PsicometriaInicial`.
- **Solapes**: se rechazan al configurar. `Dimension.AgregarBaremo` lanza `InvalidOperationException` («se solapan»), y `InstrumentoService` los rechaza al guardar o importar. Un límite compartido (por ejemplo, `[2..4]` y `[4..6]`) es un solape: hoy no hay «tramo ganador» porque esa configuración no se puede crear. Si llegaran tramos solapados por otra vía, el motor vuelve a validarlos y lanza excepción.
- **Huecos**: `InstrumentoService` rechaza huecos de más de 1 punto entre tramos consecutivos y admite los de hasta 1 (por ejemplo, `[2..3]` y `[4..6]`). Con brutos enteros no se cae en ese hueco; con promedios, pesos o valores fraccionarios sí, y entonces aplica la regla «sin tramo».

### Evaluación incompleta y errores
- No hay corrección parcial. Lanza `InvalidOperationException` si:
  - el instrumento no tiene ítems;
  - algún ítem no tiene opciones;
  - algún ítem no tiene respuesta, o su opción es nula o `Guid.Empty`;
  - la opción elegida no pertenece al ítem.
- `EvaluacionService.EnviarYCorregirAsync` corre el motor antes de cambiar el estado. Ante la excepción devuelve el error (400) y no persiste nada, así que la evaluación sigue `EnCurso`.

### Semántica vigente de ítem y total (regla vigente)
- **Puntaje de nivel `Item`**: guarda el valor de la opción elegida **sin invertir**, aunque la clave sea `Invertido`. La inversión solo afecta el aporte a la dimensión.
- **Puntaje `Total`**: es la suma de los brutos de dimensión. Un ítem con claves en dos dimensiones cuenta dos veces, y con `PROMEDIO_DIMENSION` el total es una suma de promedios. Si el instrumento no tiene dimensiones, el total es la suma de los valores elegidos (`InstrumentoService` exige al menos una dimensión, así que eso solo ocurre desde el dominio).
- El descriptor viaja en `ResultadoCorreccion.DescriptoresPorDimension`, pero no se guarda en `Puntaje`. `EvaluacionService` y el C-6 provisorio (`Infrastructure/IA/Provisorios.cs`) lo vuelven a buscar en el baremo.

### Ciclo de vida de la evaluación (State, `Domain/Psicometria/Evaluacion.cs`)
El estado se guarda como texto en `Evaluacion.Estado`; `EstadoEvaluacion.DesdeNombre` lo convierte a `EstadoAsignada`, `EstadoEnCurso`, `EstadoCompletada` o `EstadoCorregida`. Una operación no admitida lanza `TransicionEstadoInvalidaException`.

| Estado | `Iniciar` | Responder (`RegistrarRespuesta`) | Enviar (`MarcarCompletada`) | Corregir (`RegistrarCorreccion`) |
|---|---|---|---|---|
| `Asignada` | → `EnCurso` | ✗ | ✗ | ✗ |
| `EnCurso` | → `EnCurso` (`FechaInicio` no cambia) | ✓ (crea o actualiza la respuesta) | → `Completada` | ✗ |
| `Completada` | ✗ | ✗ | ✗ | → `Corregida` |
| `Corregida` | ✗ | ✗ | ✗ | ✗ |

Hoy `EnviarYCorregirAsync` hace Enviar y Corregir en el mismo pedido, así que `Completada` no queda persistido.

### Unidad de trabajo y envío definitivo
- **Unit of Work**: puerto `IUnidadDeTrabajo` (`Application/Persistencia/IUnidadDeTrabajo.cs`) con `EjecutarAsync(operacion)`. Su implementación, `UnidadDeTrabajo` (`Infrastructure/Persistence/UnidadDeTrabajo.cs`), corre dentro de la estrategia de ejecución de EF Core: abre la transacción, ejecuta la operación, guarda y confirma. Si algo lanza, deshace, limpia el seguimiento de cambios y relanza la misma excepción. Se registra como scoped.
- **Envío definitivo**: `EvaluacionService.EnviarYCorregirAsync` ejecuta en una sola unidad de trabajo la corrección, el cierre (`Completada` → `Corregida`), los puntajes, el paso de la postulación a `Evaluada` y el registro en auditoría (`IAuditoriaRegistro`, acción `EvaluacionEnviadaYCorregida`, detalle sin datos personales). El repositorio ya no abre transacciones: `RegistrarCorreccionAsync` solo deja los cambios pendientes.
- **Si falla** (motor, ítem sin responder, auditoría u otro error): no se confirma nada, la evaluación sigue `EnCurso` sin puntajes y el candidato puede modificar respuestas y reintentar. Los errores de negocio responden 400; los inesperados se propagan después del rollback.
- **Reenvío** de una evaluación `Corregida`: devuelve el resumen sin abrir la unidad de trabajo, sin recalcular ni volver a auditar.
- **Límites**: los tests usan EF Core InMemory, que ignora transacciones. La atomicidad se prueba con un doble de `IUnidadDeTrabajo` que registra commit y rollback (`EnvioDefinitivoTests`) y con la implementación real sobre InMemory (`UnidadDeTrabajoTests`, `EnvioDefinitivoEndpointsTests`). **La atomicidad real se verifica contra PostgreSQL en INT-01.** La auditoría provisoria (`AuditoriaProvisoria`) escribe en el log, que no se deshace: la bitácora real (GES-06) tiene que guardar en el mismo `AppDbContext` para quedar dentro de la transacción. No hay estrategia de reintentos configurada; si se activa (`EnableRetryOnFailure`), la operación debe poder repetirse desde cero.

### Contratos citados en el código
Los identificadores C-8, C-10 y C-12 aparecen en el código, pero su definición no está en `docs/`. Estas son las firmas reales.

- **C-8** `ICatalogoInstrumentos` (`Application/Psicometria/PuertosPsicometria.cs`, implementado por `InstrumentoService`; REST `GET /api/instrumentos/catalogo`):
  ```csharp
  Task<IReadOnlyList<InstrumentoCatalogoDto>> ListarCatalogoVigenteAsync(CancellationToken ct = default);
  Task<bool> ExisteDimensionVigenteAsync(string instrumentoCodigo, string dimensionCodigo, CancellationToken ct = default);
  // InstrumentoCatalogoDto(Guid Id, string Codigo, string Nombre, int Version, IReadOnlyList<DimensionCatalogoDto> Dimensiones)
  // DimensionCatalogoDto(string Codigo, string Nombre)
  ```
  Devuelve la última versión activa de cada código.
- **C-10** `IEstadoEvaluacionLectura` (mismo archivo, implementado por `EvaluacionService`; lo consume `ServicioAnalisisIA`):
  ```csharp
  Task<IReadOnlyList<EstadoEvaluacionPostulacionDto>> ObtenerPorPostulacionAsync(Guid postulacionId, CancellationToken ct = default);
  Task<Guid?> ObtenerPostulacionDeEvaluacionAsync(Guid evaluacionId, CancellationToken ct = default);
  // EstadoEvaluacionPostulacionDto(Guid EvaluacionId, Guid PostulacionId, string Estado, DateTime FechaAsignacion,
  //     DateTime? FechaInicio, DateTime? FechaEnvio, DateTime? FechaCorreccion, bool TieneMarcasValidez)
  ```
  `TieneMarcasValidez` hoy es siempre `false`.
- **C-12**, importación JSON de instrumentos. No tiene interfaz: es `InstrumentoService.ImportarJsonAsync` y `POST /api/instrumentos/importar`.
  ```csharp
  // ImportarInstrumentoRequest(string Origen, InstrumentoCabeceraJsonDto Instrumento, IReadOnlyList<DimensionJsonDto> Dimensiones,
  //     IReadOnlyList<ItemJsonDto> Items, IReadOnlyList<ClaveJsonDto>? Claves = null,
  //     IReadOnlyList<BaremoJsonDto>? Baremos = null, IReadOnlyList<UmbralValidezDto>? Umbrales = null)
  // InstrumentoCabeceraJsonDto(string Codigo, string Nombre, string TipoCorreccion)
  // DimensionJsonDto(string Codigo, string Nombre)
  // ItemJsonDto(int Orden, string Enunciado, bool EsDeseabilidadSocial, IReadOnlyList<OpcionJsonDto> Opciones)
  // OpcionJsonDto(int Orden, string Texto, decimal Valor)
  // ClaveJsonDto(int ItemOrden, string DimensionCodigo, decimal Peso, bool Invertido)
  // BaremoJsonDto(string DimensionCodigo, decimal PuntajeDesde, decimal PuntajeHasta, decimal Percentil, string Descriptor)
  // UmbralValidezDto(string Tipo, decimal Valor)
  ```
  `Origen` es obligatorio y vale `FICTICIO` o `REAL`. Cada importación crea una versión nueva del código.

### Pruebas
`backend/tests/TestRH.Application.Tests/MotorCorreccionTests.cs` cubre:
- las tres estrategias;
- el determinismo, con 1000 ejecuciones;
- valores sin tramo con las tres estrategias;
- los bordes de tramo y el redondeo;
- las reglas vigentes de inversión y total;
- los casos de error;
- la matriz del State.

Cobertura de `MotorCorreccion.cs` medida con `XPlat Code Coverage`: 97,6 % de líneas y 85,7 % de ramas.

## Preguntas abiertas para la psicóloga
1. **Inversión en el puntaje de ítem**: ¿el puntaje de nivel ítem debe mostrar el valor invertido o el elegido?
2. **Inversión con escalas no equidistantes**: con opciones 1, 2 y 4, invertir 2 da 3, que no es ningún valor de la escala. ¿Es correcto?
3. **Total**: ¿suma de dimensiones (un ítem en dos dimensiones cuenta dos veces), suma de ítems u otro criterio? Con promedios, ¿tiene sentido sumar promedios o el total debería ser otra cosa (o no existir)?
4. **Borde de baremo**: ¿los tramos son cerrados en ambos extremos? ¿Qué paso usan entre tramos (1 punto, 0,01)?
5. **Redondeo**: ¿2 decimales con redondeo «hacia afuera» (2,125 → 2,13) en ítem, dimensión, total y percentil, o otro criterio?
6. **Huecos de baremo**: ¿un puntaje sin tramo debe quedar sin percentil (como hoy), o hay que exigir baremos sin huecos?
7. **Dimensión sin ítems asignados**: hoy vale 0. ¿Debe permitirse?

## Pendiente
- Validación de las preguntas anteriores y, según las respuestas, el ajuste del motor y de sus tests.
- EVA-03: validación con 20 casos corregidos a mano.
- EVA-05: `ResultadoValidez` y detección de sesgo (Chain of Responsibility); `TieneMarcasValidez` sigue fijo en `false`.
- EVA-06: contraste perfil vs. puesto y el contrato C-6 real, que hoy cubre un provisorio (`Infrastructure/IA/Provisorios.cs`).
- Definición formal de los contratos C-8, C-10 y C-12 en `docs/arquitectura/`.
- EVA-04, decidido: el envío, la corrección y la auditoría son una sola operación atómica y no se separan, porque una evaluación `Completada` nunca debe persistir sin puntajes. El bloqueo por baremo con hueco, que motivaba separarlos, se resolvió devolviendo percentil nulo (EVA-02).

## Consecuencias
- Un baremo incompleto ya no impide que el candidato envíe: el puntaje bruto se guarda y el percentil queda nulo.
- Quien muestre o use el percentil tiene que contemplar el nulo. El frontend del reclutador muestra «—» y el adaptador Fake de IA, «sin baremo». El adaptador de Gemini omite los nulos al serializar (`JsonIgnoreCondition.WhenWritingNull`), así que la dimensión llega sin `percentil` ni `descriptor`; el prompt de `ServicioAnalisisIA` no dice que puedan faltar (a revisar en el módulo de IA).
- Un algoritmo nuevo es una clase que hereda de `CorrectorInstrumentoBase` y se registra como `ICorrectorStrategy`. Un instrumento nuevo con un algoritmo existente es solo datos (ADR 0003, RNF-09).
- Las reglas de ítem y total quedan fijadas por tests. Cambiarlas rompe esos tests a propósito y requiere actualizar este ADR.

## Requerimientos
RF-05, RNF-04, RNF-06, RNF-07, RNF-09.
