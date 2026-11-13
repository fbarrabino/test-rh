# Diccionario de datos — esquema gestion

Esquema con identidad, empresas, puestos, postulaciones, consentimientos y derechos. Entidades: 11. Diagrama: [der-gestion.mmd](der-gestion.mmd).

Convenciones: tipos lógicos uuid, string, int, decimal, boolean, datetime. Los valores de estados y tipos son los definitivos implementados en el dominio. La columna Req. indica los RF/RNF de docs/requerimientos.md que cubre cada campo.

### Usuario

Cuenta de acceso (tabla `Usuario` de ASP.NET Core Identity). Además de los campos de negocio, la tabla real tiene las columnas estándar de Identity (`UserName`, `NormalizedUserName`, `NormalizedEmail`, `EmailConfirmed`, `PasswordHash`, `SecurityStamp`, `ConcurrencyStamp`, `PhoneNumber`, `PhoneNumberConfirmed`, `TwoFactorEnabled`, `LockoutEnd`, `LockoutEnabled`, `AccessFailedCount`) y seis tablas auxiliares en el mismo esquema (`Rol`, `RolClaim`, `UsuarioClaim`, `UsuarioLogin`, `UsuarioRol`, `UsuarioToken`). Los roles se guardan en `Rol`/`UsuarioRol`.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del usuario. | RF-01, RNF-01 |
| Email | string | No | UK | Correo de acceso, único. Al anonimizar al candidato (D-09) se reemplaza por `anonimizado-{candidatoId}@suprimido.local`, y se anula `PasswordHash` y se bloquea la cuenta. | RF-01, RNF-01 |
| Rol | string | No | — | Administrador, Empresa, Reclutador o Candidato (vía `UsuarioRol`). | RF-01, RNF-01 |

### Empresa

Empresa cliente que publica puestos.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la empresa. | RF-02 |
| RazonSocial | string | No | — | Razón social. | RF-02 |
| Cuit | string | No | — | CUIT de la empresa. | RF-02 |
| Activa | boolean | No | — | Indica si la empresa está habilitada. | RF-02 |
| FechaAlta | datetime | No | — | Fecha de alta. | RF-02 |
| UsuarioId | uuid | Sí | FK, UK | Cuenta de acceso de la empresa (rol Empresa). Opcional, única cuando no es nula (D-04, ADR 0005). | RF-01 |

### Reclutador

Persona de una empresa que gestiona postulaciones.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del reclutador. | RF-02 |
| UsuarioId | uuid | No | FK, UK | Usuario asociado (relación 1 a 1). | RF-02 |
| EmpresaId | uuid | No | FK | Empresa a la que pertenece. | RF-02 |
| Nombre | string | No | — | Nombre. | RF-02 |
| Apellido | string | No | — | Apellido. | RF-02 |
| Activo | boolean | No | — | Indica si el reclutador está habilitado. | RF-02 |

### Candidato

Datos de identificación de la persona evaluada. Es la única entidad que los contiene (ADR 0001). Se anonimiza en lugar de borrarse (ADR 0004).

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del candidato. | RF-02 |
| UsuarioId | uuid | No | FK, UK | Usuario asociado (relación 1 a 1). | RF-02 |
| Nombre | string | Sí | — | Nombre. Se vacía al anonimizar. | RNF-01 |
| Apellido | string | Sí | — | Apellido. Se vacía al anonimizar. | RNF-01 |
| TipoDocumento | string | Sí | UK compuesta | Tipo de documento. Forma la UK con NumeroDocumento. Se vacía al anonimizar. | RNF-01 |
| NumeroDocumento | string | Sí | UK compuesta | Número de documento. Forma la UK con TipoDocumento. Se vacía al anonimizar. | RNF-01 |
| Telefono | string | Sí | — | Teléfono de contacto. Se vacía al anonimizar. | RNF-01 |
| Anonimizado | boolean | No | — | Verdadero si la identidad fue suprimida. | RF-15 |
| FechaAnonimizacion | datetime | Sí | — | Momento de la anonimización. | RF-15 |

Restricción: UK compuesta (TipoDocumento, NumeroDocumento).

### Puesto

Puesto de trabajo publicado por una empresa.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador del puesto. | RF-02 |
| EmpresaId | uuid | No | FK | Empresa que lo publica. | RF-02 |
| Titulo | string | No | — | Título del puesto. | RF-02 |
| Descripcion | string | No | — | Descripción del puesto. | RF-02 |
| Activo | boolean | No | — | Indica si recibe postulaciones. | RF-02 |

### PuestoDimension

Perfil requerido del puesto por dimensión. Se vincula por código, sin FK a Dimension, para sobrevivir a nuevas versiones del instrumento (ADR 0002). La coherencia se valida en la capa de servicios.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| PuestoId | uuid | No | PK, FK | Puesto al que pertenece el perfil. | RF-02, RF-06 |
| InstrumentoCodigo | string | No | PK | Código del instrumento (no Id). | RF-02, RF-06 |
| DimensionCodigo | string | No | PK | Código de la dimensión (no Id). | RF-02, RF-06 |
| ValorMin | decimal | No | — | Valor mínimo requerido. | RF-02, RF-06 |
| ValorMax | decimal | No | — | Valor máximo requerido. | RF-02, RF-06 |

Restricción: PK compuesta (PuestoId, InstrumentoCodigo, DimensionCodigo).

### Postulacion

Vínculo entre un candidato y un puesto. De ella cuelgan las evaluaciones.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la postulación. | RF-02 |
| PuestoId | uuid | No | FK, UK compuesta | Puesto al que se postula. | RF-02 |
| CandidatoId | uuid | No | FK, UK compuesta | Candidato que se postula. | RF-02 |
| ReclutadorId | uuid | No | FK | Reclutador responsable. | RF-02 |
| Estado | string | No | — | `Registrada`, `EnEvaluacion`, `Evaluada`, `EnEntrevista` o `Cerrada` (ADR 0005 §6). | RF-02 |
| FechaAlta | datetime | No | — | Fecha de la postulación. | RF-02 |

Restricción: UK compuesta (PuestoId, CandidatoId).

### Reunion

Reunión asociada a una postulación.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| Id | uuid | No | PK | Identificador de la reunión. | RF-12 |
| PostulacionId | uuid | No | FK | Postulación a la que pertenece. | RF-12 |
| FechaHora | datetime | No | — | Fecha y hora programadas. | RF-12 |
| Modalidad | string | No | — | `Presencial` o `Virtual`. | RF-12 |
| Estado | string | No | — | `Programada`, `Reprogramada`, `Realizada` o `Cancelada`. | RF-12 |

### ReunionParticipante

Usuarios que participan de una reunión.

| Campo | Tipo lógico | Nulo | Clave | Descripción | Req. |
|---|---|---|---|---|---|
| ReunionId | uuid | No | PK, FK | Reunión. | RF-12 |
| UsuarioId | uuid | No | PK, FK | Usuario participante. | RF-12 |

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
| Estado | string | No | — | `Pendiente`, `EnRevision`, `Resuelta` o `Rechazada`. | RF-15 |
| FechaSolicitud | datetime | No | — | Fecha de presentación. | RF-15 |
| FechaResolucion | datetime | Sí | — | Fecha de resolución. | RF-15 |
| Observaciones | string | No | — | Observaciones del resolutor. Sin datos personales innecesarios. | RF-15 |
