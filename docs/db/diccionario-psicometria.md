# Diccionario de datos — esquema psicometria

Esquema con instrumentos, evaluaciones, respuestas y puntajes. No contiene columnas de identificación (ADR 0001). Entidades: 14. Diagrama: [der-psicometria.mmd](der-psicometria.mmd).

Convenciones: tipos lógicos uuid, string, int, decimal, boolean, datetime. Los valores de estados y tipos marcados como provisorios se definen en la implementación. El mapeo a requerimientos se completa con los RF/RNF de la 2ª instancia; "—" indica que no está asignado.

### Instrumento

Instrumento de evaluación versionado (ADR 0002). Una versión usada por una evaluación es inmutable.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la versión del instrumento. | RF-05 |
| Codigo | string | No | UK compuesta | Código estable del instrumento. | RF-05, RNF-07 |
| Nombre | string | No | — | Nombre del instrumento. | RF-05 |
| Version | int | No | UK compuesta | Número de versión. | RNF-07 |
| TipoCorreccion | string | No | — | Clave que resuelve el Factory Method hacia la Strategy de corrección (ADR 0003). | RNF-06, RNF-09 |
| Activo | boolean | No | — | Indica si se puede asignar. | — |

Restricción: UK compuesta (Codigo, Version).

### Dimension

Dimensión que mide un instrumento.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la dimensión. | RF-05 |
| InstrumentoId | uuid | No | FK, UK compuesta | Instrumento al que pertenece. | RF-05 |
| Codigo | string | No | UK compuesta | Código de la dimensión dentro del instrumento. | RF-05, RNF-07 |
| Nombre | string | No | — | Nombre de la dimensión. | RF-05 |

Restricción: UK compuesta (InstrumentoId, Codigo).

### Item

Ítem de un instrumento.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del ítem. | RF-05 |
| InstrumentoId | uuid | No | FK, UK compuesta | Instrumento al que pertenece. | RF-05 |
| Orden | int | No | UK compuesta | Posición dentro del instrumento. | RF-05 |
| Enunciado | string | No | — | Texto del ítem. | RF-05 |
| EsDeseabilidadSocial | boolean | No | — | Marca los ítems usados para detectar deseabilidad social. | — |

Restricción: UK compuesta (InstrumentoId, Orden).

### OpcionRespuesta

Opción de respuesta de un ítem.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la opción. | RF-05 |
| ItemId | uuid | No | FK | Ítem al que pertenece. | RF-05 |
| Orden | int | No | — | Posición de la opción. | RF-05 |
| Texto | string | No | — | Texto de la opción. | RF-05 |
| Valor | decimal | No | — | Valor numérico asociado. | RF-05 |

### ClaveCorreccion

Clave que vincula un ítem con una dimensión. Provisoria hasta T1.1.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la clave. | RF-05 |
| ItemId | uuid | No | FK | Ítem corregido. | RF-05 |
| DimensionId | uuid | No | FK | Dimensión a la que aporta. | RF-05 |
| Peso | decimal | No | — | Peso del ítem (provisorio). | RF-05 |
| Invertido | boolean | No | — | Indica si se puntúa de forma invertida (provisorio). | RF-05 |

### Baremo

Tabla de interpretación de puntajes de una dimensión. Provisoria hasta T1.1.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del baremo. | RF-05 |
| DimensionId | uuid | No | FK | Dimensión interpretada. | RF-05 |
| PuntajeDesde | decimal | No | — | Límite inferior del tramo (provisorio). | RF-05 |
| PuntajeHasta | decimal | No | — | Límite superior del tramo (provisorio). | RF-05 |
| Percentil | decimal | No | — | Percentil asignado al tramo (provisorio). | RF-05 |
| Descriptor | string | No | — | Descriptor del tramo (provisorio). | RF-05 |

### UmbralValidez

Umbral de validez definido por el profesional para un instrumento.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del umbral. | — |
| InstrumentoId | uuid | No | FK | Instrumento al que aplica. | — |
| Tipo | string | No | — | Tipo de umbral (provisorio). | — |
| Valor | decimal | No | — | Valor del umbral definido por el profesional. | — |

