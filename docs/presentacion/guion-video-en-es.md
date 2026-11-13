# Guion del Video de Presentación (`YouTube` · 4:30 min · Inglés con subtítulos en castellano)

> **Requisitos de la cátedra cubiertos:** duración entre 4 y 5 minutos (~4:30 min), participación de los **3 integrantes** con **cámara encendida** mostrando su rostro durante toda la exposición, locución en **inglés** y archivo/texto listo para subtítulos en **castellano** (`.srt` o carga directa en YouTube Studio), más demostración de la aplicación en funcionamiento usando únicamente **datos ficticios**.

---

## 1. Reparto de bloques (total: 4 min 30 s)

| Tiempo | Integrante (en cámara) | Bloque / Tema |
|---|---|---|
| `00:00 – 01:30` | **Facundo Jáuregui** | Introducción, problema, principio rector, arquitectura y Módulo de Gestión (`M1`) en vivo |
| `01:30 – 03:00` | **Franco Barrabino** | Módulo de Evaluación (`M2`), motor determinístico, detectores de sesgo y contraste gráfico |
| `03:00 – 04:30` | **Lautaro Oporto** | Anonimización e IA (`M3`), reporte devolutivo al candidato (`M4`), derechos ARCO y cierre |

---

## 2. Guion hablado en inglés + subtítulos en castellano

### Bloque 1 — Facundo Jáuregui (`00:00 – 01:30`) · *Cámara visible + pantalla de Login / Gestión / Tablero*

- **00:00 – 00:25**
  - **EN:** *"Hello everyone. I am Facundo Jáuregui, and together with Franco Barrabino and Lautaro Oporto, we built TEST RH: a web platform for psychometric assessment assisted by artificial intelligence in personnel selection."*
  - **ES (subtítulo):** Hola a todos. Soy Facundo Jáuregui y junto con Franco Barrabino y Lautaro Oporto desarrollamos TEST RH: una plataforma web de evaluación psicométrica asistida por inteligencia artificial para selección de personal.

- **00:25 – 00:55**
  - **EN:** *"In traditional selection processes, tests are corrected manually on spreadsheets, audit trails are missing, response bias goes unnoticed, and candidates receive no feedback. Our core principle is clear: the system explains and provides evidence, while the recruiter makes the decision. We never output an 'approved' or 'rejected' verdict."*
  - **ES (subtítulo):** En la selección tradicional, los tests se corrigen a mano en planillas, falta trazabilidad, los sesgos pasan inadvertidos y el candidato no recibe devolución. Nuestro principio rector es claro: el sistema explica y aporta evidencia, mientras el reclutador decide. Nunca emitimos veredictos de «apto» o «no apto».

- **00:55 – 01:30** *(Mostrar login Admin/Empresa, puestos con perfil requerido y tablero comparativo)*
  - **EN:** *"I developed the Management module on ASP.NET Core, PostgreSQL, and React. It isolates data strictly per company using JWT claims and role authorization for Administrator, Company, Recruiter, and Candidate. Here we manage companies, job positions with expected percentile ranges, applications, recruitment boards using the Specification pattern, interview meetings with Observer notifications, and an audit log free of personal data leaks."*
  - **ES (subtítulo):** Desarrollé el módulo de Gestión en ASP.NET Core, PostgreSQL y React. Aísla estrictamente los datos por empresa mediante claims JWT y roles para Administrador, Empresa, Reclutador y Candidato. Aquí gestionamos empresas, puestos con rangos esperados en percentiles, postulaciones, tablero con el patrón Specification, reuniones con notificaciones Observer y una bitácora de auditoría sin fugas de datos personales.

---

### Bloque 2 — Franco Barrabino (`01:30 – 03:00`) · *Cámara visible + Cuestionarios, Rendición y Gráfico de Perfil*

- **01:30 – 02:00**
  - **EN:** *"Hi, I am Franco Barrabino, responsible for the Psychometric Evaluation module. Recruiters create or import versioned questionnaires and batteries, or share an access code so candidates can unlock an evaluation after accepting informed consent and AI disclosure."*
  - **ES (subtítulo):** Hola, soy Franco Barrabino, responsable del módulo de Evaluación Psicométrica. Los reclutadores crean o importan cuestionarios y baterías versionadas, o comparten un código de acceso para que el candidato desbloquee la evaluación tras aceptar el consentimiento informado y el aviso de uso de IA.

- **02:00 – 02:30** *(Mostrar rendición del candidato y envío definitivo)*
  - **EN:** *"Candidates can pause and resume without losing answers while latency is measured per item. Upon final submission, our deterministic engine applies Strategy, Template Method, and Factory Method to compute scores and percentiles with zero dependency on external AI services—verified against 20 manual test cases with zero discrepancies."*
  - **ES (subtítulo):** Los candidatos pueden pausar y retomar sin perder respuestas mientras se mide la latencia por ítem. Al enviar en forma definitiva, nuestro motor determinístico aplica Strategy, Template Method y Factory Method para calcular puntajes y percentiles sin depender de IA externa, validado con 20 casos manuales con cero discrepancias.

- **02:30 – 03:00** *(Mostrar perfil obtenido vs. perfil requerido y alertas de validez)*
  - **EN:** *"On the recruiter view, four Chain-of-Responsibility detectors flag social desirability, anomalous latency, mechanical patterns, or low consistency for professional review, alongside a visual chart comparing obtained scores against the job's required profile."*
  - **ES (subtítulo):** En la vista del reclutador, cuatro detectores en Chain of Responsibility alertan deseabilidad social, latencia anómala, patrón mecánico o baja consistencia para revisión profesional, junto con el gráfico comparativo frente al perfil requerido del puesto.

---

### Bloque 3 — Lautaro Oporto (`03:00 – 04:30`) · *Cámara visible + Informe IA, Reporte Devolutivo y Mis Datos*

- **03:00 – 03:35**
  - **EN:** *"Hello, I am Lautaro Oporto, and I built the Artificial Intelligence integration and data-rights workflows. Before calling any language model, a strict white-list Decorator removes all personal identifiers—only anonymized scores and percentiles leave our server."*
  - **ES (subtítulo):** Hola, soy Lautaro Oporto y desarrollé la integración de Inteligencia Artificial y flujos de privacidad. Antes de llamar a cualquier modelo de lenguaje, un Decorator de lista blanca elimina todo dato identificatorio: solo puntajes y percentiles anonimizados salen del servidor.

- **03:35 – 04:05** *(Mostrar informe para reclutador y reporte devolutivo del candidato)*
  - **EN:** *"Using an interchangeable Adapter pattern and guardrails against verdicts, the system generates a recruiter report with interview hypotheses in under 30 seconds—or degrades gracefully if the provider is offline. Meanwhile, candidates receive a constructive self-knowledge report after professional review, without revealing selection outcomes."*
  - **ES (subtítulo):** Mediante el patrón Adapter intercambiable y guardarraíles contra veredictos, el sistema genera un informe para el reclutador con guía de entrevista en menos de 30 segundos, o degrada sin romper la corrección si el proveedor cae. A su vez, el candidato recibe un reporte constructivo de autoconocimiento tras la revisión profesional, sin revelar resultados del proceso.

- **04:05 – 04:30** *(Mostrar Mis Datos y cierre de los 3)*
  - **EN:** *"Finally, candidates can export their data and request access, rectification, or anonymization under Law 25.326. Thank you very much for your attention."*
  - **ES (subtítulo):** Por último, los candidatos pueden exportar su información y solicitar acceso, rectificación o supresión por anonimización conforme a la Ley 25.326. Muchas gracias por su atención.
