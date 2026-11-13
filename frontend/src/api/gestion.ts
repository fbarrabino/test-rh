import { pedirAuth } from './psicometria'

// Contratos REST de Gestión (C-9, docs/arquitectura/contratos-gestion.md). Propuestos: los confirma GES-01 a GES-04.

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

export const listarEmpresas = (token: string, page: number, q?: string, pageSize?: number) =>
  pedirAuth<Paginado<EmpresaDto>>(token, `/api/empresas?${pagina(page, q, pageSize)}`)
export const crearEmpresa = (token: string, datos: { razonSocial: string; cuit: string }) =>
  pedirAuth<EmpresaDto>(token, '/api/empresas', json('POST', datos))
export const editarEmpresa = (token: string, id: string, datos: { razonSocial: string; cuit: string }) =>
  pedirAuth<EmpresaDto>(token, `/api/empresas/${id}`, json('PUT', datos))
export const cambiarEstadoEmpresa = (token: string, id: string, activa: boolean) =>
  pedirAuth<EmpresaDto>(token, `/api/empresas/${id}/estado`, json('PATCH', { activa }))

export const listarReclutadores = (token: string, page: number, q?: string) =>
  pedirAuth<Paginado<ReclutadorDto>>(token, `/api/reclutadores?${pagina(page, q)}`)
export const crearReclutador = (
  token: string,
  datos: { empresaId?: string; nombre: string; apellido: string; email: string; password: string },
) => pedirAuth<ReclutadorDto>(token, '/api/reclutadores', json('POST', datos))
export const editarReclutador = (token: string, id: string, datos: { nombre: string; apellido: string }) =>
  pedirAuth<ReclutadorDto>(token, `/api/reclutadores/${id}`, json('PUT', datos))
export const cambiarEstadoReclutador = (token: string, id: string, activo: boolean) =>
  pedirAuth<ReclutadorDto>(token, `/api/reclutadores/${id}/estado`, json('PATCH', { activo }))

export const listarPuestos = (token: string, page: number, q?: string) =>
  pedirAuth<Paginado<PuestoDto>>(token, `/api/puestos?${pagina(page, q)}`)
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

export const listarCandidatos = (token: string, page: number, q?: string) =>
  pedirAuth<Paginado<CandidatoDto>>(token, `/api/candidatos?${pagina(page, q)}`)
export const editarCandidato = (
  token: string,
  id: string,
  datos: { nombre: string; apellido: string; tipoDocumento: string; numeroDocumento: string; telefono: string },
) => pedirAuth<CandidatoDto>(token, `/api/candidatos/${id}`, json('PUT', datos))

export const obtenerCatalogoInstrumentos = (token: string) =>
  pedirAuth<InstrumentoCatalogoDto[]>(token, '/api/instrumentos/catalogo')
