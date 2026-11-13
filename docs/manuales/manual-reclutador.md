# Manual de usuario — Rol Reclutador

TEST RH · Praxis Laboral S.R.L. · Versión 1.0 · 13/11/2026

> **Principio rector de TEST RH:** el sistema evidencia y explica; decide el reclutador. Ninguna pantalla ni informe emite un veredicto «apto / no apto» ni recomienda contratar o descartar a una persona.

## 1. Para qué sirve este manual

Este manual guía a quien recluta, paso a paso, por el recorrido completo en TEST RH: iniciar sesión, dar de alta un candidato con su postulación, asignarle una batería de cuestionarios, seguir su avance, leer el contraste de su perfil con el puesto, interpretar el panel de validez, usar el informe con guía de entrevista, trabajar con el tablero y agendar reuniones.

Todas las capturas usan **datos ficticios** inventados para esta guía (empresa «Empresa Demo S.A. (ficticia)», candidatos con correos `@correo.example`). Ninguna corresponde a una persona real.

Los manuales de Administrador y Empresa (DOC-03) y de Candidato (DOC-05) son documentos aparte.

### Datos de ejemplo de esta guía

- **Reclutadora:** `reclutador.demo@ejemplo.test`
- **Puesto:** Analista de Operaciones (demo)
- **Batería:** Batería Demo para Analista de Operaciones (ficticia), con tres cuestionarios.
- **Candidatos:** Valentina Suárez (recién dada de alta), Camila Ortiz (evaluación corregida), Lucas Benítez (protocolo marcado), Ignacio Luna (en curso).

## 2. Iniciar sesión

1. Ingresá a la pantalla de acceso (`/login`).
2. Completá tu **correo electrónico** y tu **contraseña**, y confirmá.
3. El sistema te lleva al **Inicio**, con accesos directos y la barra superior: *Inicio, Tablero, Postulaciones, Cuestionarios, Baterías, Evaluaciones, Reuniones y Gestión*.

![Pantalla de acceso](img-reclutador/01-login.png)

> **Seguridad:** tras 5 intentos fallidos la cuenta se bloquea temporalmente. Cada reclutador ve únicamente los datos de su empresa; esa restricción la aplica el servidor, no la pantalla.

![Pantalla de Inicio del reclutador](img-reclutador/02-inicio.png)

## 3. Crear un candidato con su postulación

1. En la barra superior entrá a **Postulaciones**.
2. En **Registrar postulación** elegí una de las dos modalidades:
   - **Candidato existente:** seleccioná el puesto y el candidato de la lista.
   - **Alta rápida de candidato + postulación:** para una persona nueva.
3. En el alta rápida, seleccioná el **Puesto activo** y completá **Nombre**, **Apellido** y **Correo electrónico**. Son opcionales el **Tipo y número de documento** (se informan juntos) y el **Teléfono**.
4. Presioná **Registrar postulación**.

