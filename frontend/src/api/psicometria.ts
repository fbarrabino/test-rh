import { ApiError, ERROR_INESPERADO, SIN_CONEXION } from './auth'

export type BaremoDto = {
  puntajeDesde: number
  puntajeHasta: number
  percentil: number
  descriptor: string
}

export type DimensionDto = {
  id: string
  codigo: string
  nombre: string
  baremos: BaremoDto[]
}

export type OpcionRespuestaDto = {
  id: string
  orden: number
  texto: string
  valor: number
}

export type ClaveCorreccionDto = {
  dimensionCodigo: string
  peso: number
  invertido: boolean
}

export type ItemDto = {
  id: string
  orden: number
  enunciado: string
  esDeseabilidadSocial: boolean
  opciones: OpcionRespuestaDto[]
  claves: ClaveCorreccionDto[]
}

export type UmbralValidezDto = {
  tipo: string
  valor: number
}

export type InstrumentoResumenDto = {
  id: string
  codigo: string
  nombre: string
  version: number
  tipoCorreccion: string
  activo: boolean
  cantidadDimensiones: number
  cantidadItems: number
  usadoEnEvaluaciones: boolean
}

export type InstrumentoDetalleDto = {
  id: string
  codigo: string
  nombre: string
  version: number
  tipoCorreccion: string
  activo: boolean
  usadoEnEvaluaciones: boolean
  dimensiones: DimensionDto[]
  items: ItemDto[]
  umbrales: UmbralValidezDto[]
}

export type DimensionEntradaDto = {
  codigo: string
  nombre: string
  baremos?: BaremoDto[]
}

export type OpcionEntradaDto = {
  orden: number
  texto: string
  valor: number
}

export type ClaveEntradaDto = {
  dimensionCodigo: string
  peso: number
  invertido: boolean
}

export type ItemEntradaDto = {
  orden: number
  enunciado: string
  esDeseabilidadSocial: boolean
  opciones: OpcionEntradaDto[]
  claves?: ClaveEntradaDto[]
}

export type GuardarInstrumentoRequest = {
  codigo: string
  nombre: string
  tipoCorreccion: string
  activo: boolean
  dimensiones: DimensionEntradaDto[]
  items: ItemEntradaDto[]
  umbrales?: UmbralValidezDto[]
}

export type PlantillaPredeterminadaDto = {
  codigo: string
  nombre: string
  puestoSugerido: string
  categoriaPuesto: string
  modalidad: string
  descripcion: string
  instruccionesSugeridas: string
  cantidadDimensiones: number
  cantidadItems: number
  dimensionesNombres: string[]
  yaInstalado: boolean
  instrumentoIdInstalado: string | null
  definicion: GuardarInstrumentoRequest
}

export type ImportarInstrumentoRequest = {
  origen: string
  instrumento: { codigo: string; nombre: string; tipoCorreccion: string }
  dimensiones: { codigo: string; nombre: string }[]
  items: {
    orden: number
    enunciado: string
    esDeseabilidadSocial: boolean
    opciones: { orden: number; texto: string; valor: number }[]
  }[]
  claves?: { itemOrden: number; dimensionCodigo: string; peso: number; invertido: boolean }[]
  baremos?: {
    dimensionCodigo: string
    puntajeDesde: number
    puntajeHasta: number
    percentil: number
    descriptor: string
  }[]
  umbrales?: UmbralValidezDto[]
}

export type BateriaInstrumentoItemDto = {
  instrumentoId: string
  codigo: string
  nombre: string
  version: number
  orden: number
}

export type BateriaDto = {
  id: string
  puestoId: string
  nombre: string
  activa: boolean
  instrumentos: BateriaInstrumentoItemDto[]
  codigoAcceso?: string
}

export type CrearBateriaRequest = {
  nombre: string
  puestoId?: string
  instrumentos: { instrumentoId: string; orden: number }[]
}

export type CandidatoAsignableDto = {
  id: string
  usuarioId: string
  nombre: string
  apellido: string
  email: string
}

export type PuntajeDimensionResumenDto = {
  instrumentoId: string
  instrumentoNombre: string
  dimensionCodigo: string
  dimensionNombre: string
  valorBruto: number
  percentil: number | null
  descriptor: string | null
}

