using TestRH.Domain.Psicometria;

namespace TestRH.Application.Psicometria;

public sealed record PlantillaPredeterminadaDto(
    string Codigo,
    string Nombre,
    string PuestoSugerido,
    string CategoriaPuesto,
    string Modalidad,
    string Descripcion,
    string InstruccionesSugeridas,
    int CantidadDimensiones,
    int CantidadItems,
    IReadOnlyList<string> DimensionesNombres,
    bool YaInstalado,
    Guid? InstrumentoIdInstalado,
    GuardarInstrumentoRequest Definicion);

/// <summary>
/// Catálogo de tests predeterminados por perfil de puesto (inspirados en formato situacional A/B/C de cuadernillo,
/// con reactivos originales/ficticios elaborados para evaluación laboral).
/// </summary>
public static class PlantillasPredeterminadasPsicometria
{
    public const string InstruccionesCuadernilloSituacional =
        "En las páginas siguientes encontrará una serie de situaciones laborales y cotidianas seguidas de tres alternativas posibles (A, B y C). " +
        "Escoja UNA SOLA alternativa para cada situación: la que de manera espontánea le parezca preferible o más probable. " +
        "No hay respuestas buenas ni malas; responda con sinceridad y sin detenerse demasiado tiempo en cada pregunta.";

    public static IReadOnlyList<PlantillaPredeterminadaDto> ObtenerTodas(
        IReadOnlyDictionary<string, Guid>? instaladosPorCodigo = null)
    {
        var definiciones = CrearDefiniciones();
        return definiciones
            .Select(d =>
            {
                Guid? idInstalado = null;
                var instalado = instaladosPorCodigo is not null &&
                                instaladosPorCodigo.TryGetValue(d.Definicion.Codigo, out var guid) &&
                                (idInstalado = guid) != Guid.Empty;

                return d with
                {
                    YaInstalado = instalado,
                    InstrumentoIdInstalado = idInstalado,
                };
            })
            .ToList();
    }

    private static IReadOnlyList<PlantillaPredeterminadaDto> CrearDefiniciones() =>
    [
        CrearPlantillaComercialIpv(),
        CrearPlantillaLiderazgoSituacional(),
        CrearPlantillaAtencionCliente(),
        CrearPlantillaAnaliticoOperativo(),
    ];

