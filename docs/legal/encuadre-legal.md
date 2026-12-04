# Encuadre legal: datos personales, uso de IA e incumbencias (DOC-06)

> **Borrador.** Quien escribe no es abogado; este documento no constituye asesoramiento jurídico. Queda pendiente de revisión por Valeria o por la docente de Legislación.

> **Nota de formato.** El entregable final se presenta en A4, Calibri 11, con márgenes de 2,5 / 2 / 2,5 / 2 cm. Este archivo `.md` es el borrador de contenido.

- **Fecha del borrador:** 12/11/2026.
- **Base del relevamiento:** rama `dev` en el commit `362ed80`. No se consideran las ramas sin mergear (`feat/ia-04-reporte-devolutivo`, `feat/ia-05-solicitud-ia`, `feat/ges-11-abmc-gestion`, `feat/eva-08-perfil-validez`), salvo cuando se lo indica expresamente.
- **Requerimientos relacionados:** RNF-02 (marco legal), RF-08 (anonimización), RF-10 (sin veredicto), RF-11 (reporte devolutivo), RF-13 (auditoría), RF-15 (derechos sobre datos personales) y RNF-01 (seguridad y separación). Ninguna casilla de [requerimientos.md](../requerimientos.md) se tilda con este borrador: el criterio exige la revisión mencionada arriba.
- **Convenciones:** cada afirmación jurídica remite a la norma y al artículo, con enlace en la sección «Fuentes». Lo que no pudo verificarse con una fuente oficial se marca **[A validar con Valeria / docente de Legislación]**. Las mejoras sugeridas se marcan **[Propuesta]**. Para el estado del sistema se distingue entre **implementado** (código y tests en `dev`) y **pendiente**.

## 0. Resumen del sistema relevante para el encuadre

TEST RH asiste a una consultora de selección de personal en la evaluación psicométrica de candidatos. El principio rector es que el sistema evidencia y explica, y el reclutador decide: ninguna salida emite un veredicto «apto / no apto».

| Aspecto | Qué hace hoy el sistema | Estado |
|---|---|---|
| Separación de identidad y psicometría | La identidad (nombre, apellido, tipo y número de documento, teléfono) vive solo en `gestion.Candidato`; el correo, en `gestion.Usuario`. Las tablas de `psicometria` no tienen columnas de identificación ([ADR 0001](../adr/0001-separacion-identidad-psicometria.md)). | Implementado en la base. Falta un test que verifique la separación (RNF-01). |
| Consentimiento y aviso de IA | Antes de iniciar una evaluación, el candidato debe aceptar dos casillas (tratamiento de datos y uso de IA). Se registra un `ConsentimientoInformado` con versión del texto, ambas aceptaciones y fecha y hora. | Implementado (RNF-02, casillas tildadas). |
| Corrección | Motor determinístico, sin servicios externos ni IA (RF-05). | Implementado. |
| Envío a la IA | Decorator `ClienteIAAnonimizador`: lista blanca de campos y escáner con falla cerrada (RF-08). | Implementado. |
| Guardarraíl de contenido | `GuardarrailContenidoIA` rechaza veredictos, recomendaciones de contratar o descartar y diagnósticos clínicos. | Implementado (RF-10, parcial: falta el registro persistente de solicitudes, IA-05). |
| Informe de perfil para el reclutador | Backend implementado; sin contraste real con el puesto y sin pantalla (RF-09 parcial). | Parcial. |
| Reporte devolutivo al candidato | Se entrega solo si fue revisado por la profesional (D-16). | Pendiente: está en la rama `feat/ia-04-reporte-devolutivo`, sin mergear. |
| Derechos de acceso, rectificación y supresión | Solo existen las columnas `Candidato.Anonimizado` y `FechaAnonimizacion`. | **No implementado** (RF-15). |
| Bitácora de auditoría | Contrato `IAuditoriaRegistro` con una implementación provisoria que escribe en el log. | **No implementado** (RF-13). |
| Autorización por empresa | Un reclutador hoy puede listar evaluaciones y candidatos de todo el sistema. | **No implementado** (RNF-01, regla 3 del proyecto). |

Fuente del estado: [estado-implementacion.md](../estado-implementacion.md) y el código citado en cada sección.

## 1. Ley 25.326 de Protección de los Datos Personales

### 1.1 Ámbito

La ley protege los datos personales, que define como la información «referida a personas físicas o de existencia ideal determinadas o determinables» (Ley 25.326, art. 2). Los datos de identificación del candidato, sus respuestas, puntajes e informes asociados a su postulación son datos personales mientras puedan vincularse con él. El sistema forma un archivo o base de datos en el sentido del art. 2, y su formación es lícita cuando está inscripta y respeta los principios de la ley (art. 3).

¿Quién es el responsable de la base: la consultora cliente, cada empresa usuaria o ambas? ¿Y qué rol cumple quien opere técnicamente el sistema (encargado, art. 25)? Eso no está definido en el repositorio. **[A validar con Valeria / docente de Legislación]**

### 1.2 Principios y obligaciones