export type EvaluacionResumenReclutadorDto = {
  id: string
  postulacionId: string
  candidatoId: string
  candidatoNombreCompleto: string
  candidatoEmail: string
  bateriaId: string
  bateriaNombre: string
  estado: string
  totalItems: number
  itemsRespondidos: number
  fechaAsignacion: string
  fechaInicio: string | null
  fechaEnvio: string | null
  fechaCorreccion: string | null
  puntajeTotal: number | null
  puntajesDimension: PuntajeDimensionResumenDto[]
}

export type EvaluacionCandidatoResumenDto = {
  id: string
  titulo: string
  instrumentos: string[]
  estado: string
  totalItems: number
  itemsRespondidos: number
  fechaAsignacion: string
  fechaInicio: string | null
  fechaEnvio: string | null
}

export type OpcionParaRendirDto = {
  id: string
  orden: number
  texto: string
}

export type ItemParaRendirDto = {
  id: string
  instrumentoId: string
  instrumentoNombre: string
  ordenGlobal: number
  ordenEnInstrumento: number
  enunciado: string
  opciones: OpcionParaRendirDto[]
}

export type RespuestaGuardadaDto = {
  itemId: string
  opcionRespuestaId: string | null
  latenciaMs: number
}

export type EvaluacionParaRendirDto = {
  id: string
  titulo: string
  estado: string
  consentimientoAceptado: boolean
  textoConsentimiento: string
  items: ItemParaRendirDto[]
  respuestas: RespuestaGuardadaDto[]
  siguienteItemId: string | null
}

export async function pedirAuth<T>(token: string, url: string, init?: RequestInit): Promise<T> {
  let respuesta: Response
  try {
    respuesta = await fetch(url, {
      ...init,
      headers: {
        ...(init?.body ? { 'Content-Type': 'application/json' } : {}),
        Authorization: `Bearer ${token}`,
        ...(init?.headers ?? {}),
      },
    })
  } catch {
    throw new ApiError(0, [SIN_CONEXION])
  }
  if (!respuesta) throw new ApiError(0, [SIN_CONEXION])

  if (respuesta.status === 204) return undefined as T
  if (respuesta.ok) return (await respuesta.json()) as T

  let mensajes: string[] = [ERROR_INESPERADO]
  let errores: Record<string, string[]> = {}
  try {
    const cuerpo = await respuesta.json()
    if (cuerpo?.errors) {
      errores = cuerpo.errors as Record<string, string[]>
      mensajes = Object.values(errores).flat()
    } else if (cuerpo?.detail) mensajes = [cuerpo.detail as string]
  } catch {
    // cuerpo sin JSON
  }
  throw new ApiError(respuesta.status, mensajes, errores)
}

// Instrumentos y baterías
export const listarInstrumentos = (token: string) =>
  pedirAuth<InstrumentoResumenDto[]>(token, '/api/instrumentos')

export const obtenerInstrumento = (token: string, id: string) =>
  pedirAuth<InstrumentoDetalleDto>(token, `/api/instrumentos/${id}`)

export const crearInstrumento = (token: string, datos: GuardarInstrumentoRequest) =>
  pedirAuth<InstrumentoDetalleDto>(token, '/api/instrumentos', {
    method: 'POST',
    body: JSON.stringify(datos),
  })

