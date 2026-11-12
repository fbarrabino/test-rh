# ADR 0006 — Motor de evaluación

## Estado
Propuesto, pendiente de validación. Las reglas marcadas como «regla vigente» describen lo que el código hace hoy y están pendientes de validación con la psicóloga.

## Contexto
- RF-05 exige corregir con las claves del profesional, sin servicios externos y aunque la IA no esté disponible (RNF-04).
- RNF-06 compromete Strategy, Factory Method y Template Method; ADR 0003 fija que `Instrumento.TipoCorreccion` resuelve la estrategia.
- ADR 0002 exige que los resultados ya calculados sean reproducibles.
- RF-07 exige detectar deseabilidad social, consistencia interna, latencia por ítem y patrones mecánicos, y marcar el protocolo para revisión al superar los umbrales del profesional. RNF-06 compromete Chain of Responsibility para eso.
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

### Detección de sesgo (EVA-05, RF-07)
Principio: el sistema **marca el protocolo para revisión profesional**. Nunca lo invalida, descarta ni emite un veredicto; la corrección y el envío no cambian por la validez.

#### Cadena (Chain of Responsibility)
- **Dominio** (`Domain/Psicometria/DetectoresValidez.cs`, lógica pura, sin EF ni HTTP):
  - `IDetectorValidez`: `Codigo`, `Siguiente`, `EnlazarSiguiente(siguiente)` y `Procesar(ContextoValidez, ICollection<ResultadoDeteccion>)`, que agrega su resultado y pasa al siguiente eslabón.
  - `DetectorValidezBase`: esqueleto común. Si el hook `Detectar` lanza, el eslabón registra «No evaluable: el detector falló durante el cálculo (TipoDeExcepcion)…» y **la cadena sigue**. Del error se guarda solo el tipo, nunca el mensaje, para no arrastrar datos.
  - `ContextoValidez`: un instrumento y sus respuestas resueltas contra la opción elegida, en orden de `Item.Orden`. `TryObtenerUmbral(tipo)` lee `UmbralValidez` del instrumento.
  - `CadenaDetectoresValidez.Enlazar(detectores)` enlaza en el orden recibido y rechaza códigos repetidos; `PorDefecto()` arma los cuatro eslabones.
- **Application** (`Application/Psicometria/ServicioValidez.cs`): recibe los `IDetectorValidez` registrados, arma la cadena y la ejecuta **una vez por instrumento** de la evaluación. Cada resultado se guarda como `ResultadoValidez` con el detalle prefijado por `Instrumento <Código> v<Versión>.`.
- **DI** (`Infrastructure/DependencyInjection.cs`): cada detector se registra como `IDetectorValidez` transitorio (cada eslabón guarda su siguiente); el orden de registro es el orden de la cadena. **Un detector nuevo es una clase que hereda de `DetectorValidezBase` y una línea de registro**, sin tocar los existentes (probado con un detector registrado solo en un test).
- **El orden de la cadena no cambia los resultados**: cada eslabón es independiente y lee solo el contexto (probado con la cadena invertida y mezclada).

#### Detectores y definiciones provisorias
Definiciones provisorias, a validar con la psicóloga. «Superar un umbral» es **estrictamente mayor** que el umbral: un valor igual no marca. Sin umbral definido, el detector **no marca** y el detalle lo dice. Valor redondeado a 4 decimales (`AwayFromZero`) antes de comparar; `Valor` y `Umbral` son `numeric(10,4)`.

| Detector | Valor | Umbral (`UmbralValidez.Tipo`) | Marca si | No evaluable cuando |
|---|---|---|---|---|
| `DESEABILIDAD_SOCIAL` | Promedio, sobre los ítems con `EsDeseabilidadSocial`, de (valor de la opción elegida / valor máximo de las opciones del ítem) | `DESEABILIDAD_SOCIAL` | Valor > umbral | El instrumento no tiene ítems de deseabilidad; no hay respuestas a esos ítems; un ítem tiene valor máximo ≤ 0 |
| `LATENCIA` | Proporción de ítems respondidos con `LatenciaMs` **menor** que `LATENCIA_MIN_MS` (igual no cuenta) | `LATENCIA_PROP_MAX` (y `LATENCIA_MIN_MS` para calcular) | Valor > `LATENCIA_PROP_MAX` | Falta alguno de los dos umbrales; no hay respuestas |
| `PATRON_MECANICO` | Mayor longitud entre la racha más larga de la misma opción y la alternancia estricta más larga entre dos opciones (a, b, a, b…), en orden de ítem. El detalle dice cuál patrón | `PATRON_LONGITUD_MAX` | Valor > umbral | No hay respuestas |
| `CONSISTENCIA_INTERNA` | — | — | Nunca | Siempre: **pendiente de definición profesional**. El modelo no tiene pares de ítems ni un índice validado; no se inventa uno |

