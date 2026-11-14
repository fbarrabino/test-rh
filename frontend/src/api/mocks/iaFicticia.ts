import type { InformeDto, ReporteCandidatoDto } from '../ia'
import type { RutasFalsas } from './servidorFalso'

/** Datos FICTICIOS de IA-07 (C-7). El escenario se elige por el id de la evaluación; otro id = generado. */
export const ESCENARIOS_IA = {
  generado: '00000000-0000-0000-0000-0000000000a1',
  pendiente: '00000000-0000-0000-0000-0000000000a2',
  noDisponible: '00000000-0000-0000-0000-0000000000a3',
  error: '00000000-0000-0000-0000-0000000000a4',
  reporteRevisado: '00000000-0000-0000-0000-0000000000b1',
  reporteSinRevisar: '00000000-0000-0000-0000-0000000000b2',
} as const

export const informeGenerado = (evaluacionId: string): InformeDto => ({
  evaluacionId,
  estado: 'Generado',
  contenido: {
    resumen: 'Perfil FICTICIO con puntajes medios a altos en organización y comunicación.',
    dimensiones: [
      { codigo: 'D1', nombre: 'Organización', descripcion: 'Percentil 70: planifica y sostiene rutinas de trabajo.' },
      { codigo: 'D2', nombre: 'Comunicación', descripcion: 'Percentil 62: expresa ideas con claridad en equipo.' },
    ],
    coincidencias: ['Organización dentro del rango requerido.'],
    brechas: ['Tolerancia a la presión por debajo del mínimo definido.'],
    aspectosAProfundizar: ['Cómo prioriza tareas con plazos simultáneos.'],
  },
  guiaEntrevista: ['Contame una situación con dos entregas el mismo día: ¿qué hiciste?'],
  fechaGeneracion: '2026-11-02T14:00:00Z',
  modeloVersion: 'FICTICIO-modelo-1',
})

const vacio = (evaluacionId: string, estado: InformeDto['estado']): InformeDto => ({
  evaluacionId, estado, contenido: null, guiaEntrevista: null, fechaGeneracion: null, modeloVersion: null,
})

const sinIA = { status: 503, cuerpo: { title: 'Proveedor de IA no disponible', detail: 'El proveedor de IA no responde.' } }

export const reporteFicticio = (evaluacionId: string): ReporteCandidatoDto => ({
  evaluacionId,
  contenido: {
    fortalezas: ['Constancia en tareas largas.', 'Facilidad para trabajar con otras personas.'],
    estiloDeTrabajo: 'Prefiere planificar antes de actuar y trabaja con orden (texto FICTICIO).',
    rolesAfines: ['Coordinación administrativa', 'Atención a clientes'],
  },
  fechaGeneracion: '2026-11-03T10:00:00Z',
  avisoIA: 'Este reporte se elaboró con asistencia de inteligencia artificial y fue revisado por una profesional. No es un resultado de selección.',
})

export const rutasIA: RutasFalsas = {
  'GET /api/evaluaciones/:id/informe': ({ params }) => {
    if (params.id === ESCENARIOS_IA.pendiente) return { cuerpo: vacio(params.id, 'Pendiente') }
    if (params.id === ESCENARIOS_IA.noDisponible) return { cuerpo: vacio(params.id, 'NoDisponible') }
    if (params.id === ESCENARIOS_IA.error) return { status: 500, cuerpo: { title: 'Error interno' } }
    return { cuerpo: informeGenerado(params.id) }
  },
  'POST /api/evaluaciones/:id/informe': async ({ params }) => {
    await new Promise((r) => setTimeout(r, 1500))
    if (params.id === ESCENARIOS_IA.noDisponible) return sinIA
    if (params.id === ESCENARIOS_IA.error) return { status: 500, cuerpo: { title: 'Error interno' } }
    return { cuerpo: informeGenerado(params.id) }
  },
  'GET /api/mis-evaluaciones/:id/reporte': ({ params }) =>
    params.id === ESCENARIOS_IA.reporteSinRevisar
      ? { status: 404, cuerpo: { title: 'No encontrado' } }
      : { cuerpo: reporteFicticio(params.id) },
}