| Principio u obligación | Norma | Qué exige | Cómo lo atiende el sistema hoy | Brecha |
|---|---|---|---|---|
| Finalidad | Art. 4, inc. 1 y 3 | Datos adecuados, pertinentes y no excesivos para la finalidad; prohibido usarlos para fines incompatibles. | La finalidad declarada es la evaluación laboral (texto de consentimiento). `Candidato` solo guarda nombre, apellido, documento y teléfono: no se piden sexo, edad, nacionalidad ni domicilio. | La finalidad no está formalizada en un documento de política. **[Propuesta]** Declararla en el registro de la base (art. 21) y en el aviso al candidato. |
| Calidad de los datos | Art. 4, inc. 4 a 7 | Datos exactos y actualizados; destruirlos cuando dejan de ser necesarios (art. 4, inc. 7). El Decreto 1558/2001 agrega que se suprimen sin necesidad de pedido del titular. | La corrección es determinística y reproducible (RF-05), lo que favorece la exactitud de los puntajes. | No hay plazo de conservación ni supresión de oficio (ver sección 6). |
| Consentimiento informado | Art. 5, inc. 1 | Consentimiento «libre, expreso e informado», por escrito o por un medio equiparable. El Decreto 1558/2001 (art. 5) admite revocarlo en cualquier momento, sin efecto retroactivo. | Dos casillas obligatorias antes de iniciar; registro en `ConsentimientoInformado` con versión, aceptaciones y fecha y hora (`EvaluacionService.IniciarAsync`, `ConsentimientoInformado.Registrar`). | No hay forma de revocar el consentimiento desde el sistema. El aceptar el uso de IA es condición para rendir (ver 7.3). |
| Información previa | Art. 6 | Informar finalidad, destinatarios, existencia y responsable del archivo, si las respuestas son obligatorias o facultativas, consecuencias de no responder y derechos de acceso, rectificación y supresión. La Resolución AAIP 14/2018 exige exhibir esa información y una leyenda sobre la AAIP. | El texto vigente informa la finalidad y el uso anonimizado de IA. | No informa responsable, destinatarios (empresa usuaria, proveedor de IA), derechos ni la leyenda de la AAIP (ver sección 7). |
| Seguridad | Art. 9 | Medidas técnicas y organizativas que garanticen seguridad y confidencialidad. | Contraseñas con hash y sal (Identity); bloqueo tras 5 intentos; JWT; secretos fuera del repositorio (RNF-10); separación por esquemas (ADR 0001); autorización por rol en los controladores. | Falta autorización por empresa y bitácora persistente (RF-13). Las migraciones y la atomicidad no se prueban contra PostgreSQL. |
| Confidencialidad | Art. 10, inc. 1 | Quienes intervienen en cualquier fase del tratamiento están obligados al secreto profesional, aun después de terminada su relación con el titular. | La auditoría de bloqueos de IA registra el detector y el campo, nunca el dato. La bitácora prevista no guarda datos personales en `Detalle`. | **[Propuesta]** Cláusula de confidencialidad para quienes operen el sistema y, si hay encargado, contrato según el art. 25 y el Decreto 1558/2001. |
| Cesión a terceros | Art. 11, inc. 1 | Ceder datos exige interés legítimo y consentimiento previo, informando la finalidad y la identidad del cesionario. | La empresa usuaria accede al informe (`InformesIAController` admite el rol Empresa). | El consentimiento no identifica a la empresa usuaria como destinataria. **[A validar con Valeria / docente de Legislación]** si es cesión o acceso del propio responsable. |
| Registro de la base | Art. 3 y art. 21 | Las bases destinadas a dar informes se inscriben en el registro del órgano de control, con responsable, finalidad, tipo de datos, destinatarios, seguridad y tiempo de conservación. La AAIP gestiona el Registro Nacional de Bases de Datos Personales mediante trámite a distancia. | No aplica al prototipo académico con datos ficticios. | **[A validar con Valeria / docente de Legislación]** si la base de la consultora queda alcanzada y quién la inscribe antes de usar datos reales. |
| Sanciones | Arts. 31 y 32 | Sanciones administrativas (apercibimiento, suspensión, multa, clausura o cancelación) y tipos penales incorporados al Código Penal (arts. 117 bis y 157 bis). | — | Se mencionan para dimensionar el riesgo, no para evaluarlo. |

### 1.3 Derechos del titular y plazos

Verificados en el texto actualizado de InfoLEG:

| Derecho | Norma | Plazo para el responsable | Observaciones |
|---|---|---|---|
| Acceso | Art. 14, inc. 2 y 3 | **10 días corridos** desde la intimación fehaciente. | Gratuito a intervalos no inferiores a seis meses, salvo interés legítimo. Si no se responde o la respuesta es insuficiente, queda expedita la acción de hábeas data (art. 14, inc. 2; art. 33). |
| Rectificación, actualización y supresión | Art. 16, inc. 2 | **5 días hábiles** desde el reclamo o desde que se advierte el error. | Gratuitos (art. 19). Mientras se verifica, el dato se bloquea o se marca «en revisión» (art. 16, inc. 6). La supresión no procede si perjudica derechos de terceros o hay obligación legal de conservar (art. 16, inc. 5). Los datos se conservan durante los plazos legales o contractuales (art. 16, inc. 7). |
| Confidencialidad | Art. 16 (Decreto 1558/2001, art. 16) | Igual que el anterior. | El decreto aclara que las referencias de la ley a estos derechos los comprenden a todos. |

**Estado en el sistema: no implementado.** RF-15 tiene diseño de base (`gestion.SolicitudDerechos` con tipo, estado, fechas de solicitud y resolución, y `Candidato.Anonimizado`), pero no hay entidad en `AppDbContext`, ni endpoints, ni flujo. Hasta que exista, las solicitudes tendrían que atenderse fuera del sistema. **[Propuesta]** Que el flujo de RF-15 calcule el vencimiento: 10 días corridos para el acceso y 5 días hábiles para el resto, con aviso al responsable. El cálculo de días hábiles necesita un calendario de feriados. **[A validar con Valeria / docente de Legislación]** desde qué momento corre el plazo cuando la solicitud se hace por el sistema y no por intimación fehaciente.

### 1.4 Autoridad de control

