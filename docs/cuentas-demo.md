# Cuentas de prueba (Demo TEST RH)

Todas las cuentas de prueba utilizan correos `@gmail.com` sin puntos antes del arroba y comparten la contraseña configurada localmente (**`Hola1234`**).

> **Importante sobre seguridad (RNF-10):** las contraseñas reales nunca se guardan en el código fuente ni en `appsettings.json`. En cada PC de desarrollo se activan una única vez mediante `dotnet user-secrets` antes de iniciar el backend.

---

## Cómo habilitarlas en cualquier PC del equipo

Desde `backend/src/TestRH.Api`:

```powershell
dotnet user-secrets set "Demo:Sembrar" "true"
dotnet user-secrets set "Demo:Password" "Hola1234"
dotnet user-secrets set "AdminInicial:Email" "admindemo@gmail.com"
dotnet user-secrets set "AdminInicial:Password" "Hola1234"
```

Al iniciar `TestRH.Api`, el sembrador crea o actualiza automáticamente todas las cuentas debajo (si ya existían cuentas previas con `@ejemplo.test` o una contraseña distinta, migra el correo, sincroniza la clave a `Hola1234` y limpia bloqueos previos por intentos fallidos).

---

## Administrador

| Nombre | Correo | Contraseña | Qué permite probar |
|---|---|---|---|
| Admin Demo | `admindemo@gmail.com` | `Hola1234` | Panel global de **Gestión**: dar de alta/activar/desactivar empresas, crear reclutadores, vincular reclutadores independientes, gestionar puestos generales y ver auditoría/ARCO. |

---

## Empresas

| Razón social (ficticia) | CUIT | Correo | Contraseña | Estado inicial | Qué permite probar |
|---|---|---|---|---|---|
| Empresa Demo S.A. | `30-71234567-1` | `empresademo@gmail.com` | `Hola1234` | Activa | Dirección de empresa: reclutadores, invitaciones (`/invitaciones` con código `INV-DEMO2026`), puestos, perfiles, tablero y supervisión de evaluaciones/catálogo. |
| Norte Logística Demo S.R.L. | `30-72345678-5` | `nortedemo@gmail.com` | `Hola1234` | Activa | Segunda empresa activa para demostrar **aislamiento multi-tenant**: no ve datos de Empresa Demo. |
| Austral Servicios Demo S.A. | `30-73456789-9` | `australdemo@gmail.com` | `Hola1234` | **Inactiva** | No permite iniciar sesión hasta que el Administrador (`admindemo@gmail.com`) la **active desde Gestión**. |

---

## Reclutadores

| Nombre | Empresa | Correo | Contraseña | Qué permite probar |
|---|---|---|---|---|
| Reclutadora Demo | Empresa Demo S.A. | `reclutadordemo@gmail.com` | `Hola1234` | **Dueño** de Empresa Demo: gestiona equipo, invitaciones, roles, 2 puestos, baterías, 6 candidatos propios, tablero, evaluaciones con informe IA, reporte devolutivo y reuniones. |
| Marcos Paz | Empresa Demo S.A. | `marcosdemo@gmail.com` | `Hola1234` | Reclutador estándar dentro de la misma empresa (comparte puestos de Empresa Demo; atiende a Mateo y Tomás). |
| Lucía Vera | Norte Logística Demo S.R.L. | `luciademo@gmail.com` | `Hola1234` | **Dueño** de Norte Logística: gestiona su equipo/puestos y solo ve el puesto *Supervisor de Depósito (demo)* y al candidato Diego Acosta. |
| Sofía Méndez | *Independiente (sin empresa)* | `independientedemo@gmail.com` | `Hola1234` | Trabaja con *Puesto general* y su candidato Bruno Silva; tiene la invitación pendiente **`INV-DEMO2026`** de *Empresa Demo S.A.* en `/inicio` para aceptar o rechazar al instante (o puede vincularse desde Admin). |

---

## Flujos nuevos para demostrar en vivo

- **Alta autogestionada de empresa como reclutador Dueño:** en `/registro`, elegí **Soy reclutador** → **Crear mi empresa (Dueño)**, completá razón social y CUIT válido y quedás habilitado como Dueño para operar y armar tu equipo.
- **Roles de equipo e invitación de reclutadores (`/invitaciones` y **Gestión → Equipo y reclutadores**):** con `reclutadordemo@gmail.com` (Dueño) o `empresademo@gmail.com`, podés generar códigos `INV-XXXXXXXX` con rol sugerido (`Reclutador`, `Coordinador` o `Dueño`), enlaces `/registro?invitacion=CODIGO`, y cambiar roles desde la tabla del equipo.
- **Perfil completo del candidato (`/candidatos/:id`):** hacé clic sobre cualquier candidato en Gestión, Postulaciones, Tablero o Evaluaciones para ver sus datos, postulaciones, evaluaciones y reuniones en un solo lugar.
- **Aceptar invitación como reclutador independiente:** con `independientedemo@gmail.com`, en `/inicio` aparece el recuadro **Unirme a una empresa** con la invitación `INV-DEMO2026` lista para probar **Aceptar y unirme** (renueva la sesión automáticamente) o **Rechazar**.

---

## Candidatos

| Nombre | DNI | Correo | Contraseña | Estado del proceso / qué muestra |
|---|---|---|---|---|
| Camila Ortiz | `38111222` | `camilademo@gmail.com` | `Hola1234` | **Evaluada** — Evaluación corregida sin alertas, Informe IA generado, Reporte devolutivo revisado disponible y Reunión virtual programada. |
| Valentina Suárez | `39444555` | `valentinademo@gmail.com` | `Hola1234` | **Evaluada** — Evaluación corregida con brechas y marcas de validez + **Solicitud ARCO (acceso) pendiente**. |
| Mateo Pereyra | `40123456` | `mateodemo@gmail.com` | `Hola1234` | **En entrevista** — Evaluación corregida equilibrada + Reunión presencial con Marcos Paz. |
| Julieta Navarro | `41222333` | `julietademo@gmail.com` | `Hola1234` | **En evaluación** — Evaluación `EnCurso` con respuestas parciales lista para retomar y enviar. |
| Tomás Romero | `42333444` | `tomasdemo@gmail.com` | `Hola1234` | **Registrada** — Evaluación `Asignada` pendiente de aceptar consentimiento e iniciar. |
| Laura Benítez | `37999888` | `laurademo@gmail.com` | `Hola1234` | **Cerrada** — Proceso finalizado con evaluación corregida. |
| Diego Acosta | `36888777` | `diegodemo@gmail.com` | `Hola1234` | Candidato en **Norte Logística Demo** (aislamiento entre empresas) con reunión virtual con Lucía Vera. |
| Bruno Silva | `43555666` | `brunodemo@gmail.com` | `Hola1234` | Candidato de la reclutadora **independiente** Sofía Méndez en *Puesto general* + reunión virtual. |
