# Smoke de los flujos centrales contra PostgreSQL

> **Verificación manual con datos FICTICIOS** (correos `@example.com`, nombres «Ficticia Prueba»). No cambia código. Ningún secreto, token ni contraseña figura en este documento: se usan marcadores `<...>`.

- **Fecha:** 12/11/2026 (`date`: `Thu Nov 12 18:26:50 -03 2026`).
- **Commit base:** `362ed80` (rama `dev`, con EVA-01 a EVA-05 mergeados).
- **Versiones:** .NET SDK `10.0.404`; `dotnet-ef` `10.0.12`; PostgreSQL `18.6 (Ubuntu 18.6-0ubuntu0.26.04.1)`; `psql` 18.6; Docker: **no instalado** (`docker: command not found`).
- **Entorno:** WSL2 (`6.6.87.2-microsoft-standard-WSL2`).

## Alcance y desvíos

1. **Se usó PostgreSQL 18.6 local en un clúster descartable** (`initdb` en `/tmp/pgtest`, puerto 5433, solo `127.0.0.1`, sin sudo), **porque Docker no está instalado en este entorno**.
2. **`docker-compose.yml` (postgres:17 y pgAdmin) NO se probó.**
3. El `pg_ctl start` indicado no arrancó: el `postgres` de Ubuntu usa por defecto el directorio de sockets `/var/run/postgresql`, que no se puede escribir sin sudo (`FATAL: could not create lock file "/var/run/postgresql/.s.PGSQL.5433.lock": Permission denied`). Se agregó `-c unix_socket_directories=/tmp/pgtest`. Es un ajuste del entorno, no del sistema.
4. La configuración se pasó solo por variables de entorno. No hubo `.env` ni cambios en archivos del repositorio. Las variables de entorno pisan cualquier user-secret local.
5. IA con el adaptador **Fake** (`IA__Proveedor=Fake`), sin clave de Gemini.

## Cómo reproducirlo

Desde la raíz del repositorio. Reemplazar `<CLAVE_JWT_DESCARTABLE>` por una cadena aleatoria de al menos 32 caracteres que no se use en ningún otro lado.

```bash
# 1. Clúster descartable (sin sudo)
PG=/usr/lib/postgresql/18/bin
$PG/initdb -D /tmp/pgtest -U postgres --auth-local=trust --auth-host=trust
$PG/pg_ctl -D /tmp/pgtest -o "-p 5433 -c listen_addresses=127.0.0.1 -c unix_socket_directories=/tmp/pgtest" -l /tmp/pgtest.log start
$PG/createdb -h 127.0.0.1 -p 5433 -U postgres testrh

# 2. Configuración solo por variables de entorno
export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH
export ConnectionStrings__TestRH='Host=127.0.0.1;Port=5433;Database=testrh;Username=postgres'
export Jwt__Key='<CLAVE_JWT_DESCARTABLE>'
export IA__Proveedor=Fake

# 3. Migraciones
cd backend
dotnet tool restore
dotnet ef database update --project src/TestRH.Infrastructure --startup-project src/TestRH.Api

# 4. API (en otra terminal, con las mismas variables)
dotnet run --project src/TestRH.Api --launch-profile http
curl -s -o /dev/null -w "%{http_code}\n" --retry 60 --retry-connrefused --retry-delay 1 http://localhost:5095/openapi/v1.json

# 5. Base
psql -h 127.0.0.1 -p 5433 -U postgres -d testrh
```

Pedidos del flujo (`BASE=http://localhost:5095`). `<TOKEN_R1>` es el reclutador que asigna, `<TOKEN_R2>` otro reclutador y `<TOKEN_C>` el candidato. Los ids (`{instrumentoId}`, `{bateriaId}`, `{evaluacionId}`, etc.) salen de las respuestas anteriores.

