# Requerimientos de TEST RH

## Cómo usar este archivo

Esta es la fuente de requerimientos dentro del repositorio. IDs vigentes: RF-01 a RF-15 y RNF-01 a RNF-10.

1. Una casilla se tilda solo cuando la VERIFICACIÓN de la tarea pasó (build y tests en verde), y en el mismo commit del cambio.
2. Nunca se tilda por suposición.
3. No se renumeran ni se agregan IDs sin avisar.
4. Si un requerimiento choca con una tarea, frenar y avisar.
5. Principio rector: ninguna salida del sistema emite un veredicto "apto / no apto". El sistema evidencia y explica; decide el reclutador.
6. Los datos de ejemplo son siempre ficticios y están marcados como tales.

## Requerimientos funcionales

### RF-01 — Usuarios, roles y control de acceso
Dueño: Jáuregui · Tareas: T2.1 · Patrón: Specification · BD: Usuario, Reclutador, Candidato
> Registro, autenticación y gestión de usuarios con roles (administrador, empresa, reclutador, candidato); cada usuario accede solo a los datos de su perfil y su organización.

- [x] Diseño BD
- [x] Implementación
- [x] Tests

### RF-02 — ABMC de empresas, reclutadores, candidatos y puestos
Dueño: Jáuregui · Tareas: T2.2, T2.3, T2.4 · Patrón: State · BD: Empresa, Reclutador, Candidato, Puesto, PuestoDimension, Postulacion
> Altas, consultas, modificaciones y bajas; perfil requerido por puesto en dimensiones con rangos; postulaciones con estado de avance.

- [x] Diseño BD
- [x] Implementación
- [x] Tests

### RF-03 — Instrumentos psicológicos y baterías
Dueño: Barrabino · Tareas: T3.1 · Patrón: Factory Method · BD: Instrumento, Dimension, Item, OpcionRespuesta, ClaveCorreccion, Baremo, UmbralValidez, Bateria, BateriaInstrumento
> El profesional gestiona instrumentos (ítems, opciones, claves, baremos, indicadores de validez) y los agrupa en baterías ordenadas asociadas a puestos.

- [x] Diseño BD
- [ ] Implementación
- [ ] Tests

### RF-04 — Asignación y rendición de evaluaciones
Dueño: Barrabino · Tareas: T3.4, T2.4 · Patrón: State, Unit of Work · BD: Evaluacion, EvaluacionInstrumento, Respuesta
> El reclutador asigna una batería a un candidato; el candidato responde desde su dispositivo, retoma sesiones y modifica respuestas hasta el envío definitivo; el reclutador ve el estado de avance de su empresa.

- [x] Diseño BD
- [x] Implementación
- [x] Tests

### RF-05 — Corrección automática determinística
Dueño: Barrabino · Tareas: T3.2, T3.3 · Patrón: Strategy, Factory Method, Template Method, Unit of Work · BD: Puntaje, Instrumento.TipoCorreccion
> Puntajes por ítem, dimensión y escala total con las claves del profesional, sin servicios externos y operativa aunque la IA no esté disponible.

- [x] Diseño BD
- [x] Implementación
- [x] Tests

### RF-06 — Contraste de perfil vs. puesto
Dueño: Barrabino · Tareas: T3.6 · Patrón: — · BD: PuestoDimension, Puntaje (el contraste se calcula, no se guarda)
> Coincidencias, brechas y aspectos a profundizar en entrevista, en forma gráfica.

- [x] Diseño BD
- [x] Implementación
- [ ] Tests

### RF-07 — Escalas de validez y detección de sesgo
Dueño: Barrabino · Tareas: T3.5 · Patrón: Chain of Responsibility · BD: ResultadoValidez, UmbralValidez, Respuesta.LatenciaMs, Item.EsDeseabilidadSocial
> Deseabilidad social, consistencia interna, latencia por ítem y patrones mecánicos; marca el protocolo para revisión al superar los umbrales del profesional.

- [x] Diseño BD
- [x] Implementación
- [x] Tests

### RF-08 — Anonimización previa al envío a la IA
Dueño: Oporto · Tareas: T4.1 · Patrón: Decorator · BD: no aplica (código)
> Solo puntajes, percentiles y descriptores; nunca nombre, documento, correo ni datos identificatorios.

- [x] Implementación
- [x] Tests

### RF-09 — Informe de perfil en lenguaje natural
Dueño: Oporto · Tareas: T4.2, T4.3 · Patrón: Facade · BD: InformeIA
> Sobre puntajes ya calculados: describe dimensiones, contrasta con el puesto y arma una guía de entrevista.

- [x] Diseño BD
- [ ] Implementación
- [ ] Tests

### RF-10 — Proveedor de IA sustituible y sin veredicto
Dueño: Oporto · Tareas: T4.2, T4.5 · Patrón: Adapter, Facade · BD: SolicitudIA
> Proveedor sustituible sin tocar la lógica de negocio; ninguna salida expresa veredicto de aptitud ni recomendación de contratación; registro de cada solicitud (fecha, resultado, versión del modelo).

- [x] Diseño BD
- [x] Implementación
- [x] Tests

### RF-11 — Reporte devolutivo al candidato
Dueño: Oporto · Tareas: T4.4 · Patrón: — · BD: ReporteDevolutivo
> Autoconocimiento (fortalezas, estilo de trabajo, roles afines) sin revelar el resultado del proceso ni la comparación con el puesto; el candidato lo consulta y descarga.

- [x] Diseño BD
- [x] Implementación
- [x] Tests

