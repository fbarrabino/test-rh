# ADR 0001 — Separación de identidad y psicometría

## Estado
Aceptado (DOC-01, 2026-11-13). Implementado y verificado en el código y en la migración `Inicial`; los datos de instrumentos de muestra son sintéticos elaborados por el equipo.

## Contexto
Los datos que identifican a una persona y los resultados psicométricos tienen distinto nivel de sensibilidad. Al proveedor de IA solo pueden llegar datos anonimizados.

## Decisión
- Las tablas del esquema `psicometria` no tienen columnas de identificación (nombre, apellido, documento, correo, teléfono).
- `Evaluacion` cuelga de `Postulacion`; la identidad vive solo en `Candidato` (esquema `gestion`).
- El anonimizador nunca hace join a `Candidato`.

## Consecuencias
- Un acceso al esquema `psicometria` no revela quién es la persona.
- Para mostrar un informe con identidad, la capa de servicios debe resolver `Postulacion` → `Candidato` con autorización.
- Los permisos de BD pueden separarse por esquema.
- `Usuario` (ASP.NET Core Identity) guarda `Email` y nombre de usuario, que también identifican: viven en el esquema `gestion`, nunca en `psicometria`, y no se envían a la IA.

## Requerimientos
RNF-01.
