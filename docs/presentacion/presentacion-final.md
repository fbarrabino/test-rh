# Presentación final y demostración en vivo (`DOC-10`)

Material para la defensa oral e individual de la 3.ª instancia. Participan los tres integrantes y cada uno explica su módulo. **TEST RH** se presenta como una **iniciativa propia del equipo (UTN FRRe)** concebida como plataforma SaaS multi-empresa para selección de personal; todos los usuarios, empresas de muestra e instrumentos de la demo son **datos de prueba sintéticos**. El video en inglés queda fuera de esta tarea (ver [guion-video-en-es.md](./guion-video-en-es.md)).

## 1. Esquema de la presentación y reparto de tiempos (20 min + preguntas)

| # | Bloque | Contenido | Min | Expone |
|---|---|---|---:|---|
| 1 | Problema | Corrección manual en planillas, sin trazabilidad, sesgos inadvertidos, candidato sin devolución | 1:30 | Facundo |
| 2 | Solución en 4 módulos | M1 Gestión · M2 Evaluación · M3 IA con anonimización · M4 Reporte devolutivo y derechos ARCO | 1:30 | Facundo |
| 3 | Principio rector | «El sistema evidencia y explica; decide el reclutador». Sin veredicto «apto/no apto» (guardarraíl) | 1:00 | Lautaro |
| 4 | Arquitectura y patrones | 4 capas, 4 esquemas PostgreSQL, 14 patrones ([catálogo](../arquitectura/arquitectura-y-patrones.md)) | 2:30 | Franco |
| 5 | **Demo en vivo** | Ver sección 3 | 7:00 | los tres |
| 6 | Resultados medidos | Cobertura, 20 casos, informe IA, consultas (sección 2) | 2:00 | Franco |
| 7 | Validación y límites | Validación técnica integral (20 casos manuales, E2E multi-rol) y límites declarados | 1:30 | Facundo |
| 8 | Repositorio y seguimiento | Commits, PR, Issues, tablero de tareas (sección 6) | 1:00 | Lautaro |
| 9 | Cierre | Qué queda pendiente | 0:30 | Lautaro |
| | **Total** | | **18:30** | margen de 1:30 |

Tiempo por integrante: Facundo ≈ 5:00 + demo M1 · Franco ≈ 4:30 + demo M2 · Lautaro ≈ 3:30 + demo M3/M4.

## 2. Resultados medidos (con su fuente)

| Medida | Resultado | Fuente |
|---|---|---|
| Cobertura de servicios (meta ≥ 70 %) | Domain 83,8 % · Application 85,2 % · Infrastructure (repos de gestión) 92,2 % líneas | [cobertura-gestion.md](../calidad/cobertura-gestion.md); IA en [rendimiento-ia.md](../calidad/rendimiento-ia.md) |
| 20 casos manuales del motor | 0 / 20 discrepancias | [motor.md](../validacion/motor.md) |
| Informe con IA (meta < 30 s) | 20/20 corridas; prom. 210 ms, p95 287 ms, máx. 375 ms con Fake y latencia simulada 50–300 ms | [rendimiento-ia.md](../calidad/rendimiento-ia.md) |
| Consultas habituales (meta < 2 s) | 7 listados × 20 corridas; **máx. 49,5 ms**, p95 ≤ 26,7 ms | `RendimientoConsultasTests` (abajo) |
| Suite automatizada | 276 Application + 194 API (1 omitida: Gemini real) en verde, 0 errores de build; frontend 143 pruebas en 13 archivos (`oxlint` 0 advertencias) |

Tiempo de consultas (EF Core InMemory, máquina de desarrollo, 20 corridas tras un calentamiento descartado), reproducible con
`dotnet test tests/TestRH.Api.Tests --filter "FullyQualifiedName~RendimientoConsultasTests" --logger "console;verbosity=detailed"`:

| Endpoint | Mín (ms) | Prom (ms) | p95 (ms) | Máx (ms) |
|---|---:|---:|---:|---:|
| `/api/empresas` | 0,7 | 0,8 | 0,9 | 1,4 |
| `/api/puestos` | 0,9 | 6,2 | 26,7 | 49,5 |
| `/api/postulaciones` | 1,1 | 1,7 | 2,4 | 6,6 |
| `/api/tablero` | 1,6 | 2,5 | 7,2 | 8,0 |
| `/api/instrumentos` | 1,2 | 1,5 | 2,0 | 2,1 |
| `/api/baterias` | 1,1 | 1,8 | 2,6 | 2,7 |
| `/api/evaluaciones` | 0,6 | 1,3 | 1,2 | 12,3 |

**Limitación a decir en voz alta:** son tiempos del servidor con base en memoria y pocos datos; no incluyen red ni PostgreSQL con volumen real. Con PostgreSQL real el smoke ([smoke-postgres.md](../validacion/smoke-postgres.md)) mostró respuestas del orden de 0,02 s por pedido.