La Agencia de Acceso a la Información Pública (AAIP) es hoy el órgano de control de la Ley 25.326. El Decreto 746/2017 le asignó ese rol al modificar el art. 19 de la Ley 27.275, y el Decreto 899/2017 sustituyó el art. 29 del Anexo I del Decreto 1558/2001, que antes designaba a la Dirección Nacional de Protección de Datos Personales. Esto se verificó en la Resolución AAIP 14/2018 y en fuentes secundarias. El texto consolidado de los dos decretos no se consultó en InfoLEG. **[A validar con Valeria / docente de Legislación]**

## 2. ¿Los resultados psicométricos son datos sensibles?

### 2.1 Norma

- El art. 2 de la Ley 25.326 define como datos sensibles los que revelan origen racial y étnico, opiniones políticas, convicciones religiosas, filosóficas o morales, afiliación sindical e «información referente a la salud o a la vida sexual».
- Art. 7: nadie puede ser obligado a proporcionarlos (inc. 1). Solo pueden recolectarse y tratarse por razones de interés general autorizadas por ley, o con fines estadísticos o científicos cuando los titulares no puedan ser identificados (inc. 2). Se prohíbe formar archivos que revelen datos sensibles directa o indirectamente (inc. 3).
- Art. 8: los establecimientos sanitarios y los profesionales de las ciencias de la salud pueden tratar los datos de salud física o mental de sus pacientes, con respeto del secreto profesional.

### 2.2 Análisis

- **Argumento para no considerarlos sensibles.** Los instrumentos miden dimensiones de desempeño laboral (por ejemplo, organización o comunicación en el instrumento ficticio `CPS-FICT`). El sistema no emite diagnósticos: el guardarraíl bloquea «diagnóstico», «trastorno», «patología», «TDAH», «DSM», «CIE-10», «CIE-11», entre otros (`GuardarrailContenidoIA`). Además, las escalas de validez señalan rasgos del protocolo (deseabilidad social, consistencia, latencia), no rasgos de salud.
- **Argumento para considerarlos sensibles o tratarlos como tales.** Algunos instrumentos de personalidad miden constructos próximos a la salud mental (por ejemplo, estabilidad emocional o tolerancia a la presión), y el art. 7, inc. 3, alcanza también la revelación *indirecta*. Los instrumentos los carga la profesional como datos (RF-03), así que el sistema no puede garantizar por diseño que ninguno toque la salud.
- **Criterio de este borrador.** Por prudencia, conviene tratar los resultados psicométricos **como si fueran datos sensibles**. Si se los calificara como tales, el art. 7, inc. 2, no prevé el consentimiento como base suficiente, y la habilitación del art. 8 se refiere a pacientes, no a postulantes. **[A validar con Valeria / docente de Legislación]** cuál es la base legal del tratamiento en selección de personal y si el consentimiento alcanza.

### 2.3 Consecuencias si se los trata como sensibles

1. **Consentimiento verdaderamente libre** (art. 7, inc. 1). El candidato debe poder negarse sin presión indebida. Hoy, sin aceptar el uso de IA no puede rendir (ver 7.3).
2. **Acceso restringido.** El acceso a puntajes e informes debe limitarse a quien lo necesita. Hoy la autorización es por rol, no por empresa (RNF-01 pendiente). **[Propuesta]** Que la interpretación detallada (marcas de validez, puntajes por dimensión) quede para la profesional, y la empresa usuaria reciba solo lo que la profesional decida comunicar. **[A validar con Valeria / docente de Legislación]**
3. **Minimización.** El sistema ya no guarda datos clínicos ni de identidad en `psicometria`. Se mantiene la regla de no agregar campos de salud.
4. **Secreto profesional reforzado.** Ver sección 5 (Ley 23.277, art. 8, inc. 4).
5. **Auditoría de consultas.** RF-13 prevé registrar también la *consulta* de datos sensibles. Hoy no está implementado.

## 3. Transferencia al proveedor de IA en el exterior

### 3.1 Qué se envía

Según el [ADR 0007](../adr/0007-integracion-ia.md) y los [contratos del módulo de IA](../arquitectura/contratos-ia.md), el proveedor recomendado es la **Gemini API de Google**, consumida por HTTP sin SDK (`ClienteIAGemini`). El adaptador arma la solicitud así:

- `systemInstruction`: el texto fijo de las instrucciones, escrito en el código (`ServicioAnalisisIA.InstruccionesInforme`), nunca por una persona.
- `contents`: un JSON con `Dimensiones` (código, nombre, valor bruto, percentil, descriptor y, en el informe, rango requerido y estado) y `MarcasValidez` (detector y si se superó el umbral).

**Nunca salen:** nombre, apellido, documento, correo, teléfono, ids de usuario, candidato, postulación o evaluación, título del puesto, empresa, reclutador, fechas de la evaluación ni texto libre escrito por una persona (contratos-ia.md, sección 3).

### 3.2 Medidas técnicas implementadas

1. **Única ruta.** `ClienteIAAnonimizador` es la única implementación de `IClienteIA` registrada en el contenedor. Los adaptadores son `internal` y se construyen dentro del decorador. `ArquitecturaIATests` falla si otra clase depende de un adaptador.
2. **Lista blanca por tipo.** El contrato `SolicitudAnonimaIA` no tiene campos de identidad: un dato no previsto no puede viajar porque no hay dónde ponerlo.
3. **Escáner con falla cerrada.** Busca correos y secuencias de 7 o más dígitos (documento, teléfono, fecha) en todos los textos, y nombres propios (dos o más palabras capitalizadas seguidas) en las instrucciones. Además bloquea un reporte devolutivo que traiga datos del puesto o marcas de validez. Si detecta algo, lanza `EnvioIABloqueadoException`, **no** llama al proveedor y registra en auditoría el detector y el campo, nunca el dato.
4. **Metadatos sin contenido.** El registro previsto de cada solicitud (`SolicitudIA`) guarda fecha, resultado, versión del modelo y duración, nunca el contenido enviado. Hoy está vacío (`RegistroSolicitudesIAVacio`) hasta IA-05.
5. **Clave del proveedor.** Va en user-secrets o variables de entorno y viaja en el encabezado `x-goog-api-key`, no en la URL.

