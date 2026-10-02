# ADR 0001 — Separación de identidad y psicometría

## Estado
Propuesto, pendiente de validación.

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

## Requerimientos
RNF-01.
