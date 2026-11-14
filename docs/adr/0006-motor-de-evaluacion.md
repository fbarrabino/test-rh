# ADR 0006 — Motor de evaluación

## Estado
Aceptado (DOC-01, 2026-11-13). Implementado y verificado en el código y en la migración `Inicial`; los datos de instrumentos son ficticios, con aprobación de la cátedra.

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
- **Límites**: los tests usan EF Core InMemory, que ignora transacciones. La atomicidad se prueba con un doble de `IUnidadDeTrabajo` que registra commit y rollback (`EnvioDefinitivoTests`) y con la implementación real sobre InMemory (`UnidadDeTrabajoTests`, `EnvioDefinitivoEndpointsTests`). **La atomicidad real se verifica contra PostgreSQL en INT-01.** La auditoría ya es la real (GES-06: `AuditoriaService` → `AuditoriaRepositorio`). Agrega la fila a `auditoria.BitacoraAuditoria` en el mismo `AppDbContext` y no guarda por su cuenta mientras `AppDbContext.EnUnidadDeTrabajo` está activo, así que queda dentro de la transacción. `AuditoriaProvisoria` sigue en `Provisorios.cs`, pero no se usa, porque `TryAdd` no pisa el registro real. No hay estrategia de reintentos configurada; si se activa (`EnableRetryOnFailure`), la operación debe poder repetirse desde cero.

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

#### Detectores y definiciones
Definiciones vigentes (validadas en VAL-04 con material de prueba). «Superar un umbral» es **estrictamente mayor** que el umbral: un valor igual no marca. Sin umbral definido, el detector **no marca** y el detalle lo dice. Valor redondeado a 4 decimales (`AwayFromZero`) antes de comparar; `Valor` y `Umbral` son `numeric(10,4)`.

| Detector | Valor | Umbral (`UmbralValidez.Tipo`) | Marca si | No evaluable cuando |
|---|---|---|---|---|
| `DESEABILIDAD_SOCIAL` | Promedio, sobre los ítems con `EsDeseabilidadSocial`, de (valor de la opción elegida / valor máximo de las opciones del ítem) | `DESEABILIDAD_SOCIAL` | Valor > umbral | El instrumento no tiene ítems de deseabilidad; no hay respuestas a esos ítems; un ítem tiene valor máximo ≤ 0 |
| `LATENCIA` | Proporción de ítems respondidos con `LatenciaMs` **menor** que `LATENCIA_MIN_MS` (igual no cuenta) | `LATENCIA_PROP_MAX` (y `LATENCIA_MIN_MS` para calcular) | Valor > `LATENCIA_PROP_MAX` | Falta alguno de los dos umbrales; no hay respuestas |
| `PATRON_MECANICO` | Mayor longitud entre la racha más larga de la misma opción y la alternancia estricta más larga entre dos opciones (a, b, a, b…), en orden de ítem. El detalle dice cuál patrón | `PATRON_LONGITUD_MAX` | Valor > umbral | No hay respuestas |
| `CONSISTENCIA_INTERNA` | Mayor diferencia por dimensión entre ítems directos e invertidos (definición abajo) | `CONSISTENCIA_DIF_MAX` | Valor > umbral | Ninguna dimensión tiene ítems directos e invertidos respondidos |

- La «misma opción» es la misma posición en la escala (`OpcionRespuesta.Orden`), porque cada ítem tiene sus propias opciones.
- Sin umbral (o con dos valores distintos para el mismo `Tipo`): `Marcado = false`, `Umbral = 0` y el detalle termina en «Sin umbral X definido para el instrumento: no se marca.» (o «más de un valor para el umbral X»). En `DESEABILIDAD_SOCIAL` y `PATRON_MECANICO` el valor se calcula igual.
- No evaluable: `Valor = 0`, `Umbral = 0`, `Marcado = false` y el detalle empieza con «No evaluable: ». El diccionario no tiene un campo de evaluabilidad; se distingue por el detalle.
- `UmbralValidez.Tipo` se guarda en mayúsculas (`UmbralValidez.Crear`). Los códigos vigentes están en `TiposUmbralValidez`: `DESEABILIDAD_SOCIAL`, `LATENCIA_MIN_MS`, `LATENCIA_PROP_MAX`, `PATRON_LONGITUD_MAX`. Ningún valor de umbral está en el código. `CONSISTENCIA_DIF_MAX` se agrega con la implementación de la consistencia interna. `UmbralValidez.Tipo` es texto libre, así que no hace falta migración.