    private static PlantillaPredeterminadaDto CrearPlantillaComercialIpv()
    {
        var def = new GuardarInstrumentoRequest(
            Codigo: "IPV-VENTAS",
            Nombre: "Inventario Situacional de Perfil Comercial y Persuasión",
            TipoCorreccion: TiposCorreccion.SumaSimple,
            Activo: true,
            Dimensiones:
            [
                new DimensionEntradaDto("PERS", "Capacidad de persuasión y argumentación", [
                    new BaremoDto(2m, 3m, 25m, "En desarrollo"),
                    new BaremoDto(4m, 6m, 80m, "Consolidado"),
                ]),
                new DimensionEntradaDto("RECEP", "Receptividad y empatía con el cliente", [
                    new BaremoDto(2m, 3m, 25m, "En desarrollo"),
                    new BaremoDto(4m, 6m, 80m, "Consolidado"),
                ]),
                new DimensionEntradaDto("COMBAT", "Perseverancia y tolerancia a la frustración", [
                    new BaremoDto(2m, 3m, 25m, "En desarrollo"),
                    new BaremoDto(4m, 6m, 85m, "Alto"),
                ]),
                new DimensionEntradaDto("AUTON", "Iniciativa y autonomía comercial", [
                    new BaremoDto(2m, 3m, 30m, "Medio"),
                    new BaremoDto(4m, 6m, 85m, "Alto"),
                ]),
            ],
            Items:
            [
                new ItemEntradaDto(
                    Orden: 1,
                    Enunciado: "B... tiene un proyecto importante para la promoción de un nuevo servicio y va a exponer su propuesta ante un Comité de Dirección escéptico. ¿Cuál de las siguientes cualidades le será más útil para persuadir a su auditorio?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Exponer los datos técnicos sin apartarse en ningún momento del guion previsto.", 2m),
                        new OpcionEntradaDto(2, "B. Capacidad para adaptar su argumentación según las inquietudes y actitud del auditorio.", 3m),
                        new OpcionEntradaDto(3, "C. Limitarse a entregar un folleto impreso para evitar interrupciones.", 1m),
                    ],
                    Claves: [new ClaveEntradaDto("PERS", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 2,
                    Enunciado: "Entre los siguientes perfiles de asesores comerciales, ¿cuál considera que tiene mayores probabilidades de lograr acuerdos sostenibles?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Quien presenta únicamente las últimas novedades del catálogo sin indagar demasiado.", 2m),
                        new OpcionEntradaDto(2, "B. Quien procurando conocer el contexto de su cliente se interesa por sus necesidades reales.", 3m),
                        new OpcionEntradaDto(3, "C. Quien presiona para cerrar la venta de inmediato sin escuchar objeciones.", 1m),
                    ],
                    Claves: [new ClaveEntradaDto("RECEP", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 3,
                    Enunciado: "S... se propone desarrollar una nueva cartera de cuentas en un sector exigente. Después de las primeras semanas advierte que los avances son más lentos de lo previsto. ¿Cuál será su reacción?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Pensando que ese rubro es inaccesible, abandonará la búsqueda por completo.", 1m),
                        new OpcionEntradaDto(2, "B. Pedirá cambiar de sector de inmediato para no esforzarse en cuentas nuevas.", 2m),
                        new OpcionEntradaDto(3, "C. Ajustará su estrategia de contacto y continuará sus esfuerzos con constancia.", 3m),
                    ],
                    Claves: [new ClaveEntradaDto("COMBAT", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 4,
                    Enunciado: "Durante una negociación comercial, la contraparte plantea una objeción firme sobre el plazo de implementación. ¿Qué actitud adoptará M...?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Dar por caída la operación ante la primera diferencia de criterio.", 1m),
                        new OpcionEntradaDto(2, "B. Proponer alternativas de entregas parciales que den seguridad a ambas partes.", 3m),
                        new OpcionEntradaDto(3, "C. Prometer un plazo imposible de cumplir solo para salir del paso.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("PERS", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 5,
                    Enunciado: "Un cliente se comunica molesto porque hubo un malentendido con las condiciones de una entrega. ¿Qué hará R... en primer lugar?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Escuchar con atención el planteo del cliente, clarificar el punto y gestionar una solución concreta.", 3m),
                        new OpcionEntradaDto(2, "B. Discutir con el cliente para demostrarle que no leyó las condiciones.", 1m),
                        new OpcionEntradaDto(3, "C. Derivarlo a otra oficina sin interiorizarse en lo ocurrido.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("RECEP", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 6,
                    Enunciado: "T... es un profesional comercial que dispone de una mañana libre imprevista porque se reprogramó una reunión. ¿Cómo cree usted que la aprovechará?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Realizará el balance de su agenda semanal y contactará prospectos pendientes.", 3m),
                        new OpcionEntradaDto(2, "B. Esperará sin hacer nada hasta que su supervisor le indique una tarea.", 1m),
                        new OpcionEntradaDto(3, "C. Ordenará únicamente archivos antiguos sin relevancia actual.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("AUTON", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 7,
                    Enunciado: "P... participa en una licitación competitiva y, pese a haber preparado una buena carpeta, no resulta adjudicado en esa oportunidad. ¿Cuál es su reacción más probable?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Solicitar retroalimentación técnica para fortalecer la próxima presentación.", 3m),
                        new OpcionEntradaDto(2, "B. Pensar que nunca vale la pena presentarse a licitaciones.", 1m),
                        new OpcionEntradaDto(3, "C. Quejarse informalmente sin analizar qué puntos podían mejorarse.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("COMBAT", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 8,
                    Enunciado: "Se envía a G... a abrir relaciones comerciales en una región nueva que aún no conoce. ¿Cuál será su actitud inicial?",
                    EsDeseabilidadSocial: true,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Investigar las costumbres comerciales locales y generar una red propia de contactos.", 3m),
                        new OpcionEntradaDto(2, "B. Limitarse a los contactos estrictamente mínimos esperando regresar pronto.", 2m),
                        new OpcionEntradaDto(3, "C. Posponer todas las visitas por falta de entusiasmo.", 1m),
                    ],
                    Claves: [new ClaveEntradaDto("AUTON", 1m, false)]),
            ],
            Umbrales: [new UmbralValidezDto(TiposUmbralValidez.DeseabilidadSocial, 0.80m), new UmbralValidezDto(TiposUmbralValidez.ConsistenciaDifMax, 0.50m), new UmbralValidezDto(TiposUmbralValidez.LatenciaMinMs, 1500m), new UmbralValidezDto(TiposUmbralValidez.LatenciaPropMax, 0.30m), new UmbralValidezDto(TiposUmbralValidez.PatronLongitudMax, 5m)]);

