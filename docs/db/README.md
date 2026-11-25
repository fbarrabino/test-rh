# Diseño de la base de datos

La base de datos es PostgreSQL y se organiza en 29 entidades repartidas en 4 esquemas: `gestion` (11), `psicometria` (14), `ia` (3) y `auditoria` (1). El diseño es el definitivo (DOC-01) y coincide con la migración `Inicial`: las 29 tablas del modelo más las 6 tablas auxiliares de ASP.NET Identity. Claves, baremos y umbrales se cargan como datos del instrumento; los de las plantillas son datos sintéticos de muestra elaborados por el equipo.

| Esquema | Entidades | DER (fuente .mmd) | Imagen | Diccionario |
|---|---|---|---|---|
| gestión | 11 | [der-gestion.mmd](der-gestion.mmd) | [der-gestion.png](img/der-gestion.png) | [diccionario-gestion.md](diccionario-gestion.md) |
| psicometría | 14 | [der-psicometria.mmd](der-psicometria.mmd) | [der-psicometria.png](img/der-psicometria.png) | [diccionario-psicometria.md](diccionario-psicometria.md) |
| ia y auditoría | 4 | [der-ia-auditoria.mmd](der-ia-auditoria.mmd) | [der-ia-auditoria.png](img/der-ia-auditoria.png) | [diccionario-ia-auditoria.md](diccionario-ia-auditoria.md) |
| general | 29 (solo relaciones) | [der-general.mmd](der-general.mmd) | [der-general.png](img/der-general.png) | — (sin diccionario) |

## Decisiones de diseño (ADR)

Todas están en estado "Aceptado" (DOC-01, 2026-11-13); ninguna fue rechazada.

- [ADR 0001 — Separación de identidad y psicometría](../adr/0001-separacion-identidad-psicometria.md): las tablas de `psicometria` no tienen columnas de identificación; la identidad vive solo en `Candidato` y el anonimizador nunca hace join a esa tabla.
- [ADR 0002 — Versionado de instrumentos](../adr/0002-versionado-instrumentos.md): una versión usada por una evaluación es inmutable; la evaluación guarda qué versión se rindió y el perfil del puesto se vincula por código.
- [ADR 0003 — Tipo de corrección configurable](../adr/0003-tipo-correccion-configurable.md): `TipoCorreccion` resuelve el Factory Method; un instrumento nuevo con un algoritmo existente es solo datos.
- [ADR 0004 — Supresión por anonimización](../adr/0004-supresion-por-anonimizacion.md): se anonimizan `Candidato` y su `Usuario` en lugar de borrar filas, y se conservan psicometría y auditoría sin identidad; pendiente de validación legal con la tutora.
- [ADR 0005 — Arquitectura en capas y convenciones](../adr/0005-arquitectura-en-capas-y-convenciones.md): estructura en cuatro capas, un único `AppDbContext` con separación física por esquemas, convenciones REST (C-9), aislamiento entre empresas con respuesta 404 y catálogo de estados de Gestión.
- [ADR 0006 — Motor de evaluación](../adr/0006-motor-de-evaluacion.md): motor de corrección determinístico en el dominio, con Strategy, Template Method y Factory Method resuelto por `TipoCorreccion`, y sus reglas vigentes.
- [ADR 0007 — Integración de IA](../adr/0007-integracion-ia.md): proveedor Gemini detrás de un puerto, Decorator de anonimización por lista blanca, guardarraíles de contenido, modo degradado y registro de `SolicitudIA` solo con metadatos.

Estado real de la implementación frente a este diseño: [estado-implementacion.md](../estado-implementacion.md).

## Cómo regenerar las imágenes

Los archivos `.mmd` son la fuente. Al cambiar el modelo:

1. Renderizar el `.mmd` con `mmdc` (mermaid-cli, fondo blanco) o pegarlo en [mermaid.live](https://mermaid.live) con el tema claro.
2. Exportar el PNG con el mismo nombre.
3. Reemplazarlo en `img/` y commitear.

## Vista general

![DER general de relaciones entre esquemas](img/der-general.png)

## Migración inicial y datos de demo (INT-01)
- Una sola migración `Inicial`: 4 esquemas, las 29 tablas del diccionario más 6 tablas auxiliares de ASP.NET Identity (`Rol`, `RolClaim`, `UsuarioClaim`, `UsuarioLogin`, `UsuarioRol`, `UsuarioToken`) en `gestion`.
- Base vacía: `dotnet ef database update --project src/TestRH.Infrastructure --startup-project src/TestRH.Api` (desde `backend/`).
- Demo FICTICIA: con `Demo:Sembrar=true` y `Demo:Password` (user-secrets o variables de entorno) se crean un Administrador de demo (`admindemo@gmail.com`), tres empresas (una inactiva), reclutadores (de empresa e independiente), puestos con perfil, instrumentos de ejemplo, baterías y ocho candidatos en distintos estados; `CPS-FICT` viene en la migración. El administrador inicial también puede configurarse con `AdminInicial:Email` y `AdminInicial:Password`. Ver listado completo en [cuentas-demo.md](../cuentas-demo.md). Usuarios principales: `admindemo@gmail.com`, `empresademo@gmail.com` y `reclutadordemo@gmail.com`.

## Documento final

[diseno-base-de-datos-final.docx](diseno-base-de-datos-final.docx): A4, Calibri 11, márgenes 2,5 / 2 / 2,5 / 2 cm, con DER, diccionario, valores definitivos y ADR (DOC-01).
