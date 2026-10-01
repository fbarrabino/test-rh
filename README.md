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
