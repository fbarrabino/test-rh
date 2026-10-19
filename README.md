# TEST RH

Plataforma web de evaluación psicológica asistida por IA para selección de personal.
Desarrollada como Trabajo Final Integrador (UTN FRRe) para Praxis Laboral S.R.L.
Automatiza la corrección de tests y genera informes que el reclutador interpreta.

## Principio rector

El sistema evidencia y explica; decide el reclutador. Ninguna salida es un veredicto "apto/no apto".

## Stack

- Backend: ASP.NET Core Web API (C#), EF Core, PostgreSQL, ASP.NET Core Identity, Swagger/OpenAPI
- Frontend: React + TypeScript (SPA)
- Tests: xUnit (backend), Vitest + React Testing Library (frontend)

## Estructura

```
backend/    API, aplicación, dominio e infraestructura (.NET)
frontend/   SPA en React + TypeScript
docs/       documentación del proyecto
```

## Cómo clonar

```bash
git clone <URL-del-repositorio>
cd <carpeta-clonada>
git checkout dev
```

Las ramas de trabajo se crean desde `dev`. Ver [CONTRIBUTING.md](CONTRIBUTING.md).

## Cómo correrlo en local

Requisitos: .NET 10 SDK, Node.js 24 y PostgreSQL (con Docker Desktop se levanta en el paso 1).

1. Base de datos con Docker (opcional si ya tenés PostgreSQL). Creá un archivo `.env` en la raíz del repo (está en `.gitignore`):

   ```
   POSTGRES_PASSWORD=<elegí-una>
   PGADMIN_PASSWORD=<elegí-otra>
   ```

   Luego, desde la raíz: `docker compose up -d`. PostgreSQL queda en `localhost:5432` (base `testrh`, usuario `postgres`)
   y pgAdmin en http://localhost:5050 (usuario `admin@testrh.com`). En pgAdmin, registrá el servidor con host `db`, puerto `5432`.

2. Secretos de la API (quedan en tu perfil, nunca en el repo). Desde `backend/`:

   ```bash
   dotnet user-secrets set "ConnectionStrings:TestRH" "Host=localhost;Port=5432;Database=testrh;Username=postgres;Password=<tu-contraseña>" --project src/TestRH.Api
   ```

   La clave para firmar los tokens (`Jwt:Key`) tiene que ser aleatoria y de al menos 32 caracteres.
   Estos comandos generan una de 64 y la guardan sin mostrarla:

   ```powershell
   # PowerShell
   $key = node -e "console.log(require('crypto').randomBytes(48).toString('base64'))"
   dotnet user-secrets set "Jwt:Key" $key --project src/TestRH.Api
   ```

   ```bash
   # bash / Git Bash
   dotnet user-secrets set "Jwt:Key" "$(node -e "console.log(require('crypto').randomBytes(48).toString('base64'))")" --project src/TestRH.Api
   ```

   Cada integrante genera la suya: no se comparte ni se sube al repo.
   Para revisar qué quedó guardado: `dotnet user-secrets list --project src/TestRH.Api`.

3. Migraciones y API:

   ```bash
   dotnet tool restore
   dotnet ef database update --project src/TestRH.Infrastructure --startup-project src/TestRH.Api
   dotnet run --project src/TestRH.Api --launch-profile http
   ```

4. Frontend, en otra terminal:

   ```bash
   cd frontend
   npm install
   npm run dev
   ```

   Abrir http://localhost:5173.
