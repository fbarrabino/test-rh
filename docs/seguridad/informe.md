# Informe de seguridad transversal — SEG-01 (RNF-01)

Alcance: autorización por rol, IDOR entre empresas y candidatos, JWT, entradas, fuerza bruta, secretos, CORS y cabeceras. Excluye pentest externo e infraestructura. Datos ficticios. Fecha: 2026-11-13.

## 1. Inventario y matriz rol × endpoint
El inventario se arma por reflexión sobre los controladores (misma fuente que OpenAPI) en `SeguridadTransversalTests`. Cubre 72 acciones HTTP: 2 anónimas (registro, login) y 70 protegidas.
- Sin token → 401 en todas las protegidas.
- Rol fuera de los permitidos (intersección de `[Authorize]` de clase y método) → 403 en todas.
- Política por omisión: `FallbackPolicy` exige usuario autenticado; `AutorizacionControladoresTests` garantiza que solo registro y login son anónimos.

Resultado: **0 desvíos**.

## 2. IDOR y aislamiento
| Caso | Resultado |
|---|---|
| Empresa B sobre puesto de A: GET, perfil, PUT, PATCH estado, DELETE | 404, y no aparece en su listado |
| Empresa B abre `/api/empresas/{A}` | 403 (solo Administrador) |
| Empresa B crea puesto con `empresaId` de A en el body | El campo se ignora; queda en B |
| Candidato B sobre evaluación de A: detalle, iniciar, respuestas, enviar, reporte, descarga | 404; no aparece en su listado |
| Reclutador B sobre informe de evaluación de A | 404 (`EvaluacionesAislamientoTests`) |
| Empresa A sobre reclutador de B | 404 (`GestionAbmcEndpointsTests`) |

Resultado: **0 accesos entre empresas o candidatos** en lo probado.

## 3. JWT
Expirado, firma de otra clave, payload con rol editado y `alg=none` → 401. Control con token válido → 200.

## 4. Entradas
Registro con `rol=Administrador` y `empresaId` extra → 400. Filtros con `'; DROP…`, `<script>`, `%00`, path traversal y paginación fuera de rango en puestos, candidatos, empresas y auditoría → nunca 5xx.

## 5. Fuerza bruta
Bloqueo tras 5 intentos fallidos por 5 minutos (`AuthEndpointsTests`, GES-01) → funciona.

## 6. Secretos y logs
Búsqueda manual en el árbol y en el historial (`git log -G` por claves, `Password=`, `Jwt:Key`): sin secretos reales. Solo credenciales de prueba efímeras del CI (`.github/workflows/ci.yml`, base de datos del runner) y la clave de `TestRHFactory`. `.env` ignorado por git. Los `Log*` revisados no escriben nombre, correo ni documento (registran ids, rol y códigos).

## 7. Hallazgos
| ID | Sev. | Hallazgo | Evidencia | Corrección propuesta | Estado |
|---|---|---|---|---|---|
| H-01 | Media | Las respuestas de psicometría para el reclutador incluyen identidad: `EvaluacionResumenReclutadorDto` (`/api/evaluaciones`) trae `CandidatoNombreCompleto` y `CandidatoEmail`; `CandidatoAsignableDto` (`GET /api/candidatos` sin `page`) trae nombre, apellido y correo. El punto 5 de SEG-01 pide que no haya identidad en `psicometria`. | `PsicometriaDtos.cs` líneas 186–192 y 214–231 | Aceptada como excepción de diseño: la pantalla del reclutador necesita identificar al candidato; está autenticada y con aislamiento verificado. `informe` e `ia` salen sin identidad. Mejora opcional: DTO de identidad aparte (#43). | Aceptado, #43 |
| H-02 | Media | No hay cierre de sesión ni revocación: el JWT (60 min) sigue válido tras salir. No existe endpoint de logout. | `Program.cs`, `AuthController` | `POST /api/auth/logout` con `IRegistroTokensRevocados` validado en `JwtBearerEvents.OnTokenValidated` (`AuthEndpointsTests`). | Resuelto, #39 |
| H-03 | Baja | Sin cabeceras de seguridad (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, CSP) ni `UseHsts`. | `Program.cs` | Middleware de cabeceras defensivas + `UseHsts()` fuera de Development (`SeguridadTransversalTests`). | Resuelto, #40 |
| H-04 | Baja | Sin política CORS explícita. Hoy ningún origen ajeno recibe `Access-Control-Allow-Origin` (cubierto por test). El front usa proxy `/api`. | `Program.cs` | Política CORS configurable por `Cors:OrigenesPermitidos` cerrada por defecto (`[]` en prod, `http://localhost:5173` en dev). | Resuelto, #41 |
| H-05 | Baja | `AllowedHosts: "*"`. | `appsettings.json` | `AllowedHosts` restringido a `localhost;127.0.0.1` en `appsettings.json` (sobrescribible en despliegue). | Resuelto, #42 |
| H-06 | Info | Credenciales de prueba del CI versionadas (efímeras, sin acceso a datos reales). | `ci.yml` | Mover a secrets de GitHub si el repo se vuelve público. | Aceptado |

Sin hallazgos críticos. Los hallazgos H-02 a H-05 quedaron resueltos con cobertura automática en `AuthEndpointsTests` y `SeguridadTransversalTests`.

## 8. Issues / FIX
Issues: #39 (H-02, resuelto), #40 (H-03, resuelto), #41 (H-04, resuelto), #42 (H-05, resuelto) y #43 (H-01, aceptado como excepción de diseño).
