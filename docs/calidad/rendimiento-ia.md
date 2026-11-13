# Rendimiento y modo degradado del módulo de IA (IA-06)

## Objetivo
Probar con números que:

- el informe de perfil con IA se genera en **menos de 30 s** (RNF-03);
- si el proveedor de IA se cae, **el resto del sistema sigue funcionando** y el usuario recibe una respuesta clara, sin excepciones no controladas (RNF-04);
- los servicios de IA tienen una cobertura de pruebas de **70 % o más**.

Decisiones de fondo en el [ADR 0007](../adr/0007-integracion-ia.md) (puntos 6 y 7) y contratos en [contratos-ia.md](../arquitectura/contratos-ia.md).

## Entorno

| Dato | Valor |
|---|---|
| Fecha | 12/11/2026 |
| Máquina | PC de desarrollo con Windows 11 Pro x64 (genérica, sin aislamiento de carga) |
| .NET | SDK 10.0.404, runtime 10.0.15 |
| Base de datos de las pruebas | EF Core InMemory (`TestRHFactory`) |
| Modelo de Gemini | `gemini-2.5-flash` en `appsettings.json` al empezar; `gemini-3.8-flash` después (ver «Proveedor real») |
| `IA:TimeoutSegundos` | 25 (con el reintento incluido) |
| `IA:MaxRegeneraciones` | 1 |

Todas las pruebas usan datos **FICTICIOS**. La clave y las respuestas reales del proveedor no se guardan en el repositorio.

## 1. Rendimiento con el adaptador Fake

Prueba: `RendimientoIATests` (`backend/tests/TestRH.Api.Tests/RendimientoIATests.cs`).

- 20 generaciones por la **API completa**: `POST /api/evaluaciones/{id}/informe` → controlador → Facade `ServicioAnalisisIA` → Decorator `ClienteIAAnonimizador` (escáner real) → `ClienteIAFake` → guardarraíl → guardado de `InformeIA` y `SolicitudIA`.
- Latencia del proveedor simulada con un doble de prueba que envuelve al Fake: entre 50 y 300 ms al azar, con semilla fija (20261112), así la serie se repite. No se tocó código de producción.
- Perfil FICTICIO de una batería de **tres instrumentos** (personalidad laboral, competencias y razonamiento): 12 dimensiones con baremo, rango requerido y estado, más tres marcas de validez.
- El tiempo de cada corrida es el del pedido HTTP completo, medido con `Stopwatch`. p95 por rango más cercano: el valor en la posición ⌈0,95 · n⌉ de la serie ordenada (la 19.ª de 20).
- **Aserciones:** las 20 respuestas son 200 con estado `Generado`; hay 20 `SolicitudIA` `Exitosa` y ninguna regeneración; cada corrida y el **máximo** quedan por debajo de 30 s.

| Corrida | Latencia simulada medida (ms) | Total (ms) | Sobrecarga del sistema (ms) |
|---:|---:|---:|---:|
| 1 | 177 | 375 | 198 |
| 2 | 129 | 138 | 9 |
| 3 | 228 | 251 | 23 |
| 4 | 210 | 213 | 3 |
| 5 | 141 | 143 | 2 |
| 6 | 284 | 287 | 3 |
| 7 | 268 | 270 | 2 |
| 8 | 142 | 144 | 2 |
| 9 | 284 | 287 | 3 |
| 10 | 204 | 206 | 3 |
| 11 | 61 | 64 | 3 |
| 12 | 124 | 127 | 2 |
| 13 | 189 | 191 | 2 |
| 14 | 237 | 239 | 2 |
| 15 | 142 | 144 | 2 |
| 16 | 269 | 271 | 2 |
| 17 | 78 | 79 | 2 |
| 18 | 254 | 256 | 2 |
| 19 | 257 | 259 | 2 |
| 20 | 254 | 255 | 2 |

| n | Mín (ms) | Prom (ms) | p95 (ms) | Máx (ms) | Meta < 30 000 ms |
|---:|---:|---:|---:|---:|---|
| 20 | 64 | 210 | 287 | 375 | **20/20 cumple** |

La primera corrida incluye el arranque en frío (compilación JIT, primer acceso a EF y al pipeline). Sin contar esa corrida, la sobrecarga propia del sistema queda entre 2 y 23 ms por informe: casi todo el tiempo es la espera al proveedor. Los valores cambian un poco en cada ejecución porque los mide un reloj real; la latencia sorteada es siempre la misma.

