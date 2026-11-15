export type InvitacionPendienteUsuario = {
  id: string
  empresaId: string
  empresaRazonSocial: string
  codigo: string
  fechaExpiracionUtc: string
  rolEnEmpresa?: string
}

export type Usuario = {
  id: string
  email: string
  rol: string
  nombre: string | null
  empresaId?: string | null
  reclutadorId?: string | null
  candidatoId?: string | null
  rolEnEmpresa?: string | null
  invitacionesPendientes?: InvitacionPendienteUsuario[] | null
}

export type Sesion = { token: string; expiraEn: string; usuario: Usuario }

export type RolRegistro = 'Candidato' | 'Reclutador' | 'Empresa'

export type DatosRegistro = {
  nombre: string
  apellido: string
  email: string
  password: string
  aceptaTerminos: boolean
  rol?: RolRegistro
  razonSocial?: string
  cuit?: string
  codigoInvitacion?: string
}

export const SIN_CONEXION = 'No pudimos conectarnos con el servidor. Revisá tu conexión e intentá de nuevo.'
export const ERROR_INESPERADO = 'Ocurrió un error inesperado. Intentá de nuevo en unos minutos.'

/** Error de la API con los mensajes listos para mostrar. status 0 = sin conexión. */
export class ApiError extends Error {
  readonly status: number
  readonly mensajes: string[]
  /** `errors` de ValidationProblemDetails por campo, para mostrarlos junto a cada control. */
  readonly errores: Record<string, string[]>

  constructor(status: number, mensajes: string[], errores: Record<string, string[]> = {}) {
    super(mensajes.join(' '))
    this.status = status
    this.mensajes = mensajes
    this.errores = errores
  }
}

async function pedir<T>(url: string, init?: RequestInit): Promise<T> {
  let respuesta: Response
  try {
    respuesta = await fetch(url, init)
  } catch {
    throw new ApiError(0, [SIN_CONEXION])
  }
  if (respuesta.ok) return (await respuesta.json()) as T
  throw new ApiError(respuesta.status, await mensajesDeError(respuesta))
}

/** Lee ValidationProblemDetails (errors) o ProblemDetails (detail) de ASP.NET Core. */
async function mensajesDeError(respuesta: Response): Promise<string[]> {
  try {
    const cuerpo = await respuesta.json()
    if (cuerpo?.errors) return Object.values(cuerpo.errors as Record<string, string[]>).flat()
    if (cuerpo?.detail) return [cuerpo.detail as string]
  } catch {
    // cuerpo vacío o no JSON
  }
  return [ERROR_INESPERADO]
}

const postJson = (cuerpo: unknown): RequestInit => ({
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify(cuerpo),
})

export const login = (email: string, password: string) =>
  pedir<Sesion>('/api/auth/login', postJson({ email, password }))

export const registrar = (datos: DatosRegistro) => pedir<Sesion>('/api/auth/registro', postJson(datos))

export const usuarioActual = (token: string) =>
  pedir<Usuario>('/api/auth/usuario-actual', { headers: { Authorization: `Bearer ${token}` } })

export const logout = async (token: string): Promise<void> => {
  await fetch('/api/auth/logout', {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}` },
  })
}