### 3.3 Encuadre: art. 12 y datos disociados

- **Regla.** El art. 12, inc. 1, prohíbe transferir datos personales a países u organismos que no proporcionen niveles de protección adecuados. Las excepciones del inc. 2 (cooperación judicial, datos médicos, transferencias bancarias o bursátiles, tratados, cooperación entre organismos de inteligencia) no aplican a este caso.
- **Estados Unidos no figura** en el listado de países adecuados que publica la AAIP (Unión Europea y EEE, Reino Unido, Suiza, Guernsey, Jersey, Isla de Man, Islas Feroe, Canadá solo sector privado, Andorra, Nueva Zelanda, Uruguay e Israel solo para datos con tratamiento automatizado). El repositorio no determina en qué país procesa Google las solicitudes. **[A validar con Valeria / docente de Legislación]**
- **Datos disociados.** La ley define la disociación como el tratamiento por el cual la información obtenida «no pueda asociarse a persona determinada o determinable» (art. 2). El art. 11, inc. 3, ap. e, exime de consentimiento la cesión cuando se aplicó un procedimiento de disociación. El art. 12 **no prevé expresamente** una excepción general para datos disociados: solo remite a ese inciso en el caso de los datos médicos (art. 12, inc. 2, ap. b). Por eso **el argumento no es una excepción del art. 12**: es que la información disociada deja de ser «dato personal» en el sentido del art. 2, y entonces la prohibición del art. 12 no se activa. **[A validar con Valeria / docente de Legislación]** si ese razonamiento es aceptable.
- **Por qué la lista blanca es la medida principal.** El argumento anterior funciona solo si lo que sale está efectivamente disociado. Una lista negra (quitar lo identificatorio conocido) deja pasar lo que no se previó. Una lista blanca de campos tipados con falla cerrada deja salir solo puntajes, percentiles, descriptores y marcas, que no identifican a nadie por sí mismos. Es la medida que sostiene la calificación de los datos como disociados.
- **Alternativas, si los datos se consideraran personales.** El Decreto 1558/2001 (art. 12) aclara que la prohibición no rige si el titular consintió expresamente la cesión. La AAIP admite además cláusulas contractuales modelo (Disposición 60/2016 y Resolución AAIP 198/2023); otros contratos deben presentarse para su aprobación dentro de los 30 días corridos desde la firma. La capa paga de Gemini se rige por un anexo de tratamiento de datos de Google como encargado. **[A validar con Valeria / docente de Legislación]** si ese anexo equivale a las cláusulas modelo.

### 3.4 Condiciones del proveedor y desvío aceptado

Los términos de la Gemini API, vigentes desde el 23/03/2026 según la página consultada el 12/11/2026, indican:

- En los **servicios no pagos**, Google usa lo enviado y lo generado para mejorar sus productos; puede haber revisión humana (los datos se desvinculan de la cuenta y la clave antes de revisarlos); y pide expresamente no enviar información sensible, confidencial ni personal.
- En los **servicios pagos**, Google no usa prompts ni respuestas para mejorar productos; los registra por un tiempo limitado para detectar abusos; y los procesa como encargado según su anexo de tratamiento de datos.
- Se exige tener 18 años o más.

El ADR 0007 acepta la capa gratuita durante el TFI con un **desvío explícito de D-10**: solo llegan al proveedor datos **ficticios** y ya anonimizados. **Antes de procesar candidatos reales**, hay que pasar a la capa paga o a otro proveedor que no entrene con los datos. Es un cambio de configuración, sin tocar código.

### 3.5 Riesgo residual

1. **Seudonimización, no anonimización absoluta.** El sistema conserva el vínculo entre el informe y la evaluación (`InformeIA.EvaluacionId`), y desde ahí llega a la identidad. Para el proveedor los datos son disociados; para el responsable, no. **[A validar con Valeria / docente de Legislación]** si eso alcanza para la definición del art. 2.
2. **Reidentificación por combinación.** Un perfil de puntajes muy poco frecuente podría singularizar a alguien si un tercero tuviera otras fuentes. El riesgo es bajo, porque el proveedor no recibe identificadores ni fechas.
3. **Límites del escáner.** Detecta patrones (correo, secuencias numéricas, nombres propios en las instrucciones), no todo dato identificatorio posible. Lo compensan el tipado de la lista blanca y que las instrucciones sean texto fijo del código.
4. **Contenido en el exterior.** Aun disociado, el contenido queda bajo las condiciones de Google: en la capa gratuita, con uso para mejora y revisión humana.
5. **Cambios del proveedor.** Las condiciones y la capa gratuita cambian sin aviso (ADR 0007). Hay que revisarlas antes de cada cambio de etapa.

## 4. Ley 23.592 de actos discriminatorios

### 4.1 Norma

El art. 1 de la Ley 23.592 obliga a quien impida, obstruya, restrinja o menoscabe arbitrariamente el pleno ejercicio en igualdad de los derechos y garantías constitucionales a dejar sin efecto el acto discriminatorio o cesar en su realización, y a reparar el daño moral y material. Considera particularmente los actos determinados por motivos de raza, religión, nacionalidad, ideología, opinión política o gremial, sexo, posición económica, condición social o caracteres físicos.

