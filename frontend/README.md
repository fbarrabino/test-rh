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

Pantallas actuales: `/login`, `/registro` e `/inicio` (provisoria, requiere sesión).