## 3. Guion de la demo en vivo (7 min, datos de la semilla)

**Preparación (antes de entrar, 10 min antes):**
1. PostgreSQL arriba. `dotnet user-secrets` de `TestRH.Api` con `ConnectionStrings:TestRH`, `Jwt:Key`, `Demo:Sembrar=true`, `Demo:Password=<la del equipo, no se muestra>` y `IA:Proveedor=Gemini` (o `Fake`).
2. `cd backend && dotnet run --project src/TestRH.Api --launch-profile http` y, en otra terminal, `cd frontend && npm run dev` (http://localhost:5173).
3. Cuentas de demostración (datos de prueba sintéticos, ver [cuentas-demo.md](../cuentas-demo.md)): `admindemo@gmail.com` (Administrador), `reclutadordemo@gmail.com` (Reclutador Dueño de empresa de prueba), `empresademo@gmail.com` (Dirección de empresa) e `independientedemo@gmail.com` (Reclutador independiente). Instrumentos de muestra sembrados: `CPS-FICT` y plantillas predeterminadas.
4. Abrir de antemano: pestaña de la app, Swagger/OpenAPI y la bitácora de auditoría.

| Min | Quién | Paso | Qué mostrar / decir |
|---|---|---|---|
| 0:00 | Facundo | Login como **Empresa** | Aislamiento por empresa y rol (claims JWT). Puestos con perfil requerido en percentiles |
| 1:00 | Facundo | Login como **Reclutador** → postulación → tablero | Filtros (Specification). Agendar una reunión (Observer: aviso + bitácora) |
| 2:00 | Franco | Cuestionarios/batería del Reclutador → asignar a la postulación | Instrumentos versionados; código de acceso |
| 3:00 | Franco | Rendir como candidato: consentimiento + aviso de uso de IA → responder → enviar | Sin consentimiento no se evalúa. Corrección determinística, sin IA |
| 4:00 | Franco | Perfil: gráfico de contraste contra el rango del puesto + marcas de validez | Detectores (Chain of Responsibility); explica, no decide |
| 5:00 | Lautaro | **Generar informe con IA** | Cronometrar (< 30 s). Texto sin veredicto. Metadatos en la solicitud de IA, nunca el contenido |
| 6:00 | Lautaro | Reporte devolutivo al candidato y solicitud de supresión (ARCO) | Anonimización, no borrado (ADR 0004). Verificar bitácora sin datos personales |
| 6:45 | Lautaro | Cierre de la demo | Volver a las diapositivas |

### Plan B (si falla la red, el proveedor de IA o el entorno)
- **Falla solo la IA** (429/503/timeout, sin internet): no se pierde la demo. El sistema entra en modo degradado (RNF-04): la rendición y la corrección siguen, el informe queda `NoDisponible`. Mostrarlo **como característica** (probado en `ModoDegradadoIATests`) y, si hace falta el texto, reiniciar la API con `IA:Proveedor=Fake` (`dotnet user-secrets set "IA:Proveedor" "Fake" --project src/TestRH.Api`); el adaptador Fake devuelve un informe ficticio sin red.
- **Falla la app completa** (BD, puerto, Wi-Fi): pasar al **video de respaldo** grabado la víspera con la misma secuencia y el Fake (archivo local, no en línea), y capturas en [manual-reclutador.md](../manuales/manual-reclutador.md).
- **Antes de la defensa grabar el video de respaldo** (OBS o grabador de pantalla, ≈ 4 min, sin mostrar la contraseña ni secretos).
- Prueba de humo previa: `dotnet test` y `npm test` en verde, un login y un informe con el Fake.

## 4. Preguntas probables y respuestas

**¿Por qué el sistema no da un veredicto «apto / no apto»?**
Es el principio rector: decide el reclutador y el sistema evidencia y explica. Se garantiza en tres niveles: el prompt lo prohíbe; un **guardarraíl** revisa toda respuesta contra una lista de lenguaje prohibido (veredicto, recomendar contratar o descartar, diagnóstico clínico); si hay coincidencia regenera una vez y, si persiste, no guarda ni muestra el texto (`RechazadaGuardarrail` → `NoDisponible`). Pruebas: `GuardarrailContenidoIATests`, `InformesIAEndpointsTests`. Además es una decisión ética y de la Ley 25.326 (art. 20, decisiones automatizadas).

**¿Cómo se garantiza la anonimización?**
Todo envío al proveedor pasa por el Decorator `ClienteIAAnonimizador`; el registro de DI expone `IClienteIA` solo a través del decorador (`AgregarClienteIA<T>()`) y un test de arquitectura por reflexión (`ArquitecturaIATests`) falla si alguna clase fuera de `Infrastructure.IA` depende de un adaptador concreto. El payload se arma solo con datos psicométricos (identidad y psicometría viven en esquemas separados, ADR 0001) y un escáner bloquea nombre, documento, correo y teléfono (`BloqueadaAnonimizacion`). `SolicitudIA` guarda metadatos, nunca el contenido enviado.

**¿Cómo se cumple la Ley 25.326?**
Consentimiento informado explícito y aviso previo del uso de IA antes de evaluar (RNF-02); finalidad determinada; separación de datos de identificación y psicométricos (RNF-01); derechos de acceso, rectificación y supresión (RF-15, flujo ARCO) resueltos por **anonimización** en vez de borrado para conservar integridad y estadísticas sin datos personales (ADR 0004); bitácora de auditoría sin PII. **Qué decir con honestidad:** la política de retención y la validación legal del ADR 0004 siguen pendientes, y la Ley 23.592 (no discriminación) está contemplada por los detectores y el contraste de sesgo, no certificada (RNF-02 sin tildar).

**¿Dónde está cada patrón?** Ver tabla.

| Patrón | Dónde (backend/src) |
|---|---|
| Repository / Unit of Work | `Application/Persistencia` (`IUnidadDeTrabajo`), `Infrastructure/Persistence` |
| Strategy / Factory Method / Template Method | `Domain/Psicometria/MotorCorreccion.cs` (`ICorrectorStrategy`, `CorrectorFactory`, `CorrectorInstrumentoBase`) |
| Decorator | `Application/IA/ClienteIAAnonimizador.cs` |
| Adapter | `Infrastructure/IA` (`ClienteIAGemini`, `ClienteIAFake`) |
| Facade | `Application/IA/ServicioAnalisisIA.cs` |
| State | `Domain/Psicometria/Evaluacion.cs`, `Domain/Gestion` (Postulación) |
| Chain of Responsibility | `Domain/Psicometria/DetectoresValidez.cs`, `Application/Psicometria/ServicioValidez.cs` |
| Specification | `Domain/Especificaciones/Specification.cs`, `Application/Gestion/TableroService.cs` |
| Observer | `Application/Gestion/ReunionesService.cs` (`PublicadorEventosReunion`) |
| DTO / DI | `*Dtos.cs`, `Infrastructure/DependencyInjection.cs` |

**¿Y si cae la IA?** La corrección es determinística y no depende de ella (RNF-04, probado). **¿Se puede cambiar de proveedor?** Sí, por configuración (`IA:Proveedor`), gracias al Adapter (RNF-09). **¿De dónde salen los instrumentos y datos de prueba?** Es un proyecto de **iniciativa propia del equipo**: no se construyó para una empresa particular, sino como producto SaaS multi-empresa validado con instrumentos de muestra basados en literatura abierta y 20 casos manuales ([motor.md](../validacion/motor.md), [acta técnica](../validacion/acta-cierre-escenario-ficticio.md)).

## 5. Qué debe saber explicar cada integrante

| Integrante | Su módulo (en profundidad) | Del resto (nivel general) |
|---|---|---|
| Facundo Jáuregui | M1 Gestión: empresas, puestos, postulaciones, tablero, reuniones, auditoría, multi-empresa | Cómo se corrige y cómo se anonimiza |
| Franco Barrabino | M2 Evaluación: instrumentos versionados, motor determinístico, detectores, contraste | Gestión por empresa y flujo de IA |
| Lautaro Oporto | M3/M4 IA: Decorator, Adapter, guardarraíl, modo degradado, reporte devolutivo, ARCO | Corrección y tablero |

## 6. Repositorio, historial y seguimiento (mostrar en pantalla)

- Repositorio en GitHub: ramas `main` y `dev`, ramas `<tipo>/<tarea>` y PR a `dev` con merge commit (`git log --oneline --graph -20`).
- Commits convencionales en castellano por entregable; trazabilidad por IDs de tarea en el mensaje (ej. `GES-09`, `DOC-07`).
- **Issues:** hallazgos de seguridad `FIX-SEG-01*` con severidad (`gh issue list`).
- **Seguimiento de tareas:** el tablero acordado en D-12 (Notion o Trello). Abrirlo en una pestaña antes de empezar; no hay enlace en el repositorio.
- Documentación: [requerimientos.md](../requerimientos.md), [ADR](../adr/), [arquitectura](../arquitectura/arquitectura-y-patrones.md), [informe de seguridad](../seguridad/informe.md).

## 7. Ensayo con cronómetro

Registrar un ensayo completo en voz alta con los tres, cronómetro en mano y la demo real (no leída).

| Ensayo | Fecha | Duración total | Facundo | Franco | Lautaro | Demo (meta 7:00) | Ajustes |
|---|---|---|---|---|---|---|---|
| 1 | _pendiente_ | | | | | | |

Metas: total ≤ 20:00, ningún bloque pasa más de 30 s de su asignación, y una vuelta de la demo con el Fake.

## 8. Pendientes que no puede cerrar el código

- Hacer y registrar el ensayo (sección 7) y grabar el video de respaldo del plan B.
- Abrir el tablero de seguimiento (D-12) y confirmar el enlace.