### Bateria

Conjunto de instrumentos asignado a un puesto.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la batería. | — |
| PuestoId | uuid | No | FK | Puesto al que se asocia (esquema gestion). | — |
| Nombre | string | No | — | Nombre de la batería. | — |
| Activa | boolean | No | — | Indica si se puede asignar. | — |

### BateriaInstrumento

Instrumentos que componen una batería.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| BateriaId | uuid | No | PK, FK | Batería. | — |
| InstrumentoId | uuid | No | PK, FK | Instrumento incluido. | — |
| Orden | int | No | — | Orden de aplicación. | — |

Restricción: PK compuesta (BateriaId, InstrumentoId).

### Evaluacion

Evaluación asignada a una postulación. No contiene datos de identificación (ADR 0001).

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la evaluación. | RNF-01 |
| PostulacionId | uuid | No | FK | Postulación de origen (esquema gestion). | RNF-01 |
| BateriaId | uuid | No | FK | Batería asignada. | — |
| Estado | string | No | — | Asignada, EnCurso, Completada o Corregida. | — |
| FechaAsignacion | datetime | No | — | Fecha de asignación. | — |
| FechaInicio | datetime | Sí | — | Inicio de la resolución. | — |
| FechaEnvio | datetime | Sí | — | Envío de las respuestas. | — |
| FechaCorreccion | datetime | Sí | — | Momento de la corrección. | — |

### EvaluacionInstrumento

Snapshot de las versiones de instrumento que se rindieron en una evaluación (ADR 0002).

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| EvaluacionId | uuid | No | PK, FK | Evaluación. | RF-05, RNF-07 |
| InstrumentoId | uuid | No | PK, FK | Versión de instrumento rendida. | RF-05, RNF-07 |
| Orden | int | No | — | Orden de aplicación. | — |

Restricción: PK compuesta (EvaluacionId, InstrumentoId).

### Respuesta

Respuesta dada a un ítem dentro de una evaluación.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la respuesta. | — |
| EvaluacionId | uuid | No | FK, UK compuesta | Evaluación. | — |
| ItemId | uuid | No | FK, UK compuesta | Ítem respondido. | — |
| OpcionRespuestaId | uuid | Sí | FK | Opción elegida. Nulo si no respondió. | — |
| LatenciaMs | int | No | — | Tiempo de respuesta en milisegundos. | — |
| FechaHora | datetime | No | — | Momento de la respuesta. | — |
| FechaModificacion | datetime | Sí | — | Última modificación de la respuesta. | — |

Restricción: UK compuesta (EvaluacionId, ItemId).

### Puntaje

Puntaje calculado de forma determinística, por ítem, dimensión o total.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del puntaje. | RNF-06 |
| EvaluacionId | uuid | No | FK | Evaluación. | RNF-06 |
| InstrumentoId | uuid | No | FK | Versión de instrumento corregida. | RNF-06, RNF-07 |
| Nivel | string | No | — | Item, Dimension o Total. | RNF-06 |
| ItemId | uuid | Sí | FK | Ítem, si el nivel es Item. | RNF-06 |
| DimensionId | uuid | Sí | FK | Dimensión, si el nivel es Dimension. | RNF-06 |
| ValorBruto | decimal | No | — | Puntaje bruto. | RNF-06 |
| Percentil | decimal | Sí | — | Percentil según baremo, si corresponde. | RNF-06 |
| FechaCalculo | datetime | No | — | Momento del cálculo. | RNF-06 |

### ResultadoValidez

Resultado de un detector de validez sobre una evaluación.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del resultado. | — |
| EvaluacionId | uuid | No | FK | Evaluación analizada. | — |
| Detector | string | No | — | Detector aplicado (provisorio). | — |
| Valor | decimal | No | — | Valor obtenido. | — |
| Umbral | decimal | No | — | Umbral con el que se comparó. | — |
| Marcado | boolean | No | — | Verdadero si superó el umbral. | — |
| Detalle | string | No | — | Detalle técnico, sin datos de identificación. | RNF-01 |