#### Consistencia interna: definición del equipo, FICTICIA, por criterio de cátedra
Definición adoptada el 13/11/2026 para cerrar EVA-05 con datos ficticios autorizados por la cátedra. **No es un índice validado por una profesional.** Responde, por decisión del equipo, la pregunta 12. Implementada en `DetectorConsistenciaInterna` (`Domain/Psicometria/DetectoresValidez.cs`); las plantillas predeterminadas traen `CONSISTENCIA_DIF_MAX = 0.50` (ficticio).

- **Alcance:** por instrumento, como los demás detectores, sin cambios de esquema. Usa solo `ClaveCorreccion.Invertido` y las opciones del ítem.
- **Ítems de cada dimensión:** los ítems respondidos con una `ClaveCorreccion` hacia esa dimensión. Son **directos** si la clave tiene `Invertido = false` e **invertidos** si tiene `Invertido = true`. Un ítem con claves en dos dimensiones cuenta en cada una. El `Peso` no interviene.
- **Normalización:** para cada ítem, n = (v − mín) / (máx − mín), con v el valor de la opción elegida y mín y máx sobre los valores de las opciones de ese ítem. Así n queda entre 0 y 1. En los ítems invertidos se usa 1 − n, que es la normalización del valor invertido del motor, (máx + mín) − v. Sin ese paso, una persona coherente aparecería como inconsistente. Un ítem con máx ≤ mín no se usa.
- **Diferencia por dimensión:** |promedio de n en los ítems directos − promedio de (1 − n) en los ítems invertidos|. Solo se calcula en las dimensiones que tienen al menos un ítem directo y uno invertido utilizables.
- **Valor del detector:** la mayor diferencia entre esas dimensiones, redondeada a 4 decimales (`AwayFromZero`). El detalle dice qué dimensión la produce.
- **Marca:** si el valor es **estrictamente mayor** que `CONSISTENCIA_DIF_MAX`; un valor igual no marca. Sin umbral, o con dos valores distintos para el mismo `Tipo`, el valor se calcula igual y no se marca, como en `DESEABILIDAD_SOCIAL` y `PATRON_MECANICO`.
- **No evaluable:** si ninguna dimensión tiene ítems de los dos tipos, directos e invertidos.
- Como el resto de la cadena: marca para revisión profesional, nunca invalida ni emite un veredicto.

#### Integración con el envío definitivo
- `EvaluacionService.EnviarYCorregirAsync` ejecuta la cadena **dentro de la misma `IUnidadDeTrabajo`, después de la corrección** y antes de la auditoría, y deja pendiente un `ResultadoValidez` por detector y por instrumento (`IResultadoValidezRepositorio.ReemplazarAsync`).
- Si la cadena entera falla (por ejemplo, un eslabón que no hereda del esqueleto y lanza), `ServicioValidez` no lanza: la evaluación igual se corrige y se envía, sin resultados de validez para ese instrumento. Si falla la unidad de trabajo, los resultados se deshacen junto con el resto.
- **Reenvío**: una evaluación `Corregida` no vuelve a abrir la unidad de trabajo, así que no se recalcula ni se duplica. Además, `ReemplazarAsync` quita los resultados previos de la evaluación antes de agregar.
- **C-10**: `TieneMarcasValidez` es «algún `ResultadoValidez` con `Marcado`» y deja de estar fijo en `false`.

