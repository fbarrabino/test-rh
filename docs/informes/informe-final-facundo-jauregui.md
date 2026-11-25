# Informe final individual — Facundo Jáuregui (`DOC-08`)

**Proyecto:** TEST RH — Plataforma de evaluación psicométrica laboral asistida con trazabilidad y explicabilidad  
**Autor:** Facundo Jáuregui  
**Rama principal de trabajo:** `ramafacu`  
**Principio rector del sistema:** *El sistema evidencia y explica; decide el reclutador. Ninguna salida emite un veredicto «apto / no apto».*

---

## 1. Rol desempeñado y alcance asumido

Dentro del desarrollo de **TEST RH** (proyecto web multi-empresa de iniciativa propia del equipo en el marco del TFI — UTN FRRe), asumí la responsabilidad integral del **Módulo de Gestión (M1)**, la infraestructura compartida de autenticación, auditoría y despliegue continuo, la integración transversal entre Gestión y Evaluación, y la consolidación documental y de validación técnica.

Específicamente, mi participación abarcó cinco frentes:
1. **Infraestructura, entorno reproducible y arquitectura (`INF-03`, `ARQ-01`):** configuración del pipeline de Integración Continua en GitHub Actions, guía multiplataforma Windows/WSL2 sin secretos versionados (`docs/entorno.md`), y redacción de `ADR 0005` junto con los contratos entre módulos (`docs/arquitectura/contratos-gestion.md`) y la documentación integral de arquitectura y 14 patrones (`docs/arquitectura/arquitectura-y-patrones.md`).
2. **Núcleo de seguridad, multi-tenancy y auditoría (`GES-01`, `GES-06`):** diseño de `ICurrentUser`, emisión y lectura de claims JWT por rol y empresa, seed inicial de administración, y bitácora de auditoría de solo inserción (`BitacoraAuditoria`) con guardia automática anti-PII y contrato `C-5`.
3. **Funcionalidad completa del Módulo de Gestión (`GES-02` a `GES-09` + vistas `GES-11`):**
   - ABMC de Empresas (validación de CUIT módulo 11), Reclutadores y Candidatos con aislamiento estricto por empresa (`GES-02`).
   - ABMC de Puestos y perfil requerido por dimensión/percentil con contratos `C-2` y `C-3` (`GES-03`).
   - Postulaciones con máquina de estados (`Registrada → EnEvaluacion → Evaluada → EnEntrevista → Cerrada`) (`GES-04`).
   - Consentimiento informado versionado con contrato `C-4` (`GES-05`).
   - Tablero comparativo del reclutador mediante el patrón `Specification` componible y contrato `C-10` (`GES-07`).
   - Gestión de solicitudes de derechos personales, exportación integral de datos y supresión por anonimización transaccional conforme a `ADR 0004` (`GES-08`).
   - Agenda de reuniones de devolución con notificaciones desacopladas mediante el patrón `Observer` (`GES-09`).
   - Integración de todas las vistas correspondientes en la SPA React (`TableroPage`, `PostulacionesPage`, `ReunionesPage`, `MisDatosPage`, `SolicitudesAdminPage`, `AuditoriaPage`, `GestionPage`, `PerfilPuestoPage`).
4. **Calidad, cobertura e integración punta a punta (`GES-10`, `INT-03`):** ampliación de la batería de pruebas unitarias hasta superar ampliamente el umbral objetivo de 70 % de cobertura y construcción de pruebas E2E completas entre Gestión y Evaluación.
5. **Relevamiento, manuales y validación técnica integral (`REL-02`, `DOC-02`, `DOC-03`, `VAL-02`, `VAL-03`, `FIX-02`, `DOC-11`):** definición documental del segundo instrumento de muestra y casos del motor, manual operativo para roles Administrador y Empresa, plantilla de actas, guion completo de walkthrough y acta de cierre técnico con datos de prueba sintéticos elaborados por el equipo, además de la infografía para la defensa oral.

---

## 2. Desafíos técnicos enfrentados y soluciones implementadas