```bash
# a. registro e inicio de sesión (repetir para R1 y R2 con "Reclutador" y para C con "Candidato")
curl -s -X POST $BASE/api/auth/registro -H 'Content-Type: application/json' \
  -d '{"nombre":"Ficticia","apellido":"Prueba","email":"reclutador1-<n>@example.com","password":"<CONTRASEÑA_FICTICIA>","aceptaTerminos":true,"rol":"Reclutador"}'
curl -s -X POST $BASE/api/auth/login -H 'Content-Type: application/json' \
  -d '{"email":"reclutador1-<n>@example.com","password":"<CONTRASEÑA_FICTICIA>"}'      # → token

AUTH='-H "Authorization: Bearer <TOKEN>"'   # en cada pedido, con el token del actor
# b.  GET   /api/instrumentos                                   (R1)
# c.  POST  /api/instrumentos/importar   cuerpo: backend/tests/TestRH.Application.Tests/ValidacionMotor/Instrumentos/FICT-SUMA-01.json (R1)
#     POST  /api/baterias               {"nombre":"Batería Ficticia Smoke","puestoId":null,"instrumentos":[{"instrumentoId":"{instrumentoId}","orden":1}]}
# d.  GET   /api/instrumentos/{instrumentoId}  → armar GuardarInstrumentoRequest con: nombre + " (editado)",
#           enunciado del ítem 1 cambiado y un ítem 9 copia del 8 →  PUT /api/instrumentos/{instrumentoId}; GET de nuevo
# f.  GET   /api/candidatos  (R1, para el candidatoId)  →  POST /api/evaluaciones {"candidatoId":"{candidatoId}","bateriaId":"{bateriaId}"}
# e.  POST  /api/mis-evaluaciones/{evaluacionId}/iniciar  {"aceptaTratamientoDatos":true,"aceptaUsoIA":false}  (C, esperado 400)
#     POST  /api/mis-evaluaciones/{evaluacionId}/iniciar  {"aceptaTratamientoDatos":true,"aceptaUsoIA":true}   (C)
# f.  PUT   /api/mis-evaluaciones/{evaluacionId}/respuestas {"itemId":"…","opcionRespuestaId":"…","latenciaMs":1500…2596} (C, uno por ítem)
#     POST  /api/mis-evaluaciones/{evaluacionId}/enviar   (C)
# g.  GET   /api/evaluaciones   (R1)
# h.  GET   /api/evaluaciones/{evaluacionId}/validez   (R1, C y R2)
# i.  POST  /api/evaluaciones/{evaluacionId}/informe   y GET   (R1 y R2)
# j.  POST  /api/mis-evaluaciones/{evaluacionId}/enviar (C, reenvío)
#     PUT   /api/baterias/{bateriaId} {"nombre":"Batería Ficticia Smoke (editada)","instrumentos":[{"instrumentoId":"{idCPS-FICT}","orden":1},{"instrumentoId":"{instrumentoId}","orden":2}]}
#     GET   /api/mis-evaluaciones/{evaluacionId}   (C)
# k.  PUT   /api/instrumentos/{instrumentoId}  (mismo cuerpo de d con otro nombre; ya está en uso)  →  GET /api/instrumentos/{instrumentoId}
# l.  PATCH /api/baterias/{bateriaId}/estado {"activa":false}  →  POST /api/evaluaciones con esa batería
```

Limpieza:

```bash
# detener la API (Ctrl+C) y después:
/usr/lib/postgresql/18/bin/pg_ctl -D /tmp/pgtest stop
rm -rf /tmp/pgtest /tmp/pgtest.log
ss -ltn | grep 5433 || echo "nada escuchando en 5433"
```

## Migraciones (paso 5)

`dotnet ef database update` sobre la base vacía (salida, sin las líneas `info:` duplicadas):

```
Build started...
Build succeeded.
fail: Microsoft.EntityFrameworkCore.Database.Command[20102]
      Failed executing DbCommand (16ms) [Parameters=[], CommandType='Text', CommandTimeout='30']
      SELECT "MigrationId", "ProductVersion"
      FROM "__EFMigrationsHistory"
      ORDER BY "MigrationId";
Acquiring an exclusive lock for migration application. See https://aka.ms/efcore-docs-migrations-lock for more information if this takes too long.
Applying migration '20261005173209_Inicial'.
Applying migration '20261021200740_PsicometriaInicial'.
Applying migration '20261103111644_InformeIA'.
Applying migration '20261112201859_ResultadoValidez'.
Done.
```

El `fail` inicial es esperable: EF consulta `__EFMigrationsHistory` antes de crearla en una base vacía, lo registra como error y sigue. **Las 4 migraciones aplicaron limpias**, y `__EFMigrationsHistory` tiene las 4.

Tablas y filas después de migrar (`gestion`, `psicometria`, `ia`): 25 tablas.