## 2. Proveedor real (Gemini)

Prueba: `GeminiRealTests`. Solo corre con `TESTRH_IA_REAL=1` **y** la clave cargada; si no, se saltea y no rompe CI. Hace 4 generaciones por la API completa con el adaptador real `ClienteIAGemini` (elegido por configuración, detrás del decorador) y perfiles FICTICIOS de tres instrumentos que varían en cada llamada. Verifica que cada respuesta al usuario llegue en menos de 30 s, que los informes generados pasen el guardarraíl (además del control que ya hace la Facade) y que al menos uno se genere. Del proveedor anota solo metadatos: código HTTP, demora y estado del error o motivo de fin. Nunca la clave ni el texto generado.

Se corrió tres veces el 12/11/2026, más una llamada de diagnóstico con `curl`. **Ninguna generación terminó bien**, por las causas que siguen:

| Ejecución | Modelo | Corridas (ms, respuesta al usuario) | Mín / Prom / Máx (ms) | Resultado en `SolicitudIA` | Causa |
|---|---|---|---|---|---|
| A | `gemini-2.5-flash` | 8450 · 279 · 709 · 254 | 254 / 2423 / 8450 | 4 × `Error` | HTTP 404 (se identificó en B) |
| B | `gemini-2.5-flash` | 25 184 · 5956 · 708 · 263 | 263 / 8028 / 25 184 | 1 × `Timeout`, 3 × `Error` | La 1.ª no recibió respuesta en 25 s; las demás, HTTP 404 `NOT_FOUND`: «This model models/gemini-2.5-flash is no longer available to new users. Please update your code to use models/gemini-3.8-flash…» |
| C | `gemini-3.8-flash` (por variable de entorno) | 25 172 · 25 011 · 25 007 · 25 005 | 25 005 / 25 049 / 25 172 | 4 × `Timeout` | El proveedor no respondió dentro de los 25 s |
| Diagnóstico (`curl`, pedido mínimo) | `gemini-3.8-flash` | 10 384 | — | — | Conexión en 53 ms, TLS en 100 ms, primer byte a los 10,4 s: HTTP 503 `UNAVAILABLE`, «This model is currently experiencing high demand» |

Conclusiones:

- **Hallazgo de configuración, corregido:** con una clave nueva, `gemini-2.5-flash` ya no está disponible para `generateContent` (404, que el adaptador clasifica como `Error`, según el ADR). El listado del modelo (`GET models/gemini-2.5-flash`) sí responde 200, así que la clave es válida. Se cambió `IA:Gemini:Modelo` a `gemini-3.8-flash` en `appsettings.json`, que es el modelo que sugiere la API y figura en la capa gratuita del ADR 0007. Solo cambió la configuración.
- **Variabilidad del proveedor:** con `gemini-3.8-flash` el servicio estaba saturado (503 «high demand» después de unos 10 s). Con un 503 lento, el reintento único del adaptador consume el resto de los 25 s y termina en `Timeout`. La red local no fue la causa: la conexión y el TLS tardaron 53 y 100 ms. No se insistió más.
- **Lo que sí quedó medido con el proveedor real:** aun con el proveedor caído o saturado, el usuario recibe el 503 con ProblemDetails en **25,2 s como máximo**, por debajo de los 30 s de RNF-03, y `SolicitudIA` registra cada intento con su resultado. Ningún texto del proveedor llegó al usuario, así que no hubo nada que revisar con el guardarraíl.
- **Pendiente:** medir 3 a 5 generaciones exitosas con `gemini-3.8-flash` cuando el servicio no esté saturado. El comando está en «Cómo reproducir». Si el modelo tarda más de 25 s con el prompt completo, se puede probar una variante *lite* (solo configuración) o bajar el razonamiento interno del modelo (cambio en el adaptador, fuera de esta tarea).

Por eso la casilla «Informe IA < 30 s medido» de RNF-03 **no se tildó**: el tiempo del sistema y el corte a los 25 s están medidos, pero falta un informe real generado.

## 3. Modo degradado (automatizado y repetible)