#### Persistencia y lectura
- Tabla `psicometria.ResultadoValidez` (migración `ResultadoValidez`) con los campos del diccionario, FK a `Evaluacion` (cascade) e índice por `EvaluacionId`.
- `GET /api/evaluaciones/{id}/validez` devuelve `ValidezEvaluacionDto(EvaluacionId, Estado, TieneMarcasValidez, Aviso, Resultados)` con `ResultadoValidezDto(Detector, Valor, Umbral, Marcado, Detalle)`. Solo `Reclutador` y `Administrador`, con el filtro de visibilidad descrito abajo. Evaluación ajena o inexistente = 404; `Empresa` y `Candidato` = 403 (el controlador no admite esos roles). Antes del envío definitivo la lista está vacía.
- **Aislamiento por empresa (EVA-04)**: `EvaluacionService.PuedeAccederReclutadorAsync`, el mismo filtro para `GET /api/evaluaciones` y para la validez. El Administrador ve todas.
  - **Evaluación asignada:** el reclutador la ve si su postulación es visible para él. Eso ocurre si `Postulacion.ReclutadorId` es su `UsuarioId` o su `ICurrentUser.ReclutadorId` (reclutador de Gestión, GES-02), o si la empresa de la postulación, leída por C-2 (`IPostulacionLectura.ObtenerAsync` → `EmpresaId`), es su `ICurrentUser.EmpresaId`.
  - **Evaluación autodesbloqueada:** pertenece a la empresa dueña del **puesto de la batería** (C-2 `ObtenerPuestoAsync`), no a quien creó la postulación. Sin puesto real (`Bateria.PuestoGeneralId`), solo la ve el Administrador. `ServicioAnalisisIA.PuedeAccederAsync` aplica la misma regla al informe de IA.
  - Desde EVA-04 ya no existe la excepción que mostraba a cualquier reclutador las autodesbloqueadas sin empresa (commits `530804d` y `d1d1a5d`). Decisión del 13/11/2026: aislamiento estricto.
- **Asignación (EVA-04)**: `EvaluacionService.AsignarAsync`.
  - **Con `PostulacionId`:**
    - la postulación tiene que existir, ser del candidato y ser visible para quien asigna; si no, la respuesta es **404**, igual que con un recurso de otra empresa (ADR 0005);
    - la batería tiene que ser del mismo puesto («La batería no corresponde al puesto de la postulación», 400);
    - un puesto real tiene que estar activo;
    - un cuestionario suelto viaja en una batería de un solo instrumento **del puesto de la postulación**.
  - **Sin `PostulacionId`:**
    - se usa la postulación del puesto de la batería;
    - si ya existe y es de otro reclutador u otra empresa, **no se reutiliza** (400, sin postulación compartida);
    - si hay que crearla para un puesto real, ese puesto tiene que estar activo y ser de la empresa de quien asigna;
    - la postulación nueva guarda el `ReclutadorId` de Gestión si lo hay y, si no, el `UsuarioId`.
- **Listado para asignar** (`GET /api/candidatos` sin `page`, D-06): el Administrador ve todos los candidatos. El reclutador ve solo los que tienen al menos una postulación visible para él. Un candidato sin postulación se suma desde Gestión (alta con postulación) o se autodesbloquea por código.
- **Autodesbloqueo por código** (`DesbloquearPorCodigoAsync`):
  - el código de una batería deja la evaluación en el puesto de esa batería, que tiene que estar activo;
  - el código de un cuestionario suelto usa solo baterías del puesto general, así que nunca suma al candidato al puesto de una empresa.
- **Límite conocido:** el índice único (`PuestoId`, `CandidatoId`) admite una sola postulación general por candidato. Un autodesbloqueo del puesto general puede caer en la postulación general que creó un reclutador. Ese reclutador no ve la evaluación (regla de autodesbloqueo), pero el cambio de estado de la postulación al corregir la alcanza. Se resuelve asociando las baterías a puestos reales (EVA-01).
- **El candidato nunca ve la validez**: ningún DTO del candidato tiene campos de validez (probado por reflexión y sobre las respuestas JSON de sus endpoints).