| Tabla | Filas | | Tabla | Filas |
|---|---|---|---|---|
| gestion.Candidato | 0 | | psicometria.Baremo | 6 |
| gestion.ConsentimientoInformado | 0 | | psicometria.Bateria | 1 |
| gestion.Postulacion | 0 | | psicometria.BateriaInstrumento | 1 |
| gestion.Rol | 4 | | psicometria.ClaveCorreccion | 4 |
| gestion.RolClaim | 0 | | psicometria.Dimension | 2 |
| gestion.Usuario | 0 | | psicometria.Evaluacion | 0 |
| gestion.UsuarioClaim | 0 | | psicometria.EvaluacionInstrumento | 0 |
| gestion.UsuarioLogin | 0 | | psicometria.Instrumento | 1 |
| gestion.UsuarioRol | 0 | | psicometria.Item | 4 |
| gestion.UsuarioToken | 0 | | psicometria.OpcionRespuesta | 16 |
| ia.InformeIA | 0 | | psicometria.Puntaje | 0 |
| | | | psicometria.Respuesta | 0 |
| | | | psicometria.ResultadoValidez | 0 |
| | | | psicometria.UmbralValidez | 0 |

Semilla presente: los roles Administrador, Candidato, Empresa y Reclutador; `CPS-FICT` v1 activo con `SUMA_SIMPLE`; y la batería «Batería Inicial de Competencias (Ficticia)», activa, con `PuestoId` = `Bateria.PuestoGeneralId`. No hay ningún usuario sembrado.

## Flujo (pasos 6 y 7)

API levantada con `--launch-profile http`: `GET /openapi/v1.json` → **200**, con 23 rutas `/api/`. Tiempos de `curl` (`time_total`) como indicio de RNF-03, no como medición formal.

| Paso | Pedido (actor) | Esperado | Obtenido | Veredicto |
|---|---|---|---|---|
| a | `POST /api/auth/registro` (R1, R2, C) | 201 | 201, 201, 201 (1,54 s el primero, en frío; luego < 0,16 s) | OK |
| a | `POST /api/auth/login` (R1, R2, C) | 200 con token | 200, 200, 200; tokens obtenidos y no registrados | OK |
| b | `GET /api/instrumentos` (R1) | 200 con la semilla | 200: `CPS-FICT` v1 activo | OK |
| c | `POST /api/instrumentos/importar` FICT-SUMA-01 (R1) | 201 | 201: v1 con 3 dimensiones, 8 ítems, 40 opciones, 9 claves y 9 tramos | OK |
| c | `POST /api/baterias` (R1) | 201 | 201: activa, `PuestoGeneralId`, FICT-SUMA-01 v1 en orden 1 | OK |
| d | `PUT /api/instrumentos/{id}` sin uso (R1) | 200, edición en el lugar | 200 en 0,16 s | OK |
| d | `GET /api/instrumentos/{id}` (R1) | Estructura completa | 200: mismo id, v1, nombre «… (editado)», 3 dimensiones, **9 ítems, 45 opciones, 10 claves, 9 tramos**, ítem 1 con el texto nuevo | OK |
| f | `POST /api/evaluaciones` con la batería (R1) | 201 | 201: `Asignada`, 9 ítems | OK |
| f | `GET /api/mis-evaluaciones` (C) | La ve | 200: 1 evaluación `Asignada` | OK |
| e | `POST …/iniciar` con `aceptaUsoIA=false` (C) | 400 | 400 | OK |
| e | `POST …/iniciar` con ambos consentimientos (C) | 200 | 200: `EnCurso`, consentimiento aceptado, 9 ítems | OK |
| f | `PUT …/respuestas` × 9 (C), latencias de 1500 a 2596 ms | 200 | 9 de 9 con 200 (≈ 0,02 s cada uno) | OK |
| f | `POST …/enviar` (C) | 200, `Corregida` | 200: `Corregida`, 9 de 9 respondidos | OK |
| g | `GET /api/evaluaciones` (R1) | `Corregida` con puntajes | 200: total 20; ADA 8 (p50, «Medio»), COM 6 (p15, «Bajo»), ORG 6 (p15, «Bajo») | OK |
| h | `GET …/validez` (R1, asignador) | 200 | 200: 4 resultados (`CONSISTENCIA_INTERNA`, `DESEABILIDAD_SOCIAL`, `LATENCIA`, `PATRON_MECANICO`), ninguno marcado, `tieneMarcasValidez=false` | OK |
| h | `GET …/validez` (C) | 403 o 404 | 403 | OK |
| h | `GET …/validez` (R2) | 404 | 404 | OK |
| i | `POST …/informe` (R1) | 200 (Fake) | 200 en 0,07 s: `Generado`, `modeloVersion=fake-determinista-1`, resumen y guía de entrevista | OK |
| i | `GET …/informe` (R1) | 200 | 200 | OK |
| i | `POST` y `GET …/informe` (R2) | 404 | 404 y 404 | OK |
| j | `POST …/enviar` de nuevo (C) | 200, idempotente | 200: `Corregida` (en la base, sin duplicados; ver paso 8) | OK |
| j | `PUT /api/baterias/{id}` en uso (R1) | 200 | 200: «… (editada)», CPS-FICT v1 en orden 1 y FICT-SUMA-01 v1 en orden 2 | OK |
| j | `GET /api/mis-evaluaciones/{id}` (C) | Conserva su versión | 200: 9 ítems, todos de FICT-SUMA-01 v1 | OK |
| k | `PUT /api/instrumentos/{id}` ya usado (R1) | 200 con versión nueva | 200: id nuevo, FICT-SUMA-01 **v2**, 9 ítems | OK |
| k | `GET /api/instrumentos/{id v1}` (R1) | v1 sin cambios | 200: v1, nombre «… (editado)», 9 ítems, `usadoEnEvaluaciones=true` | OK |
| l | `PATCH /api/baterias/{id}/estado` `activa=false` (R1) | 200 | 200: `activa=false` | OK |
| l | `POST /api/evaluaciones` con la batería inactiva (R1) | 400 | 400: «La batería seleccionada no existe o está inactiva.» | OK |
| extra | `GET /api/evaluaciones` (C) | 403 | 403 | OK |
| extra | `POST /api/instrumentos/importar` (C) | 403 | 403 | OK |

