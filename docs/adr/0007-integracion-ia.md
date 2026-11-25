# ADR 0007 — Integración de IA

## Estado
Aceptado (DOC-01, 2026-11-13). Implementado y verificado en el código y en la migración `Inicial`; los datos de instrumentos de muestra son sintéticos elaborados por el equipo.

## Contexto
- El módulo de IA redacta, sobre puntajes ya calculados, un informe de perfil para el reclutador (RF-09) y un reporte devolutivo para el candidato (RF-11).
- Dos restricciones no se negocian: el motor de corrección no depende de la IA (RF-05, RNF-04) y toda salida hacia el proveedor pasa por el Decorator de anonimización (RF-08).
- El proveedor tiene que poder cambiarse por configuración (RF-10, RNF-09) y consumirse por API, sin modelos locales (RNF-08).
- Ninguna salida emite veredicto de aptitud ni recomendación de contratación (RF-10).
- El supuesto del proyecto es contar con una capa gratuita. Sus condiciones cambian seguido: por eso el acceso va detrás de una abstracción.

## Opciones evaluadas
Verificado en la documentación oficial el 30/10/2026.

| Criterio | Gemini API, capa gratuita | Gemini API, capa paga | Groq, capa gratuita |
|---|---|---|---|
| Capa gratuita vigente | Sí: `gemini-2.5-flash`, `gemini-3.6-flash`, `gemini-3.8-flash` y variantes *lite*, entre otros [2] | No: se paga por uso (facturación de Cloud activa) [1] | Sí [4] |
| No entrenar con los datos de la API | **No.** Google usa lo enviado y lo generado para mejorar sus productos, puede haber revisión humana y pide no enviar información sensible, confidencial ni personal [1] | Sí: no usa prompts ni respuestas para mejorar productos; los registra por un tiempo limitado para detectar abusos [1] | Sin confirmar: su página de datos no lo menciona. Por defecto no retiene las inferencias, guarda registros de hasta 30 días y ofrece retención cero (ZDR) [4] |
| Latencia compatible con < 30 s | Esperable con modelos *flash*; se mide en IA-06 | Igual que la gratuita | Esperable; sin medir |
| Disponible desde Argentina | Sí [3] | Sí [3] | Sin verificar |
| Salida estructurada | Sí: `generationConfig.responseMimeType` + `responseSchema` en `generateContent` [5] | Igual | Sin verificar |
| Costo para el TFI | Cero | Bajo, pero requiere tarjeta y cuenta de facturación | Cero |

Requisitos comunes a Gemini: mayores de 18 años y uso profesional (los términos no permiten aplicaciones dirigidas a menores) [1]. Los límites de uso son por proyecto, cambian sin aviso y se consultan en AI Studio [6].

## Decisión
1. **Proveedor recomendado: Gemini API**, por decisión del equipo de usar la **capa gratuita** durante el TFI. **Alternativa:** Groq, sujeta a verificar los criterios marcados «sin confirmar» o «sin verificar».
2. **Arquitectura** (nombres en [contratos-ia.md](../arquitectura/contratos-ia.md)):
   - Puerto `IClienteIA` en Application: recibe una `SolicitudAnonimaIA` ya tipada y devuelve texto y versión del modelo.
   - **Decorator** `ClienteIAAnonimizador`: es la única implementación de `IClienteIA` que registra el contenedor de DI. Valida la lista blanca, ejecuta el escáner y recién entonces delega.
   - **Adapter**: `ClienteIAGemini` (HTTP con `HttpClient`, sin SDK) y `ClienteIAFake` (determinístico, para tests y demo sin clave). Son `internal` en Infrastructure y nunca se registran bajo la interfaz pública. Un test de arquitectura lo verifica.
   - **Facade** `IAnalisisIA`: genera y lee el informe y el reporte; es lo único que usan los controladores.
   - El perfil entra por el contrato C-6 (`IPerfilCalculadoLectura`, de EVA-06). El módulo de IA nunca lee el esquema `gestion` ni hace join a `Candidato` (ADR 0001).
