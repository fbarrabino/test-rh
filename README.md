# TEST RH
 
Plataforma web SaaS multi-empresa de **evaluación psicológica asistida por IA** para selección de personal. Automatiza la corrección de tests psicológicos, calcula el perfil del candidato, lo contrasta con el perfil requerido del puesto y genera un informe que el reclutador interpreta.
 
Proyecto de iniciativa propia del equipo, desarrollado como Trabajo Final Integrador (TFI) de la Tecnicatura Universitaria en Programación — UTN, Facultad Regional Resistencia.
 
## Principio rector
 
> **El sistema evidencia y explica; decide el reclutador.**
> Ninguna salida de la plataforma es un veredicto "apto / no apto" ni una recomendación de contratación.
 
Dos restricciones de diseño no negociables:
 
1. **La corrección es determinística e independiente de la IA.** El motor calcula puntajes, escalas y validez con reglas explícitas. La IA solo redacta el informe a partir de esos resultados.
2. **Toda salida hacia la IA pasa por un Decorator de anonimización.** Al proveedor llegan únicamente puntajes, percentiles y descriptores, sin identidad. Si el escáner detecta un dato personal, la solicitud se bloquea (falla cerrada).
## Qué hace la aplicación
 
| Área | Funcionalidad | Req. |
|---|---|---|
| Acceso y roles | Registro, login y autorización por rol: Administrador, Empresa, Reclutador y Candidato. Bloqueo tras 5 intentos fallidos. | RF-01 |
| Gestión | ABMC de empresas, reclutadores, candidatos y puestos. Reclutadores de empresa o independientes, invitaciones por código y roles de equipo. Aislamiento de datos entre empresas. | RF-02 |
| Instrumentos | Catálogo de instrumentos versionados (ítems, opciones, claves, baremos, indicadores de validez). Alta por formulario o importación JSON, sin cambiar código. Baterías por puesto. | RF-03 |
| Evaluación | Asignación de baterías, consentimiento informado, rendición con guardado automático, retoma y envío idempotente. Vista adaptada a celular. | RF-04 |
| Corrección | Motor determinístico: puntaje por ítem, dimensión y escala total. | RF-05 |
| Perfil vs. puesto | Gráfico radar y tabla de contraste: coincidencias, brechas y aspectos a profundizar en la entrevista. | RF-06 |
| Validez y sesgo | Deseabilidad social, consistencia, latencia de respuesta y patrones mecánicos. Marca el protocolo para revisión. | RF-07 |
| IA | Anonimización previa, informe de perfil en lenguaje natural con guía de entrevista, proveedor sustituible por configuración y guardarraíl contra veredictos. | RF-08 a RF-10 |
| Reporte devolutivo | Informe de autoconocimiento para el candidato, orientado al desarrollo profesional, disponible tras la revisión profesional. No informa el resultado del proceso. | RF-11 |
| Reuniones | Agenda de entrevistas con notificaciones a las partes. | RF-12 |
| Auditoría | Bitácora de solo inserción de operaciones sobre datos sensibles. | RF-13 |
| Tablero | Tablero del reclutador con filtros por puesto, candidato y etapa. | RF-14 |
| Derechos del titular | Solicitudes de acceso, rectificación y supresión (por anonimización). | RF-15 |
 
Los requerimientos completos están en [`docs/requerimientos.md`](docs/requerimientos.md).
 
## Stack
 
