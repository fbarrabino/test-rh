# Estado de implementación — requerimientos y base de datos

- **Fecha del relevamiento:** 12/11/2026 (`date`: `Thu Nov 12 11:50:52 -03 2026`).
- **Commit base:** `cf39e4c` (rama `dev`, con EVA-02 mergeado, PR #17).
- **Alcance:** solo lo que está en `dev` en ese commit. No se consideraron ramas sin mergear: `feat/eva-08-perfil-validez`, `feat/ges-11-abmc-gestion`, `feat/ia-04-reporte-devolutivo`, `feat/ia-05-solicitud-ia`, `lau-rama` y `ramafacu`.
- **Fuentes:** [requerimientos.md](requerimientos.md), [db/](db/README.md), [adr/](adr/), [arquitectura/contratos-ia.md](arquitectura/contratos-ia.md), `AppDbContext.cs`, las tres migraciones y el código de `backend/` y `frontend/`.

## Cómo se clasifica

| Estado | Criterio |
|---|---|
| **Implementado** | Hay código y al menos un test que lo cubre, o evidencia directa y verificable (por ejemplo, ejecutar la API). |
| **Parcial** | Hay código, pero falta parte del alcance del requerimiento o falta un test que lo cubra. |
| **No implementado** | No hay código que cumpla el requerimiento. Puede haber insumos sueltos (una columna, un enum), que se mencionan. |

Los números entre paréntesis junto a un archivo de tests son métodos de test (una `Theory` cuenta una vez).

Rutas abreviadas: `Api/` = `backend/src/TestRH.Api/`, `App/` = `backend/src/TestRH.Application/`, `Dom/` = `backend/src/TestRH.Domain/`, `Inf/` = `backend/src/TestRH.Infrastructure/`, `TApi/` = `backend/tests/TestRH.Api.Tests/`, `TApp/` = `backend/tests/TestRH.Application.Tests/`, `web/` = `frontend/src/`.

## 1. Resumen

| | Implementado | Parcial | No implementado | Total |
|---|---|---|---|---|
| Funcionales (RF-01 a RF-15) | 2 | 7 | 6 | 15 |
| No funcionales (RNF-01 a RNF-10) | 2 | 7 | 1 | 10 |
| **Total** | **4** | **14** | **7** | **25** |

| Base de datos | Cantidad |
|---|---|
| Entidades del diseño | 29 |
| Implementadas (en `AppDbContext` y en una migración) | 18 |
| No implementadas | 11 |
| Esquemas del diseño / existentes | 4 / 3 (`gestion`, `psicometria`, `ia`; no existe `auditoria`) |
| Tablas extra no previstas | 6 (tablas auxiliares de ASP.NET Core Identity) |

Verificación del commit base: `dotnet build` 0 errores y 0 advertencias; `dotnet test` 142 tests, 0 fallidos (93 + 49); `npm test` 35 tests, 0 fallidos; `npm run build` y `npm run lint` sin errores. Detalle en la sección 4.

## 2. Requerimientos

### 2.1 Funcionales

| ID | Estado | Evidencia (código y tests) | Brecha |
|---|---|---|---|
| RF-01 Usuarios, roles y acceso | Parcial | Backend: `Api/Controllers/AuthController.cs` (`POST api/auth/registro`, `POST api/auth/login`, `GET api/auth/usuario-actual`), `App/Auth/AuthService.cs`, `Inf/Identity/IdentidadService.cs`, `Inf/Auth/JwtTokenService.cs`; 4 roles sembrados en `AppDbContext` (`Dom/Roles.cs`); bloqueo tras 5 intentos. Tests: `TApi/AuthEndpointsTests.cs` (13), `TApp/AuthServiceTests.cs` (8). Frontend: `web/paginas/LoginPage.tsx`, `RegistroPage.tsx`, `web/sesion/Sesion.tsx` (`RutaProtegida`); tests `LoginPage.test.tsx`, `RegistroPage.test.tsx`, `RutaProtegida.test.tsx`. | El registro solo crea Candidato o Reclutador; no hay gestión de usuarios ni alta de Administrador o Empresa. No hay organización: nada restringe a un reclutador a los datos de su empresa. |
| RF-02 ABMC de empresas, reclutadores, candidatos y puestos | Parcial | `Dom/Gestion/Candidato.cs` (alta solo vía registro), `Dom/Gestion/Postulacion.cs` (estados `Registrada`, `EnEvaluacion`, `Evaluada`, `EnEntrevista`, `Cerrada` como constantes de texto); la postulación se crea sola al asignar (`PsicometriaRepositorio.ObtenerOCrearPostulacionAsync`). Sin tests propios de RF-02. | No existen `Empresa`, `Reclutador`, `Puesto` ni `PuestoDimension`, ni endpoints de ABMC. La postulación no aplica el patrón State. `Postulacion.PuestoId` usa un puesto fijo (`Bateria.PuestoGeneralId`) y `ReclutadorId` guarda el Id del usuario que asigna; al desbloquear por código guarda el Id del usuario candidato. |
| RF-03 Instrumentos y baterías | Parcial | Backend: `Api/Controllers/InstrumentosController.cs` (listar, catálogo, obtener, crear, editar con nueva versión si ya se usó, activar/desactivar, importar JSON, plantillas predeterminadas, listar y crear baterías), `App/Psicometria/InstrumentoService.cs`, `Dom/Psicometria/Catalogo.cs`. Tests: `TApi/PsicometriaEndpointsTests.cs` (importar, versionar al editar, plantillas, candidato sin acceso). Frontend: `web/paginas/InstrumentosPage.tsx` (rutas `/instrumentos` y `/baterias`); test `CuestionariosPage.test.tsx`. | Las baterías no se asocian a puestos reales: todas usan `Bateria.PuestoGeneralId`. La baja es lógica (`Activo`), no hay borrado. |
| RF-04 Asignación y rendición | Parcial | Backend: `Api/Controllers/EvaluacionesController.cs` (`GET/POST api/evaluaciones`, `GET api/candidatos`, `api/mis-evaluaciones/...`: listar, desbloquear por código, obtener, iniciar, guardar respuesta, enviar), `App/Psicometria/EvaluacionService.cs`, `Dom/Psicometria/Evaluacion.cs` (State). Retoma (`SiguienteItemId`), modificación de respuestas hasta el envío, envío idempotente. Tests: `TApi/PsicometriaEndpointsTests.Flujo_completo_asignacion_consentimiento_retoma_envio_idempotente_y_aislamiento_entre_candidatos`, `Candidato_puede_desbloquear_cuestionario...`, `TApp/MotorCorreccionTests.Patron_State_respeta_la_matriz_de_transiciones_validas_e_invalidas`. Frontend: `EvaluacionesReclutadorPage.tsx`, `MisEvaluacionesPage.tsx`, `RendirEvaluacionPage.tsx`; tests en `CuestionariosPage.test.tsx`. | El reclutador ve todas las evaluaciones y todos los candidatos (`ListarParaReclutadorAsync`, `ListarCandidatosAsignablesAsync` no filtran por empresa). |
| RF-05 Corrección determinística | **Implementado** | `Dom/Psicometria/MotorCorreccion.cs` (`ICorrectorStrategy`, `CorrectorInstrumentoBase`, `CorrectorFactory`, tres estrategias); `TestRH.Domain` no referencia paquetes; `EvaluacionService` no depende del módulo de IA. Tests: `TApp/MotorCorreccionTests.cs` (incluye determinismo en 1000 ejecuciones) y el flujo completo de `PsicometriaEndpointsTests`. Decisión: [ADR 0006](adr/0006-motor-de-evaluacion.md). | — (reglas marcadas «regla vigente» en ADR 0006, pendientes de validación con la psicóloga). |
| RF-06 Contraste perfil vs. puesto | No implementado | Solo existe `web/componentes/PerfilRadar.tsx`, una ilustración del login con valores ficticios fijos. `EvaluacionesReclutadorPage.tsx` muestra puntajes por dimensión, sin rango requerido. | Falta `PuestoDimension`, el cálculo de coincidencias, brechas y aspectos a profundizar, y su gráfico. |
| RF-07 Validez y sesgo | No implementado | Solo insumos: `Respuesta.LatenciaMs` se registra (test de frontend verifica latencia ≥ 1), `Item.EsDeseabilidadSocial` y `UmbralValidez` se guardan. `EvaluacionService.ObtenerPorPostulacionAsync` devuelve `TieneMarcasValidez: false` fijo. | Faltan los detectores (Chain of Responsibility), `ResultadoValidez` y la marca de revisión. |
| RF-08 Anonimización antes de la IA | **Implementado** | `App/IA/ClienteIAAnonimizador.cs` (Decorator, lista blanca y escáner con falla cerrada), `Inf/IA/RegistroClienteIA.AgregarClienteIA` (única ruta al adaptador). Tests: `TApp/ClienteIAAnonimizadorTests.cs` (6), `TApi/ArquitecturaIATests.cs` (5), `TApp/ServicioAnalisisIATests.Al_proveedor_solo_llega_el_perfil_del_contrato_C6`. | — |
| RF-09 Informe de perfil con IA | Parcial | Backend: `App/IA/ServicioAnalisisIA.cs` (Facade `IAnalisisIA`), `Api/Controllers/InformesIAController.cs` (`POST/GET api/evaluaciones/{evaluacionId}/informe`), `Dom/IA/InformeIA.cs`, `Inf/Persistence/InformeIARepositorio.cs`. Tests: `TApp/ServicioAnalisisIATests.cs` (16), `TApi/InformesIAEndpointsTests.cs` (4), `TApi/InformeIARepositorioTests.cs` (2). | El contraste con el puesto no llega: el perfil usa `PerfilCalculadoProvisorio` con rango requerido y estado en `null`. No hay pantalla en el frontend que pida o muestre el informe. |
| RF-10 Proveedor sustituible y sin veredicto | Parcial | Adapter `Inf/IA/ClienteIAGemini.cs` y `ClienteIAFake.cs`, elegido por `IA:Proveedor`; guardarraíl `App/IA/GuardarrailContenidoIA.cs` con una regeneración. Tests: `TApi/AdaptadoresIATests.La_configuracion_elige_el_adaptador_sin_tocar_codigo`, `TApp/GuardarrailContenidoIATests.cs` (4), `ServicioAnalisisIATests` (regeneración y rechazo). | El registro de cada solicitud no persiste: `IRegistroSolicitudesIA` está implementado por `RegistroSolicitudesIAVacio` (`Inf/IA/Provisorios.cs`) y no existe la tabla `SolicitudIA`. |
| RF-11 Reporte devolutivo | No implementado | Solo reglas previas: `TipoSalidaIA.ReporteDevolutivo`, el bloqueo del decorador para datos del puesto y validez, y el vocabulario extra del guardarraíl, con tests. | Faltan la generación, `ReporteDevolutivo`, la revisión profesional, los endpoints y la pantalla del candidato. |
| RF-12 Reuniones y notificaciones | No implementado | — | Faltan `Reunion`, `ReunionParticipante`, Observer y notificaciones. |
| RF-13 Bitácora de auditoría | No implementado | Contrato `App/Auditoria/IAuditoriaRegistro.cs` con implementación provisoria `AuditoriaProvisoria` que solo escribe en el log (`Inf/IA/Provisorios.cs`); hoy solo la usa el decorador de IA al bloquear. | Faltan `BitacoraAuditoria`, el esquema `auditoria` y el registro de creación, modificación y consulta. |
| RF-14 Tablero del reclutador | No implementado | Lo más cercano es el listado de `EvaluacionesReclutadorPage.tsx`, sin filtros por puesto, candidato o etapa ni consolidación por empresa. | Falta el tablero con filtros (Specification). |
| RF-15 Derechos sobre datos (Ley 25.326) | No implementado | Solo `Candidato.Anonimizado` y `FechaAnonimizacion`; `ListarCandidatosAsignablesAsync` excluye candidatos anonimizados. | Faltan `SolicitudDerechos`, el flujo de acceso, rectificación y supresión, y la anonimización ([ADR 0004](adr/0004-supresion-por-anonimizacion.md)). |

### 2.2 No funcionales

| ID | Estado | Evidencia | Brecha |
|---|---|---|---|
| RNF-01 Seguridad y separación | Parcial | Hash con sal de Identity, sin hasher propio: test `AuthEndpointsTests.La_contrasena_se_guarda_con_hash_y_no_en_texto_plano`. Las tablas de `psicometria` no tienen columnas de identificación (migración `PsicometriaInicial`). `[Authorize]` con roles en `EvaluacionesController`, `InstrumentosController` e `InformesIAController`; acceso por dueño en `ObtenerEvaluacionPropiaAsync` y `ServicioAnalisisIA.PuedeAccederAsync`. Tests: `Candidato_no_puede_crear_ni_listar_instrumentos_de_gestion`, aislamiento entre candidatos en el flujo completo, `Otro_reclutador_recibe_404_y_el_candidato_403`. | No hay autorización por empresa. Ningún test verifica la separación de esquemas. |
| RNF-02 Marco legal | Parcial | `ConsentimientoInformado` (`Dom/Gestion/Postulacion.cs`) con `AceptaTratamientoDatos` y `AceptaUsoIA`; `EvaluacionService.IniciarAsync` exige ambos antes de iniciar y el texto (`TextoConsentimientoVigente`) avisa del uso de IA. Tests: el flujo completo verifica 400 sin consentimiento y el inicio tras aceptar; `CuestionariosPage.test.tsx` muestra el texto y exige las casillas. | Ningún test cubre el rechazo con `AceptaUsoIA = false`. No hay política de retención ni supresión implementada (ADR 0004 pendiente). No hay previsiones verificables de la Ley 23.592. |
| RNF-03 Rendimiento | No implementado | No hay mediciones. `IA:TimeoutSegundos` = 25 en `appsettings.json` limita la generación, pero no es una medición. | Medir consultas (< 2 s) e informe IA (< 30 s). |
| RNF-04 Disponibilidad sin IA | Parcial | La corrección no depende de la IA: `EvaluacionService` recibe solo repositorio, fábrica y reloj. Con el proveedor caído, el informe queda `NoDisponible` (503) sin lanzar: tests `ServicioAnalisisIATests.Un_fallo_del_proveedor_no_lanza_y_deja_el_informe_no_disponible`, `AdaptadoresIATests.Gemini_con_dos_5xx_seguidos_queda_proveedor_no_disponible`. | Falta una prueba de rendición y corrección con el proveedor caído (los tests usan el adaptador Fake). |
| RNF-05 Responsive | Parcial | `web/index.css` tiene una media query `@media (max-width: 640px)`. | No se verificó en escritorio, tableta ni móvil. |
| RNF-06 Arquitectura y patrones | Parcial | Capas: cuatro proyectos; `Domain` sin referencias, `Application` → `Domain`, `Infrastructure` → `Application` y `Domain`, `Api` → `Application` e `Infrastructure`. Detalle por patrón en la tabla 2.3. | Faltan Chain of Responsibility, Specification y Observer. Unit of Work y DTO con capa de mapeo, parciales. |
| RNF-07 Calidad y trazabilidad | Parcial | Cobertura de líneas medida con `coverlet.collector`, ya referenciado en los proyectos de tests: `TestRH.Application` 78,39 % solo con `TestRH.Api.Tests` (la cobertura combinada no puede ser menor). OpenAPI: con la API levantada en perfil `http` (Development), `GET /openapi/v1.json` → HTTP 200 con 20 rutas `/api/...`. Remoto: `origin` en GitHub con `origin/main` y `origin/dev`. | No hay registro de los 20 casos manuales. OpenAPI se publica solo en Development (`app.MapOpenApi()`), sin interfaz Swagger UI. |
| RNF-08 Stack | **Implementado** | ASP.NET Core Web API (.NET 10), React 19 con TypeScript, `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`. LLM por HTTP: `ClienteIAGemini` usa `HttpClient` contra `generativelanguage.googleapis.com`, sin SDK ni modelos locales; test `AdaptadoresIATests.Gemini_manda_la_clave_en_el_encabezado_y_devuelve_texto_y_version_del_modelo` con un handler HTTP falso. | Ningún test llama al proveedor real. |
| RNF-09 Extensibilidad | Parcial | Instrumento nuevo como datos (crear, importar JSON, plantillas) con `TipoCorreccion` resuelto por `CorrectorFactory`; proveedor por configuración (test `La_configuracion_elige_el_adaptador_sin_tocar_codigo`). | No existen empresas ni puestos, así que su alta no puede verificarse. |
| RNF-10 Despliegue y configuración | **Implementado** | `UserSecretsId` en `Api/TestRH.Api.csproj`; `appsettings.json` sin secretos; cadena de conexión `ConnectionStrings:TestRH`, `Jwt:Key`, `IA:Gemini:ApiKey` y límites (`IA:TimeoutSegundos`, `IA:MaxRegeneraciones`) se leen de configuración. Verificado: sin `Jwt:Key` la API no arranca (`OptionsValidationException`); con `Jwt__Key` como variable de entorno arranca y sirve OpenAPI. | — |

### 2.3 Patrones (RNF-06)

| Patrón | Estado | Evidencia |
|---|---|---|
| Repository | Implementado | `IPsicometriaRepositorio` / `PsicometriaRepositorio`, `IInformeIARepositorio` / `InformeIARepositorio`; test `InformeIARepositorioTests` (2) y tests de integración. |
| Unit of Work | Parcial | `PsicometriaRepositorio.RegistrarCorreccionAtomicaAsync` abre una transacción y guarda puntajes, estado y postulación juntos. Los tests usan EF Core InMemory, que ignora transacciones (`TransactionIgnoredWarning` silenciado en `TestRHFactory`): la atomicidad no está probada. |
| Strategy, Factory Method, Template Method | Implementado | `MotorCorreccion.cs`; `MotorCorreccionTests` (ADR 0006). |
| Decorator | Implementado | `ClienteIAAnonimizador`; `ClienteIAAnonimizadorTests`, `ArquitecturaIATests`. |
| Adapter | Implementado | `ClienteIAGemini`, `ClienteIAFake`; `AdaptadoresIATests` (11). |
| Facade | Implementado | `IAnalisisIA` / `ServicioAnalisisIA`; `ServicioAnalisisIATests`. |
| State | Implementado (evaluación) | `EstadoEvaluacion` y sus cuatro estados en `Dom/Psicometria/Evaluacion.cs`; test `Patron_State_respeta_la_matriz_de_transiciones_validas_e_invalidas`. La postulación (RF-02) no lo usa. |
| Chain of Responsibility | No implementado | Sin código (era para RF-07). |
| Specification | No implementado | Sin código (RF-01, RF-14). |
| Observer | No implementado | Sin código (RF-12). |
| DTO con capa de mapeo | Parcial | Los controladores devuelven DTOs (`PsicometriaDtos.cs`, `AuthDtos.cs`, `DtosIA.cs`). El mapeo está en métodos privados de los servicios (`AResumenCandidato`, `AResumenReclutador`, `ADtoDetalle`), no en una capa propia. |
| Inyección de dependencias | Implementado | `Inf/DependencyInjection.cs`, `Api/Program.cs`; `ArquitecturaIATests` revisa los registros. |

## 3. Base de datos: diseño contra implementación

Diseño: [db/README.md](db/README.md) y los tres diccionarios. Implementación: `Inf/Persistence/AppDbContext.cs` y `Inf/Persistence/Migrations/`. `dotnet ef migrations has-pending-model-changes` respondió `No changes have been made to the model since the last migration.`: el modelo y las migraciones coinciden.

### 3.1 Las 29 entidades

| # | Entidad | Esquema del diseño | ¿En AppDbContext? | Migración que la crea | Esquema real |
|---|---|---|---|---|---|
| 1 | Usuario | gestion | Sí (Identity, `Users`) | Inicial | gestion |
| 2 | Empresa | gestion | No | — | — |
| 3 | Reclutador | gestion | No | — | — |
| 4 | Candidato | gestion | Sí (`Candidatos`) | Inicial | gestion |
| 5 | Puesto | gestion | No | — | — |
| 6 | PuestoDimension | gestion | No | — | — |
| 7 | Postulacion | gestion | Sí (`Postulaciones`) | PsicometriaInicial | gestion |
| 8 | Reunion | gestion | No | — | — |
| 9 | ReunionParticipante | gestion | No | — | — |
| 10 | ConsentimientoInformado | gestion | Sí (`Consentimientos`) | PsicometriaInicial | gestion |
| 11 | SolicitudDerechos | gestion | No | — | — |
| 12 | Instrumento | psicometria | Sí | PsicometriaInicial | psicometria |
| 13 | Dimension | psicometria | Sí | PsicometriaInicial | psicometria |
| 14 | Item | psicometria | Sí | PsicometriaInicial | psicometria |
| 15 | OpcionRespuesta | psicometria | Sí | PsicometriaInicial | psicometria |
| 16 | ClaveCorreccion | psicometria | Sí | PsicometriaInicial | psicometria |
| 17 | Baremo | psicometria | Sí | PsicometriaInicial | psicometria |
| 18 | UmbralValidez | psicometria | Sí | PsicometriaInicial | psicometria |
| 19 | Bateria | psicometria | Sí | PsicometriaInicial | psicometria |
| 20 | BateriaInstrumento | psicometria | Sí | PsicometriaInicial | psicometria |
| 21 | Evaluacion | psicometria | Sí | PsicometriaInicial | psicometria |
| 22 | EvaluacionInstrumento | psicometria | Sí | PsicometriaInicial | psicometria |
| 23 | Respuesta | psicometria | Sí | PsicometriaInicial | psicometria |
| 24 | Puntaje | psicometria | Sí | PsicometriaInicial | psicometria |
| 25 | ResultadoValidez | psicometria | No | — | — |
| 26 | InformeIA | ia | Sí (`InformesIA`) | InformeIA | ia |
| 27 | SolicitudIA | ia | No | — | — |
| 28 | ReporteDevolutivo | ia | No | — | — |
| 29 | BitacoraAuditoria | auditoria | No | — | — (el esquema no existe) |

Ninguna entidad implementada quedó en un esquema distinto del previsto.

### 3.2 Entidades extra no previstas

`Usuario` usa ASP.NET Core Identity, que agrega seis tablas en `gestion` (migración `Inicial`): `Rol`, `UsuarioRol`, `UsuarioClaim`, `UsuarioLogin`, `UsuarioToken` y `RolClaim`. `Rol` se siembra con los cuatro roles (Administrador, Empresa, Reclutador, Candidato).

### 3.3 Diferencias de campos

| Entidad | Diferencia con el diccionario |
|---|---|
| Usuario | No tiene columna `Rol`: el rol va en `UsuarioRol` → `Rol`. Tiene las columnas propias de Identity (`UserName`, `NormalizedUserName`, `NormalizedEmail`, `EmailConfirmed`, `PasswordHash`, `SecurityStamp`, `ConcurrencyStamp`, `PhoneNumber`, `PhoneNumberConfirmed`, `TwoFactorEnabled`, `LockoutEnd`, `LockoutEnabled`, `AccessFailedCount`). `Email` admite nulos en la tabla; la obligatoriedad y la unicidad las aplican Identity (`RequireUniqueEmail`) y el índice único sobre `NormalizedEmail`. |
| Bateria | `PuestoId` existe, pero sin tabla `Puesto`; las baterías creadas desde la aplicación usan el valor fijo `Bateria.PuestoGeneralId`. |
| Resto de las 18 | Mismos campos y nulabilidad que el diccionario. Las longitudes de texto y la precisión decimal (`numeric(10,2)`) son de la implementación; el diccionario no las fija. |

Datos semilla FICTICIOS en `PsicometriaInicial`: un instrumento (`CPS-FICT`) con 2 dimensiones, 4 ítems con 4 opciones cada uno, claves, baremos y una batería.

### 3.4 Claves e índices

| Entidad | Diferencia con el diccionario |
|---|---|
| Usuario | UK de correo como índice único `EmailIndex` sobre `NormalizedEmail`. Índice único extra `UserNameIndex` sobre `NormalizedUserName` (Identity). |
| OpcionRespuesta | Índice único extra `IX_OpcionRespuesta_ItemId_Orden` (`ItemId`, `Orden`), no previsto en el diccionario. |
| Postulacion | Índice no único extra `IX_Postulacion_CandidatoId`. La UK (`PuestoId`, `CandidatoId`) existe. |
| InformeIA | Índice no único extra `IX_InformeIA_EvaluacionId_FechaGeneracion`. |
| Evaluacion, Puntaje, ConsentimientoInformado | Índices no únicos sobre `PostulacionId`, `EvaluacionId` y `CandidatoId`. |
| Resto | Las PK, PK compuestas y UK compuestas del diccionario existen (Candidato, Instrumento, Dimension, Item, BateriaInstrumento, EvaluacionInstrumento, Respuesta). |

### 3.5 Claves foráneas

**Existen** (todas dentro del mismo esquema):

- `gestion`: `Candidato.UsuarioId` → `Usuario` (Restrict) y las FK de las tablas de Identity.
- `psicometria`: `Dimension`, `Item` y `UmbralValidez` → `Instrumento` (Cascade); `OpcionRespuesta` → `Item` (Cascade); `ClaveCorreccion.ItemId` → `Item` (Cascade) y `ClaveCorreccion.DimensionId` → `Dimension` (Restrict); `Baremo` → `Dimension` (Cascade); `BateriaInstrumento` → `Bateria` (Cascade) e `Instrumento` (Restrict); `Evaluacion.BateriaId` → `Bateria` (Restrict); `EvaluacionInstrumento` → `Evaluacion` (Cascade) e `Instrumento` (Restrict); `Respuesta` → `Evaluacion` (Cascade), `Item` y `OpcionRespuesta` (Restrict); `Puntaje.EvaluacionId` → `Evaluacion` (Cascade).

**Previstas en el diccionario y ausentes:**

| Columna | Destino previsto | Entre esquemas |
|---|---|---|
| `Postulacion.CandidatoId` | Candidato | No |
| `Postulacion.PuestoId`, `ReclutadorId` | Puesto, Reclutador (no existen) | No |
| `ConsentimientoInformado.CandidatoId` | Candidato | No |
| `Bateria.PuestoId` | Puesto (no existe) | Sí |
| `Evaluacion.PostulacionId` | Postulacion | Sí |
| `Puntaje.InstrumentoId`, `ItemId`, `DimensionId` | Instrumento, Item, Dimension | No |
| `InformeIA.EvaluacionId` | Evaluacion | Sí |

**Resultado (actualizado en INT-01):** las FK entre esquemas están activas: `Evaluacion`→`Postulacion`, `Bateria`→`Puesto`, `InformeIA`/`SolicitudIA`/`ReporteDevolutivo`→`Evaluacion` y `BitacoraAuditoria`→`Usuario`. `PuestoDimension` sigue sin FK (ADR 0002) y `Postulacion` no tiene FK a `Puesto` ni a `Reclutador` porque el flujo "sin puesto" usa `PuestoGeneralId` y, en el autodesbloqueo, el usuario del candidato como `ReclutadorId`. La migración `Inicial` es única. `PuestoGeneralId` existe como fila técnica (empresa y puesto con filtro global, invisibles para la aplicación) para sostener la FK de `Bateria`.

### 3.6 Migraciones

| Migración | Crea |
|---|---|
| `20261005173209_Inicial` | Esquema `gestion`; `Usuario`, `Candidato` y las seis tablas de Identity; siembra los cuatro roles. |
| `20261021200740_PsicometriaInicial` | Esquema `psicometria` con sus 13 tablas implementadas; además `gestion.Postulacion` y `gestion.ConsentimientoInformado`; datos semilla ficticios. |
| `20261103111644_InformeIA` | Esquema `ia` y la tabla `InformeIA`. |

`dotnet ef migrations list --no-connect` lista exactamente esas tres. No se verificó cuáles están aplicadas en una base real: no hubo conexión a PostgreSQL en este relevamiento, y los tests usan EF Core InMemory (`TApi/TestRHFactory.cs`), que no ejecuta las migraciones.

### 3.7 DbContext y esquemas

- Hay un único `AppDbContext`, que hereda de `IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>` y declara 17 `DbSet`: 3 de `gestion`, 13 de `psicometria` y 1 de `ia`, además de los de Identity. Los esquemas se asignan con `ToTable(nombre, esquema)`.
- Ningún ADR registra la decisión de un contexto único.
- Esquemas existentes: `gestion`, `psicometria` e `ia`. No existe `auditoria`.

## 4. Resultados de build y tests

Corridos sobre `cf39e4c` el 12/11/2026, desde `backend/` y `frontend/`. Extractos literales:

`dotnet build`
```
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

`dotnet test`
```
Passed!  - Failed:     0, Passed:    93, Skipped:     0, Total:    93, Duration: 173 ms - TestRH.Application.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:    49, Skipped:     0, Total:    49, Duration: 2 s - TestRH.Api.Tests.dll (net10.0)
```

`npm ci`
```
added 109 packages, and audited 110 packages in 4s
```

`npm run build`
```
✓ 111 modules transformed.
✓ built in 210ms
```

`npm test`
```
 Test Files  5 passed (5)
      Tests  35 passed (35)
```

`npm run lint` (oxlint): terminó con código 0, sin errores ni advertencias en la salida.

Cobertura (`dotnet test --collect:"XPlat Code Coverage"`, sin dependencias nuevas), tasa de líneas por paquete:

| Paquete | TestRH.Api.Tests | TestRH.Application.Tests |
|---|---|---|
| TestRH.Application | 78,39 % | 31,50 % |
| TestRH.Domain | 88,43 % | 70,20 % |
| TestRH.Infrastructure | 13,14 % (incluye migraciones generadas) | — |
| TestRH.Api | 25,77 % | — |

## 5. Pendiente y desvíos

El Plan del proyecto no está en el repositorio. Esta comparación se hace contra [requerimientos.md](requerimientos.md), el diseño de [db/](db/README.md) y los ADR.

1. **Gestión no está en `dev`.** No hay empresas, reclutadores, puestos, perfil por puesto, reuniones, auditoría, tablero ni derechos. Esto afecta RF-01, RF-02, RF-06, RF-12, RF-13, RF-14, RF-15, RNF-01 y RNF-09.
2. **No hay autorización por empresa.** Un reclutador lista todas las evaluaciones y todos los candidatos del sistema. Contradice la regla 3 de `.claude/CLAUDE.md` y RNF-01.
3. **Validez y sesgo (RF-07) sin implementar.** La latencia se captura, pero ningún detector la usa.
4. **IA a medias.** El informe existe en el backend, sin contraste con el puesto y sin pantalla. El registro de solicitudes descarta todo (`RegistroSolicitudesIAVacio`). No hay reporte devolutivo. Siguen activas las implementaciones provisorias de `Inf/IA/Provisorios.cs` (perfil, postulación, auditoría y registro de solicitudes).
5. **Base de datos.** Faltan 11 de 29 entidades y el esquema `auditoria`. No hay FK entre esquemas ni las FK de `Puntaje`, `Postulacion` y `ConsentimientoInformado`. `Postulacion` y `ConsentimientoInformado` se crearon en la migración `PsicometriaInicial`, no en una de gestión. Hay un índice único no documentado en `OpcionRespuesta`.
6. **Datos de postulación sustitutos.** `Postulacion.PuestoId` y `Bateria.PuestoId` usan un puesto fijo. `Postulacion.ReclutadorId` guarda un Id de usuario y, si el candidato desbloquea por código, su propio Id de usuario.
7. **Sin mediciones.** Rendimiento (RNF-03), responsive (RNF-05) y los 20 casos manuales (RNF-07) no tienen evidencia.
8. **Pruebas sobre InMemory.** Las migraciones y la atomicidad de la corrección no se prueban contra PostgreSQL.
9. **ADR.** Existen 0001 a 0004, 0006 y 0007; no hay ADR 0005. Todos están en estado «Propuesto, pendiente de validación». ADR 0004 está pendiente de validación legal.
10. **OpenAPI** se publica solo en Development y sin Swagger UI.
