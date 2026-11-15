import type { Sesion } from './auth'
import { pedirAuth } from './psicometria'

// Contratos REST de Gestión (C-9, docs/arquitectura/contratos-gestion.md).

export type Paginado<T> = { items: T[]; total: number; page: number; pageSize: number }

export type EmpresaDto = { id: string; razonSocial: string; cuit: string; activa: boolean; fechaAlta: string }

export type ReclutadorDto = {
  id: string
  empresaId: string
  empresaRazonSocial: string
  nombre: string
  apellido: string
  email: string
  activo: boolean
  rolEnEmpresa?: string
}

export type ReclutadorIndependienteDto = {
  usuarioId: string
  email: string
  nombre: string
  apellido: string
}

export type InvitacionReclutadorDto = {
  id: string
  empresaId: string
  empresaRazonSocial: string
  email: string
  nombreSugerido?: string | null
  apellidoSugerido?: string | null
  codigo: string
  estado: string
  fechaCreacionUtc: string
  fechaExpiracionUtc: string
  rolEnEmpresa?: string
}

export type PuestoDto = {
  id: string
  empresaId: string
  empresaRazonSocial: string
  titulo: string
  descripcion: string
  activo: boolean
  dimensionesPerfil: number
}

export type PuestoDimensionDto = { instrumentoCodigo: string; dimensionCodigo: string; valorMin: number; valorMax: number }

export type CandidatoDto = {
  id: string
  usuarioId: string
  email: string
  nombre: string | null
  apellido: string | null
  tipoDocumento: string | null
  numeroDocumento: string | null
  telefono: string | null
  anonimizado: boolean
}

export type PostulacionDto = {
  id: string
  puestoId: string
  puestoTitulo: string
  empresaId: string
  empresaRazonSocial: string
  candidatoId: string
  candidatoNombre: string
  candidatoApellido: string
  candidatoEmail: string
  reclutadorId: string
  estado: string
  fechaAlta: string
}

export type FilaTableroDto = {
  postulacionId: string
  puestoId: string
  puestoTitulo: string
  empresaId: string
  empresaRazonSocial: string
  candidatoId: string
  candidatoNombre: string
  candidatoApellido: string
  candidatoEmail: string
  candidatoDocumento: string
  etapa: string
  fechaPostulacion: string
  evaluacionesTotal: number
  evaluacionesAsignadas: number
  evaluacionesEnCurso: number
  evaluacionesCorregidas: number
  ultimaEvaluacionId: string | null
}

export type ReunionDto = {
  id: string
  postulacionId: string
  puestoTitulo: string
  candidatoNombreCompleto: string
  fechaHora: string
  modalidad: string
  estado: string
  participantesUsuarioIds: string[]
}

export type SolicitudDerechosDto = {
  id: string
  candidatoId: string
  tipo: string
  estado: string
  fechaSolicitud: string
  fechaVencimientoLegal: string
  fechaResolucion: string | null
  observaciones: string
}

export type DatosRectificacionDto = {
  nombre: string
  apellido: string
  tipoDocumento?: string
  numeroDocumento?: string
  telefono?: string
}

export type ExportacionDatosCandidatoDto = {
  candidatoId: string
  email: string
  nombre: string | null
  apellido: string | null
  tipoDocumento: string | null
  numeroDocumento: string | null
  telefono: string | null
  anonimizado: boolean
  fechaExportacion: string
  consentimientos: { id: string; versionTexto: string; aceptaTratamientoDatos: boolean; aceptaUsoIA: boolean; fechaHora: string }[]
  postulaciones: { postulacionId: string; puestoId: string; puestoTitulo: string; estado: string; fechaAlta: string }[]
  evaluaciones: { evaluacionId: string; postulacionId: string; estado: string; fechaAsignacion: string; fechaEnvio: string | null }[]
}

