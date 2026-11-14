import { ApiError, ERROR_INESPERADO, SIN_CONEXION } from './auth'
import { pedirAuth } from './psicometria'

// Contrato C-7 (docs/arquitectura/contratos-ia.md).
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

/** Lo ve el Administrador para generar, revisar y aprobar el reporte devolutivo (RF-11). */
export type ReporteRevisionDto = {
  evaluacionId: string
  estado: EstadoIA
  contenido: ContenidoReporteDto | null
  revisadoPorProfesional: boolean
  fechaGeneracion: string | null
}

/** Solo existe si la profesional lo revisó; si no, la API responde 404. */
export type ReporteCandidatoDto = {
  evaluacionId: string
  contenido: ContenidoReporteDto
  fechaGeneracion: string
  avisoIA: string
}

export type SolicitudIADto = {
  id: string
  evaluacionId: string
  tipo: 'InformePerfil' | 'ReporteDevolutivo' | string
  fechaHora: string
  resultado: string
  modeloVersion: string
  duracionMs: number
}

export type ResumenSolicitudesIADto = {
  cantidad: number
  duracionPromedioMs: number
  tasaError: number
  porResultado: Record<string, number>
}

export type SolicitudesIAPaginaDto = {
  items: SolicitudIADto[]
  page: number
  pageSize: number
  total: number
  resumen: ResumenSolicitudesIADto
}

export const obtenerInforme = (token: string, id: string) =>
  pedirAuth<InformeDto>(token, `/api/evaluaciones/${id}/informe`)

export const generarInforme = (token: string, id: string, signal?: AbortSignal) =>
  pedirAuth<InformeDto>(token, `/api/evaluaciones/${id}/informe`, { method: 'POST', signal })

export const obtenerReporteRevision = (token: string, id: string) =>
  pedirAuth<ReporteRevisionDto>(token, `/api/evaluaciones/${id}/reporte`)

export const generarReporteRevision = (token: string, id: string, signal?: AbortSignal) =>
  pedirAuth<ReporteRevisionDto>(token, `/api/evaluaciones/${id}/reporte`, { method: 'POST', signal })

export const marcarReporteRevisado = (token: string, id: string) =>
  pedirAuth<void>(token, `/api/evaluaciones/${id}/reporte/revision`, { method: 'PUT' })

export const obtenerMiReporte = (token: string, id: string) =>
  pedirAuth<ReporteCandidatoDto>(token, `/api/mis-evaluaciones/${id}/reporte`)

export async function descargarMiReporteTexto(
  token: string,
  id: string,
): Promise<{ nombreArchivo: string; texto: string }> {
  let respuesta: Response
  try {
    respuesta = await fetch(`/api/mis-evaluaciones/${id}/reporte/descarga`, {
      headers: { Authorization: `Bearer ${token}` },
    })
  } catch {
    throw new ApiError(0, [SIN_CONEXION])
  }
  if (!respuesta.ok) throw new ApiError(respuesta.status, [ERROR_INESPERADO])

  const disp = respuesta.headers.get('content-disposition') ?? ''
  const match = /filename\*?=(?:UTF-8'')?["']?([^"';\n]+)/i.exec(disp)
  const nombreArchivo = match?.[1] ? decodeURIComponent(match[1]) : 'reporte-devolutivo.txt'
  const texto = await respuesta.text()
  return { nombreArchivo, texto }
}

export const consultarSolicitudesIA = (
  token: string,
  filtro: { desde?: string; hasta?: string; resultado?: string; page?: number; pageSize?: number } = {},
) => {
  const qs = new URLSearchParams()
  if (filtro.desde) qs.set('desde', filtro.desde)
  if (filtro.hasta) qs.set('hasta', filtro.hasta)
  if (filtro.resultado) qs.set('resultado', filtro.resultado)
  qs.set('page', String(filtro.page ?? 1))
  qs.set('pageSize', String(filtro.pageSize ?? 20))
  return pedirAuth<SolicitudesIAPaginaDto>(token, `/api/ia/solicitudes?${qs}`)
}
