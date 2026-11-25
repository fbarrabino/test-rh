# Diccionario de datos — esquema psicometria

Esquema con instrumentos, evaluaciones, respuestas y puntajes. No contiene columnas de identificación (ADR 0001). Entidades: 14. Diagrama: [der-psicometria.mmd](der-psicometria.mmd).

Convenciones: tipos lógicos uuid, string, int, decimal, boolean, datetime. Los valores de estados y tipos son los definitivos implementados en el dominio. La columna Req. indica los RF/RNF de docs/requerimientos.md que cubre cada campo.

### Instrumento

Instrumento de evaluación versionado (ADR 0002). Una versión usada por una evaluación es inmutable.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la versión del instrumento. | RF-03 |
| Codigo | string | No | UK compuesta | Código estable del instrumento. | RF-03 |
| Nombre | string | No | — | Nombre del instrumento. | RF-03 |
| Version | int | No | UK compuesta | Número de versión. | RF-05 |
| TipoCorreccion | string | No | — | Clave que resuelve el Factory Method hacia la Strategy de corrección (ADR 0003). | RF-05, RNF-09 |
| Activo | boolean | No | — | Indica si se puede asignar. | RF-03 |

Restricción: UK compuesta (Codigo, Version).

### Dimension

Dimensión que mide un instrumento.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la dimensión. | RF-03 |
| InstrumentoId | uuid | No | FK, UK compuesta | Instrumento al que pertenece. | RF-03 |
| Codigo | string | No | UK compuesta | Código de la dimensión dentro del instrumento. | RF-03 |
| Nombre | string | No | — | Nombre de la dimensión. | RF-03 |

Restricción: UK compuesta (InstrumentoId, Codigo).

### Item

Ítem de un instrumento.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del ítem. | RF-03 |
| InstrumentoId | uuid | No | FK, UK compuesta | Instrumento al que pertenece. | RF-03 |
| Orden | int | No | UK compuesta | Posición dentro del instrumento. | RF-03 |
| Enunciado | string | No | — | Texto del ítem. | RF-03 |
| EsDeseabilidadSocial | boolean | No | — | Marca los ítems usados para detectar deseabilidad social. | RF-07 |

Restricción: UK compuesta (InstrumentoId, Orden).

### OpcionRespuesta

Opción de respuesta de un ítem.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la opción. | RF-03 |
| ItemId | uuid | No | FK | Ítem al que pertenece. | RF-03 |
| Orden | int | No | — | Posición de la opción. | RF-03 |
| Texto | string | No | — | Texto de la opción. | RF-03 |
| Valor | decimal | No | — | Valor numérico asociado. | RF-03 |

### ClaveCorreccion

Clave que vincula un ítem con una dimensión. Valores cargados por instrumento como datos (datos sintéticos de muestra elaborados por el equipo): en la plantilla `INST-01-FICT` todos los pesos son 1 y los ítems inversos tienen `Invertido = true`.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la clave. | RF-03 |
| ItemId | uuid | No | FK | Ítem corregido. | RF-03 |
| DimensionId | uuid | No | FK | Dimensión a la que aporta. | RF-03 |
| Peso | decimal | No | — | Peso del ítem en la dimensión (1 en la plantilla). | RF-03 |
| Invertido | boolean | No | — | Indica si se puntúa de forma invertida. | RF-03 |

### Baremo

Tabla de interpretación de puntajes de una dimensión. Tramos ficticios por dimensión (en `INST-01-FICT`: Bajo = percentil 15, Medio = 50, Alto = 90).

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del baremo. | RF-03 |
| DimensionId | uuid | No | FK | Dimensión interpretada. | RF-03 |
| PuntajeDesde | decimal | No | — | Límite inferior del tramo. | RF-03 |
| PuntajeHasta | decimal | No | — | Límite superior del tramo. | RF-03 |
| Percentil | decimal | No | — | Percentil asignado al tramo. | RF-03 |
| Descriptor | string | No | — | Descriptor del tramo (`Bajo`, `Medio`, `Alto`). | RF-03 |

### UmbralValidez

Umbral de validez definido por el profesional para un instrumento.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del umbral. | RF-03, RF-07 |
| InstrumentoId | uuid | No | FK | Instrumento al que aplica. | RF-03, RF-07 |
| Tipo | string | No | — | `DESEABILIDAD_SOCIAL`, `LATENCIA_MIN_MS`, `LATENCIA_PROP_MAX`, `PATRON_LONGITUD_MAX` o `CONSISTENCIA_DIF_MAX`. | RF-03, RF-07 |
| Valor | decimal | No | — | Valor del umbral. En las plantillas: `LATENCIA_MIN_MS` = 1500, `LATENCIA_PROP_MAX` = 0,30, `PATRON_LONGITUD_MAX` = 5 (VAL-04). | RF-03, RF-07 |