### Contratos
Las firmas reales de C-6 (provisorio hasta EVA-06), C-8, C-10 y C-12 están en [contratos-evaluacion.md](../arquitectura/contratos-evaluacion.md). C-10 sumó `EsAutodesbloqueadaAsync`, que consume `ServicioAnalisisIA`.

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
12. **Consistencia interna**: ¿qué índice usar (pares de ítems equivalentes o inversos, diferencia máxima admitida)? Hace falta modelar los pares en el instrumento antes de implementarlo. *Respondida por el equipo con una definición FICTICIA, por criterio de cátedra: ver «Consistencia interna: definición del equipo, FICTICIA, por criterio de cátedra».*
13. **Batería con varios instrumentos**: hoy cada instrumento se evalúa con sus propios umbrales y genera sus propios resultados. ¿Debe haber además una lectura del protocolo completo?
14. **Sin umbral**: ¿un instrumento sin umbrales debe poder asignarse, o hay que exigirlos?

## Pendiente
- Validación de las preguntas anteriores y, según las respuestas, el ajuste del motor y de sus tests.
- EVA-03, cerrado: 20 casos FICTICIOS calculados a mano por el equipo, sin discrepancias, aceptados por la cátedra como validación ([validacion/motor.md](../validacion/motor.md)).
- EVA-05, hecho salvo consistencia interna: la cadena, `ResultadoValidez`, la migración, `TieneMarcasValidez` y el endpoint de lectura. Falta implementar la consistencia interna con la definición FICTICIA de este ADR (umbral `CONSISTENCIA_DIF_MAX`). Las preguntas 8 a 11, 13 y 14 siguen abiertas.
- EVA-04, cerrado: aislamiento por empresa, asignación contra el puesto de la postulación y sin postulación compartida (ver «Persistencia y lectura»). Queda el límite de la postulación general única por candidato.
- EVA-06: contraste perfil vs. puesto y el contrato C-6 real, que hoy cubre un provisorio (`Infrastructure/IA/Provisorios.cs`). Escala y estados en [contratos-evaluacion.md](../arquitectura/contratos-evaluacion.md).
- EVA-01: restricción de las escrituras de instrumentos y baterías al Administrador (D-07) y baterías asociadas a puestos reales. Ver «Hallazgos de EVA-01».
- EVA-04, decidido: el envío, la corrección y la auditoría son una sola operación atómica y no se separan, porque una evaluación `Completada` nunca debe persistir sin puntajes. El bloqueo por baremo con hueco, que motivaba separarlos, se resolvió devolviendo percentil nulo (EVA-02).

### Hallazgos de EVA-01
Relevados el 12/11/2026 y actualizados el 13/11/2026 sobre `dev` en `eea6ee4`. Estos hallazgos no cambiaron código de EVA-01.

**1. Umbral de deseabilidad social en las plantillas: resuelto** (commit `e63bfc8`, Facundo).
- **Backend** (`backend/src/TestRH.Application/Psicometria/PlantillasPredeterminadasPsicometria.cs`):
  - Las cuatro plantillas (`IPV-VENTAS`, `LID-EQUIPOS`, `ATC-SERVICIO`, `ANA-GESTION`) cargan `TiposUmbralValidez.DeseabilidadSocial` = 0,80 (líneas 177, 286, 369 y 452).
  - Cada una tiene un ítem con `EsDeseabilidadSocial = true` (líneas 168, 277, 360 y 443): 4 de 22 ítems en total.