El consentimiento (paso e) no tiene endpoint propio: se registra al iniciar la evaluación (`IniciarAsync`). Por eso e se ejecutó después de asignar, como parte de f.

Todos los pedidos tardaron menos de 2 s; el más lento fue el primer registro (1,54 s, API en frío) y el resto, menos de 0,25 s.

## Base después del flujo (paso 8)

| Verificación | Resultado | Veredicto |
|---|---|---|
| Estado de la evaluación | `Corregida`, con `FechaEnvio` y `FechaCorreccion` | OK |
| Puntajes por nivel (tras el reenvío) | `Item` 9, `Dimension` 3, `Total` 1: 13, sin duplicados | OK |
| Puntaje de ítem = valor de la opción elegida | 0 discrepancias | OK |
| Bruto por dimensión contra un cálculo SQL independiente (Σ vᵢ, con inversión máx + mín − elegido; 4 claves invertidas) | ADA 8 = 8, COM 6 = 6, ORG 6 = 6. Total 20 = suma de dimensiones | OK |
| Respuestas | 9, latencias de 1500 a 2596 ms | OK |
| `ResultadoValidez` (tras el reenvío) | 4 filas, una por detector, ninguna marcada | OK |
| `ia.InformeIA` | 1 fila, `fake-determinista-1` | OK |
| FICT-SUMA-01 | v1 y v2, ambas con 9 ítems | OK |
| Copia de la evaluación (`EvaluacionInstrumento`) | FICT-SUMA-01 v1, orden 1 (no cambió al editar la batería ni al crear la v2) | OK |
| Baterías | «Batería Ficticia Smoke (editada)» inactiva; la batería sembrada sigue activa | OK |

Columnas de las 14 tablas de `psicometria`:

| Tabla | Columnas |
|---|---|
| Baremo | Id, DimensionId, PuntajeDesde, PuntajeHasta, Percentil, Descriptor |
| Bateria | Id, PuestoId, Nombre, Activa |
| BateriaInstrumento | BateriaId, InstrumentoId, Orden |
| ClaveCorreccion | Id, ItemId, DimensionId, Peso, Invertido |
| Dimension | Id, InstrumentoId, Codigo, Nombre |
| Evaluacion | Id, PostulacionId, BateriaId, Estado, FechaAsignacion, FechaInicio, FechaEnvio, FechaCorreccion |
| EvaluacionInstrumento | EvaluacionId, InstrumentoId, Orden |
| Instrumento | Id, Codigo, Nombre, Version, TipoCorreccion, Activo |
| Item | Id, InstrumentoId, Orden, Enunciado, EsDeseabilidadSocial |
| OpcionRespuesta | Id, ItemId, Orden, Texto, Valor |
| Puntaje | Id, EvaluacionId, InstrumentoId, Nivel, ItemId, DimensionId, ValorBruto, Percentil, FechaCalculo |
| Respuesta | Id, EvaluacionId, ItemId, OpcionRespuestaId, LatenciaMs, FechaHora, FechaModificacion |
| ResultadoValidez | Id, EvaluacionId, Detector, Valor, Umbral, Marcado, Detalle |
| UmbralValidez | Id, InstrumentoId, Tipo, Valor |