- La «misma opción» es la misma posición en la escala (`OpcionRespuesta.Orden`), porque cada ítem tiene sus propias opciones.
- Sin umbral (o con dos valores distintos para el mismo `Tipo`): `Marcado = false`, `Umbral = 0` y el detalle termina en «Sin umbral X definido para el instrumento: no se marca.» (o «más de un valor para el umbral X»). En `DESEABILIDAD_SOCIAL` y `PATRON_MECANICO` el valor se calcula igual.
- No evaluable: `Valor = 0`, `Umbral = 0`, `Marcado = false` y el detalle empieza con «No evaluable: ». El diccionario no tiene un campo de evaluabilidad; se distingue por el detalle.
- `UmbralValidez.Tipo` se guarda en mayúsculas (`UmbralValidez.Crear`). Los códigos vigentes están en `TiposUmbralValidez`: `DESEABILIDAD_SOCIAL`, `LATENCIA_MIN_MS`, `LATENCIA_PROP_MAX`, `PATRON_LONGITUD_MAX`. Ningún valor de umbral está en el código.

#### Integración con el envío definitivo
- `EvaluacionService.EnviarYCorregirAsync` ejecuta la cadena **dentro de la misma `IUnidadDeTrabajo`, después de la corrección** y antes de la auditoría, y deja pendiente un `ResultadoValidez` por detector y por instrumento (`IResultadoValidezRepositorio.ReemplazarAsync`).
- Si la cadena entera falla (por ejemplo, un eslabón que no hereda del esqueleto y lanza), `ServicioValidez` no lanza: la evaluación igual se corrige y se envía, sin resultados de validez para ese instrumento. Si falla la unidad de trabajo, los resultados se deshacen junto con el resto.
- **Reenvío**: una evaluación `Corregida` no vuelve a abrir la unidad de trabajo, así que no se recalcula ni se duplica. Además, `ReemplazarAsync` quita los resultados previos de la evaluación antes de agregar.
- **C-10**: `TieneMarcasValidez` es «algún `ResultadoValidez` con `Marcado`» y deja de estar fijo en `false`.

#### Persistencia y lectura
- Tabla `psicometria.ResultadoValidez` (migración `ResultadoValidez`) con los campos del diccionario, FK a `Evaluacion` (cascade) e índice por `EvaluacionId`.
- `GET /api/evaluaciones/{id}/validez` devuelve `ValidezEvaluacionDto(EvaluacionId, Estado, TieneMarcasValidez, Aviso, Resultados)` con `ResultadoValidezDto(Detector, Valor, Umbral, Marcado, Detalle)`. Solo `Reclutador` (con el mismo filtro provisorio por `Postulacion.ReclutadorId` de EVA-04) y `Administrador`; evaluación ajena o inexistente = 404; `Empresa` y `Candidato` = 403. Antes del envío definitivo la lista está vacía.
- **El candidato nunca ve la validez**: ningún DTO del candidato tiene campos de validez (probado por reflexión y sobre las respuestas JSON de sus endpoints).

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
  `TieneMarcasValidez` es `true` si la evaluación tiene algún `ResultadoValidez` marcado (EVA-05).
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

La detección de sesgo se prueba en:
- `TestRH.Application.Tests/DetectoresValidezTests.cs`: protocolo normal, racha, alternancia, latencia, deseabilidad alta, valor igual al umbral, umbral leído como dato, sin umbrales, latencia con un solo umbral, sin ítems de deseabilidad, máximo no positivo, umbral duplicado, consistencia pendiente, detector que lanza, orden alterado, detector agregado, código repetido, vocabulario sin veredictos y `ServicioValidez` con varios instrumentos y con la cadena rota.
- `TestRH.Application.Tests/EnvioDefinitivoTests.cs`: la cadena corre en la misma unidad, después de corregir; `TieneMarcasValidez`; cadena rota sin afectar el envío; reenvío sin duplicados; rollback; filtro por reclutador.
- `TestRH.Api.Tests/ValidezEnvioDefinitivoTests.cs` y `ValidezEndpointsTests.cs`: DI real, persistencia, reenvío, detector registrado solo en el test, reclutador dueño, ajeno (404), administrador, empresa y candidato (403) y respuestas del candidato sin validez.

Cobertura con `XPlat Code Coverage` (solo `TestRH.Application.Tests`): `DetectoresValidez.cs` 98,2 % de líneas y 92,4 % de ramas; `ServicioValidez.cs` 100 % y 100 %.

