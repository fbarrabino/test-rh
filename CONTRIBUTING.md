# Guía de contribución

## Ramas

- `main`: estable y protegida.
- `dev`: integración.
- `feat/*`, `fix/*`, `docs/*`, `test/*`: ramas de trabajo, siempre creadas desde `dev`.
- Una rama por tarea, con formato `tipo/tarea` (ej. `docs/der-bd`, `feat/instrumentos`).
- Los cambios vuelven a `dev` mediante Pull Request.

## Commits

- Convencionales y en castellano: `feat`, `fix`, `test`, `docs`, `chore`, `refactor`.
  Ejemplo: `feat: agregar corrección del test de personalidad`.
- Un commit por cambio lógico.
- Cada commit debe compilar y pasar los tests.
- Prohibidos los trailers de IA en los commits (por ejemplo `Co-Authored-By`).

## Reglas

- Prohibido el force push a `main` y `dev`.
- No subir secretos ni datos reales de personas.