Ninguna columna de `psicometria` contiene apellido, documento, email ni teléfono. La búsqueda por patrón encuentra `Nombre` en `Bateria`, `Dimension` e `Instrumento`, pero es el nombre del catálogo (batería, dimensión o instrumento), no un dato de una persona. **Separación de identidad (ADR 0001) confirmada en el esquema real.**

## Fallos encontrados

**Ninguno en el sistema.** Todos los pasos dieron el resultado esperado. En particular:

- La edición en el lugar de un instrumento sin uso (EVA-01), que borra e inserta la estructura con índices únicos (`Item(InstrumentoId, Orden)`, `Dimension(InstrumentoId, Codigo)`, `OpcionRespuesta(ItemId, Orden)`) en una sola persistencia, **funciona contra PostgreSQL**. Era el riesgo anotado para INT-01.
- La FK `ResultadoValidez → Evaluacion` y la columna `Detalle` de hasta 500 caracteres aceptaron los datos reales.

Observaciones, ninguna bloqueante:

| # | Observación | Causa probable | Archivo |
|---|---|---|---|
| 1 | El `pg_ctl start` indicado no arranca sin sudo | El `postgres` de Ubuntu usa `/var/run/postgresql` para los sockets | Entorno; se resolvió con `-c unix_socket_directories=/tmp/pgtest` |
| 2 | `fail:` de EF al iniciar `database update` | Consulta a `__EFMigrationsHistory` antes de crearla | Comportamiento de EF Core; no afecta |
| 3 | `warn: Failed to determine the https port for redirect.` | `UseHttpsRedirection` con el perfil `http` | `backend/src/TestRH.Api/Program.cs` |
| 4 | El orden de los resultados en `GET …/validez` sigue el texto del `Detalle`, no el código del detector (salió `LATENCIA`, `DESEABILIDAD_SOCIAL`, `CONSISTENCIA_INTERNA`, `PATRON_MECANICO`). Con otra intercalación de la base puede cambiar | `OrderBy(r => r.Detalle).ThenBy(r => r.Detector)` | `backend/src/TestRH.Infrastructure/Persistence/ResultadoValidezRepositorio.cs` (`ListarPorEvaluacionAsync`) |
| 5 | Al terminar, un `curl` a `localhost:5095` sin timeout quedó colgado aunque no había nada escuchando; con `127.0.0.1` y `-m 5` terminó por timeout | Red de WSL2 con `localhost` | Entorno; usar `-m` en los `curl` de comprobación |

## Riesgos no cubiertos

- **Diferencia de versión:** se probó PostgreSQL **18.6**; `docker-compose.yml` usa **postgres:17**. No se verificó con 17.
- **`docker-compose.yml` sin probar:** ni el servicio `db` ni pgAdmin, ni el `.env` que piden. La demo, si usa el compose, depende de eso.
- **Frontend:** no se probó; se prueba a mano.
- **Gemini real:** solo el adaptador Fake. El tiempo del informe (0,07 s) no dice nada de RNF-03 con un proveedor real (< 30 s).
- **Rollback real:** solo se recorrieron caminos felices. Que una falla a mitad del envío definitivo o de una edición deshaga todo en PostgreSQL (transacción real) no se forzó acá; los tests lo prueban sobre InMemory, que ignora transacciones.
- **Validez marcada:** FICT-SUMA-01 no tiene umbrales ni ítems de deseabilidad, así que ningún detector marcó. La persistencia de un resultado marcado y `TieneMarcasValidez = true` contra PostgreSQL no quedaron ejercitados (sí en los tests sobre InMemory).
- **Administrador:** no existe ningún usuario Administrador ni forma de crearlo (ADR 0006, «Hallazgos de EVA-01»), así que no se probó ese rol.
- **Concurrencia y volumen:** un solo usuario por rol y pocos datos. Los tiempos son indicativos, no una medición de RNF-03.
- **Clúster con autenticación `trust`:** sin contraseña de base. No se probó una cadena de conexión con usuario y clave reales.

## Requerimientos relacionados

RF-03, RF-04, RF-05, RF-07, RF-09, RNF-03 (indicio, no medición), RNF-07, RNF-08, RNF-10.
