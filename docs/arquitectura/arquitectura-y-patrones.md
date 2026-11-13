# Arquitectura y catálogo de patrones — TEST RH (`DOC-02`)

Documentación arquitectónica consolidada del sistema **TEST RH**, alineada con la implementación vigente del repositorio y las decisiones registradas en [ADR 0001 a 0007](../adr/0005-arquitectura-en-capas-y-convenciones.md).

---

## 1. Principio rector y pilares de diseño

> **El sistema evidencia y explica; decide el reclutador. Ninguna salida emite un veredicto «apto / no apto».**

El diseño responde a cuatro ejes no negociables:
1. **Separación de datos personales y psicométricos (`RNF-01`, ADR 0001):** las entidades psicométricas e informes de IA no almacenan nombres, documentos, correos ni teléfonos; la identidad del candidato vive exclusivamente en el esquema `gestion`.
2. **Aislamiento multi-empresa y autorización en servidor (`RNF-01`, ADR 0005):** toda consulta y mutación verifica el rol y la pertenencia a la empresa desde los claims del JWT mediante `ICurrentUser`.
3. **Motor determinístico independiente de la IA (`RF-05`, `RNF-04`, ADR 0006):** la corrección, los baremos y los detectores de validez funcionan sin servicios externos.
4. **Salida anonimizada hacia proveedores de IA (`RF-08`, `RNF-08`, ADR 0007):** toda llamada externa al proveedor pasa obligatoriamente por el decorador `ClienteIAAnonimizador` antes de alcanzar el adaptador concreto (`ClienteIAGemini` o `ClienteIAFake`).

---

## 2. Vistas arquitectónicas (C4 + flujos clave)

### 2.1 Nivel 1 — Diagrama de contexto

```mermaid
flowchart LR
    Admin["Administrador"] -->|Gestiona empresas, reclutadores y solicitudes| Sistema["Sistema TEST RH"]
    Empresa["Empresa / Reclutador"] -->|Configura puestos, baterías, postulaciones, tablero y reuniones| Sistema
    Candidato["Candidato"] -->|Acepta consentimiento y rinde evaluaciones| Sistema
    Psicologo["Psicóloga / Profesional"] -->|Aporta instrumentos, claves de corrección, baremos y umbrales| Sistema

    Sistema -->|Solicita redacción anonimizada de informes| IA["API Externa de IA (Gemini / Proveedor configurado)"]
    Sistema -->|Envía notificaciones y avisos de reunión| SMTP["Servicio de Correo / Notificación"]
    Sistema -->|Persiste datos en 4 esquemas| DB[("PostgreSQL 17 (testrh)")]
```

### 2.2 Nivel 2 — Diagrama de contenedores

```mermaid
flowchart TB
    SPA["Frontend SPA<br/>React 19 + TypeScript + Vite<br/>(frontend/)"]
    API["API REST<br/>ASP.NET Core .NET 10<br/>(TestRH.Api + Application + Domain + Infrastructure)"]
    PG[("PostgreSQL 17<br/>Esquemas: auth, gestion, psicometria, ia")]
    ExtIA["Proveedor de IA externo<br/>Gemini API (REST) / ClienteIAFake"]

    SPA -->|HTTPS + JSON + Bearer JWT| API
    API -->|EF Core + Npgsql| PG
    API -->|HTTPS + payload anonimizado| ExtIA
```

### 2.3 Nivel 3 — Arquitectura en cuatro capas del backend (`TestRH.*`)

```mermaid
flowchart TB
    Presentacion["Capa de Presentación<br/>TestRH.Api (Controllers, Program, filtros y middlewares HTTP)"]
    Aplicacion["Capa de Aplicación<br/>TestRH.Application (Servicios, DTOs, IUnidadDeTrabajo, Decorador IA, Detectores de Validez, Contratos de Repositorio)"]
    Dominio["Capa de Dominio<br/>TestRH.Domain (Entidades, Reglas de Estado, Strategy/Factory/Template de Corrección, Specification)"]
    Infraestructura["Capa de Infraestructura<br/>TestRH.Infrastructure (EF Core DbContext, Repositorios, UnidadDeTrabajo, Identity/JWT, Adaptadores IA, Notificaciones)"]

    Presentacion --> Aplicacion
    Aplicacion --> Dominio
    Infraestructura --> Aplicacion
    Infraestructura --> Dominio
```

*Regla de dependencias:* `TestRH.Domain` no referencia a ninguna otra capa ni a EF Core o ASP.NET Core; `TestRH.Application` depende únicamente de `TestRH.Domain` y expone interfaces de persistencia/adaptadores que `TestRH.Infrastructure` implementa e inyecta mediante `AddInfrastructure(...)`.

