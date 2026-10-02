# TEST RH — guía para Claude Code

## Qué es
Plataforma web de evaluación psicológica asistida por IA para selección de personal (TFI UTN). Cliente: Praxis Laboral S.R.L.
Principio rector: el sistema evidencia y explica; decide el reclutador. Ninguna salida puede ser un veredicto "apto/no apto".

## Stack
- Backend: ASP.NET Core Web API (C#), EF Core, PostgreSQL, ASP.NET Core Identity, Swagger/OpenAPI. Usar la versión de .NET ya instalada; no cambiarla.
- Frontend: React + TypeScript (SPA).
- Tests: xUnit (backend), Vitest + React Testing Library (frontend). Defaults míos: cambiar si el equipo decidió otra cosa.

## Estructura
backend/ → Api (controllers) · Application (servicios) · Domain (entidades, reglas) · Infrastructure (EF Core, repositorios)
frontend/ → React + TS
Si la estructura real difiere, seguir la real y avisar.

## Reglas no negociables
1. Motor de corrección determinístico: sin servicios externos ni IA.
2. Todo envío al proveedor de IA pasa por el Decorator de anonimización. Sin rutas alternativas. Nunca enviar nombre, documento ni correo.
3. Autorización siempre en el servidor (por rol y por empresa). Nunca confiar en el cliente.
4. Las entidades de dominio no se exponen por la API: usar DTOs.
5. Datos de identificación separados de los psicométricos.
6. Secretos en user-secrets o variables de entorno. Nunca en el repo.
7. Sin datos reales de personas en código, tests ni fixtures.

## Patrones del proyecto
Repository, Unit of Work, Strategy, Factory Method, Template Method, Decorator, Adapter, Facade, State, Chain of Responsibility, Specification, Observer, DTO, inyección de dependencias. No agregar otros sin avisar.

## Cómo trabajar
- Leer antes de escribir. No inventar rutas ni nombres.
- Tests primero o junto con el código. Cobertura objetivo >=70% en servicios.
- Un cambio = una tarea. No refactorizar ni tocar módulos fuera del pedido. No agregar dependencias sin avisar.
- Antes de dar algo por terminado: correr build y tests. Con tests rojos no se cierra.
- Al terminar: qué cambió y qué se verificó, en pocas líneas.

## Git
- Ramas: main (estable), dev (integración), <tipo>/<tarea> desde dev (ej. docs/der-bd, feat/instrumentos). PR a dev.
- Commits convencionales: feat/fix/test/docs/refactor.
- Commit automático por entregable, solo después de cumplir su verificación.
- `git add` con rutas explícitas, nunca `-A`. Antes de cada commit: `git status --short` y `git diff --cached --stat`.
- Un archivo fuera de alcance no se agrega al commit y se avisa.
- Nunca push, amend, force, `--no-verify` ni `reset --hard`.
- Mensajes convencionales en castellano, sin trailers de IA.
- NO agregar "Co-Authored-By", "Generated with Claude Code" ni ninguna atribución a IA en commits ni PRs.

## Comandos
(Completar cuando exista el proyecto base: build, test, run.)

## Requerimientos
La lista vigente está en docs/requerimientos.md (RF-01 a RF-15, RNF-01 a RNF-10).
- Antes de empezar una tarea, leer los RF/RNF que cubre.
- Al terminar y verificar (build y tests en verde), tildar las casillas en el mismo commit del cambio.
- Nunca tildar sin verificación. No renumerar ni agregar IDs sin avisar.
