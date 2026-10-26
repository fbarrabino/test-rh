import type { GuardarInstrumentoRequest, OpcionEntradaDto } from '../api/psicometria'

export const OPCIONES_LIKERT_BASE: OpcionEntradaDto[] = [
  { orden: 1, texto: 'Nunca', valor: 1 },
  { orden: 2, texto: 'A veces', valor: 2 },
  { orden: 3, texto: 'Frecuentemente', valor: 3 },
  { orden: 4, texto: 'Siempre', valor: 4 },
]

export const OPCIONES_SITUACIONALES_ABC: OpcionEntradaDto[] = [
  { orden: 1, texto: 'A. Primera alternativa de acción ante la situación.', valor: 2 },
  { orden: 2, texto: 'B. Segunda alternativa de acción ante la situación.', valor: 3 },
  { orden: 3, texto: 'C. Tercera alternativa de acción ante la situación.', valor: 1 },
]

export const INSTRUCCIONES_CUADERNILLO_IPV =
  'En las páginas siguientes encontrará cierto número de situaciones y de preguntas seguidas de tres respuestas posibles (A, B y C). Se le pide que escoja UNA SOLA alternativa para cada pregunta: la que de manera espontánea le parezca preferible. En este cuestionario no hay respuestas buenas ni malas; responda con sinceridad y sin detenerse demasiado tiempo en cada situación.'

export type PlantillaPuestoLocal = {
  codigo: string
  nombre: string
  puestoSugerido: string
  categoriaPuesto: string
  modalidad: string
  descripcion: string
  instruccionesSugeridas: string
  definicion: GuardarInstrumentoRequest
}

