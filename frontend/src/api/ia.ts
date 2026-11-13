import { pedirAuth } from './psicometria'

// Contrato C-7 (docs/arquitectura/contratos-ia.md). Hasta IA-03/IA-04 e INT-01 responden las rutas falsas.
export type EstadoIA = 'Generado' | 'Pendiente' | 'NoDisponible'

export type ContenidoInformeDto = {
  resumen: string
  dimensiones: { codigo: string; nombre: string; descripcion: string }[]
  coincidencias: string[]
  brechas: string[]
  aspectosAProfundizar: string[]
}

export type InformeDto = {
  evaluacionId: string
  estado: EstadoIA
  contenido: ContenidoInformeDto | null
  guiaEntrevista: string[] | null
  fechaGeneracion: string | null
  modeloVersion: string | null
}

export type ContenidoReporteDto = {
  fortalezas: string[]
  estiloDeTrabajo: string
  rolesAfines: string[]
}

/** Solo existe si la profesional lo revisó; si no, la API responde 404. */
export type ReporteCandidatoDto = {
  evaluacionId: string
  contenido: ContenidoReporteDto
  fechaGeneracion: string
  avisoIA: string
}

export const obtenerInforme = (token: string, id: string) =>
  pedirAuth<InformeDto>(token, `/api/evaluaciones/${id}/informe`)

export const generarInforme = (token: string, id: string, signal?: AbortSignal) =>
  pedirAuth<InformeDto>(token, `/api/evaluaciones/${id}/informe`, { method: 'POST', signal })

export const obtenerMiReporte = (token: string, id: string) =>
  pedirAuth<ReporteCandidatoDto>(token, `/api/mis-evaluaciones/${id}/reporte`)