### 4.2 Cómo lo atienden las restricciones de diseño

| Riesgo de discriminación | Restricción de diseño | Estado |
|---|---|---|
| Que el sistema decida sobre el candidato | Principio rector: el sistema evidencia y explica; decide el reclutador. Ninguna salida emite «apto / no apto» (RF-10). El aviso de validez lo repite: «No son un veredicto: la decisión es del reclutador» (`EvaluacionService.AvisoValidez`). | Implementado. |
| Que la IA emita un veredicto o recomiende descartar | Guardarraíl anti-veredicto: rechaza «apto», «no apto», «idóneo», «candidato ideal», «se recomienda descartar», «rechazar al candidato», «no contratar», entre otros. Si persiste tras una regeneración, el texto no se guarda ni se muestra. | Implementado. Es una red de seguridad, no una garantía (ADR 0007). |
| Que la IA use características protegidas | La lista blanca no incluye sexo, edad, nacionalidad, religión ni datos de identidad, y el sistema ni siquiera los recolecta: `Candidato` guarda solo nombre, apellido, documento y teléfono. | Implementado. |
| Que el candidato sea juzgado por su identidad | Separación de identidad y psicometría (ADR 0001); la IA nunca lee el esquema `gestion`. | Implementado en el diseño de base. |
| Que el reporte al candidato revele el resultado del proceso | Al guardarraíl del reporte se agregan «puesto», «vacante», «brecha», «resultado del proceso», «seleccionado». Además, el reporte se entrega solo revisado por la profesional (D-16). | Reglas implementadas; el reporte está en una rama sin mergear. |

### 4.3 Límites

- **Discriminación indirecta.** Un instrumento o un baremo mal calibrado podría perjudicar de forma sistemática a un grupo, aunque el sistema no vea características protegidas. La validez de los instrumentos y baremos es responsabilidad de la profesional que los carga. **[A validar con Valeria / docente de Legislación]**
- **Perfil del puesto.** Los rangos requeridos (RF-06, no implementado) los define la empresa sobre dimensiones psicométricas. El sistema no puede impedir criterios arbitrarios fuera de él.
- **Decisión humana.** La responsabilidad por el acto de selección sigue siendo de quien decide. El sistema la deja explícitamente en el reclutador; la UI lo debe decir (IA-07).
- RNF-02 mantiene sin tildar la casilla «Previsiones de la Ley 23.592 contempladas» hasta la revisión.

## 5. Incumbencias profesionales

### 5.1 Ley nacional 23.277

- **Ámbito territorial.** La ley rige el ejercicio de la psicología en «la Capital Federal» y el entonces territorio nacional de Tierra del Fuego, Antártida e Islas del Atlántico Sur (art. 1).
- **Qué es ejercicio profesional.** La aplicación o indicación de teorías, métodos, recursos, procedimientos y técnicas específicas en el diagnóstico, pronóstico y tratamiento de la personalidad (art. 2, inc. a) y en certificaciones, consultas, asesoramiento, estudios, informes, dictámenes y peritajes (art. 2, inc. d). No menciona expresamente la psicología laboral ni la selección de personal.
- **Requisitos.** Título habilitante de licenciado en psicología (art. 4, inc. 1). No prestar la firma ni el nombre profesional a terceros (art. 5).
- **Secreto profesional.** Guardar «el más riguroso secreto profesional» (art. 8, inc. 4).

### 5.2 Norma provincial aplicable

La psicología es una profesión reglamentada en cada provincia, y la Ley 23.277 rige solo en el ámbito del art. 1. La norma aplicable depende de la jurisdicción donde ejerce la profesional y donde se presta el servicio, que no se conoce. **[A validar con Valeria]**: jurisdicción, ley provincial de ejercicio profesional, colegio o consejo de matriculación y código de ética aplicable.

### 5.3 Cómo se refleja en el sistema

- **La interpretación es de la profesional; el sistema asiste.** El motor corrige con las claves y baremos que carga la profesional (RF-03, RF-05). El informe de IA describe y contrasta puntajes ya calculados. Las marcas de validez «señalan aspectos del protocolo para revisión profesional».
- **Revisión profesional del reporte devolutivo** (D-16): el candidato lo ve solo con `RevisadoPorProfesional = true`. Lo revisa el Administrador, que actúa por la profesional (D-07).
- **Brecha detectada.** La restricción de las escrituras de instrumentos y baterías al Administrador (D-07) **quedó pospuesta** ([ADR 0006](../adr/0006-motor-de-evaluacion.md), «Hallazgos de EVA-01»): hoy el rol Reclutador también puede crear y editar instrumentos. Además, el rol Administrador no exige que quien lo tenga sea psicólogo matriculado. **[Propuesta]** Que la carga de instrumentos, baremos y umbrales y la revisión del reporte queden para una cuenta asociada a la profesional habilitada, con su matrícula registrada. **[A validar con Valeria]**
- **Informe al reclutador.** El reclutador, que puede no ser psicólogo, lee un informe redactado por IA sobre puntajes psicométricos. **[A validar con Valeria]** si la profesional debe revisar o firmar el informe antes de que llegue a la empresa, como ya se exige para el reporte devolutivo.

## 6. Retención y supresión por anonimización

### 6.1 Política propuesta ([ADR 0004](../adr/0004-supresion-por-anonimizacion.md))

Ante una solicitud de supresión, la fila no se borra (rompería postulaciones, evaluaciones y auditoría): se anonimiza.

