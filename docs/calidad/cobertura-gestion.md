# Reporte de Cobertura de Pruebas Unitarias e Integración — Módulo de Gestión y Auditoría (GES-10)

**Fecha de ejecución:** 2026-11-12  
**Responsable:** Facundo Jáuregui  
**Requisito / Criterio de calidad:** Cobertura de líneas $\ge 70\%$ en entidades de dominio, especificaciones, servicios de aplicación y bitácora de auditoría del módulo de Gestión (`TestRH.Domain.Gestion`, `TestRH.Domain.Especificaciones`, `TestRH.Domain.Auditoria`, `TestRH.Application.Gestion`, `TestRH.Application.Auditoria`).

---

## 1. Comando de Reproducción

Desde el directorio `backend/`:

```powershell
dotnet test -c Release --collect:"XPlat Code Coverage" --results-directory ./TestResults/CoberturaGestion
```

Resultados de ejecución:
- `TestRH.Application.Tests`: **214 pruebas pasadas**, 0 fallidas, 0 omitidas (~210 ms).
- `TestRH.Api.Tests`: **99 pruebas pasadas**, 0 fallidas, 0 omitidas (~6 s).
- **Total backend:** **313 pruebas automatizadas pasadas (100 % éxito)**.

---

## 2. Resumen de Cobertura por Ensamblado

| Ensamblado | Cobertura de Líneas (`line-rate`) | Cobertura de Ramas (`branch-rate`) | Umbral Objetivo | Estado |
| :--- | :---: | :---: | :---: | :---: |
| `TestRH.Domain` (Unitarias) | **83,8 %** | **63,5 %** | $\ge 70,0\%$ | Cumplido |
| `TestRH.Application` (Combinada Unitarias + API) | **85,2 %** | **56,9 %** | $\ge 70,0\%$ | Cumplido |
| `TestRH.Infrastructure` (`GestionRepositorio` + `AuditoriaRepositorio`) | **92,2 %** | **75,0 %** | $\ge 70,0\%$ | Cumplido |

---

## 3. Desglose por Componente del Módulo de Gestión y Auditoría

### 3.1. Capa de Dominio (`TestRH.Domain`)

| Clase / Componente | Cobertura de Líneas | Cobertura de Ramas | Invariantes y Reglas Probadas |
| :--- | :---: | :---: | :--- |
| `Gestion.Empresa` | **83,1 %** | 62,5 % | Validación de CUIT con algoritmo módulo 11 AFIP, normalización de 11 dígitos, activación/desactivación y actualización de razón social y contacto. |
| `Gestion.Reclutador` | **81,3 %** | 50,0 % | Asociación obligatoria a `Empresa`, normalización de correo electrónico, cambio de estado activo/inactivo. |
| `Gestion.Candidato` | **93,9 %** | 55,0 % | Alta, actualización de datos personales, vínculo con cuenta de identidad y anonimización irreversible (`CANDIDATO_SUPRIMido_<hash8>`). |
| `Gestion.Puesto` | **87,8 %** | 62,5 % | Creación por empresa, edición de título/área/descripción y baja lógica. |
| `Gestion.PuestoDimension` | **86,4 %** | 62,5 % | Invariante `ValorMin <= ValorMax`, normalización de códigos `InstrumentoCodigo` y `DimensionCodigo` en mayúsculas. |
| `Gestion.Postulacion` | **96,5 %** | 81,8 % | Máquina de estados (`Registrada -> EnEvaluacion -> Evaluada -> EnEntrevista -> Cerrada`), registro de `FechaEvaluacion` y bloqueo de transiciones inválidas. |
| `Gestion.ConsentimientoInformado` | **100,0 %** | 75,0 % | Registro inmutable de versión de texto legal, aceptación/rechazo, fecha UTC, IP y User-Agent. |
| `Gestion.SolicitudDerechos` | **84,9 %** | 85,7 % | Cálculo de vencimiento legal (10 días corridos para `Acceso`; 5 días hábiles excluyendo sábados y domingos para `Rectificacion` y `Supresion`), resolución y rechazo motivado. |
| `Gestion.Reunion` y `EventosReunion` | **88,9 % – 100 %** | 55,6 % – 100 % | Creación con modalidad (`VIRTUAL`/`PRESENCIAL`), reprogramación, cancelación y emisión de eventos de dominio (`ReunionCreada`, `ReunionModificada`, `ReunionCancelada`). |
| `Especificaciones.Specification<T>` (`And`, `Or`, `Not`) | **100,0 %** | 100,0 % | Composición booleana de árboles de expresión LINQ (`ReemplazadorParametro`) compatibles con EF Core (`IQueryable<T>`) y memoria (`EsSatisfechaPor`). |
| `Especificaciones.Tablero` (`DeLaEmpresa`, `PorPuesto`, `PorCandidato`, `PorEtapa`) | **83,3 % – 90,0 %** | 50,0 % – 62,5 % | Filtrado multi-criterio aislado por empresa, puesto, búsqueda parcial por nombre/correo de candidato y etapa operativa. |
| `Auditoria.BitacoraAuditoria` | **94,4 %** | 77,8 % | Guardia anti-PII en `Detalle` (rechazo de emails, CUIT, DNI y claves sensibles según ADR 0001) y fábrica inmutable `Crear`. |