export type EntradaAuditoriaDto = {
  id: string
  usuarioId: string | null
  fechaHora: string
  accion: string
  entidad: string
  entidadId: string
  detalle: string
}

/** C-8 (`GET /api/instrumentos/catalogo`): última versión activa de cada código, con sus dimensiones. */
export type InstrumentoCatalogoDto = {
  id: string
  codigo: string
  nombre: string
  version: number
  dimensiones: { codigo: string; nombre: string }[]
}

export const TAMANO_PAGINA = 10

/** `q` es la búsqueda opcional del listado (contratos-gestion.md); vacía no se envía. */
const pagina = (page: number, q = '', pageSize = TAMANO_PAGINA) =>
  `page=${page}&pageSize=${pageSize}${q ? `&q=${encodeURIComponent(q)}` : ''}`
const json = (method: string, cuerpo: unknown): RequestInit => ({ method, body: JSON.stringify(cuerpo) })

export const listarEmpresas = (
  token: string,
  page: number,
  q?: string,
  pageSize?: number,
  incluirInactivas?: boolean,
) =>
  pedirAuth<Paginado<EmpresaDto>>(
    token,
    `/api/empresas?${pagina(page, q, pageSize)}${incluirInactivas ? '&incluirInactivas=true' : ''}`,
  )
export const crearEmpresa = (
  token: string,
  datos: { razonSocial: string; cuit: string; emailCuenta?: string; passwordCuenta?: string },
) => pedirAuth<EmpresaDto>(token, '/api/empresas', json('POST', datos))
export const editarEmpresa = (token: string, id: string, datos: { razonSocial: string; cuit: string }) =>
  pedirAuth<EmpresaDto>(token, `/api/empresas/${id}`, json('PUT', datos))
export const cambiarEstadoEmpresa = (token: string, id: string, activa: boolean) =>
  pedirAuth<EmpresaDto>(token, `/api/empresas/${id}/estado`, json('PATCH', { activa }))

export const listarReclutadores = (token: string, page: number, q?: string, incluirInactivos?: boolean) =>
  pedirAuth<Paginado<ReclutadorDto>>(
    token,
    `/api/reclutadores?${pagina(page, q)}${incluirInactivos ? '&incluirInactivos=true' : ''}`,
  )
export const crearReclutador = (
  token: string,
  datos: { empresaId?: string; nombre: string; apellido: string; email: string; password: string; rolEnEmpresa?: string },
) => pedirAuth<ReclutadorDto>(token, '/api/reclutadores', json('POST', datos))
export const editarReclutador = (
  token: string,
  id: string,
  datos: { nombre: string; apellido: string; rolEnEmpresa?: string },
) => pedirAuth<ReclutadorDto>(token, `/api/reclutadores/${id}`, json('PUT', datos))
export const cambiarEstadoReclutador = (token: string, id: string, activo: boolean) =>
  pedirAuth<ReclutadorDto>(token, `/api/reclutadores/${id}/estado`, json('PATCH', { activo }))
export const cambiarRolReclutador = (token: string, id: string, rolEnEmpresa: string) =>
  pedirAuth<ReclutadorDto>(token, `/api/reclutadores/${id}/rol`, json('PATCH', { rolEnEmpresa }))

export const listarPuestos = (
  token: string,
  page: number,
  q?: string,
  pageSize?: number,
  incluirInactivos?: boolean,
) =>
  pedirAuth<Paginado<PuestoDto>>(
    token,
    `/api/puestos?${pagina(page, q, pageSize)}${incluirInactivos ? '&incluirInactivos=true' : ''}`,
  )
export const crearPuesto = (token: string, datos: { empresaId?: string; titulo: string; descripcion: string }) =>
  pedirAuth<PuestoDto>(token, '/api/puestos', json('POST', datos))
export const editarPuesto = (token: string, id: string, datos: { titulo: string; descripcion: string }) =>
  pedirAuth<PuestoDto>(token, `/api/puestos/${id}`, json('PUT', datos))