1. En `Candidato` se vacían `Nombre`, `Apellido`, `TipoDocumento`, `NumeroDocumento` y `Telefono`; se marca `Anonimizado = true` y se completa `FechaAnonimizacion`.
2. Del `Usuario` asociado se reemplazan el correo y el nombre de usuario por valores no identificables (respetando la unicidad del correo) y se bloquea el acceso.
3. Se conservan la psicometría y la auditoría, sin identidad.
4. La acción queda en `BitacoraAuditoria` sin datos personales.

### 6.2 Estado

- **No implementado.** Solo existen las columnas y un filtro que excluye candidatos anonimizados del listado de asignables (`ListarCandidatosAsignablesAsync`).
- RNF-02 mantiene sin tildar «Política de retención y supresión definida (ADR 0004 pendiente de validación legal)».

### 6.3 A validar (decisión abierta D-09)

1. **Supresión por anonimización.** ¿Satisface el art. 16, que habla de suprimir? La conservación de la psicometría se apoya en la definición de disociación (art. 2) y en el uso estadístico o científico sin identificación (art. 7, inc. 2). Sin embargo, el vínculo con `Postulacion` se mantiene. **[A validar con Valeria / docente de Legislación]**
2. **Plazo de conservación.** No hay ninguno definido. El art. 4, inc. 7, y el Decreto 1558/2001 exigen suprimir de oficio lo que ya no es necesario para la finalidad. **[Propuesta]** Fijar un plazo desde el cierre de la postulación, tras el cual se anonimiza de oficio. El plazo concreto queda **[A validar con Valeria / docente de Legislación]**.
3. **Consentimientos.** El ADR 0004 deja abierto qué hacer con `ConsentimientoInformado`, que es prueba de que el tratamiento fue lícito. **[A validar con Valeria / docente de Legislación]**
4. **Informes y reportes de IA.** ¿Se conservan tras la anonimización? Su texto no contiene identidad por diseño, pero describe a una persona concreta. **[A validar con Valeria / docente de Legislación]**
5. **Obligación de conservar.** Si la profesional tiene una obligación de conservar sus registros, prevalece sobre la supresión (art. 16, inc. 5 y 7). **[A validar con Valeria]**
6. **Plazos del art. 16.** El flujo de RF-15 debe resolver en 5 días hábiles y bloquear el dato mientras verifica (art. 16, inc. 6).

## 7. Transparencia hacia el candidato

### 7.1 Texto vigente en el código

Constante `EvaluacionService.TextoConsentimientoVigente` (versión `ConsentimientoInformado.VersionVigente = "1.0"`), que se muestra en `RendirEvaluacionPage.tsx` antes de iniciar:

> «Autorizo el tratamiento confidencial de mis respuestas con fines de evaluación laboral y tomo conocimiento de que los puntajes numéricos serán procesados de forma estrictamente anonimizada (sin nombre, documento ni correo) por un asistente de inteligencia artificial como apoyo descriptivo para el profesional reclutador.»

Casillas obligatorias de la pantalla:

1. «Acepto participar de la evaluación y el tratamiento confidencial de mis respuestas para este proceso de selección.» (`AceptaTratamientoDatos`)
2. «Comprendo que el sistema brinda asistencia analítica sobre datos anonimizados y que la decisión final siempre corresponde a un profesional reclutador.» (`AceptaUsoIA`)

Sin las dos casillas, `ConsentimientoInformado.Registrar` lanza una excepción y la evaluación no se inicia.

### 7.2 Contraste con el art. 6 y con la Resolución AAIP 14/2018

| Requisito | ¿Está? |
|---|---|
| Finalidad | Sí: «fines de evaluación laboral». |
| Destinatarios | Parcial: menciona al «profesional reclutador» y a «un asistente de inteligencia artificial». No nombra a la empresa usuaria ni al proveedor (Google), ni dice que el procesamiento ocurre en el exterior. |
| Existencia del archivo y responsable | No. |
| Carácter obligatorio o facultativo y consecuencias de no responder | No. |
| Derechos de acceso, rectificación y supresión, y cómo ejercerlos | No. |
| Leyenda de la AAIP como órgano de control | No. |
| Exactitud de lo que se envía a la IA | Impreciso: dice «puntajes numéricos», pero también se envían nombres y descriptores de dimensión y marcas de validez (todos sin identidad). |
| Mención del proveedor y de las condiciones del desvío de D-10 | No, aunque el ADR 0007 lo exige para el aviso y para este documento. |

### 7.3 Problemas de diseño

1. **Consentimiento atado.** Aceptar el uso de IA es condición para rendir. Si los resultados se tratan como sensibles (sección 2), el consentimiento debe ser libre (art. 5, inc. 1; art. 7, inc. 1). **[Propuesta]** Que el candidato pueda rendir sin aceptar el uso de IA: la corrección y el contraste no dependen de la IA (RF-05, RNF-04), y el informe quedaría sin generar para esa evaluación. Requiere cambios de dominio y servicio (GES-05).
2. **Versión y texto separados.** La versión vive en `ConsentimientoInformado` (Domain) y el texto en `EvaluacionService` (Application). Si se cambia el texto sin subir la versión, se pierde la trazabilidad de qué aceptó cada candidato. **[Propuesta]** Mantener versión y texto juntos y guardar un historial de versiones.
3. **Revocación.** No hay forma de revocar el consentimiento (Decreto 1558/2001, art. 5). **[Propuesta]** Incluirla en el flujo de RF-15.

### 7.4 Texto propuesto **[Propuesta]**

A coordinar con **GES-05 (Facundo)**, que es dueño del flujo de consentimiento, y a revisar por Valeria o la docente. Los corchetes son datos a completar; no se inventan datos del responsable.