### 2.1 Autenticación ASP.NET Core Identity, JWT y contrato `ICurrentUser` multi-empresa
- **Desafío:** desacoplar los servicios de aplicación de `HttpContext` sin debilitar el control de acceso ni permitir que un usuario autenticado opere sobre recursos de otra empresa cliente.
- **Solución:** se implementó la abstracción `ICurrentUser` respaldada por claims firmados en el JWT (`UserId`, `Rol`, `EmpresaId`, `CandidatoId`). En todos los repositorios y servicios de Gestión, el identificador de empresa se resuelve desde el servidor para los roles `Empresa`, `Reclutador` y `Candidato`, devolviendo `404` o listas vacías frente a intentos de cruce inter-empresa y `403` ante operaciones fuera de rol. Esta garantía quedó validada por la matriz completa `401/403/404` en `IntegracionGestionEvaluacionTests`.

### 2.2 Transaccionalidad real con `IUnidadDeTrabajo` frente a `EF Core InMemoryDatabase`
- **Desafío:** casos críticos como la supresión por anonimización (`ADR 0004`), que actualiza simultáneamente `Candidato`, `Usuario` y `BitacoraAuditoria`, requieren rollback atómico en PostgreSQL; sin embargo, el proveedor `InMemoryDatabase` utilizado en pruebas de integración no soporta transacciones relacionales nativas.
- **Solución:** `UnidadDeTrabajo` encapsula las transacciones verificando el soporte transaccional del proveedor (`Database.IsRelational()`), permitiendo rollback efectivo en PostgreSQL y ejecución consistente en pruebas automatizadas, verificándose explícitamente el comportamiento de reversión ante fallos en `UnidadDeTrabajoTests` y `GestionAbmcEndpointsTests`.

### 2.3 Composición dinámica de filtros (`Specification<T>`) con `ExpressionVisitor`
- **Desafío:** al combinar dinámicamente especificaciones (`DeLaEmpresaSpecification`, `PorPuestoSpecification`, `PorCandidatoSpecification`, `PorEtapaSpecification`) mediante operadores `And`, `Or` y `Not`, los árboles de expresión originalmente referenciaban instancias distintas de `ParameterExpression`, provocando fallos de compilación o de traducción a SQL por EF Core.
- **Solución:** se implementó `ReemplazadorParametro` heredando de `ExpressionVisitor` para unificar el parámetro en cada expresión compuesta, logrando 100 % de cobertura en `SpecificationTests` y traducción directa a consultas PostgreSQL sin cargar tablas completas en memoria.

### 2.4 Brecha detectada durante la integración E2E (`INT-03`) en `PostulacionId`
- **Desafío:** al escribir el recorrido completo `Admin → Empresa → Reclutador → Candidato → Envío → Tablero → Reunión → Auditoría`, se detectó que `EvaluacionService.AsignarAsync` generaba una postulación nueva asociada a un puesto general aunque ya existiera una postulación explícita para el puesto vacante, desconectando la evaluación rendida de la fila mostrada en el tablero.
- **Solución:** se incorporó `Guid? PostulacionId = null` en `AsignarEvaluacionRequest` y se adaptó `EvaluacionService.AsignarAsync` (`commit a6d1cff`) para vincular la evaluación directamente sobre la postulación indicada cuando corresponde, quedando todo el circuito punta a punta verificado de punta a punta en `IntegracionGestionEvaluacionTests`.

---

## 3. Enfoque de proyecto propio y validación con datos de prueba sintéticos

El proyecto **TEST RH** se planteó y desarrolló como una **iniciativa propia e independiente del equipo** en la cátedra TFI (TUP, UTN FRRe), sin empresa receptora externa vinculada, concebido como una plataforma SaaS multi-empresa abierta a organizaciones, equipos de selección y reclutadores independientes.

Para validar técnicamente todo el circuito con reproducibilidad y sin usar datos personales reales:
1. Toda regla psicométrica, baremo, empresa de muestra e instrumento incluido como ejemplo en el sistema está modelado con datos sintéticos basados en literatura abierta y claramente delimitado (`ADR 0006` y `docs/relevamiento/rel-02-instrumento2-y-casos.md`).
2. La verificación del motor determinístico se realizó contra **20 casos de cálculo manual** con `0 / 20` discrepancias (`docs/validacion/motor.md` y `docs/requerimientos.md`, `RNF-07`).
3. Sobre esa base se cerraron `REL-02`, `VAL-02`, `VAL-03` y `FIX-02` utilizando el paquete reproducible (`motor.md`, `smoke-postgres.md`, el walkthrough paso a paso de `docs/validacion/validacion-experta-valeria.md` y el acta [acta-cierre-escenario-ficticio.md](../validacion/acta-cierre-escenario-ficticio.md)) mediante validación técnica interna del equipo.

