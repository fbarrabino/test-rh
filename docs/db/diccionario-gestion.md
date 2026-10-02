# Diccionario de datos — esquema gestion

Esquema con identidad, empresas, puestos, postulaciones, consentimientos y derechos. Entidades: 11. Diagrama: [der-gestion.mmd](der-gestion.mmd).

Convenciones: tipos lógicos uuid, string, int, decimal, boolean, datetime. Los valores de estados y tipos marcados como provisorios se definen en la implementación. El mapeo a requerimientos se completa con los RF/RNF de la 2ª instancia; "—" indica que no está asignado.

### Usuario

Cuenta de acceso. Abstrae ASP.NET Core Identity; no se modelan hash ni sal.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del usuario. | — |
| Email | string | No | UK | Correo de acceso, único. | — |
| Rol | string | No | — | Administrador, Empresa, Reclutador o Candidato (provisorio). | — |

### Empresa

Empresa cliente que publica puestos.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la empresa. | — |
| RazonSocial | string | No | — | Razón social. | — |
| Cuit | string | No | — | CUIT de la empresa. | — |
| Activa | boolean | No | — | Indica si la empresa está habilitada. | — |
| FechaAlta | datetime | No | — | Fecha de alta. | — |

### Reclutador

Persona de una empresa que gestiona postulaciones.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del reclutador. | — |
| UsuarioId | uuid | No | FK, UK | Usuario asociado (relación 1 a 1). | — |
| EmpresaId | uuid | No | FK | Empresa a la que pertenece. | — |
| Nombre | string | No | — | Nombre. | — |
| Apellido | string | No | — | Apellido. | — |
| Activo | boolean | No | — | Indica si el reclutador está habilitado. | — |

### Candidato

Datos de identificación de la persona evaluada. Es la única entidad que los contiene (ADR 0001). Se anonimiza en lugar de borrarse (ADR 0004).

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del candidato. | RNF-01 |
| UsuarioId | uuid | No | FK, UK | Usuario asociado (relación 1 a 1). | RNF-01 |
| Nombre | string | Sí (tras anonimizar) | — | Nombre. Se vacía al anonimizar. | RNF-01, RF-15 |
| Apellido | string | Sí (tras anonimizar) | — | Apellido. Se vacía al anonimizar. | RNF-01, RF-15 |
| TipoDocumento | string | Sí (tras anonimizar) | UK compuesta | Tipo de documento. Forma la UK con NumeroDocumento. | RNF-01, RF-15 |
| NumeroDocumento | string | Sí (tras anonimizar) | UK compuesta | Número de documento. Forma la UK con TipoDocumento. | RNF-01, RF-15 |
| Telefono | string | Sí | — | Teléfono de contacto. | RNF-01 |
| Anonimizado | boolean | No | — | Verdadero si la identidad fue suprimida. | RF-15 |
| FechaAnonimizacion | datetime | Sí | — | Momento de la anonimización. | RF-15 |

Restricción: UK compuesta (TipoDocumento, NumeroDocumento).

### Puesto

Puesto de trabajo publicado por una empresa.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del puesto. | — |
| EmpresaId | uuid | No | FK | Empresa que lo publica. | — |
| Titulo | string | No | — | Título del puesto. | — |
| Descripcion | string | No | — | Descripción del puesto. | — |
| Activo | boolean | No | — | Indica si recibe postulaciones. | — |

### PuestoDimension

Perfil requerido del puesto por dimensión. Se vincula por código, sin FK a Dimension, para sobrevivir a nuevas versiones del instrumento (ADR 0002). La coherencia se valida en la capa de servicios.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| PuestoId | uuid | No | PK, FK | Puesto al que pertenece el perfil. | RF-06 |
| InstrumentoCodigo | string | No | PK | Código del instrumento (no Id). | RF-06, RNF-07 |
| DimensionCodigo | string | No | PK | Código de la dimensión (no Id). | RF-06, RNF-07 |
| ValorMin | decimal | No | — | Valor mínimo requerido. | RF-06 |
| ValorMax | decimal | No | — | Valor máximo requerido. | RF-06 |

Restricción: PK compuesta (PuestoId, InstrumentoCodigo, DimensionCodigo).

### Postulacion

Vínculo entre un candidato y un puesto. De ella cuelgan las evaluaciones.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la postulación. | — |
| PuestoId | uuid | No | FK, UK compuesta | Puesto al que se postula. | — |
| CandidatoId | uuid | No | FK, UK compuesta | Candidato que se postula. | — |
| ReclutadorId | uuid | No | FK | Reclutador responsable. | — |
| Estado | string | No | — | Estado de la postulación (provisorio). | — |
| FechaAlta | datetime | No | — | Fecha de la postulación. | — |

Restricción: UK compuesta (PuestoId, CandidatoId).

### Reunion

Reunión asociada a una postulación.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la reunión. | — |
| PostulacionId | uuid | No | FK | Postulación a la que pertenece. | — |
| FechaHora | datetime | No | — | Fecha y hora programadas. | — |
| Modalidad | string | No | — | Modalidad de la reunión (provisorio). | — |
| Estado | string | No | — | Estado de la reunión (provisorio). | — |

### ReunionParticipante

Usuarios que participan de una reunión.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| ReunionId | uuid | No | PK, FK | Reunión. | — |
| UsuarioId | uuid | No | PK, FK | Usuario participante. | — |

Restricción: PK compuesta (ReunionId, UsuarioId).

### ConsentimientoInformado

Consentimiento otorgado por el candidato, con la versión del texto aceptado.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del consentimiento. | RNF-02 |
| CandidatoId | uuid | No | FK | Candidato que consiente. | RNF-02 |
| VersionTexto | string | No | — | Versión del texto aceptado. | RNF-02 |
| AceptaTratamientoDatos | boolean | No | — | Acepta el tratamiento de sus datos. | RNF-02 |
| AceptaUsoIA | boolean | No | — | Acepta el uso de IA sobre sus resultados anonimizados. | RNF-02 |
| FechaHora | datetime | No | — | Momento del consentimiento. | RNF-02 |

### SolicitudDerechos

Solicitud del candidato sobre sus datos (acceso, rectificación o supresión).

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la solicitud. | RF-15 |
| CandidatoId | uuid | No | FK | Candidato solicitante. | RF-15 |
| Tipo | string | No | — | Acceso, Rectificacion o Supresion. | RF-15 |
| Estado | string | No | — | Estado de la solicitud (provisorio). | RF-15 |
| FechaSolicitud | datetime | No | — | Fecha de presentación. | RF-15 |
| FechaResolucion | datetime | Sí | — | Fecha de resolución. | RF-15 |
| Observaciones | string | No | — | Observaciones del resolutor. Sin datos personales innecesarios. | RF-15 |