export const PLANTILLAS_PREDETERMINADAS_PUESTOS: PlantillaPuestoLocal[] = [
  {
    codigo: 'IPV-VENTAS',
    nombre: 'Inventario Situacional de Perfil Comercial y Persuasión',
    puestoSugerido: 'Ejecutivo Comercial / Ventas / Asesor de Cuentas',
    categoriaPuesto: 'Comercial y Ventas',
    modalidad: 'Situacional A / B / C (Estilo cuadernillo I.P.V)',
    descripcion:
      'Evalúa disposición general para la venta, persuasión, receptividad con el cliente, tolerancia a la frustración e iniciativa mediante situaciones prácticas con alternativas A, B y C.',
    instruccionesSugeridas: INSTRUCCIONES_CUADERNILLO_IPV,
    definicion: {
      codigo: 'IPV-VENTAS',
      nombre: 'Inventario Situacional de Perfil Comercial y Persuasión',
      tipoCorreccion: 'SUMA_SIMPLE',
      activo: true,
      dimensiones: [
        {
          codigo: 'PERS',
          nombre: 'Capacidad de persuasión y argumentación',
          baremos: [
            { puntajeDesde: 2, puntajeHasta: 3, percentil: 25, descriptor: 'En desarrollo' },
            { puntajeDesde: 4, puntajeHasta: 6, percentil: 80, descriptor: 'Consolidado' },
          ],
        },
        {
          codigo: 'RECEP',
          nombre: 'Receptividad y empatía con el cliente',
          baremos: [
            { puntajeDesde: 2, puntajeHasta: 3, percentil: 25, descriptor: 'En desarrollo' },
            { puntajeDesde: 4, puntajeHasta: 6, percentil: 80, descriptor: 'Consolidado' },
          ],
        },
        {
          codigo: 'COMBAT',
          nombre: 'Perseverancia y tolerancia a la frustración',
          baremos: [
            { puntajeDesde: 2, puntajeHasta: 3, percentil: 25, descriptor: 'En desarrollo' },
            { puntajeDesde: 4, puntajeHasta: 6, percentil: 85, descriptor: 'Alto' },
          ],
        },
        {
          codigo: 'AUTON',
          nombre: 'Iniciativa y autonomía comercial',
          baremos: [
            { puntajeDesde: 2, puntajeHasta: 3, percentil: 30, descriptor: 'Medio' },
            { puntajeDesde: 4, puntajeHasta: 6, percentil: 85, descriptor: 'Alto' },
          ],
        },
      ],
      items: [
        {
          orden: 1,
          enunciado:
            'B... tiene un proyecto importante para la promoción de un nuevo servicio y va a exponer su propuesta ante un Comité de Dirección escéptico. ¿Cuál de las siguientes cualidades le será más útil para persuadir a su auditorio?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Exponer los datos técnicos sin apartarse en ningún momento del guion previsto.',
              valor: 2,
            },
            {
              orden: 2,
              texto: 'B. Capacidad para adaptar su argumentación según las inquietudes y actitud del auditorio.',
              valor: 3,
            },
            {
              orden: 3,
              texto: 'C. Limitarse a entregar un folleto impreso para evitar interrupciones.',
              valor: 1,
            },
          ],
          claves: [{ dimensionCodigo: 'PERS', peso: 1, invertido: false }],
        },
        {
          orden: 2,
          enunciado:
            'Entre los siguientes perfiles de asesores comerciales, ¿cuál considera que tiene mayores probabilidades de lograr acuerdos sostenibles?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Quien presenta únicamente las últimas novedades del catálogo sin indagar demasiado.',
              valor: 2,
            },
            {
              orden: 2,
              texto: 'B. Quien procurando conocer el contexto de su cliente se interesa por sus necesidades reales.',
              valor: 3,
            },
            {
              orden: 3,
              texto: 'C. Quien presiona para cerrar la venta de inmediato sin escuchar objeciones.',
              valor: 1,
            },
          ],
          claves: [{ dimensionCodigo: 'RECEP', peso: 1, invertido: false }],
        },
        {
          orden: 3,
          enunciado:
            'S... se propone desarrollar una nueva cartera de cuentas en un sector exigente. Después de las primeras semanas advierte que los avances son más lentos de lo previsto. ¿Cuál será su reacción?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Pensando que ese rubro es inaccesible, abandonará la búsqueda por completo.',
              valor: 1,
            },
            {
              orden: 2,
              texto: 'B. Pedirá cambiar de sector de inmediato para no esforzarse en cuentas nuevas.',
              valor: 2,
            },
            {
              orden: 3,
              texto: 'C. Ajustará su estrategia de contacto y continuará sus esfuerzos con constancia.',
              valor: 3,
            },
          ],
          claves: [{ dimensionCodigo: 'COMBAT', peso: 1, invertido: false }],
        },
        {
          orden: 4,
          enunciado:
            'Durante una negociación comercial, la contraparte plantea una objeción firme sobre el plazo de implementación. ¿Qué actitud adoptará M...?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Dar por caída la operación ante la primera diferencia de criterio.',
              valor: 1,
            },
            {
              orden: 2,
              texto: 'B. Proponer alternativas de entregas parciales que den seguridad a ambas partes.',
              valor: 3,
            },
            {
              orden: 3,
              texto: 'C. Prometer un plazo imposible de cumplir solo para salir del paso.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'PERS', peso: 1, invertido: false }],
        },
        {
          orden: 5,
          enunciado:
            'Un cliente se comunica molesto porque hubo un malentendido con las condiciones de una entrega. ¿Qué hará R... en primer lugar?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Escuchar con atención el planteo del cliente, clarificar el punto y gestionar una solución concreta.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Discutir con el cliente para demostrarle que no leyó las condiciones.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Derivarlo a otra oficina sin interiorizarse en lo ocurrido.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'RECEP', peso: 1, invertido: false }],
        },
        {
          orden: 6,
          enunciado:
            'T... es un profesional comercial que dispone de una mañana libre imprevista porque se reprogramó una reunión. ¿Cómo cree usted que la aprovechará?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Realizará el balance de su agenda semanal y contactará prospectos pendientes.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Esperará sin hacer nada hasta que su supervisor le indique una tarea.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Ordenará únicamente archivos antiguos sin relevancia actual.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'AUTON', peso: 1, invertido: false }],
        },
        {
          orden: 7,
          enunciado:
            'P... participa en una licitación competitiva y, pese a haber preparado una buena carpeta, no resulta adjudicado en esa oportunidad. ¿Cuál es su reacción más probable?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Solicitar retroalimentación técnica para fortalecer la próxima presentación.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Pensar que nunca vale la pena presentarse a licitaciones.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Quejarse informalmente sin analizar qué puntos podían mejorarse.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'COMBAT', peso: 1, invertido: false }],
        },
        {
          orden: 8,
          enunciado:
            'Se envía a G... a abrir relaciones comerciales en una región nueva que aún no conoce. ¿Cuál será su actitud inicial?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Investigar las costumbres comerciales locales y generar una red propia de contactos.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Limitarse a los contactos estrictamente mínimos esperando regresar pronto.',
              valor: 2,
            },
            {
              orden: 3,
              texto: 'C. Posponer todas las visitas por falta de entusiasmo.',
              valor: 1,
            },
          ],
          claves: [{ dimensionCodigo: 'AUTON', peso: 1, invertido: false }],
        },
      ],
      umbrales: [{ tipo: 'DeseabilidadSocialMax', valor: 0.8 }],
    },
  },
  {
    codigo: 'LID-EQUIPOS',
    nombre: 'Cuestionario Situacional de Liderazgo y Coordinación de Equipos',
    puestoSugerido: 'Líder de Equipo / Coordinador / Supervisor / Jefe de Área',
    categoriaPuesto: 'Liderazgo y Supervisión',
    modalidad: 'Situacional A / B / C (Estilo cuadernillo)',
    descripcion:
      'Evalúa estilo de conducción, equidad en la toma de decisiones, resolución constructiva de desacuerdos y formación de colaboradores.',
    instruccionesSugeridas: INSTRUCCIONES_CUADERNILLO_IPV,
    definicion: {
      codigo: 'LID-EQUIPOS',
      nombre: 'Cuestionario Situacional de Liderazgo y Coordinación de Equipos',
      tipoCorreccion: 'SUMA_SIMPLE',
      activo: true,
      dimensiones: [
        {
          codigo: 'COND',
          nombre: 'Conducción adaptativa y criterio directivo',
          baremos: [
            { puntajeDesde: 2, puntajeHasta: 3, percentil: 25, descriptor: 'En desarrollo' },
            { puntajeDesde: 4, puntajeHasta: 6, percentil: 80, descriptor: 'Consolidado' },
          ],
        },
        {
          codigo: 'RESOL',
          nombre: 'Mediación y resolución de conflictos',
          baremos: [
            { puntajeDesde: 2, puntajeHasta: 3, percentil: 25, descriptor: 'En desarrollo' },
            { puntajeDesde: 4, puntajeHasta: 6, percentil: 85, descriptor: 'Alto' },
          ],
        },
        {
          codigo: 'DELEG',
          nombre: 'Planificación y desarrollo del equipo',
          baremos: [
            { puntajeDesde: 2, puntajeHasta: 3, percentil: 30, descriptor: 'Medio' },
            { puntajeDesde: 4, puntajeHasta: 6, percentil: 85, descriptor: 'Alto' },
          ],
        },
      ],
      items: [
        {
          orden: 1,
          enunciado:
            'E... ha sido nombrado recientemente para un puesto que implica responsabilidades de coordinación sobre un equipo heterogéneo. ¿Qué actitud tomará probablemente frente a sus colaboradores?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Adecuar su forma de coordinar según la experiencia de las personas y las circunstancias del proyecto.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Imponer un esquema rígido e inflexible sin escuchar al equipo.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Dejarse guiar únicamente por la improvisación del momento.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'COND', peso: 1, invertido: false }],
        },
        {
          orden: 2,
          enunciado:
            'M... debe incorporar a una persona que se encargará de coordinar un servicio clave. Teniendo en cuenta que tendrá responsabilidades jerárquicas, ¿a cuál de las siguientes cualidades dará mayor importancia?',
          esDeseabilidadSocial: false,
          opciones: [
            { orden: 1, texto: 'A. Imponer autoridad sin admitir sugerencias.', valor: 1 },
            { orden: 2, texto: 'B. Ser persuasivo y comunicativo con el equipo.', valor: 2 },
            {
              orden: 3,
              texto: 'C. Actuar con equidad, criterio justo y claridad en los objetivos.',
              valor: 3,
            },
          ],
          claves: [{ dimensionCodigo: 'COND', peso: 1, invertido: false }],
        },
        {
          orden: 3,
          enunciado:
            'T... trabaja en una empresa y ha propuesto algunos cambios en la organización del trabajo que generan críticas en parte de sus colegas. ¿Cuál será la reacción de T...?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Explicar los fundamentos técnicos ante sus colegas y abrir un espacio para evaluar ajustes reales.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Desestimar cualquier opinión ajena sin escuchar razones.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Retirar la propuesta inmediatamente al primer comentario adverso.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'RESOL', peso: 1, invertido: false }],
        },
        {
          orden: 4,
          enunciado:
            'En una reunión de proyecto, L... advierte que dos áreas mantienen posturas contrapuestas que bloquean un lanzamiento. ¿Qué hará L...?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Evitar intervenir esperando que el tiempo diluya el desacuerdo.',
              valor: 1,
            },
            {
              orden: 2,
              texto: 'B. Facilitar el intercambio identificando el objetivo común y acordando compromisos verificables.',
              valor: 3,
            },
            {
              orden: 3,
              texto: 'C. Tomar partido impulsivamente sin escuchar a una de las áreas.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'RESOL', peso: 1, invertido: false }],
        },
        {
          orden: 5,
          enunciado:
            'N... tiene que elegir un plan de capacitación para las personas de su departamento. Desearía una formación interesante para todos, pero a la vez eficaz y aplicable. ¿Qué elegirá?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Un plan organizado en función de las necesidades reales del sector y con seguimiento práctico.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Charlas aisladas sin relación con las tareas del puesto.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Un curso teórico estándar sin contemplar el nivel de cada participante.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'DELEG', peso: 1, invertido: false }],
        },
        {
          orden: 6,
          enunciado:
            'Cuando un integrante nuevo del equipo comete un error operativo durante su etapa de aprendizaje, ¿cuál es, a su modo de ver, la mejor reacción del coordinador?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Sancionarlo severamente sin explicarle la causa del problema.',
              valor: 1,
            },
            {
              orden: 2,
              texto: 'B. Explicarle el impacto del procedimiento situándolo en su contexto y acordar cómo prevenirlo.',
              valor: 3,
            },
            {
              orden: 3,
              texto: 'C. Hacer el trabajo por él sin darle devolución alguna.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'DELEG', peso: 1, invertido: false }],
        },
      ],
      umbrales: [{ tipo: 'DeseabilidadSocialMax', valor: 0.8 }],
    },
  },
  {
    codigo: 'ATC-SERVICIO',
    nombre: 'Cuestionario Situacional de Atención al Público y Trato Interpersonal',
    puestoSugerido: 'Atención al Cliente / Soporte / Recepción / Asistencia',
    categoriaPuesto: 'Atención al Cliente y Soporte',
    modalidad: 'Situacional A / B / C (Estilo cuadernillo)',
    descripcion:
      'Evalúa claridad comunicativa, empatía, colaboración y manejo sereno de situaciones de tensión en puestos de trato directo.',
    instruccionesSugeridas: INSTRUCCIONES_CUADERNILLO_IPV,
    definicion: {
      codigo: 'ATC-SERVICIO',
      nombre: 'Cuestionario Situacional de Atención al Público y Trato Interpersonal',
      tipoCorreccion: 'SUMA_SIMPLE',
      activo: true,
      dimensiones: [
        {
          codigo: 'EMPAT',
          nombre: 'Escucha activa y calidez interpersonal',
          baremos: [
            { puntajeDesde: 2, puntajeHasta: 3, percentil: 25, descriptor: 'En desarrollo' },
            { puntajeDesde: 4, puntajeHasta: 6, percentil: 85, descriptor: 'Alto' },
          ],
        },
        {
          codigo: 'TEMPL',
          nombre: 'Autocontrol y diplomacia ante tensión',
          baremos: [
            { puntajeDesde: 2, puntajeHasta: 3, percentil: 25, descriptor: 'En desarrollo' },
            { puntajeDesde: 4, puntajeHasta: 6, percentil: 85, descriptor: 'Alto' },
          ],
        },
      ],
      items: [
        {
          orden: 1,
          enunciado:
            'R... tiene que explicar un trámite o sistema informático a personas que no tienen conocimientos previos en ese tema. ¿Cuál de las siguientes alternativas le planteará menos inconvenientes?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Utilizar un vocabulario comprensible para todos y verificar con ejemplos que haya quedado claro.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Emplear jerga técnica compleja sin detenerse en consultas.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Derivar la explicación para no tener que responder preguntas.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'EMPAT', peso: 1, invertido: false }],
        },
        {
          orden: 2,
          enunciado:
            'Un compañero recién incorporado solicita orientación a X... sobre un circuito administrativo en un día de bastante trabajo. ¿Qué hará X...?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Orientarlo con buena disposición indicándole los pasos clave para que no quede bloqueado.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Decirle bruscamente que busque la respuesta por su cuenta.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Postergar la ayuda indefinidamente sin mirarlo.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'EMPAT', peso: 1, invertido: false }],
        },
        {
          orden: 3,
          enunciado:
            'Durante una jornada de alta demanda en recepción, un visitante manifiesta su impaciencia de forma poco cortés por una demora ajena al sector. ¿Cuál será la reacción de D...?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Mantener la serenidad, brindarle información precisa sobre el estado de su gestión y ofrecer una alternativa.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Confrontar en voz alta con el visitante frente al resto de la sala.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Retirarse del puesto de atención dejando a la persona sin respuesta.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'TEMPL', peso: 1, invertido: false }],
        },
        {
          orden: 4,
          enunciado:
            'F... recibe un producto o expediente con un error de carga proveniente de otra sucursal y debe gestionarlo antes del cierre. ¿De qué forma se comportará?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Dejará constancia clara del caso y se comunicará con el área correspondiente para destrabarlo a tiempo.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Guardará el expediente en un cajón sin avisar a nadie.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Se limitará a quejarse con quienes tiene alrededor sin iniciar la gestión.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'TEMPL', peso: 1, invertido: false }],
        },
      ],
      umbrales: [{ tipo: 'DeseabilidadSocialMax', valor: 0.8 }],
    },
  },
  {
    codigo: 'ANA-GESTION',
    nombre: 'Cuestionario Situacional de Perfil Analítico y Gestión Operativa',
    puestoSugerido: 'Analista Funcional / Sistemas / Administración / Control de Gestión',
    categoriaPuesto: 'Analítico, Técnico y Administrativo',
    modalidad: 'Situacional A / B / C (Estilo cuadernillo)',
    descripcion:
      'Evalúa rigor metodológico, previsión, análisis previo y organización operativa para puestos técnicos, administrativos y de sistemas.',
    instruccionesSugeridas: INSTRUCCIONES_CUADERNILLO_IPV,
    definicion: {
      codigo: 'ANA-GESTION',
      nombre: 'Cuestionario Situacional de Perfil Analítico y Gestión Operativa',
      tipoCorreccion: 'SUMA_SIMPLE',
      activo: true,
      dimensiones: [
        {
          codigo: 'METOD',
          nombre: 'Rigor metodológico y previsión',
          baremos: [
            { puntajeDesde: 2, puntajeHasta: 3, percentil: 25, descriptor: 'En desarrollo' },
            { puntajeDesde: 4, puntajeHasta: 6, percentil: 85, descriptor: 'Alto' },
          ],
        },
        {
          codigo: 'PLANIF',
          nombre: 'Organización y resolución operativa',
          baremos: [
            { puntajeDesde: 2, puntajeHasta: 3, percentil: 25, descriptor: 'En desarrollo' },
            { puntajeDesde: 4, puntajeHasta: 6, percentil: 85, descriptor: 'Alto' },
          ],
        },
      ],
      items: [
        {
          orden: 1,
          enunciado:
            'C... está realizando una tarea técnica compleja y, al llegar a la mitad del proceso, advierte que existe riesgo de error si no revisa un parámetro previo. ¿Cuál será su decisión?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Verificar el parámetro y ajustar el procedimiento a tiempo para asegurar un resultado confiable.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Continuar sin revisar esperando que nadie note la diferencia.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Abandonar definitivamente la tarea sin consultar a su equipo.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'METOD', peso: 1, invertido: false }],
        },
        {
          orden: 2,
          enunciado:
            'D... debe preparar un proyecto para un área con la que nunca ha trabajado antes. Para organizarse adecuadamente, ¿qué cree usted que hará en primer lugar?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Analizar la documentación disponible y relevar los requerimientos clave con los referentes del sector.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Improvisar sobre la marcha sin informarse previamente.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Copiar un informe antiguo sin verificar si aplica al caso actual.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'METOD', peso: 1, invertido: false }],
        },
        {
          orden: 3,
          enunciado:
            'R... ha de exponer un proyecto técnico ante un colega de otra especialidad. Para que R... pueda hacerse comprender con eficacia por su interlocutor, es preferible que:',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. Conozca los antecedentes del proyecto y estructure los puntos clave con orden y claridad.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. Presente datos desordenados sin contexto previo.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. Omita las conclusiones principales del análisis.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'PLANIF', peso: 1, invertido: false }],
        },
        {
          orden: 4,
          enunciado:
            'El responsable de un área técnica dispone de recursos acotados para lanzar una mejora operativa. ¿En cuál de los siguientes aspectos priorizará el esfuerzo inicial?',
          esDeseabilidadSocial: false,
          opciones: [
            {
              orden: 1,
              texto: 'A. En relevar las necesidades reales de los usuarios y validar el funcionamiento del proceso crítico.',
              valor: 3,
            },
            {
              orden: 2,
              texto: 'B. En aspectos puramente accesorios sin probar el circuito principal.',
              valor: 1,
            },
            {
              orden: 3,
              texto: 'C. En postergar toda decisión hasta el año siguiente.',
              valor: 2,
            },
          ],
          claves: [{ dimensionCodigo: 'PLANIF', peso: 1, invertido: false }],
        },
      ],
      umbrales: [{ tipo: 'DeseabilidadSocialMax', valor: 0.8 }],
    },
  },
]
