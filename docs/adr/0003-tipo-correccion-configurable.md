# ADR 0003 — Tipo de corrección configurable

## Estado
Aceptado (DOC-01, 2026-11-13). Implementado y verificado en el código y en la migración `Inicial`; los datos de instrumentos de muestra son sintéticos elaborados por el equipo.

## Contexto
Se necesita agregar instrumentos sin reescribir el motor de corrección, que debe seguir siendo determinístico.

## Decisión
- `Instrumento.TipoCorreccion` es una clave de texto que resuelve el Factory Method hacia la Strategy de corrección.
- Instrumento nuevo con algoritmo existente: solo datos.
- Algoritmo nuevo: una clase Strategy nueva y su registro en la fábrica.

## Consecuencias
- Concilia RNF-09 (extensibilidad) con RNF-06 (corrección determinística).
- Una clave desconocida debe fallar de forma explícita al corregir.
- Los valores válidos de `TipoCorreccion` se definen en código, no en la BD.

## Requerimientos
RNF-09, RNF-06.