### Bateria

Conjunto de instrumentos asignado a un puesto.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la batería. | RF-03 |
| PuestoId | uuid | No | FK | Puesto al que se asocia (esquema gestion). | RF-03 |
| Nombre | string | No | — | Nombre de la batería. | RF-03 |
| Activa | boolean | No | — | Indica si se puede asignar. | RF-03 |

### BateriaInstrumento

Instrumentos que componen una batería.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| BateriaId | uuid | No | PK, FK | Batería. | RF-03 |
| InstrumentoId | uuid | No | PK, FK | Instrumento incluido. | RF-03 |
| Orden | int | No | — | Orden de aplicación. | RF-03 |

Restricción: PK compuesta (BateriaId, InstrumentoId).

### Evaluacion

Evaluación asignada a una postulación. No contiene datos de identificación (ADR 0001).

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la evaluación. | RF-04 |
| PostulacionId | uuid | No | FK | Postulación de origen (esquema gestion). | RF-04 |
| BateriaId | uuid | No | FK | Batería asignada. Regla de servicio: Bateria.PuestoId debe coincidir con Postulacion.PuestoId; no se fuerza por FK. | RF-04 |
| Estado | string | No | — | Asignada, EnCurso, Completada o Corregida. | RF-04 |
| FechaAsignacion | datetime | No | — | Fecha de asignación. | RF-04 |
| FechaInicio | datetime | Sí | — | Inicio de la resolución. | RF-04 |
| FechaEnvio | datetime | Sí | — | Envío de las respuestas. | RF-04 |
| FechaCorreccion | datetime | Sí | — | Momento de la corrección. | RF-04 |
| Autodesbloqueada | boolean | No | — | Indica que el reclutador evaluado por sí mismo (su propio candidato) habilitó la evaluación; el tablero la señala. | RF-04, RF-14 |

### EvaluacionInstrumento

Snapshot de las versiones de instrumento que se rindieron en una evaluación (ADR 0002).

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| EvaluacionId | uuid | No | PK, FK | Evaluación. | RF-04, RF-05 |
| InstrumentoId | uuid | No | PK, FK | Versión de instrumento rendida. | RF-04, RF-05 |
| Orden | int | No | — | Orden de aplicación. | RF-04, RF-05 |

Restricción: PK compuesta (EvaluacionId, InstrumentoId).

### Respuesta

Respuesta dada a un ítem dentro de una evaluación.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la respuesta. | RF-04 |
| EvaluacionId | uuid | No | FK, UK compuesta | Evaluación. | RF-04 |
| ItemId | uuid | No | FK, UK compuesta | Ítem respondido. | RF-04 |
| OpcionRespuestaId | uuid | Sí | FK | Opción elegida. Nulo si no respondió. | RF-04 |
| LatenciaMs | int | No | — | Tiempo de respuesta en milisegundos. | RF-07 |
| FechaHora | datetime | No | — | Momento de la respuesta. | RF-04 |
| FechaModificacion | datetime | Sí | — | Última modificación de la respuesta. | RF-04 |

Restricción: UK compuesta (EvaluacionId, ItemId).

### Puntaje

Puntaje calculado de forma determinística, por ítem, dimensión o total.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del puntaje. | RF-05, RF-06 |
| EvaluacionId | uuid | No | FK | Evaluación. | RF-05, RF-06 |
| InstrumentoId | uuid | No | FK | Versión de instrumento corregida. | RF-05, RF-06 |
| Nivel | string | No | — | Item, Dimension o Total. | RF-05, RF-06 |
| ItemId | uuid | Sí | FK | Ítem, si el nivel es Item. | RF-05, RF-06 |
| DimensionId | uuid | Sí | FK | Dimensión, si el nivel es Dimension. | RF-05, RF-06 |
| ValorBruto | decimal | No | — | Puntaje bruto. | RF-05, RF-06 |
| Percentil | decimal | Sí | — | Percentil según baremo, si corresponde. | RF-05, RF-06 |
| FechaCalculo | datetime | No | — | Momento del cálculo. | RF-05, RF-06 |

### ResultadoValidez

Resultado de un detector de validez sobre una evaluación.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del resultado. | RF-07 |
| EvaluacionId | uuid | No | FK | Evaluación analizada. | RF-07 |
| Detector | string | No | — | `DESEABILIDAD_SOCIAL`, `LATENCIA`, `PATRON_MECANICO` o `CONSISTENCIA_INTERNA`. | RF-07 |
| Valor | decimal | No | — | Valor obtenido. | RF-07 |
| Umbral | decimal | No | — | Umbral con el que se comparó. | RF-07 |
| Marcado | boolean | No | — | Verdadero si superó el umbral. | RF-07 |
| Detalle | string | No | — | Detalle técnico, sin datos de identificación. | RF-07 |
