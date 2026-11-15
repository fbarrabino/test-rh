# Guía de entorno local y CI (INF-03)

Este documento describe cómo preparar el entorno de desarrollo local de **TEST RH** de forma reproducible tanto en **PowerShell (Windows)** como en **WSL2 (Linux)**, cómo configurar secretos locales sin versionarlos (RNF-10) y cómo opera el pipeline de Integración Continua (RNF-07).

---

## 1. Requisitos previos

| Herramienta | Versión requerida | Verificación |
|---|---|---|
| **.NET SDK** | 10.0 (`10.0.x`) | `dotnet --version` |
| **Node.js** | 22 LTS (con `npm`) | `node --version` / `npm --version` |
| **PostgreSQL** | 16 o 17 (local o vía Docker Compose) | `psql --version` o `docker compose version` |
| **Git** | 2.40+ | `git --version` |

Para restaurar la herramienta local de Entity Framework Core (`dotnet-ef`) definida en `.config/dotnet-tools.json` o `backend/dotnet-tools.json`:

```bash
cd backend
dotnet tool restore
```

---

## 2. Base de datos PostgreSQL local

### Opción A — Con Docker Compose (recomendada)

Desde la raíz del repositorio:

```bash
docker compose up -d
```

Esto levanta:
- **PostgreSQL 17** en `localhost:5432` (base `testrh`, usuario `postgres`).
- **pgAdmin 4** en `http://localhost:5050`.

### Opción B — Instalación nativa de PostgreSQL

Si se utiliza una instancia local de PostgreSQL sin Docker, crear el usuario y la base de datos ejecutando en `psql`:

```sql
CREATE USER testrh WITH PASSWORD 'cambiar_en_local';
CREATE DATABASE testrh OWNER testrh;
GRANT ALL PRIVILEGES ON DATABASE testrh TO testrh;
```

---

## 3. Configuración de `user-secrets` (RNF-10)

Ninguna cadena de conexión, clave de firma JWT ni credencial de API se guarda en `appsettings.json`. El proyecto `TestRH.Api` tiene `UserSecretsId` configurado.

### En PowerShell (Windows)

```powershell
cd backend/src/TestRH.Api

dotnet user-secrets set "ConnectionStrings:TestRH" "Host=localhost;Port=5432;Database=testrh;Username=postgres;Password=TU_PASSWORD_LOCAL"
dotnet user-secrets set "Jwt:Key" "clave-secreta-local-de-desarrollo-con-al-menos-32-caracteres"
dotnet user-secrets set "IA:Proveedor" "Fake"
# Opcional para sembrar Administrador inicial y datos de demo ficticios al iniciar:
# dotnet user-secrets set "AdminInicial:Email" "admindemo@gmail.com"
# dotnet user-secrets set "AdminInicial:Password" "TU_PASSWORD_ADMIN"
# dotnet user-secrets set "Demo:Sembrar" "true"
# dotnet user-secrets set "Demo:Password" "TU_PASSWORD_DEMO"
# Opcional para envío real de correos SMTP (por defecto ModoSimulado = true):
# dotnet user-secrets set "Smtp:ModoSimulado" "false"
# dotnet user-secrets set "Smtp:Host" "smtp.ejemplo.test"
# dotnet user-secrets set "Smtp:Port" "587"
# dotnet user-secrets set "Smtp:Usuario" "TU_USUARIO_SMTP"
# dotnet user-secrets set "Smtp:Password" "TU_PASSWORD_SMTP"
# dotnet user-secrets set "Smtp:Remitente" "no-responder@ejemplo.test"
# dotnet user-secrets set "Smtp:UsarSsl" "true"
# Opcional para probar contra Gemini real:
# dotnet user-secrets set "IA:Proveedor" "Gemini"
# dotnet user-secrets set "IA:Gemini:ApiKey" "TU_API_KEY"
```

### En bash (WSL2 / Linux / macOS)

```bash
cd backend/src/TestRH.Api

dotnet user-secrets set "ConnectionStrings:TestRH" "Host=localhost;Port=5432;Database=testrh;Username=postgres;Password=TU_PASSWORD_LOCAL"
dotnet user-secrets set "Jwt:Key" "clave-secreta-local-de-desarrollo-con-al-menos-32-caracteres"
dotnet user-secrets set "IA:Proveedor" "Fake"
# Opcional: AdminInicial:Email / AdminInicial:Password, Demo:Sembrar / Demo:Password, Smtp:*
```

> Listado completo de cuentas demo (`@gmail.com` y clave `Hola1234`) en [cuentas-demo.md](cuentas-demo.md).

### Aplicar migraciones a la base local

```bash
cd backend
dotnet ef database update --project src/TestRH.Infrastructure --startup-project src/TestRH.Api
```

---

## 4. Ejecución y verificación local

### Backend (.NET 10)

```bash
cd backend
dotnet restore
dotnet build
dotnet test --collect:"XPlat Code Coverage"
dotnet run --project src/TestRH.Api
```

### Frontend (React + TypeScript + Vite)

```bash
cd frontend
npm ci
npm run lint
npm run build
npm test
npm run dev
```

---

## 5. Trampas conocidas en WSL2

1. **Fin de línea (`CRLF` vs `LF`):**
   - El archivo `.gitattributes` en la raíz fuerza `eol=lf` para archivos de código y `eol=crlf` para scripts de Windows. Si clonaste antes de tener configurado Git, ejecutá `git add --renormalize .` o verificá `git config core.autocrlf input` dentro de WSL2.
2. **Ubicación del repositorio en el sistema de archivos:**
   - Si trabajás desde WSL2, cloná el repositorio dentro del filesystem nativo de Linux (por ejemplo `~/proyectos/test-rh`) y **no** sobre `/mnt/c/...`. El acceso I/O cruzado sobre `/mnt/c` degrada drásticamente el tiempo de `npm ci`, Vite HMR y `dotnet build`.
3. **Conexión desde WSL2 hacia un PostgreSQL que corre en Windows:**
   - Si PostgreSQL corre como servicio nativo de Windows (y no en Docker Desktop con integración WSL2), `localhost` dentro de WSL2 puede no resolver al motor de Windows según el modo de red (`NAT` vs `mirrored`).
   - En modo `NAT`, obtené la IP del host de Windows con `ip route show | awk '/default/ {print $3}'` (o `$(hostname).local`) y usala como `Host=` en la cadena de conexión, asegurándote de que `pg_hba.conf` y el firewall de Windows permitan conexiones desde la subred de WSL2.

---

## 6. Integración Continua (GitHub Actions) y protección de ramas

El archivo `.github/workflows/ci.yml` ejecuta automáticamente en cada `push` a `dev` y en cada `pull_request` hacia `dev` o `main`:
- **Job `backend`:** levanta un servicio `postgres:17-alpine`, restaura paquetes, compila en `Release` y ejecuta `dotnet test` con recolección de cobertura (`XPlat Code Coverage`).
- **Job `frontend`:** instala dependencias con `npm ci`, ejecuta `npm run lint`, `npm run build` y `npm test`.

### Reglas de protección de ramas recomendadas en GitHub (`Settings -> Branches`)

Para las ramas **`main`** y **`dev`**:
1. **Require a pull request before merging:** activado (mínimo 1 revisión de otro integrante del equipo).
2. **Require status checks to pass before merging:** activado, exigiendo los checks `Backend (.NET 10)` y `Frontend (React + TypeScript)`.
3. **Do not allow bypassing the above settings** y **Block force pushes** (`Allow force pushes: Off`).