---

## 4. Aportes del proyecto y de la participación individual

- **A la formación profesional:** consolidación de criterio arquitectónico en un sistema real en cuatro capas (`Api`, `Application`, `Domain`, `Infrastructure`), aplicación efectiva de los 14 patrones de diseño requeridos con verificación automatizada, disciplina de commits atómicos por historia y diagnóstico real de fallos mediante pruebas E2E.
- **A las organizaciones y equipos de selección:** herramienta trazable con aislamiento multi-empresa, bitácora auditable libre de datos personales expuestos innecesariamente, y tablero comparativo que respalda entrevistas técnicas sin delegar en algoritmos decisiones sobre personas.
- **A las personas candidatas y a la comunidad:** respeto activo de la privacidad desde el diseño mediante consentimiento informado previo (`C-4`), visibilidad de los datos propios, mecanismo reversible de exportación y supresión por anonimización irreversible sin ruptura de integridad histórica.

---

## 5. Índice de evidencias verificables

| Evidencia | Detalle verificado en el repositorio |
|---|---|
| **Commits principales en `ramafacu`** | `1a3a21f`, `69213bb` (`INF-03`), `01eac7b` (`ARQ-01`), `d8afff5`, `711f69c` (`GES-01`), `98abdf4` (`GES-06`), `79bad88` (`GES-02`), `be3e917` (`GES-03`), `f69ad10` (`GES-04`), `9bb3536` (`GES-05`), `0125cab` (`GES-07`), `d9d9ce9` (`GES-08`), `655bfcf` (`GES-09`), `eb313ee` (`GES-10`), `4817e65`, `461bc03` (`GES-11`/vistas), `c37e34f`, `a6d1cff` (`INT-03`), `d53a5fc` (`REL-02`), `57d1881` (`DOC-02`), `dac94bb` (`DOC-03`), `9e1fd7d` (`VAL-02`/`VAL-03`), `7b35641`, `d1d1a5d`, `3e13781`, `72a39e1` (`FIX-02`/integración `dev`). |
| **Pruebas automatizadas backend** | `470` pruebas pasadas en `TestRH.slnx` (`276` en `TestRH.Application.Tests` + `194` pasadas y `1` omitida opcional de Gemini real en `TestRH.Api.Tests`, incluyendo `IntegracionGestionEvaluacionTests` y `ArquitecturaIATests`). |
| **Pruebas automatizadas frontend** | `143` pruebas en `13` archivos (`Vitest` + `Testing Library`, más `oxlint` y `tsc -b && vite build` sin errores). |
| **Cobertura medida (`GES-10`, `docs/calidad/cobertura-gestion.md`)** | `TestRH.Domain`: **83,8 %** líneas (`63,5 %` ramas); `TestRH.Application`: **85,2 %** líneas (`56,9 %` ramas); `TestRH.Infrastructure` (`GestionRepositorio` + `AuditoriaRepositorio`): **92,2 %** líneas (`75,0 %` ramas). |
| **Documentación producida** | `docs/entorno.md`, `docs/adr/0005-arquitectura-en-capas-y-convenciones.md`, `docs/arquitectura/contratos-gestion.md`, `docs/arquitectura/arquitectura-y-patrones.md`, `docs/calidad/cobertura-gestion.md`, `docs/relevamiento/rel-02-instrumento2-y-casos.md`, `docs/manuales/manual-administrador-y-empresa.md`, `docs/validacion/acta-plantilla.md`, `docs/validacion/validacion-experta-valeria.md`, `docs/validacion/acta-cierre-escenario-ficticio.md`, `docs/informes/informe-final-facundo-jauregui.md`, `docs/infografia/infografia-test-rh.html`. |