- **Frontend**:
  - `frontend/src/paginas/plantillasPredeterminadas.ts` usa `DESEABILIDAD_SOCIAL` = 0,8 (líneas 273, 454, 587 y 720), con ítems de deseabilidad en las líneas 252, 433, 566 y 699.
  - En `frontend/src/paginas/InstrumentosPage.tsx`, el ejemplo `ADAP-FICT` (ítem en la línea 58) y el formulario vacío usan `DESEABILIDAD_SOCIAL` = 0,75 (líneas 73 y 101).
- Con esto, el detector de deseabilidad evalúa los instrumentos instalados desde las plantillas.
- Sigue pendiente:
  - Ninguna plantilla trae `LATENCIA_MIN_MS`, `LATENCIA_PROP_MAX`, `PATRON_LONGITUD_MAX` ni `CONSISTENCIA_DIF_MAX`, así que esos detectores informan «Sin umbral…».
  - Los instrumentos creados antes con `DeseabilidadSocialMax` no se corrigen solos.

**2. Administrador inicial: resuelto** (GES-01, Facundo).
- **Seeder:** `AdminInicialSeeder` (`backend/src/TestRH.Infrastructure/Auth/AdminInicialSeeder.cs`) es un `IHostedService` registrado en `Infrastructure/DependencyInjection.cs`.
- **Configuración:** lee `AdminInicial:Email` y `AdminInicial:Password` de user-secrets o variables de entorno. Si falta alguno, no hace nada.
- **Idempotencia:** si el correo ya existe, solo le agrega el rol. Si Identity rechaza la contraseña, deja un warning y no lanza.
- **Test:** `AuthEndpointsTests.AdminInicialSeeder_crea_administrador_desde_configuracion_y_permite_login`.
- El registro público sigue admitiendo solo Candidato o Reclutador (`backend/src/TestRH.Application/Auth/AuthService.cs:19`).

**3. D-07 sigue sin aplicarse.**
- `InstrumentosController` exige `[Authorize(Roles = Reclutador, Administrador)]` a nivel de clase, para lecturas y escrituras.
- En el frontend, `/instrumentos` y `/baterias` usan `ROLES_GESTION` (`frontend/src/sesion/roles.ts`), que incluye Empresa, rol que el backend rechaza con 403.
- Con el Administrador inicial ya no hay bloqueo: la restricción y su matriz de roles quedan para EVA-01.

**4. Baterías y puestos.**
- `CrearBateriaRequest.PuestoId` se acepta sin validar que el puesto exista ni que sea de la empresa. Sin puesto, se usa `Bateria.PuestoGeneralId`.
- `EditarBateriaRequest` no permite cambiar el puesto.
- No hay FK `Bateria.PuestoId` → `Puesto` (INT-01).

## Consecuencias
- Un baremo incompleto ya no impide que el candidato envíe: el puntaje bruto se guarda y el percentil queda nulo.
- Quien muestre o use el percentil tiene que contemplar el nulo. El frontend del reclutador muestra «—» y el adaptador Fake de IA, «sin baremo». El adaptador de Gemini omite los nulos al serializar (`JsonIgnoreCondition.WhenWritingNull`), así que la dimensión llega sin `percentil` ni `descriptor`; el prompt de `ServicioAnalisisIA` no dice que puedan faltar (a revisar en el módulo de IA).
- Un algoritmo nuevo es una clase que hereda de `CorrectorInstrumentoBase` y se registra como `ICorrectorStrategy`. Un instrumento nuevo con un algoritmo existente es solo datos (ADR 0003, RNF-09).
- Las reglas de ítem y total quedan fijadas por tests. Cambiarlas rompe esos tests a propósito y requiere actualizar este ADR.
- Un detector de validez nuevo es una clase y un registro. Cambiar un umbral es un dato del instrumento, no código. Cambiar una definición provisoria (por ejemplo, «mayor o igual») rompe sus tests a propósito y requiere actualizar este ADR.

## Requerimientos
RF-05, RF-07, RNF-01, RNF-04, RNF-06, RNF-07, RNF-09.