Pruebas: `ModoDegradadoIATests` y `AdaptadoresIATests`. Corren a nivel API (`TestRHFactory`) con el adaptador real `ClienteIAGemini` elegido por configuración (`IA:Proveedor=Gemini` con una clave ficticia) y un `HttpMessageHandler` falso: no salen a la red. La evaluación es real: se asigna, se responde y se corrige por la API.

En cada escenario se verifica:

1. `POST /informe` responde **503** con `application/problem+json`, `status` 503 y un `detail` que dice que la IA no está disponible, que la evaluación y los puntajes no se ven afectados y que se puede probar de nuevo.
2. No hay informe: `GET /informe` devuelve `NoDisponible` sin contenido ni guía.
3. `SolicitudIA` tiene **una** fila con el resultado clasificado y `modeloVersion = sin-respuesta`.
4. La evaluación sigue `Corregida` y con sus puntajes.
5. Cuando el proveedor vuelve, el reintento genera el informe (200, `Generado`) y queda una segunda fila `Exitosa`.

| Escenario | Simulación | Pedidos al proveedor | Resultado esperado (ADR 0007) | Resultado obtenido | Respuesta al usuario |
|---|---|---:|---|---|---|
| Conexión rechazada | `HttpRequestException` (SocketError.ConnectionRefused) | 2 (1 reintento) | `ProveedorNoDisponible` | `ProveedorNoDisponible` | 503 ProblemDetails |
| Conexión rechazada real | Puerto local cerrado, handler real de .NET | 2 | `ProveedorNoDisponible` | `ProveedorNoDisponible` | 503 ProblemDetails |
| Tiempo agotado | El proveedor no responde (límite de 0,5 s en la prueba) | 1 | `Timeout` | `Timeout` | 503 ProblemDetails |
| Error 500 | HTTP 500 | 2 (1 reintento) | `ProveedorNoDisponible` | `ProveedorNoDisponible` | 503 ProblemDetails |
| Error 503 | HTTP 503 | 2 (1 reintento) | `ProveedorNoDisponible` | `ProveedorNoDisponible` | 503 ProblemDetails |
| Cuota agotada | HTTP 429 | 1 (sin reintento) | `ProveedorNoDisponible` | `ProveedorNoDisponible` | 503 ProblemDetails |

Además se prueba que un informe ya generado se sigue mostrando como `Generado` aunque un intento posterior falle con 429. `AdaptadoresIATests` ya cubría, a nivel del adaptador, los otros 4xx (`Error`, sin reintento y sin exponer la clave) y las respuestas sin texto o que no son JSON (`Error`).

El mapeo del código coincide con el del ADR 0007 en los cuatro casos pedidos; no se encontró ninguno mal clasificado. El 404 de un modelo retirado queda como `Error` (otro 4xx), que también es lo que dice el ADR.

**Mensaje al usuario:** el `detail` es claro, en castellano, e invita a reintentar. Hay dos detalles menores que no se tocaron para no cambiar el controlador: el `title` queda con el valor por defecto de ASP.NET Core, en inglés («Service Unavailable»), y no se envía el encabezado `Retry-After`.

## 4. Evaluación completa con la IA caída

Prueba: `EvaluacionSinIATests`, con el proveedor caído por conexión rechazada y también por 429. Por la API se hace la evaluación completa: asignación, consentimiento (rechazado sin aceptar y aceptado después), rendición con retoma a mitad de camino, envío, corrección determinística (puntaje 6, descriptor «Medio») y lectura de validez con las marcas calculadas. Todo responde sin error y **sin un solo pedido al proveedor de IA** (RF-05: el motor no depende de la IA). Solo el informe se degrada: 503 con ProblemDetails y `NoDisponible`. La evaluación sigue `Corregida` con el mismo puntaje, tanto para el reclutador como para el candidato.

El contraste contra el perfil del puesto todavía no existe en `dev` (el C-6 provisorio no trae rango requerido), así que no entra en esta prueba.

## 5. Cobertura

`dotnet test --collect:"XPlat Code Coverage"` (coverlet, ya referenciado en los dos proyectos de tests). Se unieron los dos reportes Cobertura: una línea cuenta como cubierta si la cubre cualquiera de los dos proyectos.