        return new PlantillaPredeterminadaDto(
            Codigo: def.Codigo,
            Nombre: def.Nombre,
            PuestoSugerido: "Ejecutivo Comercial / Ventas / Asesor de Cuentas",
            CategoriaPuesto: "Comercial y Ventas",
            Modalidad: "Situacional A / B / C (Estilo cuadernillo I.P.V)",
            Descripcion: "Evalúa disposición comercial, persuasión, empatía con el cliente, tolerancia a la frustración e iniciativa mediante situaciones prácticas con 3 alternativas (A, B, C).",
            InstruccionesSugeridas: InstruccionesCuadernilloSituacional,
            CantidadDimensiones: def.Dimensiones.Count,
            CantidadItems: def.Items.Count,
            DimensionesNombres: def.Dimensiones.Select(d => d.Nombre).ToList(),
            YaInstalado: false,
            InstrumentoIdInstalado: null,
            Definicion: def);
    }

    private static PlantillaPredeterminadaDto CrearPlantillaLiderazgoSituacional()
    {
        var def = new GuardarInstrumentoRequest(
            Codigo: "LID-EQUIPOS",
            Nombre: "Cuestionario Situacional de Liderazgo y Coordinación de Equipos",
            TipoCorreccion: TiposCorreccion.SumaSimple,
            Activo: true,
            Dimensiones:
            [
                new DimensionEntradaDto("COND", "Conducción adaptativa y criterio directivo", [
                    new BaremoDto(2m, 3m, 25m, "En desarrollo"),
                    new BaremoDto(4m, 6m, 80m, "Consolidado"),
                ]),
                new DimensionEntradaDto("RESOL", "Mediación y resolución de conflictos", [
                    new BaremoDto(2m, 3m, 25m, "En desarrollo"),
                    new BaremoDto(4m, 6m, 85m, "Alto"),
                ]),
                new DimensionEntradaDto("DELEG", "Planificación y desarrollo del equipo", [
                    new BaremoDto(2m, 3m, 30m, "Medio"),
                    new BaremoDto(4m, 6m, 85m, "Alto"),
                ]),
            ],
            Items:
            [
                new ItemEntradaDto(
                    Orden: 1,
                    Enunciado: "E... ha sido nombrado recientemente para un puesto que implica responsabilidades de coordinación sobre un equipo heterogéneo. ¿Qué actitud tomará probablemente frente a sus colaboradores?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Adecuar su forma de coordinar según la experiencia de las personas y las circunstancias del proyecto.", 3m),
                        new OpcionEntradaDto(2, "B. Imponer un esquema rígido e inflexible sin escuchar al equipo.", 1m),
                        new OpcionEntradaDto(3, "C. Dejarse guiar únicamente por la improvisación del momento.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("COND", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 2,
                    Enunciado: "M... debe incorporar a una persona que se encargará de coordinar un servicio clave. Teniendo en cuenta que tendrá responsabilidades jerárquicas, ¿a cuál de las siguientes cualidades dará mayor importancia?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Imponer autoridad sin admitir sugerencias.", 1m),
                        new OpcionEntradaDto(2, "B. Ser persuasivo y comunicativo con el equipo.", 2m),
                        new OpcionEntradaDto(3, "C. Actuar con equidad, criterio justo y claridad en los objetivos.", 3m),
                    ],
                    Claves: [new ClaveEntradaDto("COND", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 3,
                    Enunciado: "T... trabaja en una empresa y ha propuesto algunos cambios en la organización del trabajo que generan críticas en parte de sus colegas. ¿Cuál será la reacción de T...?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Explicar los fundamentos técnicos ante sus colegas y abrir un espacio para evaluar ajustes reales.", 3m),
                        new OpcionEntradaDto(2, "B. Desestimar cualquier opinión ajena sin escuchar razones.", 1m),
                        new OpcionEntradaDto(3, "C. Retirar la propuesta inmediatamente al primer comentario adverso.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("RESOL", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 4,
                    Enunciado: "En una reunión de proyecto, L... advierte que dos áreas mantienen posturas contrapuestas que bloquean un lanzamiento. ¿Qué hará L...?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Evitar intervenir esperando que el tiempo diluya el desacuerdo.", 1m),
                        new OpcionEntradaDto(2, "B. Facilitar el intercambio identificando el objetivo común y acordando compromisos verificables.", 3m),
                        new OpcionEntradaDto(3, "C. Tomar partido impulsivamente sin escuchar a una de las áreas.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("RESOL", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 5,
                    Enunciado: "N... tiene que elegir un plan de capacitación para las personas de su departamento. Desearía una formación interesante para todos, pero a la vez eficaz y aplicable. ¿Qué elegirá?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Un plan organizado en función de las necesidades reales del sector y con seguimiento práctico.", 3m),
                        new OpcionEntradaDto(2, "B. Charlas aisladas sin relación con las tareas del puesto.", 1m),
                        new OpcionEntradaDto(3, "C. Un curso teórico estándar sin contemplar el nivel de cada participante.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("DELEG", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 6,
                    Enunciado: "Cuando un integrante nuevo del equipo comete un error operativo durante su etapa de aprendizaje, ¿cuál es, a su modo de ver, la mejor reacción del coordinador?",
                    EsDeseabilidadSocial: true,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Sancionarlo severamente sin explicarle la causa del problema.", 1m),
                        new OpcionEntradaDto(2, "B. Explicarle el impacto del procedimiento situándolo en su contexto y acordar cómo prevenirlo.", 3m),
                        new OpcionEntradaDto(3, "C. Hacer el trabajo por él sin darle devolución alguna.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("DELEG", 1m, false)]),
            ],
            Umbrales: [new UmbralValidezDto(TiposUmbralValidez.DeseabilidadSocial, 0.80m), new UmbralValidezDto(TiposUmbralValidez.ConsistenciaDifMax, 0.50m), new UmbralValidezDto(TiposUmbralValidez.LatenciaMinMs, 1500m), new UmbralValidezDto(TiposUmbralValidez.LatenciaPropMax, 0.30m), new UmbralValidezDto(TiposUmbralValidez.PatronLongitudMax, 5m)]);

        return new PlantillaPredeterminadaDto(
            Codigo: def.Codigo,
            Nombre: def.Nombre,
            PuestoSugerido: "Líder de Equipo / Coordinador / Supervisor / Jefe de Área",
            CategoriaPuesto: "Liderazgo y Supervisión",
            Modalidad: "Situacional A / B / C (Estilo cuadernillo)",
            Descripcion: "Evalúa estilo de mando, equidad, resolución de desacuerdos, delegación y formación de equipos a través de situaciones de gestión.",
            InstruccionesSugeridas: InstruccionesCuadernilloSituacional,
            CantidadDimensiones: def.Dimensiones.Count,
            CantidadItems: def.Items.Count,
            DimensionesNombres: def.Dimensiones.Select(d => d.Nombre).ToList(),
            YaInstalado: false,
            InstrumentoIdInstalado: null,
            Definicion: def);
    }

    private static PlantillaPredeterminadaDto CrearPlantillaAtencionCliente()
    {
        var def = new GuardarInstrumentoRequest(
            Codigo: "ATC-SERVICIO",
            Nombre: "Cuestionario Situacional de Atención al Público y Trato Interpersonal",
            TipoCorreccion: TiposCorreccion.SumaSimple,
            Activo: true,
            Dimensiones:
            [
                new DimensionEntradaDto("EMPAT", "Escucha activa y calidez interpersonal", [
                    new BaremoDto(2m, 3m, 25m, "En desarrollo"),
                    new BaremoDto(4m, 6m, 85m, "Alto"),
                ]),
                new DimensionEntradaDto("TEMPL", "Autocontrol y diplomacia ante tensión", [
                    new BaremoDto(2m, 3m, 25m, "En desarrollo"),
                    new BaremoDto(4m, 6m, 85m, "Alto"),
                ]),
            ],
            Items:
            [
                new ItemEntradaDto(
                    Orden: 1,
                    Enunciado: "R... tiene que explicar un trámite o sistema informático a personas que no tienen conocimientos previos en ese tema. ¿Cuál de las siguientes alternativas le planteará menos inconvenientes?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Utilizar un vocabulario comprensible para todos y verificar con ejemplos que haya quedado claro.", 3m),
                        new OpcionEntradaDto(2, "B. Emplear jerga técnica compleja sin detenerse en consultas.", 1m),
                        new OpcionEntradaDto(3, "C. Derivar la explicación para no tener que responder preguntas.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("EMPAT", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 2,
                    Enunciado: "Un compañero recién incorporado solicita orientación a X... sobre un circuito administrativo en un día de bastante trabajo. ¿Qué hará X...?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Orientarlo con buena disposición indicándole los pasos clave para que no quede bloqueado.", 3m),
                        new OpcionEntradaDto(2, "B. Decirle bruscamente que busque la respuesta por su cuenta.", 1m),
                        new OpcionEntradaDto(3, "C. Postergar la ayuda indefinidamente sin mirarlo.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("EMPAT", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 3,
                    Enunciado: "Durante una jornada de alta demanda en recepción, un visitante manifiesta su impaciencia de forma poco cortés por una demora ajena al sector. ¿Cuál será la reacción de D...?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Mantener la serenidad, brindarle información precisa sobre el estado de su gestión y ofrecer una alternativa.", 3m),
                        new OpcionEntradaDto(2, "B. Confrontar en voz alta con el visitante frente al resto de la sala.", 1m),
                        new OpcionEntradaDto(3, "C. Retirarse del puesto de atención dejando a la persona sin respuesta.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("TEMPL", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 4,
                    Enunciado: "F... recibe un producto o expediente con un error de carga proveniente de otra sucursal y debe gestionarlo antes del cierre. ¿De qué forma se comportará?",
                    EsDeseabilidadSocial: true,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Dejará constancia clara del caso y se comunicará con el área correspondiente para destrabarlo a tiempo.", 3m),
                        new OpcionEntradaDto(2, "B. Guardará el expediente en un cajón sin avisar a nadie.", 1m),
                        new OpcionEntradaDto(3, "C. Se limitará a quejarse con quienes tiene alrededor sin iniciar la gestión.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("TEMPL", 1m, false)]),
            ],
            Umbrales: [new UmbralValidezDto(TiposUmbralValidez.DeseabilidadSocial, 0.80m), new UmbralValidezDto(TiposUmbralValidez.ConsistenciaDifMax, 0.50m), new UmbralValidezDto(TiposUmbralValidez.LatenciaMinMs, 1500m), new UmbralValidezDto(TiposUmbralValidez.LatenciaPropMax, 0.30m), new UmbralValidezDto(TiposUmbralValidez.PatronLongitudMax, 5m)]);

        return new PlantillaPredeterminadaDto(
            Codigo: def.Codigo,
            Nombre: def.Nombre,
            PuestoSugerido: "Atención al Cliente / Soporte / Recepción / Asistencia",
            CategoriaPuesto: "Atención al Cliente y Soporte",
            Modalidad: "Situacional A / B / C (Estilo cuadernillo)",
            Descripcion: "Evalúa claridad comunicativa, empatía, colaboración y manejo sereno de situaciones de presión en puestos de contacto directo con personas.",
            InstruccionesSugeridas: InstruccionesCuadernilloSituacional,
            CantidadDimensiones: def.Dimensiones.Count,
            CantidadItems: def.Items.Count,
            DimensionesNombres: def.Dimensiones.Select(d => d.Nombre).ToList(),
            YaInstalado: false,
            InstrumentoIdInstalado: null,
            Definicion: def);
    }

    private static PlantillaPredeterminadaDto CrearPlantillaAnaliticoOperativo()
    {
        var def = new GuardarInstrumentoRequest(
            Codigo: "ANA-GESTION",
            Nombre: "Cuestionario Situacional de Perfil Analítico y Gestión Operativa",
            TipoCorreccion: TiposCorreccion.SumaSimple,
            Activo: true,
            Dimensiones:
            [
                new DimensionEntradaDto("METOD", "Rigor metodológico y previsión", [
                    new BaremoDto(2m, 3m, 25m, "En desarrollo"),
                    new BaremoDto(4m, 6m, 85m, "Alto"),
                ]),
                new DimensionEntradaDto("PLANIF", "Organización y resolución operativa", [
                    new BaremoDto(2m, 3m, 25m, "En desarrollo"),
                    new BaremoDto(4m, 6m, 85m, "Alto"),
                ]),
            ],
            Items:
            [
                new ItemEntradaDto(
                    Orden: 1,
                    Enunciado: "C... está realizando una tarea técnica compleja y, al llegar a la mitad del proceso, advierte que existe riesgo de error si no revisa un parámetro previo. ¿Cuál será su decisión?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Verificar el parámetro y ajustar el procedimiento a tiempo para asegurar un resultado confiable.", 3m),
                        new OpcionEntradaDto(2, "B. Continuar sin revisar esperando que nadie note la diferencia.", 1m),
                        new OpcionEntradaDto(3, "C. Abandonar definitivamente la tarea sin consultar a su equipo.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("METOD", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 2,
                    Enunciado: "D... debe preparar un proyecto para un área con la que nunca ha trabajado antes. Para organizarse adecuadamente, ¿qué cree usted que hará en primer lugar?",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Analizar la documentación disponible y relevar los requerimientos clave con los referentes del sector.", 3m),
                        new OpcionEntradaDto(2, "B. Improvisar sobre la marcha sin informarse previamente.", 1m),
                        new OpcionEntradaDto(3, "C. Copiar un informe antiguo sin verificar si aplica al caso actual.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("METOD", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 3,
                    Enunciado: "R... ha de exponer un proyecto técnico ante un colega de otra especialidad. Para que R... pueda hacerse comprender con eficacia por su interlocutor, es preferible que:",
                    EsDeseabilidadSocial: false,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. Conozca los antecedentes del proyecto y estructure los puntos clave con orden y claridad.", 3m),
                        new OpcionEntradaDto(2, "B. Presente datos desordenados sin contexto previo.", 1m),
                        new OpcionEntradaDto(3, "C. Omita las conclusiones principales del análisis.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("PLANIF", 1m, false)]),
                new ItemEntradaDto(
                    Orden: 4,
                    Enunciado: "El responsable de un área técnica dispone de recursos acotados para lanzar una mejora operativa. ¿En cuál de los siguientes aspectos priorizará el esfuerzo inicial?",
                    EsDeseabilidadSocial: true,
                    Opciones:
                    [
                        new OpcionEntradaDto(1, "A. En relevar las necesidades reales de los usuarios y validar el funcionamiento del proceso crítico.", 3m),
                        new OpcionEntradaDto(2, "B. En aspectos puramente accesorios sin probar el circuito principal.", 1m),
                        new OpcionEntradaDto(3, "C. En postergar toda decisión hasta el año siguiente.", 2m),
                    ],
                    Claves: [new ClaveEntradaDto("PLANIF", 1m, false)]),
            ],
            Umbrales: [new UmbralValidezDto(TiposUmbralValidez.DeseabilidadSocial, 0.80m), new UmbralValidezDto(TiposUmbralValidez.ConsistenciaDifMax, 0.50m), new UmbralValidezDto(TiposUmbralValidez.LatenciaMinMs, 1500m), new UmbralValidezDto(TiposUmbralValidez.LatenciaPropMax, 0.30m), new UmbralValidezDto(TiposUmbralValidez.PatronLongitudMax, 5m)]);

        return new PlantillaPredeterminadaDto(
            Codigo: def.Codigo,
            Nombre: def.Nombre,
            PuestoSugerido: "Analista Funcional / Sistemas / Administración / Control de Gestión",
            CategoriaPuesto: "Analítico, Técnico y Administrativo",
            Modalidad: "Situacional A / B / C (Estilo cuadernillo)",
            Descripcion: "Evalúa rigor metodológico, previsión, análisis previo y organización operativa para puestos técnicos, administrativos y de sistemas.",
            InstruccionesSugeridas: InstruccionesCuadernilloSituacional,
            CantidadDimensiones: def.Dimensiones.Count,
            CantidadItems: def.Items.Count,
            DimensionesNombres: def.Dimensiones.Select(d => d.Nombre).ToList(),
            YaInstalado: false,
            InstrumentoIdInstalado: null,
            Definicion: def);
    }
}
