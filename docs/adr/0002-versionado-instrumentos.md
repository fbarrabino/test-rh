# ADR 0002 — Versionado de instrumentos

## Estado
Aceptado (DOC-01, 2026-11-13). Implementado y verificado en el código y en la migración `Inicial`; los datos de instrumentos de muestra son sintéticos elaborados por el equipo.

## Contexto
Los instrumentos (ítems, claves, baremos) pueden cambiar con el tiempo. Los resultados ya calculados deben seguir siendo reproducibles.

## Decisión
- `Instrumento` tiene `Version`; la clave natural es (`Codigo`, `Version`).
- Una versión usada por una evaluación es inmutable; cambios de claves o baremos crean una nueva versión.
- `EvaluacionInstrumento` guarda el snapshot de qué versión se rindió.
- `PuestoDimension` (perfil requerido) y el contraste de RF-06 se vinculan por `InstrumentoCodigo` y `DimensionCodigo`, no por Id.

## Consecuencias
- El perfil del puesto sobrevive a nuevas versiones del instrumento.
- No hay FK entre `PuestoDimension` y `Dimension`: la coherencia se valida en la capa de servicios.
- Hay que resolver la versión vigente al asignar una evaluación.

## Requerimientos
RF-05, RF-06, RNF-07.
