# Diccionario de datos — esquemas ia y auditoria

Esquemas con la salida de IA y la bitácora de auditoría. Entidades: 3 (ia) y 1 (auditoria). Diagrama: [der-ia-auditoria.mmd](der-ia-auditoria.mmd).

Convenciones: tipos lógicos uuid, string, int, decimal, boolean, datetime. Los valores de estados y tipos marcados como provisorios se definen en la implementación. El mapeo a requerimientos se completa con los RF/RNF de la 2ª instancia; "—" indica que no está asignado.

## Esquema ia

### InformeIA

Informe generado por el proveedor de IA a partir de datos anonimizados.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del informe. | — |
| EvaluacionId | uuid | No | FK | Evaluación de origen (esquema psicometria). | — |
| Contenido | string | No | — | Texto del informe. Evidencia y explica; no emite veredicto. | — |
| GuiaEntrevista | string | No | — | Guía de entrevista sugerida. | — |
| ModeloVersion | string | No | — | Versión del modelo usado. | — |
| DuracionMs | int | No | — | Duración de la generación en milisegundos. | — |
| FechaGeneracion | datetime | No | — | Momento de la generación. | — |

### SolicitudIA

Registro de cada llamada al proveedor de IA.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la solicitud. | — |
| EvaluacionId | uuid | No | FK | Evaluación consultada. | — |
| FechaHora | datetime | No | — | Momento de la llamada. | — |
| Resultado | string | No | — | Exitosa, Error, Timeout o ProveedorNoDisponible. | — |
| ModeloVersion | string | No | — | Versión del modelo. | — |
| DuracionMs | int | No | — | Duración en milisegundos. | — |

### ReporteDevolutivo

Reporte de devolución para el candidato, sujeto a revisión profesional.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del reporte. | — |
| EvaluacionId | uuid | No | FK | Evaluación de origen. | — |
| Contenido | string | No | — | Texto del reporte. | — |
| FechaGeneracion | datetime | No | — | Momento de la generación. | — |
| RevisadoPorProfesional | boolean | No | — | Verdadero si un profesional lo revisó. | — |

## Esquema auditoria

### BitacoraAuditoria

Bitácora de solo inserción. El campo Detalle no contiene datos personales.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del registro. | — |
| UsuarioId | uuid | Sí | FK | Usuario que ejecutó la acción (esquema gestion). Nulo si fue el sistema. | — |
| FechaHora | datetime | No | — | Momento de la acción. | — |
| Accion | string | No | — | Acción realizada (provisorio). | — |
| Entidad | string | No | — | Nombre de la entidad afectada. | — |
| EntidadId | uuid | No | — | Identificador de la entidad afectada. | — |
| Detalle | string | No | — | Detalle sin datos personales. | — |

Restricción: solo se permite insertar; no se actualiza ni se borra.