### RF-12 — Reuniones y notificaciones
Dueño: Jáuregui · Tareas: T2.5 · Patrón: Observer · BD: Reunion, ReunionParticipante
> Fecha, hora, modalidad y participantes; notificación automática ante creación, modificación o cancelación.

- [x] Diseño BD
- [x] Implementación
- [x] Tests

### RF-13 — Bitácora de auditoría
Dueño: Jáuregui · Tareas: T2.7 · Patrón: Unit of Work, Repository · BD: BitacoraAuditoria
> Registro de creación, modificación y consulta de datos sensibles: usuario, marca de tiempo y acción.

- [x] Diseño BD
- [x] Implementación
- [x] Tests

### RF-14 — Tablero del reclutador
Dueño: Jáuregui · Tareas: T2.6 · Patrón: Specification · BD: no aplica (consulta; índices a definir)
> Estado consolidado de los procesos de su empresa con filtros por puesto, candidato y etapa.

- [x] Implementación
- [x] Tests

### RF-15 — Derechos sobre datos personales (Ley 25.326)
Dueño: Barrabino · Tareas: T3.7 · Patrón: — · BD: SolicitudDerechos, Candidato.Anonimizado
> Solicitudes de acceso, rectificación y supresión de datos personales del candidato.

- [x] Diseño BD
- [x] Implementación
- [x] Tests

## Requerimientos no funcionales

### RNF-01 — Seguridad y separación de datos
Dueño: Equipo · Tareas: T2.1, T3.7, T5.2
> Contraseñas con hash y sal; identidad separada de lo psicométrico; autorización validada en el servidor en cada solicitud.

- [x] Separación identidad/psicometría en el diseño de BD (ADR 0001)
- [x] Contraseñas con hash y sal (Identity)
- [ ] Separación verificada en código y tests
- [x] Autorización validada en servidor en cada solicitud

### RNF-02 — Marco legal (Leyes 25.326 y 23.592)
Dueño: Equipo · Tareas: T3.7, T4.1, T6.4
> Consentimiento informado explícito, finalidad determinada, retención limitada, política de supresión; aviso previo y explícito del uso de IA.

- [x] Entidad ConsentimientoInformado en el diseño de BD
- [x] Consentimiento explícito registrado antes de evaluar
- [x] Aviso explícito de uso de IA previo a la evaluación
- [ ] Política de retención y supresión definida (ADR 0004 pendiente de validación legal)
- [ ] Previsiones de la Ley 23.592 contempladas

### RNF-03 — Rendimiento
Dueño: Equipo · Tareas: T4.6, T5.1
> Consultas y navegación habituales en menos de 2 s; informe con IA en menos de 30 s.

- [x] Consultas habituales < 2 s medido (EF Core InMemory; ver docs/presentacion/presentacion-final.md)
- [ ] Informe IA < 30 s medido

### RNF-04 — Disponibilidad ante caída de la IA
Dueño: Equipo · Tareas: T4.6
> Rendición y corrección operativas aunque el proveedor de IA no esté disponible.

- [x] Modo degradado probado con el proveedor caído

### RNF-05 — Interfaz responsive
Dueño: Equipo · Tareas: T5.3
> Uso en escritorio, tableta y móvil sin pérdida de funcionalidad.

- [ ] Verificado en escritorio, tableta y móvil

### RNF-06 — Arquitectura y patrones
Dueño: Equipo · Tareas: T1.7
> Arquitectura en capas y los patrones comprometidos.

- [x] Capas (presentación, aplicación, dominio, datos)
- [x] Repository
- [x] Unit of Work
- [x] Strategy
- [x] Factory Method
- [x] Template Method
- [x] Decorator (anonimización)
- [x] Adapter
- [x] Facade
- [x] State
- [x] Chain of Responsibility
- [x] Specification
- [x] Observer
- [x] DTO con capa de mapeo
- [x] Inyección de dependencias

### RNF-07 — Calidad y trazabilidad
Dueño: Equipo · Tareas: T1.5, T1.6, T2.8, T3.3
> Cobertura >= 70 % en la capa de servicios; 20 casos manuales sin discrepancias; API documentada con OpenAPI; control de versiones con repositorio remoto.

- [x] Cobertura >= 70 % en servicios
- [x] 20 casos manuales sin discrepancias
- [x] OpenAPI accesible desde el entorno
- [x] Repositorio remoto en GitHub con ramas main y dev

### RNF-08 — Stack tecnológico
Dueño: Equipo · Tareas: T1.6
> ASP.NET Core Web API (C#), React con TypeScript, PostgreSQL con EF Core, ASP.NET Core Identity, LLM por API sin modelos locales.

- [x] Backend ASP.NET Core Web API
- [x] Frontend React con TypeScript
- [x] PostgreSQL con EF Core
- [x] ASP.NET Core Identity
- [x] LLM consumido por API, sin ejecución local

### RNF-09 — Extensibilidad
Dueño: Equipo · Tareas: T3.1, T4.2
> Nuevas empresas, puestos e instrumentos sin tocar código; proveedor de IA reemplazable por configuración.

- [x] TipoCorreccion en el diseño de BD (ADR 0003)
- [ ] Alta de empresa, puesto e instrumento sin modificar código, verificada
- [x] Cambio de proveedor de IA por configuración, verificado

### RNF-10 — Despliegue y configuración
Dueño: Equipo · Tareas: T1.6
> Cadena de conexión, credenciales de IA y límites operativos por configuración, sin modificar código.

- [x] Configuración por user-secrets y variables de entorno