### 2.4 Flujo de evaluación, detección de validez y análisis con IA

```mermaid
sequenceDiagram
    actor C as Candidato
    participant API as EvaluacionesController
    participant EvSrv as EvaluacionService
    participant Motor as CorrectorFactory / Strategy / Template
    participant Cadena as ServicioValidez (CoR)
    participant UoW as IUnidadDeTrabajo (EF Core)
    participant Facade as ServicioAnalisisIA
    participant Dec as ClienteIAAnonimizador
    participant Adp as ClienteIAGemini / Fake

    C->>API: POST /api/evaluaciones/{id}/enviar
    API->>EvSrv: ConfirmarEnvioAsync(id)
    EvSrv->>Motor: ObtenerCorrector(TipoCorreccion).Corregir(...)
    Motor-->>EvSrv: Puntajes por dimensión y percentil
    EvSrv->>Cadena: EvaluarValidez(...)
    Cadena-->>EvSrv: Banderas e indicadores (Deseabilidad, Latencia, Patrón, Consistencia)
    EvSrv->>UoW: GuardarCambiosAsync()
    API-->>C: 200 OK (Evaluación Enviada + Postulación en estado Evaluada)

    note over Facade,Adp: Generación posterior de informe narrativo (RF-09 / RF-11)
    API->>Facade: GenerarInformeReclutadorAsync(evaluacionId)
    Facade->>Dec: CompletarAsync(solicitud)
    Dec->>Dec: Verifica ausencia de PII + registra auditoría
    Dec->>Adp: CompletarAsync(solicitudAnonimizada)
    Adp-->>Dec: Texto generado
    Dec-->>Facade: Respuesta validada sin veredicto apto/no apto
    Facade-->>API: InformeIADto
```

---

## 3. Estructura real de carpetas del repositorio

```text
test-rh/
├── .github/workflows/          # Pipeline CI (backend, cobertura y frontend)
├── backend/
│   ├── TestRH.slnx
│   ├── src/
│   │   ├── TestRH.Api/         # Controllers REST, Swagger, autenticación JWT y Program.cs
│   │   ├── TestRH.Application/ # Auditoria, Auth, Gestion, IA, Persistencia, Psicometria
│   │   ├── TestRH.Domain/      # Auditoria, Especificaciones, Gestion, IA, Psicometria
│   │   └── TestRH.Infrastructure/ # Auth, IA, Identity, Notificaciones, Persistence
│   └── tests/
│       ├── TestRH.Application.Tests/ # Pruebas unitarias de dominio, servicios y casos de validación
│       └── TestRH.Api.Tests/         # Pruebas de endpoints, arquitectura, seguridad e integración E2E
├── docs/
│   ├── adr/                    # Registros de decisión arquitectónica (0001–0007)
│   ├── arquitectura/           # Contratos de módulo y este documento (DOC-02)
│   ├── calidad/                # Reportes de cobertura (ej. cobertura-gestion.md)
│   ├── informes/               # Informes finales individuales
│   ├── infografia/             # Infografía visual del proyecto
│   ├── manuales/               # Manuales de usuario por rol
│   ├── relevamiento/           # Relevamiento de instrumentos y casos
│   └── validacion/             # Validación del motor y validación experta con la psicóloga
└── frontend/
    └── src/
        ├── api/                # Clientes HTTP tipados y mocks (VITE_API_MOCKS)
        ├── componentes/        # Componentes reutilizables (Abm, BarraNavegacion, etc.)
        ├── paginas/            # Pantallas por flujo funcional y rol
        ├── sesion/             # Gestión de sesión, JWT y control de roles en UI
        └── test/               # Configuración de pruebas (Vitest + Testing Library)
```

---

## 4. Catálogo de los 14 patrones de diseño (`RNF-06`)