## Preguntas abiertas para la psicóloga
1. **Inversión en el puntaje de ítem**: ¿el puntaje de nivel ítem debe mostrar el valor invertido o el elegido?
2. **Inversión con escalas no equidistantes**: con opciones 1, 2 y 4, invertir 2 da 3, que no es ningún valor de la escala. ¿Es correcto?
3. **Total**: ¿suma de dimensiones (un ítem en dos dimensiones cuenta dos veces), suma de ítems u otro criterio? Con promedios, ¿tiene sentido sumar promedios o el total debería ser otra cosa (o no existir)?
4. **Borde de baremo**: ¿los tramos son cerrados en ambos extremos? ¿Qué paso usan entre tramos (1 punto, 0,01)?
5. **Redondeo**: ¿2 decimales con redondeo «hacia afuera» (2,125 → 2,13) en ítem, dimensión, total y percentil, o otro criterio?
6. **Huecos de baremo**: ¿un puntaje sin tramo debe quedar sin percentil (como hoy), o hay que exigir baremos sin huecos?
7. **Dimensión sin ítems asignados**: hoy vale 0. ¿Debe permitirse?

### Detección de sesgo (EVA-05)
8. **Superar el umbral**: ¿es estrictamente mayor (como hoy) o mayor o igual?
9. **Deseabilidad social**: ¿la normalización valor elegido / valor máximo es correcta? Con opciones 1 a 4, la opción más baja da 0,25 y no 0. ¿Conviene (elegido − mínimo) / (máximo − mínimo)? ¿Hay ítems de deseabilidad invertidos?
10. **Latencia**: ¿qué latencia mínima por ítem y qué proporción máxima son razonables? Hoy se usa la latencia de la última respuesta del ítem: si el candidato cambia una respuesta, se pisa la anterior. ¿Debe medirse la primera?
11. **Patrón mecánico**: ¿la «misma opción» es la misma posición en la escala? ¿Deben contarse otros patrones (escalera 1, 2, 3, 4…; alternancia entre más de dos opciones)? ¿Se mide por instrumento (como hoy) o sobre toda la batería?
12. **Consistencia interna**: ¿qué índice usar (pares de ítems equivalentes o inversos, diferencia máxima admitida)? Hace falta modelar los pares en el instrumento antes de implementarlo.
13. **Batería con varios instrumentos**: hoy cada instrumento se evalúa con sus propios umbrales y genera sus propios resultados. ¿Debe haber además una lectura del protocolo completo?
14. **Sin umbral**: ¿un instrumento sin umbrales debe poder asignarse, o hay que exigirlos?

## Pendiente
- Validación de las preguntas anteriores y, según las respuestas, el ajuste del motor y de sus tests.
- EVA-03: validación con 20 casos corregidos a mano.
- EVA-05, hecho salvo consistencia interna: la cadena, `ResultadoValidez`, la migración, `TieneMarcasValidez` y el endpoint de lectura. Pendientes: el índice de consistencia interna (pregunta 12) y la validación de las preguntas 8 a 14.
- Plantillas y código del umbral de deseabilidad: ver «Hallazgos de EVA-01» más abajo (corrige lo que se anotó en EVA-05: con las plantillas del backend el detector no informa «Sin umbral», sino «No evaluable»).
- Alta de un usuario Administrador y restricción de las escrituras de instrumentos y baterías al Administrador (D-07): ver «Hallazgos de EVA-01».

### Hallazgos de EVA-01 (pendientes)
Relevados el 12/11/2026 sobre `dev` con EVA-05 mergeado. No se cambió código por estos hallazgos.

