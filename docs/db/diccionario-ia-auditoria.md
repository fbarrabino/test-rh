# Diccionario de datos — esquemas ia y auditoria

Esquemas con la salida de IA y la bitácora de auditoría. Entidades: 3 (ia) y 1 (auditoria). Diagrama: [der-ia-auditoria.mmd](der-ia-auditoria.mmd).

Convenciones: tipos lógicos uuid, string, int, decimal, boolean, datetime. Los valores de estados y tipos marcados como provisorios se definen en la implementación. La columna Req. indica los RF/RNF de docs/requerimientos.md que cubre cada campo.

## Esquema ia

### InformeIA

Informe generado por el proveedor de IA a partir de datos anonimizados.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del informe. | RF-09 |
| EvaluacionId | uuid | No | FK | Evaluación de origen (esquema psicometria). | RF-09 |
| Contenido | string | No | — | JSON de `contenido` del contrato C-7. Evidencia y explica; no emite veredicto (pasó el guardarraíl). | RF-09 |
| GuiaEntrevista | string | No | — | JSON de `guiaEntrevista` del contrato C-7: preguntas sugeridas. | RF-09 |
| ModeloVersion | string | No | — | Versión del modelo usado. | RF-09 |
| DuracionMs | int | No | — | Duración de la generación en milisegundos. | RF-09 |
| FechaGeneracion | datetime | No | — | Momento de la generación. | RF-09 |

### SolicitudIA

Registro de cada llamada al proveedor de IA.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la solicitud. | RF-10 |
| EvaluacionId | uuid | No | FK | Evaluación consultada. | RF-10 |
| Tipo | string | No | — | InformePerfil o ReporteDevolutivo: separa el estado de cada salida. | RF-10 |
| FechaHora | datetime | No | — | Momento de la llamada. | RF-10 |
| Resultado | string | No | — | Exitosa, Error, Timeout, ProveedorNoDisponible, BloqueadaAnonimizacion o RechazadaGuardarrail (ADR 0007). | RF-10 |
| ModeloVersion | string | No | — | Versión del modelo. | RF-10 |
| DuracionMs | int | No | — | Duración en milisegundos. | RF-10 |

### ReporteDevolutivo

Reporte de devolución para el candidato, sujeto a revisión profesional.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del reporte. | RF-11 |
| EvaluacionId | uuid | No | FK | Evaluación de origen. | RF-11 |
| Contenido | string | No | — | JSON de `ContenidoReporte` del contrato C-7 (fortalezas, estilo de trabajo, roles afines). Pasó el guardarraíl del reporte. | RF-11 |
| FechaGeneracion | datetime | No | — | Momento de la generación. | RF-11 |
| RevisadoPorProfesional | boolean | No | — | Verdadero si un profesional lo revisó. | RF-11 |

## Esquema auditoria

### BitacoraAuditoria

Bitácora de solo inserción. El campo Detalle no contiene datos personales.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del registro. | RF-13 |
| UsuarioId | uuid | Sí | FK | Usuario que ejecutó la acción (esquema gestion). Nulo si fue el sistema. | RF-13 |
| FechaHora | datetime | No | — | Momento de la acción. | RF-13 |
| Accion | string | No | — | Acción realizada (`Creacion`, `Modificacion`, `Consulta`, `BajaLogica`, `Anonimizacion`, `ConsentimientoRegistrado`, `EvaluacionEnviadaYCorregida`, `EnvioIABloqueado`, `EnvioIA`). | RF-13 |
| Entidad | string | No | — | Nombre de la entidad afectada. | RF-13 |
| EntidadId | uuid | No | — | Identificador de la entidad afectada. | RF-13 |
| Detalle | string | No | — | Detalle sin datos personales. | RF-13 |

Restricción: solo se permite insertar; no se actualiza ni se borra.
