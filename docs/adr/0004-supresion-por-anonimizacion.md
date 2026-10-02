# ADR 0004 — Supresión por anonimización

## Estado
Propuesto, pendiente de validación.

## Contexto
RF-15 exige atender solicitudes de supresión de datos. Borrar la fila de `Candidato` rompería la integridad de postulaciones, evaluaciones y auditoría.

## Decisión
- Se anonimiza la fila de `Candidato`: `Anonimizado = true`, `FechaAnonimizacion` completada y campos de identidad vaciados.
- No se borra la fila.
- Se conservan la psicometría y la auditoría, sin identidad.
- Pendiente de validación legal con la tutora.

## Consecuencias
- Se preservan las FK y las estadísticas, sin datos personales.
- La acción queda registrada en `BitacoraAuditoria` sin PII.
- Hay que definir qué hacer con el `Usuario` asociado y los consentimientos.

## Requerimientos
RF-15.
