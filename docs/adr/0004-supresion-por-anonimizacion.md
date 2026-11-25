# ADR 0004 — Supresión por anonimización

## Estado
Aceptado (DOC-01, 2026-11-13). Implementado y verificado en el código y en la migración `Inicial`; los datos de instrumentos de muestra son sintéticos elaborados por el equipo.

## Contexto
RF-15 exige atender solicitudes de supresión de datos. Borrar la fila de `Candidato` rompería la integridad de postulaciones, evaluaciones y auditoría.

## Decisión
- Se anonimiza la fila de `Candidato`: `Nombre`, `Apellido`, `TipoDocumento`, `NumeroDocumento` y `Telefono` quedan vacíos; `Anonimizado = true` y `FechaAnonimizacion` completada.
- Del `Usuario` asociado se vacían `Email` y nombre de usuario, con valores no identificables, y se bloquea el acceso.
- No se borran las filas.
- Se conservan la psicometría y la auditoría, sin identidad.
- Pendiente de validación legal con la tutora.

## Consecuencias
- Se preservan las FK y las estadísticas, sin datos personales.
- La acción queda registrada en `BitacoraAuditoria` sin PII.
- Los valores de reemplazo de `Email` deben respetar su unicidad.
- Hay que definir qué hacer con los consentimientos.

## Requerimientos
RF-15.