3. **Anonimización por lista blanca** (RF-08): solo pueden salir los campos listados en contratos-ia.md, que son puntajes, percentiles, descriptores, rango requerido y marcas de validez. Nunca nombre, apellido, documento, correo, teléfono, título del puesto ni empresa. Tampoco texto libre escrito por una persona.
4. **Falla cerrada**: si el escáner detecta algo parecido a un dato personal (correo, teléfono, secuencia de 7 o más dígitos, nombre propio en las instrucciones), o si un reporte devolutivo trae datos del puesto o de validez, se lanza `EnvioIABloqueadoException` y **no** se llama al proveedor. El intento se registra en auditoría (C-5) con el detector y el campo, nunca con el dato detectado.
5. **Guardarraíles de contenido**: toda respuesta se revisa contra la lista de lenguaje prohibido de contratos-ia.md: veredictos, recomendación de contratar o descartar, diagnóstico clínico. Si hay coincidencia, se regenera **una sola vez** con la instrucción reforzada. Si persiste, el texto **no se guarda ni se muestra**: el resultado queda `RechazadaGuardarrail` y el usuario ve el estado `NoDisponible`.
6. **Modo degradado** (RNF-04): el tiempo máximo por generación es configurable (`IA:TimeoutSegundos`, 25 s por defecto, reintento incluido, para entrar en los 30 s de RNF-03). Ante un error transitorio (5xx o conexión rechazada) se reintenta **una sola vez**, a mano y sin librerías. Un tiempo agotado, una cuota excedida (HTTP 429) u otro 4xx no se reintentan. Clasificación: 5xx, 429 o sin conexión → `ProveedorNoDisponible`; tiempo agotado → `Timeout`; otro 4xx o respuesta sin texto → `Error`. El informe queda `NoDisponible` (la API responde 503), la UI ofrece reintentar y rendición, corrección y contraste siguen operativos.
7. **Qué se guarda de cada solicitud** (`SolicitudIA`): solo metadatos, que son fecha y hora, resultado, versión del modelo (`modelVersion` de la respuesta) y duración. **Nunca** el contenido enviado. Valores de `Resultado` (definen los valores del DER, D-13): `Exitosa`, `Error`, `Timeout`, `ProveedorNoDisponible`, `BloqueadaAnonimizacion` y `RechazadaGuardarrail`.
8. **Reporte devolutivo** (RF-11): usa una entrada distinta, la variante de C-6 sin rango requerido ni estado contra el puesto. Se entrega al candidato **solo** con `RevisadoPorProfesional = true` (D-16). Lo revisa el Administrador, que actúa por la profesional (D-07).
9. **Configuración** (RNF-10): `IA:Proveedor` (`Gemini` o `Fake`), `IA:Gemini:Modelo`, `IA:TimeoutSegundos` e `IA:MaxRegeneraciones` van en appsettings. `IA:Gemini:ApiKey` va **solo** en user-secrets o en variables de entorno, nunca en el repositorio. La clave viaja en el encabezado `x-goog-api-key`, nunca en la URL. El modelo concreto se fija en IA-02 midiendo la latencia.

## Desvío respecto de D-10
D-10 pide «no entrenamiento con datos de API» y la capa gratuita de Gemini **no lo cumple**. Se acepta solo con estas condiciones:
- Durante el TFI (desarrollo, pruebas y demostraciones) al proveedor llegan **solo datos sintéticos de prueba** y ya anonimizados. Esto ya lo exigen la regla 7 del proyecto y D-17.
- **Antes de procesar evaluaciones de candidatos reales** hay que pasar a la capa paga de Gemini (mismo adaptador: solo cambian el proyecto y la clave) o a otro proveedor que cumpla D-10. Ese cambio no toca código, solo configuración.
- El aviso de uso de IA al candidato (RNF-02) y el encuadre legal (DOC-06) mencionan el proveedor y estas condiciones.
- Lo decidió el dueño de D-10 (Lautaro) el 30/10/2026: el sistema es un proyecto académico de iniciativa propia, no se comercializa ni atiende clientes reales, y la capa paga se adopta si eso cambia. Se informa al equipo y a la docente.

## Consecuencias
- Cambiar de proveedor es escribir un adaptador nuevo y cambiar `IA:Proveedor`; la lógica de negocio no se toca (RNF-09).
- Sin clave configurada, el sistema arranca con `ClienteIAFake` y el ciclo completo se puede demostrar igual.
- Las cuotas de la capa gratuita pueden agotarse el día de la demo: se cubre con el modo degradado y con el adaptador Fake.
- El texto de la IA nunca se guarda si no pasó el guardarraíl; el reclutador puede ver `NoDisponible` aunque el proveedor haya respondido.
- La lista de lenguaje prohibido es una red de seguridad, no una garantía: el reclutador sigue decidiendo y la UI lo dice (IA-07).

## Requerimientos
RF-08, RF-09, RF-10, RF-11, RNF-02, RNF-03, RNF-04, RNF-06, RNF-08, RNF-09, RNF-10.

## Fuentes (consultadas el 30/10/2026)
1. Gemini API Additional Terms of Service — https://ai.google.dev/gemini-api/terms (actualizada el 28/04/2026).
2. Gemini API Pricing — https://ai.google.dev/gemini-api/docs/pricing (actualizada el 28/10/2026).
3. Gemini API Available regions — https://ai.google.dev/gemini-api/docs/available-regions (actualizada el 22/10/2026).
4. Groq, Your data — https://console.groq.com/docs/your-data (sin fecha).
5. Gemini API reference, generateContent — https://ai.google.dev/api/generate-content.
6. Gemini API Rate limits — https://ai.google.dev/gemini-api/docs/rate-limits (actualizada el 28/10/2026).