| Capa | Tecnología |
|---|---|
| Backend | ASP.NET Core 10 Web API (C#), EF Core 10, ASP.NET Core Identity, JWT, OpenAPI |
| Base de datos | PostgreSQL 18, 4 esquemas (`gestion`, `psicometria`, `ia`, `auditoria`), 29 entidades |
| Frontend | React 19 + TypeScript (SPA con Vite) |
| IA | Adapter para Gemini por HTTP, con adaptador Fake para pruebas y modo degradado |
| Tests | xUnit + Coverlet (backend), Vitest + React Testing Library (frontend) |
| Herramientas | Git / GitHub, Docker Compose (PostgreSQL y pgAdmin), Figma, Trello |
 
## Arquitectura
 
Arquitectura en capas con dependencias hacia el dominio:
 
```
Api  →  Application  →  Domain
  ↘          ↑
   Infrastructure  →  Application, Domain
```
 
- `TestRH.Domain`: entidades y reglas. Sin referencias a paquetes externos (incluye el motor de corrección).
- `TestRH.Application`: servicios, contratos y casos de uso.
- `TestRH.Infrastructure`: EF Core, repositorios, Identity, adaptadores de IA.
- `TestRH.Api`: controladores, DTO y configuración.
Patrones de diseño aplicados (RNF-06): Repository, Unit of Work, Strategy, Factory Method, Template Method, Decorator, Adapter, Facade, State, Chain of Responsibility, Specification, Observer, DTO e Inyección de Dependencias. El detalle de dónde se usa cada uno está en [`docs/arquitectura/arquitectura-y-patrones.md`](docs/arquitectura/arquitectura-y-patrones.md) y las decisiones en [`docs/adr/`](docs/adr/).
 
## Seguridad y marco legal
 
- Contraseñas con hash y sal de Identity. Autorización por rol y por empresa, validada en el servidor en cada solicitud.
- Las tablas de psicometría no guardan datos de identificación (separación de esquemas).
- Secretos fuera del repositorio: `dotnet user-secrets` o variables de entorno. Sin `Jwt:Key` la API no arranca.
- Consentimiento informado explícito, con aviso del uso de IA, antes de iniciar una evaluación.
- Ley 25.326 (protección de datos personales) y Ley 23.592 (actos discriminatorios).
- Informe de seguridad: [`docs/seguridad/informe.md`](docs/seguridad/informe.md).
## Estructura del repositorio
 
```
backend/    API, aplicación, dominio e infraestructura (.NET) y sus tests
frontend/   SPA en React + TypeScript
docs/       documentación del proyecto
```
 
Dentro de `docs/`:
 
| Carpeta / archivo | Contenido |
|---|---|
| `requerimientos.md` | RF-01 a RF-15 y RNF-01 a RNF-10 |
| `db/` | Diseño de la base de datos: DER, diccionarios por esquema |
| `adr/` | Decisiones de arquitectura (ADR 0001 a 0007) |
| `arquitectura/` | Arquitectura, patrones y contratos entre módulos |
| `validacion/` | Validación del motor y actas |
| `calidad/` | Cobertura y rendimiento |
| `seguridad/` | Informe de seguridad |
| `manuales/` | Manuales de usuario |
| `cuentas-demo.md` | Cuentas de prueba y datos de demostración |
| `entorno.md` | Configuración del entorno |
 
## Cómo clonar
 
```bash
git clone <URL-del-repositorio>
cd <carpeta-clonada>
git checkout dev
```
 
Las ramas de trabajo se crean desde `dev`. Ver [`CONTRIBUTING.md`](CONTRIBUTING.md).
 
## Cómo correrlo en local
 
Requisitos: .NET 10 SDK, Node.js 24 y PostgreSQL (con Docker Desktop se levanta en el paso 1).
 
### 1. Base de datos con Docker (opcional si ya tenés PostgreSQL)
 
Creá un archivo `.env` en la raíz del repo (está en `.gitignore`):
 
```
POSTGRES_PASSWORD=<elegí-una>
PGADMIN_PASSWORD=<elegí-otra>
```
 
Desde la raíz:
 
```bash
docker compose up -d
```
 
PostgreSQL queda en `localhost:5432` (base `testrh`, usuario `postgres`) y pgAdmin en `http://localhost:5050` (usuario `admin@testrh.com`). En pgAdmin, registrá el servidor con host `db`, puerto `5432`.
 
### 2. Secretos de la API
 
Quedan en tu perfil, nunca en el repo. Desde `backend/`:
 
```bash
dotnet user-secrets set "ConnectionStrings:TestRH" "Host=localhost;Port=5432;Database=testrh;Username=postgres;Password=<tu-contraseña>" --project src/TestRH.Api
```
 
La clave para firmar los tokens (`Jwt:Key`) tiene que ser aleatoria y de al menos 32 caracteres. Estos comandos generan una de 64 y la guardan sin mostrarla:
 
```powershell
# PowerShell
$key = node -e "console.log(require('crypto').randomBytes(48).toString('base64'))"
dotnet user-secrets set "Jwt:Key" $key --project src/TestRH.Api
```
 
```bash
# bash / Git Bash
dotnet user-secrets set "Jwt:Key" "$(node -e "console.log(require('crypto').randomBytes(48).toString('base64'))")" --project src/TestRH.Api
```
 
Cada integrante genera la suya: no se comparte ni se sube al repo. Para revisar qué quedó guardado: `dotnet user-secrets list --project src/TestRH.Api`.
 
### 3. Proveedor de IA (opcional)
 
Por defecto se puede trabajar con el adaptador Fake, que no llama a ningún servicio externo. Para usar Gemini, guardá la clave como secreto:
 
```bash
dotnet user-secrets set "IA:Gemini:ApiKey" "<tu-clave>" --project src/TestRH.Api
```
 
El proveedor se elige con `IA:Proveedor`. El tiempo máximo de generación (`IA:TimeoutSegundos`) y los reintentos de regeneración (`IA:MaxRegeneraciones`) también se leen de la configuración. Si el proveedor no responde, la corrección y el perfil siguen funcionando y el informe queda como no disponible.
 
### 4. Datos de demostración (opcional)
 
Para cargar cuentas y casos de ejemplo, activá el sembrador desde `backend/`:
 
```bash
dotnet user-secrets set "Demo:Sembrar" "true" --project src/TestRH.Api
dotnet user-secrets set "Demo:Password" "<elegí-una>" --project src/TestRH.Api
```
 
Todos los datos son sintéticos, elaborados por el equipo. Las cuentas disponibles y lo que permite probar cada una están en [`docs/cuentas-demo.md`](docs/cuentas-demo.md).
 
### 5. Migraciones y API
 
Desde `backend/`:
 
```bash
dotnet tool restore
dotnet ef database update --project src/TestRH.Infrastructure --startup-project src/TestRH.Api
dotnet run --project src/TestRH.Api --launch-profile http
```
 
Con la API levantada en `Development`, la especificación OpenAPI se publica en `/openapi/v1.json`.
 
### 6. Frontend
 
En otra terminal:
 
```bash
cd frontend
npm install
npm run dev
```
 
Abrir `http://localhost:5173`.
 
## Tests y calidad
 
Backend, desde `backend/`:
 
```bash
dotnet build
dotnet test
dotnet test --collect:"XPlat Code Coverage"   # cobertura de líneas
```
 
Frontend, desde `frontend/`:
 
```bash
npm test
npm run build
npm run lint
```
 
Metas de calidad del proyecto:
 
| Meta | Valor |
|---|---|
| Cobertura de pruebas unitarias en la capa de servicios | ≥ 70 % |
| Validación del motor contra casos corregidos manualmente | 20 casos, sin discrepancias |
| Generación del informe con IA | < 30 s |
| Consultas | < 2 s |
 
La validación del motor está en [`docs/validacion/motor.md`](docs/validacion/motor.md) y la cobertura en [`docs/calidad/`](docs/calidad/).
 
## Datos de demostración
 
Los instrumentos psicológicos incluidos, sus claves de corrección, baremos y los casos de verificación son **de demostración**: se modelaron sobre literatura psicométrica abierta y datos sintéticos elaborados por el equipo, sin usar información ni marcas de terceros. No constituyen instrumentos validados para uso clínico ni de selección real. Los instrumentos propios se cargan como datos, sin modificar código.
 
## Equipo
 
| Integrante | Módulo |
|---|---|
| Facundo Jáuregui | Módulo 1: núcleo de gestión, autenticación, auditoría e infraestructura |
| Franco Barrabino | Módulo 2: motor de evaluación |
| Lautaro Oporto | Módulo 3: IA y reporte devolutivo |
 
Tutoría y referente del dominio: Valeria Leticia Rivarola Ibañez (psicóloga).
 
Trabajo Final Integrador — Tecnicatura Universitaria en Programación, UTN FRRe, 2026.