| # | Patrón | Clases e interfaces en el código | Requisito / ADR | Pruebas que lo verifican |
|---|---|---|---|---|
| 1 | **Repository** | `IPsicometriaRepositorio` / `PsicometriaRepositorio`, `IGestionRepositorio` / `GestionRepositorio`, `IAuditoriaRepositorio` / `AuditoriaRepositorio`, `IInformeIARepositorio` / `InformeIARepositorio` | `RNF-06`, ADR 0005 | `InformeIARepositorioTests`, `GestionAbmcEndpointsTests`, `AuditoriaEndpointsTests`, `GestionServiciosCoberturaTests` |
| 2 | **Unit of Work** | `IUnidadDeTrabajo` (`TestRH.Application.Persistencia`), `UnidadDeTrabajo` (`TestRH.Infrastructure.Persistence`) | `RNF-06`, `RF-15` | `UnidadDeTrabajoTests`, `GestionAbmcEndpointsTests` (`Solicitudes_derechos...`), `BitacoraAuditoriaTests` |
| 3 | **Strategy** | `ICorrectorStrategy`, `CorrectorSumaSimpleStrategy`, `CorrectorSumaPonderadaStrategy`, `CorrectorPromedioDimensionStrategy` | `RF-05`, `RNF-06`, ADR 0003 | `MotorCorreccionTests`, `ValidacionMotor/EjecutorCasosValidacionTests` |
| 4 | **Factory Method** | `ICorrectorFactory`, `CorrectorFactory` | `RF-05`, `RNF-06`, ADR 0003 | `MotorCorreccionTests` |
| 5 | **Template Method** | `CorrectorInstrumentoBase` (`TestRH.Domain.Psicometria`) | `RF-05`, `RNF-06`, ADR 0006 | `MotorCorreccionTests` |
| 6 | **Decorator** | `ClienteIAAnonimizador` decorando a `IClienteIA` | `RF-08`, `RNF-06`, ADR 0007 | `ClienteIAAnonimizadorTests`, `ArquitecturaIATests` |
| 7 | **Adapter** | `ClienteIAGemini`, `ClienteIAFake` (`TestRH.Infrastructure.IA`) | `RF-10`, `RNF-09`, ADR 0007 | `AdaptadoresIATests`, `ArquitecturaIATests` |
| 8 | **Facade** | `IAnalisisIA`, `ServicioAnalisisIA` (`TestRH.Application.IA`) | `RF-09`, `RF-11`, `RNF-06` | `ServicioAnalisisIATests`, `InformesIAEndpointsTests` |
| 9 | **State** | `Evaluacion` (`Asignada` → `EnCurso` → `Completada` → `Corregida`) y `Postulacion` (`Registrada` → `EnEvaluacion` → `Evaluada` → `EnEntrevista` → `Cerrada`) | `RF-04`, `RF-12`, `RNF-06` | `MotorCorreccionTests`, `EnvioDefinitivoTests`, `GestionPostulacionesTests` |
| 10 | **Chain of Responsibility** | `IDetectorValidez`, `ServicioValidez`, `DetectorDeseabilidadSocial`, `DetectorLatencia`, `DetectorPatronMecanico`, `DetectorConsistenciaInterna` | `RF-07`, `RNF-06`, ADR 0006 | `DetectoresValidezTests`, `ValidezEndpointsTests`, `ValidezEnvioDefinitivoTests` |
| 11 | **Specification** | `ISpecification<T>`, `Specification<T>`, `AndSpecification<T>`, `OrSpecification<T>`, `NotSpecification<T>`, `ReemplazadorParametro`, `DeLaEmpresaSpecification`, `PorPuestoSpecification`, `PorCandidatoSpecification`, `PorEtapaSpecification` | `RF-12`, `RNF-06`, ADR 0005 | `SpecificationTests`, `TableroSpecificationsTests` |
| 12 | **Observer** | `IObservadorEvento<TEvento>`, `IObservadorReunion`, `PublicadorEventosReunion`, `NotificadorCorreoReunion`, `RegistradorBitacoraReunion` | `RF-13`, `RNF-06`, ADR 0005 | `ReunionesObserverTests` |
| 13 | **DTO + mapeo explícito** | `GestionDtos.cs` (`EmpresaDto`, `PuestoDto`, `PostulacionDto`, `FilaTableroDto`, `SolicitudDerechosDto`, `ReunionDto`), `PsicometriaDtos.cs`, `DtosIA.cs` | `RNF-06`, ADR 0005 | `GestionAbmcEndpointsTests`, `EvaluacionesEndpointsTests`, `IntegracionGestionEvaluacionTests` |
| 14 | **Dependency Injection** | `DependencyInjection.AddInfrastructure(...)` y `RegistroClienteIA.AgregarClienteIA(...)` invocados desde `Program.cs` | `RNF-06`, `RNF-09` | `ArquitecturaIATests`, `IntegracionGestionEvaluacionTests` |

---

## 5. Reglas arquitectónicas no negociables y su verificación automática