**1. Umbral de deseabilidad social en las plantillas.** A resolver con Facundo, dueño de las plantillas.
- El detector `DESEABILIDAD_SOCIAL` busca `UmbralValidez.Tipo` = `DESEABILIDAD_SOCIAL` (`TiposUmbralValidez`). Las plantillas cargan `DeseabilidadSocialMax`, que se guarda como `DESEABILIDADSOCIALMAX` y no coincide.
- **Backend** (`backend/src/TestRH.Application/Psicometria/PlantillasPredeterminadasPsicometria.cs`): umbral `DeseabilidadSocialMax` = 0,80 en las líneas 177, 286, 369 y 452 (`IPV-VENTAS`, `LID-EQUIPOS`, `ATC-SERVICIO`, `ANA-GESTION`). Además, **ninguno de sus 22 ítems tiene `EsDeseabilidadSocial = true`**. Con un instrumento instalado desde estas plantillas el detector informa «No evaluable: el instrumento no tiene ítems de deseabilidad social»: corregir solo el código del umbral no alcanza para que marque.
- **Frontend**, que instala sus propias plantillas con `POST /api/instrumentos` y no usa las del backend:
  - `frontend/src/paginas/plantillasPredeterminadas.ts`: umbral `DeseabilidadSocialMax` = 0,8 en las líneas 273, 454, 587 y 720; ningún ítem con `esDeseabilidadSocial: true`. Mismo resultado: «No evaluable».
  - `frontend/src/paginas/InstrumentosPage.tsx`: el ejemplo JSON `ADAP-FICT` tiene un ítem de deseabilidad (línea 58) y el umbral `DeseabilidadSocialMax` = 0,75 (línea 73). Es el único caso en que el detector informa «Sin umbral DESEABILIDAD_SOCIAL definido para el instrumento: no se marca.». El formulario vacío de instrumento también propone `DeseabilidadSocialMax` = 0,75 (línea 101).
- Para resolver: usar `DESEABILIDAD_SOCIAL` en las plantillas de backend y frontend, y definir con la psicóloga qué ítems son de deseabilidad social (preguntas 9 y 14). Los instrumentos ya creados con el código viejo no se corrigen solos.

**2. No existe ningún usuario Administrador ni forma de crearlo.**
- La migración `Inicial` solo siembra los cuatro roles (`backend/src/TestRH.Infrastructure/Persistence/Migrations/20261005173209_Inicial.cs:211` para Administrador), sin usuarios.
- El registro público solo admite Candidato o Reclutador (`backend/src/TestRH.Application/Auth/AuthService.cs:19`). `IdentidadService` solo tiene `RegistrarCandidatoAsync` (línea 17) y `RegistrarReclutadorAsync` (línea 36). El frontend solo ofrece «Soy candidato» y «Soy reclutador» (`frontend/src/paginas/RegistroPage.tsx:15`).
- El frontend sí dejaría entrar al Administrador a `/instrumentos` y `/baterias` (`ROLES_GESTION` en `frontend/src/sesion/roles.ts:1`), pero hoy nadie puede iniciar sesión con ese rol. Los tests que lo usan emiten el token directamente con `ITokenService`.
- Consecuencia: la decisión D-07 (las escrituras de instrumentos y baterías las hace el Administrador, que actúa por la psicóloga; el Reclutador solo lee para asignar) **quedó pospuesta**. Restringir hoy las escrituras dejaría el sistema sin nadie que pueda crear instrumentos ni baterías. Tarea aparte: un alta de Administrador (por ejemplo, desde configuración, sin datos en el repositorio) y, después, la restricción con su matriz de roles. Mientras tanto, Reclutador y Administrador siguen pudiendo escribir.
- EVA-06: contraste perfil vs. puesto y el contrato C-6 real, que hoy cubre un provisorio (`Infrastructure/IA/Provisorios.cs`).
- Definición formal de los contratos C-8, C-10 y C-12 en `docs/arquitectura/`.
- EVA-04, decidido: el envío, la corrección y la auditoría son una sola operación atómica y no se separan, porque una evaluación `Completada` nunca debe persistir sin puntajes. El bloqueo por baremo con hueco, que motivaba separarlos, se resolvió devolviendo percentil nulo (EVA-02).

## Consecuencias
- Un baremo incompleto ya no impide que el candidato envíe: el puntaje bruto se guarda y el percentil queda nulo.
- Quien muestre o use el percentil tiene que contemplar el nulo. El frontend del reclutador muestra «—» y el adaptador Fake de IA, «sin baremo». El adaptador de Gemini omite los nulos al serializar (`JsonIgnoreCondition.WhenWritingNull`), así que la dimensión llega sin `percentil` ni `descriptor`; el prompt de `ServicioAnalisisIA` no dice que puedan faltar (a revisar en el módulo de IA).
- Un algoritmo nuevo es una clase que hereda de `CorrectorInstrumentoBase` y se registra como `ICorrectorStrategy`. Un instrumento nuevo con un algoritmo existente es solo datos (ADR 0003, RNF-09).
- Las reglas de ítem y total quedan fijadas por tests. Cambiarlas rompe esos tests a propósito y requiere actualizar este ADR.
- Un detector de validez nuevo es una clase y un registro. Cambiar un umbral es un dato del instrumento, no código. Cambiar una definición provisoria (por ejemplo, «mayor o igual») rompe sus tests a propósito y requiere actualizar este ADR.

## Requerimientos
RF-05, RF-07, RNF-01, RNF-04, RNF-06, RNF-07, RNF-09.