export const cambiarEstadoPuesto = (token: string, id: string, activo: boolean) =>
  pedirAuth<PuestoDto>(token, `/api/puestos/${id}/estado`, json('PATCH', { activo }))
export const obtenerPerfilPuesto = (token: string, id: string) =>
  pedirAuth<PuestoDimensionDto[]>(token, `/api/puestos/${id}/perfil`)
export const guardarPerfilPuesto = (token: string, id: string, perfil: PuestoDimensionDto[]) =>
  pedirAuth<PuestoDimensionDto[]>(token, `/api/puestos/${id}/perfil`, json('PUT', perfil))

export const listarCandidatos = (token: string, page: number, q?: string, pageSize?: number) =>
  pedirAuth<Paginado<CandidatoDto>>(token, `/api/candidatos?${pagina(page, q, pageSize)}`)
export const obtenerCandidato = (token: string, id: string) =>
  pedirAuth<CandidatoDto>(token, `/api/candidatos/${id}`)
export const crearCandidato = (
  token: string,
  datos: {
    nombre: string
    apellido: string
    email: string
    password?: string
    tipoDocumento?: string
    numeroDocumento?: string
    telefono?: string
    puestoId?: string
  },
) => pedirAuth<CandidatoDto>(token, '/api/candidatos', json('POST', datos))
export const listarReclutadoresIndependientes = (token: string, page: number, q = '') => {
  const params = new URLSearchParams({ page: String(page), pageSize: String(TAMANO_PAGINA) })
  if (q.trim()) params.set('q', q.trim())
  return pedirAuth<Paginado<ReclutadorIndependienteDto>>(token, `/api/reclutadores/independientes?${params.toString()}`)
}

export const vincularReclutador = (
  token: string,
  datos: { usuarioId: string; empresaId: string; rolEnEmpresa?: string },
) => pedirAuth<ReclutadorDto>(token, '/api/reclutadores/vincular', json('POST', datos))

export const listarInvitacionesReclutador = (token: string) =>
  pedirAuth<InvitacionReclutadorDto[]>(token, '/api/reclutadores/invitaciones')

export const crearInvitacionReclutador = (
  token: string,
  datos: { empresaId?: string; email: string; nombre?: string; apellido?: string; rolEnEmpresa?: string },
) => pedirAuth<InvitacionReclutadorDto>(token, '/api/reclutadores/invitaciones', json('POST', datos))

export const revocarInvitacionReclutador = (token: string, id: string) =>
  pedirAuth<InvitacionReclutadorDto>(token, `/api/reclutadores/invitaciones/${id}/revocar`, { method: 'PATCH' })

export const listarMisInvitacionesReclutador = (token: string) =>
  pedirAuth<InvitacionReclutadorDto[]>(token, '/api/reclutadores/invitaciones/mias')

export const aceptarInvitacionReclutador = (token: string, codigo: string) =>
  pedirAuth<Sesion>(token, '/api/reclutadores/invitaciones/aceptar', json('POST', { codigo }))

export const rechazarInvitacionReclutador = (token: string, id: string) =>
  pedirAuth<InvitacionReclutadorDto>(token, `/api/reclutadores/invitaciones/${id}/rechazar`, { method: 'POST' })

export const editarCandidato = (
  token: string,
  id: string,
  datos: { nombre: string; apellido: string; tipoDocumento: string; numeroDocumento: string; telefono: string },
) => pedirAuth<CandidatoDto>(token, `/api/candidatos/${id}`, json('PUT', datos))