| Regla arquitectónica | Mecanismo que la garantiza | Prueba automatizada |
|---|---|---|
| **Ninguna clase fuera de `TestRH.Infrastructure.IA` puede depender de un adaptador concreto de IA y toda salida pasa por `ClienteIAAnonimizador`** | Método de extensión `AgregarClienteIA<TAdaptador>()` registra `IClienteIA` apuntando exclusivamente al decorador, e inspección por reflexión mediante `ReglasArquitecturaIA`. | `ArquitecturaIATests` (`Ninguna_clase_de_produccion_fuera_del_modulo_depende_de_un_adaptador_concreto`, `AgregarClienteIA_resuelve_la_interfaz_al_decorador_y_no_registra_el_adaptador`) |
| **Aislamiento estricto multi-empresa y sin cruce de PII hacia `psicometria` / `ia`** | Esquemas separados (`gestion`, `psicometria`, `ia`), filtros por `EmpresaId` desde `ICurrentUser` en repositorios/servicios y prohibición de joins de identidad en el anonimizador. | `IntegracionGestionEvaluacionTests`, `GestionAbmcEndpointsTests`, `EvaluacionesEndpointsTests`, `ClienteIAAnonimizadorTests` |

---

## 6. Índice de ADR (`docs/adr/`)

| ADR | Título | Estado |
|---|---|---|
| [ADR 0001](../adr/0001-separacion-identidad-psicometria.md) | Separación de identidad y psicometría | Propuesto, pendiente de validación |
| [ADR 0002](../adr/0002-versionado-instrumentos.md) | Versionado de instrumentos | Propuesto, pendiente de validación |
| [ADR 0003](../adr/0003-tipo-correccion-configurable.md) | Tipo de corrección configurable | Propuesto, pendiente de validación |
| [ADR 0004](../adr/0004-supresion-por-anonimizacion.md) | Supresión por anonimización | Propuesto, pendiente de validación |
| [ADR 0005](../adr/0005-arquitectura-en-capas-y-convenciones.md) | Arquitectura en capas, convenciones REST y modelo de Gestión | Propuesto, pendiente de validación |
| [ADR 0006](../adr/0006-motor-de-evaluacion.md) | Motor de evaluación | Propuesto, pendiente de validación |
| [ADR 0007](../adr/0007-integracion-ia.md) | Integración de IA (cierra D-10 con desvío documentado) | Propuesto, pendiente de validación |

---

## 7. Despliegue y configuración segura (`RNF-10`)

El repositorio no versiona credenciales ni claves (`appsettings.json` mantiene valores vacíos o marcadores). La configuración local y de CI se inyecta mediante `dotnet user-secrets` o variables de entorno estándar de ASP.NET Core (ver detalle completo en [docs/entorno.md](../entorno.md)):

| Clave de configuración / variable | Propósito | Ejemplo en desarrollo local (sin secretos reales) |
|---|---|---|
| `ConnectionStrings:TestRH` (`ConnectionStrings__TestRH`) | Cadena de conexión a PostgreSQL 17 | `Host=localhost;Port=5432;Database=testrh;Username=postgres;Password=...` |
| `Jwt:Key` (`Jwt__Key`) | Clave simétrica HMAC para firma de tokens JWT | Cadena secreta local de ≥ 32 caracteres en `user-secrets` |
| `IA:Proveedor` (`IA__Proveedor`) | Selector del adaptador de IA activo (`Fake` \| `Gemini`) | `Fake` (en tests/desarrollo sin red) o `Gemini` |
| `IA:Gemini:ApiKey` (`IA__Gemini__ApiKey`) | Clave de API cuando `IA:Proveedor = Gemini` | Guardada únicamente en `user-secrets` o secretos de entorno |
| `VITE_API_MOCKS` | Bandera de build del frontend para usar `servidorFalso` sin backend | `false` (API real) o `true` (mocks locales) |

---

## 8. Decisiones arquitectónicas descartadas

| Alternativa descartada | Motivo del descarte en TEST RH |
|---|---|
| **Singleton** para servicios o contextos de corrección | Rompe el alcance por request HTTP (`Scoped`) de `DbContext`, `IUnidadDeTrabajo` e `ICurrentUser`, poniendo en riesgo el aislamiento por empresa y la concurrencia. |
| **Abstract Factory** para instanciar familias de correctores | Los algoritmos varían en un único eje (`Instrumento.TipoCorreccion`) y no requieren familias acopladas de objetos; un **Factory Method** (`CorrectorFactory`) sobre `Strategy` (`ICorrectorStrategy`) es más simple y extensible. |
| **CQRS** con buses y bases de lectura/escritura separadas | Introduce complejidad operativa innecesaria para el volumen del TFI; el patrón **Specification** combinado con proyecciones DTO resuelve los filtros del tablero directamente sobre PostgreSQL. |
| **Microservicios** por módulo (`Gestión`, `Evaluación`, `IA`) | Penalizaría la latencia y las transacciones atómicas requeridas entre módulos (por ejemplo, envío definitivo + cambio de estado de postulación + auditoría). El **monolito modular con 4 esquemas en PostgreSQL** logra aislamiento lógico manteniendo transacciones ACID mediante `IUnidadDeTrabajo`. |