> **Aviso de privacidad y consentimiento informado (versión 2.0, propuesta)**
>
> **Responsable.** [Razón social y domicilio del responsable de la base], que presta el servicio de evaluación para [empresa usuaria].
>
> **Finalidad.** Tus respuestas se usan solo para la evaluación psicolaboral de este proceso de selección. No se usan para otros fines.
>
> **Quién accede.** La profesional psicóloga a cargo y el equipo de selección de [empresa usuaria], según lo que la profesional decida comunicar.
>
> **Carácter facultativo.** Responder es voluntario. Si no aceptás, no se realiza la evaluación, pero eso no afecta tus derechos.
>
> **Uso de inteligencia artificial (opcional).** Si lo aceptás, un asistente de inteligencia artificial de un proveedor externo (Google, Gemini API), que puede procesar la información fuera de la Argentina, redacta una descripción de apoyo a partir de tus puntajes, percentiles y descriptores por dimensión. No recibe tu nombre, documento, correo, teléfono, ni datos de la empresa o del puesto. La IA no decide ni recomienda: la decisión es siempre de una persona. Podés no aceptar y rendir igual la evaluación.
>
> **Conservación.** Tus datos de identificación se conservan hasta [plazo a definir] desde el cierre del proceso; después se anonimizan.
>
> **Tus derechos.** Podés pedir acceso a tus datos (gratis, cada seis meses salvo interés legítimo; respuesta en 10 días corridos) y su rectificación, actualización o supresión (respuesta en 5 días hábiles), en [canal]. Podés revocar este consentimiento en cualquier momento, sin efecto retroactivo.
>
> **Órgano de control.** La AGENCIA DE ACCESO A LA INFORMACIÓN PÚBLICA, en su carácter de Órgano de Control de la Ley N° 25.326, tiene la atribución de atender las denuncias y reclamos de quienes resulten afectados en sus derechos por incumplimiento de las normas vigentes en materia de protección de datos personales.
>
> ☐ Acepto el tratamiento de mis datos para esta evaluación. (obligatoria para rendir)
> ☐ Acepto que un asistente de IA procese mis puntajes anonimizados. (opcional)

La leyenda de la AAIP es un resumen: el texto exacto debe copiarse del art. 3 de la Resolución AAIP 14/2018 antes de usarlo. **[A validar con Valeria / docente de Legislación]**

## 8. Riesgos legales residuales

| # | Riesgo | Mitigación actual | Quién decide |
|---|---|---|---|
| R1 | Los resultados psicométricos se califican como datos sensibles y el consentimiento no alcanza como base legal (art. 7). | Sin diagnósticos (guardarraíl), sin datos de salud en el modelo, separación de identidad (ADR 0001). | Valeria y la docente de Legislación. |
| R2 | La transferencia a Gemini se considera transferencia internacional de datos personales a un país no adecuado (art. 12). | Lista blanca tipada, escáner con falla cerrada, única ruta por el Decorator, datos ficticios durante el TFI. | Docente de Legislación (criterio jurídico); Lautaro, dueño de D-10 (proveedor). |
| R3 | Se procesan datos reales con la capa gratuita de Gemini, que usa los datos para mejorar productos y admite revisión humana. | Desvío de D-10 condicionado en el ADR 0007; el cambio a la capa paga es solo de configuración. | Lautaro (D-10) y la consultora cliente antes de usar datos reales. |
| R4 | Derechos de acceso, rectificación y supresión sin flujo en el sistema; plazos de 10 días corridos y 5 días hábiles sin control. | Diseño de base de RF-15 y ADR 0004; atención manual fuera del sistema. | Barrabino (dueño de RF-15); validación legal: Valeria o la docente. |
| R5 | Supresión por anonimización no aceptada como supresión; sin plazo de conservación (D-09). | ADR 0004 propuesto; columnas `Anonimizado` y `FechaAnonimizacion`. | Valeria / tutora (validación legal del ADR 0004); el equipo para D-09. |
| R6 | Aviso incompleto según el art. 6 y la Resolución AAIP 14/2018 (responsable, destinatarios, derechos, leyenda, proveedor). | Texto vigente con finalidad y aviso de IA; versión registrada. | Facundo (GES-05) para el texto; Valeria o la docente para aprobarlo. |
| R7 | Consentimiento de IA atado a la evaluación, lo que puede afectar su carácter libre. | Ninguna: hoy es obligatorio. | Equipo (cambio de diseño) con criterio de Valeria. |
| R8 | Acceso excesivo: un reclutador ve evaluaciones de otras empresas. | Autorización por rol y por dueño en algunos endpoints. | Jáuregui (RF-01 y RNF-01). |
| R9 | Sin bitácora persistente de creación, modificación y consulta de datos sensibles. | Auditoría provisoria en el log (solo bloqueos de IA). | Jáuregui (RF-13). |
| R10 | Interpretación o carga de instrumentos por personas no habilitadas (D-07 pospuesto; el rol Administrador no exige matrícula). | Revisión profesional obligatoria del reporte devolutivo (D-16), en una rama sin mergear. | Valeria (incumbencias) y Barrabino (restricción de escrituras). |
| R11 | Norma provincial de ejercicio profesional desconocida. | Ninguna. | Valeria. |
| R12 | Discriminación indirecta por instrumentos, baremos o perfiles de puesto mal calibrados (Ley 23.592). | Sin características protegidas, sin veredicto, decisión del reclutador, validez de instrumentos a cargo de la profesional. | Valeria (instrumentos y baremos); la empresa usuaria (perfiles de puesto). |
| R13 | Base no inscripta en el Registro Nacional de Bases de Datos Personales (art. 21) al pasar a uso real. | No aplica mientras se usen datos ficticios. | Consultora cliente, con asesoramiento legal. |
| R14 | El guardarraíl no detecta un veredicto redactado con otras palabras. | Regeneración y descarte; la UI indica que decide el reclutador (IA-07). | Oporto (IA) y Valeria para ampliar la lista de lenguaje prohibido. |
| R15 | Uso de instrumentos psicométricos protegidos por derechos de autor sin licencia. | Instrumentos y casos ficticios en el repositorio. | Valeria / consultora cliente. **[A validar con Valeria / docente de Legislación]** |