![Alta rápida de candidato y postulación](img-reclutador/03-alta-candidato.png#150-1000)

El sistema crea el candidato, su cuenta de acceso y la postulación en un solo paso. Si el documento ya existe en el sistema, el candidato se vincula a tu postulación sin mostrar procesos de otras empresas.

El **listado de postulaciones** se puede filtrar por **puesto** y por **estado**. Cada postulación avanza por estas etapas: *Registrada → En evaluación → Evaluada → En entrevista → Cerrada*. Con el botón de **avanzar estado** de cada fila la pasás a la etapa siguiente; el sistema no permite saltear ni retroceder etapas.

![Listado de postulaciones con sus filtros](img-reclutador/04-postulaciones.png#150-1100)

## 4. Asignar una batería

1. Entrá a **Evaluaciones**.
2. En **Asignar evaluación a un candidato** elegí el **Candidato**, su **Postulación**, el **Tipo de asignación** (*Cuestionario individual* o *Batería completa*) y la **Batería a asignar**.
3. Presioná **Asignar evaluación**. Aparece un aviso verde de confirmación.

![Formulario de asignación](img-reclutador/05-asignar-bateria.png)

> Antes de comenzar, el candidato debe aceptar el consentimiento informado y el aviso de uso de IA. Sin esa aceptación no puede iniciar la evaluación.

## 5. Seguir el avance

En **Seguimiento de evaluaciones** cada tarjeta muestra a la persona, la batería y el estado:

| Estado | Qué significa |
|---|---|
| Asignada | El candidato todavía no empezó. |
| EnCurso | Empezó; se ve cuántos ítems respondió sobre el total (por ejemplo, 3 / 8). |
| Corregida | Envió todo y el motor de corrección ya calculó los puntajes. |

Una evaluación **Corregida** muestra el puntaje bruto, el percentil y el descriptor de cada dimensión, y el enlace **Ver perfil vs. requerido**. La corrección es determinística: el mismo protocolo siempre da el mismo resultado y no interviene ninguna IA.

![Seguimiento de evaluaciones: asignación recién hecha y tarjetas](img-reclutador/06-seguimiento.png#380-1000)

## 6. Contraste de perfil con su gráfico

Desde **Ver perfil vs. requerido** se abre el contraste entre lo que obtuvo la persona y el **rango que el puesto requiere** en cada dimensión.

- **Resumen:** cuatro etiquetas con la cantidad de dimensiones que *Coinciden*, quedan *Por debajo*, *Por encima* o *No evaluadas* (el puesto no define rango para esa dimensión).
- **Gráfico radar:** cada vértice es una dimensión; la banda beige es el rango requerido y el marcador es el percentil del candidato. Cada estado usa un ícono distinto además del color (✓ coincide, ▼ por debajo, ▲ por encima, ○ sin rango).
- **Tabla equivalente:** los mismos datos en texto: percentil, rango requerido, estado, brecha, puntaje bruto y descriptor.

![Contraste de perfil: resumen, gráfico y tabla](img-reclutador/09-perfil-contraste.png#400-1580)

### Aspectos a profundizar en la entrevista

Debajo del gráfico, una lista ordenada de mayor a menor brecha respecto del rango requerido. Es una **guía de preguntas para la entrevista**: indica dónde conviene indagar, no qué decidir.

![Aspectos a profundizar](img-reclutador/09-perfil-contraste.png#1590-1850)

## 7. Panel de validez del protocolo

Al pie del perfil, **Validez del protocolo** analiza *cómo* se respondió, no *qué* se respondió. Cada detector se calcula por cuestionario:

| Detector | Qué mira |
|---|---|
| Latencia de respuesta | Proporción de ítems respondidos más rápido que un mínimo razonable de lectura. |
| Consistencia interna | Diferencia entre ítems directos e invertidos de una misma dimensión. |
| Deseabilidad social | Tendencia a responder lo «bien visto». |
| Patrón mecánico | Rachas o alternancias largas de la misma opción. |

Cada fila muestra el **valor** obtenido, el **umbral** del cuestionario y un **resultado**: *Dentro del umbral*, *Superó el umbral: para revisión profesional* o *No evaluable* (por ejemplo, el cuestionario no tiene ítems para ese detector).

![Panel de validez con un protocolo marcado](img-reclutador/10-perfil-validez-marcado.png#1870-2650)

### Qué significa un protocolo marcado

Un protocolo marcado (aviso ⚑ en amarillo) **es una señal para revisión, no un veredicto**. Significa que al menos un detector superó su umbral: por ejemplo, muchas respuestas muy rápidas. Puede deberse a apuro, cansancio, un problema de lectura o una distracción; no prueba mala fe ni invalida a la persona.

Qué hacer: revisá el detalle de cada detector marcado, comentalo con la profesional de psicología antes de la entrevista y, si corresponde, indagá en la entrevista. La decisión sobre la persona sigue siendo tuya. El propio panel lo recuerda: *«Las marcas señalan aspectos del protocolo para revisión profesional. No son un veredicto»*.

## 8. Informe con guía de entrevista

Para cada evaluación **Corregida** el sistema puede generar, con apoyo de IA, un **informe de perfil** que contiene: un resumen, la descripción de las dimensiones, las coincidencias, las brechas, los aspectos a profundizar y una **guía de entrevista** con preguntas sugeridas.

Cómo leerlo:

- Es una redacción de apoyo sobre puntajes ya calculados; **no cambia ni corrige** ningún puntaje.
- Nunca incluye un «apto / no apto». Un guardarraíl revisa el texto y, si detecta lenguaje de veredicto, lo regenera una vez; si persiste, lo rechaza.
- Antes de enviarse a la IA, los datos pasan por un filtro de anonimización: **nunca se envían nombre, documento ni correo**, solo puntajes y descriptores.
- El informe queda guardado: pedirlo de nuevo no altera la evaluación.

> **Estado de la interfaz:** en la versión del sistema usada para este manual (rama `dev` al 13/11/2026) la generación del informe está disponible en el servidor (`POST` y `GET /api/evaluaciones/{id}/informe`), pero **todavía no tiene un botón en las pantallas**. Hasta que la interfaz lo incorpore, la pantalla de perfil (sección 6) ofrece la guía de «Aspectos a profundizar» calculada sin IA. Cuando el botón exista, esta sección se completará con su captura.

### Si la IA no está disponible

Si el proveedor de IA no responde o demora más del tiempo permitido, el sistema muestra: *«La IA no está disponible en este momento. La evaluación y sus puntajes no se ven afectados; probá de nuevo más tarde.»*

1. Los puntajes, el contraste y el panel de validez **siguen disponibles**: no dependen de la IA.
2. Podés seguir con tu trabajo y la entrevista usando los «Aspectos a profundizar».
3. Para **reintentar**, pedí el informe de nuevo pasados unos minutos. No se pierde nada ni se duplica la evaluación.
4. Si el aviso persiste durante varias horas, avisá al Administrador de la plataforma.

Si la evaluación todavía no está corregida, el informe no se puede generar: el sistema lo indica y conviene esperar a que el candidato termine.

## 9. Tablero con filtros

El **Tablero** resume los procesos de tu empresa, con una fila por postulación: candidato, puesto, etapa, evaluaciones y fecha de alta.

1. Abrí **Tablero**.
2. Filtrá por **Puesto** (lista), por **Candidato** (nombre, apellido o correo) o por **Etapa**. Los filtros se pueden combinar.
3. Con el filtro vacío vuelven a verse todos.

![Tablero de procesos](img-reclutador/07-tablero.png#150-900)

![Tablero filtrado por candidato «Ortiz»](img-reclutador/08-tablero-filtro.png#150-900)

> El tablero solo resume avances objetivos; no emite recomendaciones automáticas de contratación o descarte.

## 10. Gestionar reuniones

Las reuniones son las entrevistas con cada candidato.

1. En **Postulaciones**, presioná **Agenda** en la fila del candidato (o entrá a **Reuniones**).
2. En **Agendar entrevista** elegí la **Postulación**, la **Fecha y hora** y la **Modalidad** (*Virtual* o *Presencial*).
3. Presioná **Agendar reunión**.

![Agendar una entrevista](img-reclutador/11-reunion-agendar.png)

En **Entrevistas registradas** ves candidato, puesto, fecha y hora, modalidad y estado. Cada fila permite **Reprogramar** (cambia fecha u modalidad) o **Cancelar** la reunión.

![Listado de entrevistas registradas](img-reclutador/12-reuniones.png)

## 11. Resumen del recorrido

1. Iniciar sesión → 2. Alta de candidato y postulación → 3. Asignar batería → 4. Seguir el avance → 5. Leer el contraste y los aspectos a profundizar → 6. Revisar la validez (marcado = revisar, no descartar) → 7. Informe y guía de entrevista → 8. Tablero → 9. Agendar la entrevista → 10. Decidir, con criterio profesional.

## 12. Preguntas frecuentes

- **¿«Por debajo» significa que no sirve para el puesto?** No. Es una brecha respecto del rango; el sistema no emite veredictos.
- **¿Un protocolo marcado invalida la evaluación?** No. Es una señal para revisión profesional.
- **¿La IA corrige las respuestas?** No. La corrección es determinística y propia del sistema; la IA solo redacta el informe.
- **¿La IA conoce el nombre del candidato?** No. Se anonimiza antes de enviar.
- **¿Qué hago si no veo a un candidato?** Solo ves los de tu empresa. Si falta, verificá que tenga una postulación en tu empresa.