export const editarInstrumento = (token: string, id: string, datos: GuardarInstrumentoRequest) =>
  pedirAuth<InstrumentoDetalleDto>(token, `/api/instrumentos/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })

export const cambiarEstadoInstrumento = (token: string, id: string, activo: boolean) =>
  pedirAuth<InstrumentoResumenDto>(token, `/api/instrumentos/${id}/estado`, {
    method: 'PATCH',
    body: JSON.stringify({ activo }),
  })

export const importarInstrumentoJson = (token: string, datos: ImportarInstrumentoRequest) =>
  pedirAuth<InstrumentoDetalleDto>(token, '/api/instrumentos/importar', {
    method: 'POST',
    body: JSON.stringify(datos),
  })

export const listarPlantillasPredeterminadas = (token: string) =>
  pedirAuth<PlantillaPredeterminadaDto[]>(token, '/api/instrumentos/predeterminados')

export const instalarPlantillaPredeterminada = (token: string, codigo: string) =>
  pedirAuth<InstrumentoDetalleDto>(
    token,
    `/api/instrumentos/predeterminados/${encodeURIComponent(codigo)}`,
    { method: 'POST' },
  )

export const listarBaterias = (token: string) =>
  pedirAuth<BateriaDto[]>(token, '/api/baterias')

export const crearBateria = (token: string, datos: CrearBateriaRequest) =>
  pedirAuth<BateriaDto>(token, '/api/baterias', {
    method: 'POST',
    body: JSON.stringify(datos),
  })

// Asignación y seguimiento (Reclutador)
export const listarCandidatosAsignables = (token: string) =>
  pedirAuth<CandidatoAsignableDto[]>(token, '/api/candidatos')

export const listarEvaluacionesReclutador = (token: string, candidatoId?: string) => {
  const qs = candidatoId ? `?candidatoId=${encodeURIComponent(candidatoId)}` : ''
  return pedirAuth<EvaluacionResumenReclutadorDto[]>(token, `/api/evaluaciones${qs}`)
}

export const asignarEvaluacion = (
  token: string,
  datos: { candidatoId: string; bateriaId?: string; instrumentoId?: string; postulacionId?: string },
) =>
  pedirAuth<EvaluacionResumenReclutadorDto>(token, '/api/evaluaciones', {
    method: 'POST',
    body: JSON.stringify(datos),
  })

// Rendición (Candidato)
export const listarMisEvaluaciones = (token: string) =>
  pedirAuth<EvaluacionCandidatoResumenDto[]>(token, '/api/mis-evaluaciones')

export const desbloquearEvaluacionPorCodigo = (token: string, codigo: string) =>
  pedirAuth<EvaluacionCandidatoResumenDto>(token, '/api/mis-evaluaciones/desbloquear', {
    method: 'POST',
    body: JSON.stringify({ codigo }),
  })

export const obtenerMiEvaluacion = (token: string, id: string) =>
  pedirAuth<EvaluacionParaRendirDto>(token, `/api/mis-evaluaciones/${id}`)

export const iniciarMiEvaluacion = (
  token: string,
  id: string,
  datos: { aceptaTratamientoDatos: boolean; aceptaUsoIA: boolean },
) =>
  pedirAuth<EvaluacionParaRendirDto>(token, `/api/mis-evaluaciones/${id}/iniciar`, {
    method: 'POST',
    body: JSON.stringify(datos),
  })

export const guardarRespuestaEvaluacion = (
  token: string,
  id: string,
  datos: { itemId: string; opcionRespuestaId: string; latenciaMs: number },
) =>
  pedirAuth<RespuestaGuardadaDto>(token, `/api/mis-evaluaciones/${id}/respuestas`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })

export const enviarMiEvaluacion = (token: string, id: string) =>
  pedirAuth<EvaluacionCandidatoResumenDto>(token, `/api/mis-evaluaciones/${id}/enviar`, {
    method: 'POST',
  })

// Perfil calculado vs. requerido (C-6 REST propuesto, docs/arquitectura/contratos-evaluacion.md)
/** Estado que calcula EVA-06 en el servidor; el frontend no lo recalcula. */
export type EstadoDimension = 'Coincide' | 'Brecha' | 'AProfundizar'

export type DimensionPerfilDto = {
  instrumentoCodigo: string
  dimensionCodigo: string
  dimensionNombre: string
  /** null: el puesto requiere la dimensión pero la batería no la evaluó. */
  valorBruto: number | null
  percentil: number | null
  descriptor: string | null
  requeridoMinimo: number | null
  requeridoMaximo: number | null
  estado: EstadoDimension | null
}

export type PerfilEvaluacionDto = {
  evaluacionId: string
  fechaCorreccion: string
  dimensiones: DimensionPerfilDto[]
}

export const obtenerPerfilEvaluacion = (token: string, id: string) =>
  pedirAuth<PerfilEvaluacionDto>(token, `/api/evaluaciones/${id}/perfil`)

// Validez del protocolo (EVA-05, ya en dev): GET /api/evaluaciones/{id}/validez → ValidezEvaluacionDto
export type ResultadoValidezDto = {
  /** Código del detector en mayúsculas, p. ej. LATENCIA (CodigosDetectorValidez). */
  detector: string
  valor: number
  umbral: number
  marcado: boolean
  /** Prefijado con «Instrumento <Código> v<Versión>.»; contiene «No evaluable:» si el detector no pudo calcularse. */
  detalle: string
}

export type ValidezEvaluacionDto = {
  evaluacionId: string
  estado: string
  tieneMarcasValidez: boolean
  aviso: string
  resultados: ResultadoValidezDto[]
}

export const obtenerValidezEvaluacion = (token: string, id: string) =>
  pedirAuth<ValidezEvaluacionDto>(token, `/api/evaluaciones/${id}/validez`)