export const listarPostulaciones = (
  token: string,
  page: number,
  filtros?: { puestoId?: string; candidatoId?: string; estado?: string; pageSize?: number },
) => {
  const params = new URLSearchParams({
    page: String(page),
    pageSize: String(filtros?.pageSize ?? TAMANO_PAGINA),
  })
  if (filtros?.puestoId) params.set('puestoId', filtros.puestoId)
  if (filtros?.candidatoId) params.set('candidatoId', filtros.candidatoId)
  if (filtros?.estado) params.set('estado', filtros.estado)
  return pedirAuth<Paginado<PostulacionDto>>(token, `/api/postulaciones?${params.toString()}`)
}
export const crearPostulacion = (token: string, datos: { puestoId: string; candidatoId: string }) =>
  pedirAuth<PostulacionDto>(token, '/api/postulaciones', json('POST', datos))
export const cambiarEstadoPostulacion = (token: string, id: string, estado: string) =>
  pedirAuth<PostulacionDto>(token, `/api/postulaciones/${id}/estado`, json('PATCH', { estado }))

export const consultarTablero = (
  token: string,
  page: number,
  filtros?: { puestoId?: string; candidato?: string; etapa?: string },
) => {
  const params = new URLSearchParams({ page: String(page), pageSize: String(TAMANO_PAGINA) })
  if (filtros?.puestoId) params.set('puestoId', filtros.puestoId)
  if (filtros?.candidato) params.set('candidato', filtros.candidato)
  if (filtros?.etapa) params.set('etapa', filtros.etapa)
  return pedirAuth<Paginado<FilaTableroDto>>(token, `/api/tablero?${params.toString()}`)
}

export const listarReuniones = (token: string, postulacionId?: string) => {
  const qs = postulacionId ? `?postulacionId=${encodeURIComponent(postulacionId)}` : ''
  return pedirAuth<ReunionDto[]>(token, `/api/reuniones${qs}`)
}
export const crearReunion = (token: string, datos: { postulacionId: string; fechaHora: string; modalidad: string }) =>
  pedirAuth<ReunionDto>(token, '/api/reuniones', json('POST', datos))
export const reprogramarReunion = (token: string, id: string, datos: { fechaHora: string; modalidad: string }) =>
  pedirAuth<ReunionDto>(token, `/api/reuniones/${id}`, json('PUT', datos))
export const cancelarReunion = (token: string, id: string) =>
  pedirAuth<ReunionDto>(token, `/api/reuniones/${id}`, { method: 'DELETE' })

export const listarSolicitudesDerechos = (token: string, page: number, filtros?: { estado?: string; tipo?: string }) => {
  const params = new URLSearchParams({ page: String(page), pageSize: String(TAMANO_PAGINA) })
  if (filtros?.estado) params.set('estado', filtros.estado)
  if (filtros?.tipo) params.set('tipo', filtros.tipo)
  return pedirAuth<Paginado<SolicitudDerechosDto>>(token, `/api/solicitudes-derechos?${params.toString()}`)
}
export const crearSolicitudDerechos = (
  token: string,
  datos: { tipo: string; observaciones?: string; rectificacion?: DatosRectificacionDto },
) => pedirAuth<SolicitudDerechosDto>(token, '/api/solicitudes-derechos', json('POST', datos))
export const resolverSolicitudDerechos = (
  token: string,
  id: string,
  datos: { estado: string; observaciones?: string; rectificacion?: DatosRectificacionDto },
) => pedirAuth<SolicitudDerechosDto>(token, `/api/solicitudes-derechos/${id}`, json('PATCH', datos))
export const exportarMisDatos = (token: string) =>
  pedirAuth<ExportacionDatosCandidatoDto>(token, '/api/mis-datos/exportar')

export const consultarAuditoria = (token: string, page: number, filtros?: { entidad?: string }) => {
  const params = new URLSearchParams({ page: String(page), pageSize: String(TAMANO_PAGINA) })
  if (filtros?.entidad) params.set('entidad', filtros.entidad)
  return pedirAuth<Paginado<EntradaAuditoriaDto>>(token, `/api/auditoria?${params.toString()}`)
}

export const obtenerCatalogoInstrumentos = (token: string) =>
  pedirAuth<InstrumentoCatalogoDto[]>(token, '/api/instrumentos/catalogo')