### 3.2. Capa de Aplicación (`TestRH.Application`)

| Servicio / Clase | Cobertura de Líneas | Cobertura de Ramas | Casos de Uso Cubiertos |
| :--- | :---: | :---: | :--- |
| `Gestion.GestionService` | **93,5 %** | 67,9 % | ABMC completo de Empresas, Reclutadores, Puestos (`PuestoDimension` validado contra `ICatalogoInstrumentos` C-8 y expuesto vía `IPerfilRequeridoLectura` C-3), Candidatos y Postulaciones (`IPostulacionLectura` C-2), aislamiento multi-empresa (`403`/`404`) y baja lógica de puestos con postulaciones. |
| `Gestion.ConsentimientoService` | **91,7 % – 100 %** | 71,4 % – 83,3 % | Contrato `IConsentimientoVerificador` (C-4), validación de versión vigente desde configuración y registro auditable. |
| `Gestion.TableroService` | **91,3 % – 100 %** | 62,5 % | Composición dinámica de especificaciones y enriquecimiento con `IEstadoEvaluacionLectura` (C-10). |
| `Gestion.DerechosDatosService` | **95,0 % – 100 %** | 75,0 % | Solicitudes de derechos, exportación integral (`ExportarMisDatosAsync`) y supresión por anonimización transaccional (`EjecutarSupresionTransaccionalAsync`) preservando `psicometria`, `ia` y `auditoria` (ADR 0004). |
| `Gestion.ReunionesService` y `PublicadorEventosReunion` | **83,3 % – 100 %** | 66,7 % – 75,0 % | Agenda de entrevistas, aislamiento de fallos entre observadores (`IObservadorEvento<T>`), notificación por correo y registro en bitácora. |
| `Auditoria.AuditoriaService` | **100,0 %** | 50,0 % | Implementación del contrato `IAuditoriaRegistro` (C-5) y consulta paginada con filtros. |

---

## 4. Suites de Prueba Incluidas

1. `backend/tests/TestRH.Application.Tests/EspecificacionesTests.cs` — Operadores `And`, `Or`, `Not` sobre árboles de expresión y evaluación en memoria.
2. `backend/tests/TestRH.Application.Tests/BitacoraAuditoriaTests.cs` — Guardia anti-PII y contrato `IAuditoriaRegistro` (C-5).
3. `backend/tests/TestRH.Application.Tests/GestionEmpresasReclutadoresTests.cs` — Validación módulo 11 de CUIT y entidades `Empresa`, `Reclutador`, `Candidato`.
4. `backend/tests/TestRH.Application.Tests/GestionPuestosTests.cs` — `Puesto`, `PuestoDimension` e invariantes de rango requerido.
5. `backend/tests/TestRH.Application.Tests/GestionPostulacionesTests.cs` — Transiciones de estado válidas e inválidas de `Postulacion`.
6. `backend/tests/TestRH.Application.Tests/ConsentimientoTests.cs` — `ConsentimientoInformado` y `ConsentimientoService` (C-4).
7. `backend/tests/TestRH.Application.Tests/TableroSpecificationsTests.cs` — Especificaciones del tablero y `TableroService` (C-10).
8. `backend/tests/TestRH.Application.Tests/SolicitudesDerechosTests.cs` — Plazos legales corridos/hábiles y anonimización irreversible de `Candidato`.
9. `backend/tests/TestRH.Application.Tests/ReunionesObserverTests.cs` — Eventos de dominio `Reunion`, aislamiento de excepciones en `PublicadorEventosReunion`.
10. `backend/tests/TestRH.Application.Tests/GestionServiciosCoberturaTests.cs` — Pruebas unitarias exhaustivas de `GestionService`, `TableroService`, `DerechosDatosService`, `ReunionesService` y `AuditoriaService` con dobles de prueba en memoria.
11. `backend/tests/TestRH.Api.Tests/GestionAbmcEndpointsTests.cs` — Pruebas de integración HTTP de todos los endpoints de Gestión, contratos C-2, C-3, C-4, C-5, C-10, atomicidad de `UnidadDeTrabajo` y rendimiento del tablero ($< 2\text{ s}$ con 500 postulaciones).