| Archivo | Líneas | Ramas |
|---|---:|---:|
| Api/Controllers/InformesIAController.cs | 100,0 % (24/24) | 66,7 % (10/15) |
| Api/Controllers/SolicitudesIAController.cs | 100,0 % (7/7) | 100,0 % (4/4) |
| Application/IA/ClienteIAAnonimizador.cs | 97,7 % (43/44) | 97,2 % (35/36) |
| Application/IA/ContratosIA.cs | 100,0 % (19/19) | — |
| Application/IA/DtosIA.cs | 100,0 % (34/34) | — |
| Application/IA/GuardarrailContenidoIA.cs | 100,0 % (31/31) | 91,7 % (11/12) |
| Application/IA/PuertosIA.cs | 100,0 % (20/20) | — |
| Application/IA/ServicioAnalisisIA.cs | 100,0 % (93/93) | 93,5 % (43/46) |
| Application/IA/ServicioConsultaSolicitudesIA.cs | 100,0 % (41/41) | 100,0 % (28/28) |
| Domain/IA/InformeIA.cs | 100,0 % (22/22) | 50,0 % (2/4) |
| Domain/IA/SolicitudIA.cs | 100,0 % (21/21) | 50,0 % (3/6) |
| Infrastructure/IA/ClienteIAFake.cs | 95,7 % (22/23) | 50,0 % (4/8) |
| Infrastructure/IA/ClienteIAGemini.cs | 100,0 % (88/88) | 89,3 % (25/28) |
| Infrastructure/IA/OpcionesIA.cs | 100,0 % (6/6) | — |
| Infrastructure/IA/Provisorios.cs | 100,0 % (27/27) | 80,0 % (8/10) |
| Infrastructure/IA/RegistroClienteIA.cs | 100,0 % (28/28) | 90,0 % (9/10) |
| Infrastructure/Persistence/InformeIARepositorio.cs | 100,0 % (28/28) | 100,0 % (2/2) |
| Infrastructure/Persistence/SolicitudIARepositorio.cs | 100,0 % (37/37) | 100,0 % (12/12) |
| **Total del módulo de IA** | **99,7 % (591/593)** | **88,7 % (196/221)** |

Supera la meta de 70 %, así que no hicieron falta más pruebas.

## 6. Cómo reproducir

Todo desde `backend/`.

```bash
# Build y todas las pruebas (la del proveedor real se saltea)
dotnet build
dotnet test

# Rendimiento con Fake, mostrando la tabla
dotnet test tests/TestRH.Api.Tests --filter "FullyQualifiedName~RendimientoIATests" --logger "console;verbosity=detailed"

# Modo degradado y evaluación sin IA
dotnet test tests/TestRH.Api.Tests --filter "FullyQualifiedName~ModoDegradadoIATests|FullyQualifiedName~EvaluacionSinIATests|FullyQualifiedName~AdaptadoresIATests"

# Cobertura (los reportes quedan en el directorio indicado; no se suben)
dotnet test --collect:"XPlat Code Coverage" --results-directory <directorio-fuera-del-repo>
```

Proveedor real. La clave va **solo** en user-secrets de `TestRH.Api` (o en la variable `IA__Gemini__ApiKey`), nunca en el repositorio ni en la línea de comandos:

```bash
# Cargar la clave sin que se vea ni quede en el historial (Git Bash)
read -rs K && dotnet user-secrets set "IA:Gemini:ApiKey" "$K" --project src/TestRH.Api; unset K

# Comprobar que está cargada, sin mostrarla
dotnet user-secrets list --project src/TestRH.Api | sed 's/ = .*/ = <oculto>/'

# Correr la prueba real (4 generaciones). Opcional: IA__Gemini__Modelo=<modelo> para probar otro modelo
TESTRH_IA_REAL=1 dotnet test tests/TestRH.Api.Tests --filter "FullyQualifiedName~GeminiRealTests" --logger "console;verbosity=detailed"
```

En PowerShell: `$env:TESTRH_IA_REAL = '1'; dotnet test tests/TestRH.Api.Tests --filter "FullyQualifiedName~GeminiRealTests" --logger "console;verbosity=detailed"; Remove-Item Env:TESTRH_IA_REAL`.

La capa gratuita tiene cuotas por proyecto: conviene no repetir la prueba real más de una o dos veces seguidas. Si el proveedor responde 429 o 503, es variabilidad del servicio, no un error del sistema; el modo degradado lo cubre.