## Puntos a validar (resumen)

1. Responsable de la base y rol de la empresa usuaria y del operador técnico (1.1, 1.2).
2. Si la base queda alcanzada por la inscripción del art. 21 y quién la inscribe (1.2).
3. Cómputo de plazos cuando la solicitud llega por el sistema (1.3).
4. Texto consolidado de los Decretos 746/2017 y 899/2017 (1.4).
5. Calificación de los resultados como datos sensibles y base legal del tratamiento (2.2, 2.3).
6. País de procesamiento de Gemini; validez del argumento de datos disociados frente al art. 12; equivalencia del anexo de datos de Google con las cláusulas modelo (3.3, 3.5).
7. Discriminación indirecta y validez de instrumentos y baremos (4.3).
8. Norma provincial de ejercicio profesional, matrícula y código de ética (5.2).
9. Quién carga instrumentos y quién revisa informes y reportes (5.3).
10. Supresión por anonimización, plazo de conservación, consentimientos, informes de IA y obligación de conservar de la profesional (6.3, D-09).
11. Texto definitivo del aviso y de la leyenda de la AAIP (7.4).
12. Licencias de los instrumentos (R15).

## Fuentes

Consultadas el 12/11/2026.

**Normas (InfoLEG y argentina.gob.ar)**

1. Ley 25.326 de Protección de los Datos Personales, texto actualizado (arts. 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 16, 19, 21, 25, 29, 31, 32 y 33): https://servicios.infoleg.gob.ar/infolegInternet/anexos/60000-64999/64790/texact.htm
2. Decreto 1558/2001, reglamentario de la Ley 25.326 (arts. 4, 5, 11, 12, 14, 16 y 25): https://servicios.infoleg.gob.ar/infolegInternet/anexos/70000-74999/70368/norma.htm
3. Ley 23.592 de Actos Discriminatorios, texto actualizado (art. 1): https://servicios.infoleg.gob.ar/infolegInternet/anexos/20000-24999/20465/texact.htm
4. Ley 23.277 de Ejercicio Profesional de la Psicología (arts. 1, 2, 4, 5 y 8): https://www.argentina.gob.ar/normativa/nacional/ley-23277-1985-20059/texto
5. Disposición DNPDP 60-E/2016 (países adecuados y cláusulas contractuales modelo): https://www.argentina.gob.ar/normativa/nacional/267922/texto
6. Resolución AAIP 14/2018 (información previa y leyenda de la AAIP), Boletín Oficial del 09/03/2018: https://www.boletinoficial.gob.ar/detalleAviso/primera/179914/20180309
7. Resolución AAIP 198/2023 (cláusulas contractuales modelo de la Red Iberoamericana), Boletín Oficial del 18/10/2023: https://www.boletinoficial.gob.ar/detalleAviso/primera/296189/20231018
8. Decreto 746/2017 (normas modificadas): https://www.argentina.gob.ar/normativa/nacional/decreto-746-2017-279940/normas-modificadas (texto consolidado no verificado; ver 1.4).

**AAIP**

9. Transferencias internacionales (listado de países adecuados y mecanismos): https://www.argentina.gob.ar/aaip/datospersonales/transferencias-internacionales
10. Obligaciones de los responsables de bases de datos personales: https://www.argentina.gob.ar/node/53779
11. Trámites de datos personales (inscripción en el Registro Nacional de Bases de Datos Personales): https://www.argentina.gob.ar/aaip/datospersonales/tramites

**Proveedor de IA**

12. Gemini API Additional Terms of Service (servicios pagos y no pagos, requisito de edad), vigentes desde el 23/03/2026: https://ai.google.dev/gemini-api/terms (redirige a https://aistudio.google.com/docs/terms)

**Documentos del proyecto**

13. [requerimientos.md](../requerimientos.md), [estado-implementacion.md](../estado-implementacion.md), [ADR 0001](../adr/0001-separacion-identidad-psicometria.md), [ADR 0004](../adr/0004-supresion-por-anonimizacion.md), [ADR 0006](../adr/0006-motor-de-evaluacion.md), [ADR 0007](../adr/0007-integracion-ia.md), [contratos-ia.md](../arquitectura/contratos-ia.md), [diccionario-gestion.md](../db/diccionario-gestion.md), [diccionario-ia-auditoria.md](../db/diccionario-ia-auditoria.md).
14. Código: `backend/src/TestRH.Application/IA/ClienteIAAnonimizador.cs`, `GuardarrailContenidoIA.cs`, `ServicioAnalisisIA.cs`; `backend/src/TestRH.Infrastructure/IA/ClienteIAGemini.cs`, `Provisorios.cs`; `backend/src/TestRH.Domain/Gestion/Postulacion.cs` (`ConsentimientoInformado`); `backend/src/TestRH.Application/Psicometria/EvaluacionService.cs` (`TextoConsentimientoVigente`, `AvisoValidez`); `frontend/src/paginas/RendirEvaluacionPage.tsx`.
