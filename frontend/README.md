# TEST RH — frontend

SPA en React + TypeScript (Vite). En desarrollo, `/api` se redirige a la API en `http://localhost:5095`
(perfil `http` de `backend/src/TestRH.Api`), así que hay que levantar el backend primero.

```bash
npm install
npm run dev        # http://localhost:5173
npm test           # Vitest + React Testing Library
npm run lint       # oxlint
npm run build      # chequeo de tipos + build de producción
```

## Rutas por rol

`RutaProtegida` sin sesión lleva a `/login`; con `roles` (`ROLES_GESTION`, `ROLES_CANDIDATO` de `src/sesion/roles.ts`),
un usuario de otro rol vuelve a `/inicio`. Solo ordena la navegación: la autorización la valida el servidor.

## Desarrollo contra mocks

Para construir una pantalla antes de que exista su API (contratos C-7 y C-9), se registran rutas falsas
con datos FICTICIOS en `src/api/mocks/rutas.ts` y se levanta con:

```bash
VITE_API_MOCKS=true npm run dev     # PowerShell: $env:VITE_API_MOCKS='true'; npm run dev
```

Las rutas registradas se responden en memoria; el resto sigue yendo al backend. Al integrar se borra la ruta falsa.
