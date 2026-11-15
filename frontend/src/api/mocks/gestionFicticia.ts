import type {
  CandidatoDto,
  EmpresaDto,
  EntradaAuditoriaDto,
  ExportacionDatosCandidatoDto,
  FilaTableroDto,
  InstrumentoCatalogoDto,
  Paginado,
  PostulacionDto,
  PuestoDimensionDto,
  PuestoDto,
  ReclutadorDto,
  ReclutadorIndependienteDto,
  ReunionDto,
  SolicitudDerechosDto,
} from '../gestion'
import type { PedidoFalso, RespuestaFalsa, RutasFalsas } from './servidorFalso'

// Datos FICTICIOS en memoria para GES-11 y módulos de Gestión contra docs/arquitectura/contratos-gestion.md.
// ponytail: un solo store para todos los roles; el filtrado por empresa lo hace el servidor real con C-1.

const empresas: EmpresaDto[] = [
  { id: 'e0000000-0000-0000-0000-000000000001', razonSocial: 'Empresa Ficticia Uno S.A.', cuit: '30-00000001-0', activa: true, fechaAlta: '2026-10-01T12:00:00Z' },
  { id: 'e0000000-0000-0000-0000-000000000002', razonSocial: 'Empresa Ficticia Dos S.R.L.', cuit: '30-00000002-0', activa: true, fechaAlta: '2026-10-05T12:00:00Z' },
]

const reclutadores: ReclutadorDto[] = [
  { id: 'r0000000-0000-0000-0000-000000000001', empresaId: empresas[0].id, empresaRazonSocial: empresas[0].razonSocial, nombre: 'Reclutadora', apellido: 'Ficticia', email: 'reclutadora@example.com', activo: true },
]

const independientes: ReclutadorIndependienteDto[] = [
  { usuarioId: 'u0000000-0000-0000-0000-000000000090', email: 'independiente.ficticio@example.com', nombre: 'Sofía', apellido: 'Méndez' },
]

const puestos: PuestoDto[] = [
  { id: 'p0000000-0000-0000-0000-000000000001', empresaId: empresas[0].id, empresaRazonSocial: empresas[0].razonSocial, titulo: 'Analista administrativo (ficticio)', descripcion: 'Puesto FICTICIO para pruebas.', activo: true, dimensionesPerfil: 2 },
  { id: 'p0000000-0000-0000-0000-000000000002', empresaId: empresas[1].id, empresaRazonSocial: empresas[1].razonSocial, titulo: 'Coordinador de equipo (ficticio)', descripcion: 'Puesto FICTICIO para pruebas.', activo: true, dimensionesPerfil: 0 },
]

const perfiles: Record<string, PuestoDimensionDto[]> = {
  [puestos[0].id]: [
    { instrumentoCodigo: 'CPS-FICT', dimensionCodigo: 'TRAB_EQUIPO', valorMin: 50, valorMax: 85 },
    { instrumentoCodigo: 'CPS-FICT', dimensionCodigo: 'ORIENT_RES', valorMin: 60, valorMax: 90 },
  ],
}

const candidatos: CandidatoDto[] = [
  { id: 'c0000000-0000-0000-0000-000000000001', usuarioId: 'u0000000-0000-0000-0000-000000000001', email: 'candidata@example.com', nombre: 'Candidata', apellido: 'Ficticia', tipoDocumento: 'DNI', numeroDocumento: '00000001', telefono: '000-0000', anonimizado: false },
  { id: 'c0000000-0000-0000-0000-000000000002', usuarioId: 'u0000000-0000-0000-0000-000000000002', email: 'candidato@example.com', nombre: 'Candidato', apellido: 'Ficticio', tipoDocumento: null, numeroDocumento: null, telefono: null, anonimizado: false },
]

const postulaciones: PostulacionDto[] = [
  {
    id: 'a0000000-0000-0000-0000-000000000001',
    puestoId: puestos[0].id,
    puestoTitulo: puestos[0].titulo,
    empresaId: empresas[0].id,
    empresaRazonSocial: empresas[0].razonSocial,
    candidatoId: candidatos[0].id,
    candidatoNombre: candidatos[0].nombre ?? '',
    candidatoApellido: candidatos[0].apellido ?? '',
    candidatoEmail: candidatos[0].email,
    reclutadorId: reclutadores[0].id,
    estado: 'EnEvaluacion',
    fechaAlta: '2026-10-10T14:00:00Z',
  },
]

const reuniones: ReunionDto[] = [
  {
    id: 'm0000000-0000-0000-0000-000000000001',
    postulacionId: postulaciones[0].id,
    puestoTitulo: postulaciones[0].puestoTitulo,
    candidatoNombreCompleto: 'Ficticia, Candidata',
    fechaHora: '2026-11-20T15:00:00Z',
    modalidad: 'Virtual',
    estado: 'Creada',
    participantesUsuarioIds: [candidatos[0].usuarioId],
  },
]

const solicitudesDerechos: SolicitudDerechosDto[] = [
  {
    id: 's0000000-0000-0000-0000-000000000001',
    candidatoId: candidatos[0].id,
    tipo: 'Acceso',
    estado: 'Pendiente',
    fechaSolicitud: '2026-11-01T10:00:00Z',
    fechaVencimientoLegal: '2026-11-11T10:00:00Z',
    fechaResolucion: null,
    observaciones: 'Solicitud ficticia de consulta de datos.',
  },
]

const auditoria: EntradaAuditoriaDto[] = [
  {
    id: 'b0000000-0000-0000-0000-000000000001',
    usuarioId: 'u0000000-0000-0000-0000-000000000099',
    fechaHora: '2026-11-01T09:30:00Z',
    accion: 'CREACION',
    entidad: 'Postulacion',
    entidadId: postulaciones[0].id,
    detalle: 'Alta de postulacion en puesto activo.',
  },
]

/** Catálogo C-8 FICTICIO: los códigos coinciden con los perfiles de arriba. */
const catalogo: InstrumentoCatalogoDto[] = [
  {
    id: 'i0000000-0000-0000-0000-000000000001',
    codigo: 'CPS-FICT',
    nombre: 'Cuestionario de Personalidad Ficticio',
    version: 1,
    dimensiones: [
      { codigo: 'TRAB_EQUIPO', nombre: 'Trabajo en equipo' },
      { codigo: 'ORIENT_RES', nombre: 'Orientación a resultados' },
      { codigo: 'ORG', nombre: 'Organización' },
    ],
  },
  {
    id: 'i0000000-0000-0000-0000-000000000002',
    codigo: 'APT-FICT',
    nombre: 'Prueba de Aptitudes Ficticia',
    version: 2,
    dimensiones: [
      { codigo: 'RAZ_VERBAL', nombre: 'Razonamiento verbal' },
      { codigo: 'RAZ_NUMERICO', nombre: 'Razonamiento numérico' },
    ],
  },
]

const vacio = (v: unknown) => typeof v !== 'string' || v.trim() === ''
const nuevoId = () => crypto.randomUUID()

/** Pagina y, con `q`, filtra por cualquier campo de texto sin distinguir mayúsculas. */
function paginar<T extends object>(todos: T[], { url }: PedidoFalso): RespuestaFalsa {
  const page = Math.max(1, Number(url.searchParams.get('page') ?? 1))
  const pageSize = Math.max(1, Number(url.searchParams.get('pageSize') ?? 10))
  const q = (url.searchParams.get('q') ?? '').trim().toLowerCase()
  const items = q
    ? todos.filter((x) => Object.values(x).some((v) => typeof v === 'string' && v.toLowerCase().includes(q)))
    : todos
  const cuerpo: Paginado<T> = { items: items.slice((page - 1) * pageSize, page * pageSize), total: items.length, page, pageSize }
  return { cuerpo }
}

/** ProblemDetails de validación (C-9): null si no hay errores. */
function validar(reglas: [boolean, string, string][]): RespuestaFalsa | null {
  const errors: Record<string, string[]> = {}
  for (const [falla, campo, mensaje] of reglas) if (falla) (errors[campo] ??= []).push(mensaje)
  return Object.keys(errors).length ? { status: 400, cuerpo: { title: 'Datos inválidos', status: 400, errors } } : null
}

const noEncontrado: RespuestaFalsa = { status: 404, cuerpo: { title: 'No encontrado', status: 404 } }

function buscar<T extends { id: string }>(lista: T[], id: string, cambiar: (fila: T) => RespuestaFalsa | void): RespuestaFalsa {
  const fila = lista.find((x) => x.id === id)
  if (!fila) return noEncontrado
  return cambiar(fila) ?? { cuerpo: fila }
}

type Cuerpo = Record<string, unknown>

function validarEmpresa(c: Cuerpo, id?: string) {
  return validar([
    [vacio(c.razonSocial), 'razonSocial', 'La razón social es obligatoria.'],
    [!/^\d{2}-\d{8}-\d$/.test(String(c.cuit ?? '')), 'cuit', 'El CUIT debe tener el formato 00-00000000-0.'],
    [empresas.some((e) => e.cuit === c.cuit && e.id !== id), 'cuit', 'Ya existe una empresa con ese CUIT.'],
  ])
}

function validarPersona(c: Cuerpo) {
  return [
    [vacio(c.nombre), 'nombre', 'El nombre es obligatorio.'],
    [vacio(c.apellido), 'apellido', 'El apellido es obligatorio.'],
  ] as [boolean, string, string][]
}

function validarPuesto(c: Cuerpo) {
  return validar([
    [vacio(c.titulo), 'titulo', 'El título es obligatorio.'],
    [vacio(c.descripcion), 'descripcion', 'La descripción es obligatoria.'],
  ])
}

const empresaDe = (c: Cuerpo) => empresas.find((e) => e.id === c.empresaId) ?? empresas[0] // sin empresaId: la de C-1

export const rutasGestion: RutasFalsas = {
  'GET /api/empresas': (p) => paginar(empresas, p),
  'POST /api/empresas': ({ cuerpo }) => {
    const c = cuerpo as Cuerpo
    const error = validarEmpresa(c)
    if (error) return error
    const nueva: EmpresaDto = { id: nuevoId(), razonSocial: String(c.razonSocial).trim(), cuit: String(c.cuit), activa: true, fechaAlta: new Date().toISOString() }
    empresas.push(nueva)
    return { status: 201, cuerpo: nueva }
  },
  'PUT /api/empresas/:id': ({ params, cuerpo }) =>
    buscar(empresas, params.id, (e) => {
      const c = cuerpo as Cuerpo
      const error = validarEmpresa(c, e.id)
      if (error) return error
      Object.assign(e, { razonSocial: String(c.razonSocial).trim(), cuit: String(c.cuit) })
    }),
  'PATCH /api/empresas/:id/estado': ({ params, cuerpo }) =>
    buscar(empresas, params.id, (e) => void (e.activa = Boolean((cuerpo as Cuerpo).activa))),

  'GET /api/reclutadores': (p) => paginar(reclutadores, p),
  'GET /api/reclutadores/independientes': (p) => paginar(independientes, p),
  'POST /api/reclutadores/vincular': ({ cuerpo }) => {
    const c = cuerpo as Cuerpo
    const idx = independientes.findIndex((i) => i.usuarioId === c.usuarioId)
    if (idx === -1) return noEncontrado
    const emp = empresas.find((e) => e.id === c.empresaId)
    if (!emp) return noEncontrado
    const [indep] = independientes.splice(idx, 1)
    const nuevo: ReclutadorDto = {
      id: nuevoId(),
      empresaId: emp.id,
      empresaRazonSocial: emp.razonSocial,
      nombre: indep.nombre,
      apellido: indep.apellido,
      email: indep.email,
      activo: true,
    }
    reclutadores.push(nuevo)
    return { status: 201, cuerpo: nuevo }
  },
  'POST /api/reclutadores': ({ cuerpo }) => {
    const c = cuerpo as Cuerpo
    const error = validar([
      ...validarPersona(c),
      [!String(c.email ?? '').includes('@'), 'email', 'El correo no es válido.'],
      [!/^(?=.*\d)(?=.*[a-z])(?=.*[A-Z]).{8,}$/.test(String(c.password ?? '')), 'password',
        'La contraseña inicial necesita al menos 8 caracteres, una mayúscula, una minúscula y un número.'],
    ])
    if (error) return error
    const empresa = empresaDe(c)
    const nuevo: ReclutadorDto = { id: nuevoId(), empresaId: empresa.id, empresaRazonSocial: empresa.razonSocial, nombre: String(c.nombre).trim(), apellido: String(c.apellido).trim(), email: String(c.email).trim(), activo: true }
    reclutadores.push(nuevo)
    return { status: 201, cuerpo: nuevo }
  },
  'PUT /api/reclutadores/:id': ({ params, cuerpo }) =>
    buscar(reclutadores, params.id, (r) => {
      const c = cuerpo as Cuerpo
      const error = validar(validarPersona(c))
      if (error) return error
      Object.assign(r, { nombre: String(c.nombre).trim(), apellido: String(c.apellido).trim() })
    }),
  'PATCH /api/reclutadores/:id/estado': ({ params, cuerpo }) =>
    buscar(reclutadores, params.id, (r) => void (r.activo = Boolean((cuerpo as Cuerpo).activo))),

  'GET /api/puestos': (p) => paginar(puestos, p),
  'POST /api/puestos': ({ cuerpo }) => {
    const c = cuerpo as Cuerpo
    const error = validarPuesto(c)
    if (error) return error
    const empresa = empresaDe(c)
    const nuevo: PuestoDto = { id: nuevoId(), empresaId: empresa.id, empresaRazonSocial: empresa.razonSocial, titulo: String(c.titulo).trim(), descripcion: String(c.descripcion).trim(), activo: true, dimensionesPerfil: 0 }
    puestos.push(nuevo)
    return { status: 201, cuerpo: nuevo }
  },
  'PUT /api/puestos/:id': ({ params, cuerpo }) =>
    buscar(puestos, params.id, (p) => {
      const c = cuerpo as Cuerpo
      const error = validarPuesto(c)
      if (error) return error
      Object.assign(p, { titulo: String(c.titulo).trim(), descripcion: String(c.descripcion).trim() })
    }),
  'PATCH /api/puestos/:id/estado': ({ params, cuerpo }) =>
    buscar(puestos, params.id, (p) => void (p.activo = Boolean((cuerpo as Cuerpo).activo))),
  'GET /api/puestos/:id/perfil': ({ params }) =>
    puestos.some((p) => p.id === params.id) ? { cuerpo: perfiles[params.id] ?? [] } : noEncontrado,
  'PUT /api/puestos/:id/perfil': ({ params, cuerpo }) =>
    buscar(puestos, params.id, (p) => {
      const filas = cuerpo as PuestoDimensionDto[]
      const error = validar(
        filas.flatMap((f, i) => [
          [vacio(f.instrumentoCodigo) || vacio(f.dimensionCodigo), `perfil[${i}]`, `Fila ${i + 1}: elegí cuestionario y dimensión.`],
          [!(f.valorMin >= 0 && f.valorMax <= 100 && f.valorMin <= f.valorMax), `perfil[${i}]`,
            `Fila ${i + 1}: el rango tiene que estar entre 0 y 100 y el mínimo no puede superar al máximo.`],
        ] as [boolean, string, string][]),
      )
      if (error) return error
      perfiles[p.id] = filas
      p.dimensionesPerfil = filas.length
      return { cuerpo: filas }
    }),

  'GET /api/instrumentos/catalogo': () => ({ cuerpo: catalogo }),

  // Compatibilidad: sin `page` responde como el GET /api/candidatos actual de asignación (contratos-gestion.md, punto 1).
  'GET /api/candidatos': (p) =>
    p.url.searchParams.has('page')
      ? paginar(candidatos, p)
      : { cuerpo: candidatos.map(({ id, usuarioId, nombre, apellido, email }) => ({ id, usuarioId, nombre, apellido, email })) },
  'POST /api/candidatos': ({ cuerpo }) => {
    const c = cuerpo as Cuerpo
    const error = validar([
      ...validarPersona(c),
      [!String(c.email ?? '').includes('@'), 'email', 'El correo no es válido.'],
    ])
    if (error) return error
    const texto = (v: unknown) => (vacio(v) ? null : String(v).trim())
    const nuevo: CandidatoDto = {
      id: nuevoId(),
      usuarioId: nuevoId(),
      email: String(c.email).trim(),
      nombre: texto(c.nombre),
      apellido: texto(c.apellido),
      tipoDocumento: texto(c.tipoDocumento),
      numeroDocumento: texto(c.numeroDocumento),
      telefono: texto(c.telefono),
      anonimizado: false,
    }
    candidatos.push(nuevo)
    if (!vacio(c.puestoId)) {
      const pto = puestos.find((p) => p.id === c.puestoId) ?? puestos[0]
      postulaciones.push({
        id: nuevoId(),
        puestoId: pto.id,
        puestoTitulo: pto.titulo,
        empresaId: pto.empresaId,
        empresaRazonSocial: pto.empresaRazonSocial,
        candidatoId: nuevo.id,
        candidatoNombre: nuevo.nombre ?? '',
        candidatoApellido: nuevo.apellido ?? '',
        candidatoEmail: nuevo.email,
        reclutadorId: reclutadores[0].id,
        estado: 'Registrada',
        fechaAlta: new Date().toISOString(),
      })
    }
    return { status: 201, cuerpo: nuevo }
  },
  'PUT /api/candidatos/:id': ({ params, cuerpo }) =>
    buscar(candidatos, params.id, (cand) => {
      const c = cuerpo as Cuerpo
      const texto = (v: unknown) => (vacio(v) ? null : String(v).trim())
      const tipo = texto(c.tipoDocumento)
      const numero = texto(c.numeroDocumento)
      const error = validar([
        ...validarPersona(c),
        [(tipo === null) !== (numero === null), 'numeroDocumento', 'Completá el tipo y el número de documento, o dejá los dos vacíos.'],
        [numero !== null && candidatos.some((x) => x.id !== cand.id && x.tipoDocumento === tipo && x.numeroDocumento === numero),
          'numeroDocumento', 'Ya existe un candidato con ese documento.'],
      ])
      if (error) return error
      Object.assign(cand, {
        nombre: texto(c.nombre),
        apellido: texto(c.apellido),
        tipoDocumento: texto(c.tipoDocumento),
        numeroDocumento: texto(c.numeroDocumento),
        telefono: texto(c.telefono),
      })
    }),

  'GET /api/postulaciones': (p) => {
    const puestoId = p.url.searchParams.get('puestoId')
    const candidatoId = p.url.searchParams.get('candidatoId')
    const estado = p.url.searchParams.get('estado')
    const filtradas = postulaciones.filter(
      (x) =>
        (!puestoId || x.puestoId === puestoId) &&
        (!candidatoId || x.candidatoId === candidatoId) &&
        (!estado || x.estado === estado),
    )
    return paginar(filtradas, p)
  },
  'POST /api/postulaciones': ({ cuerpo }) => {
    const c = cuerpo as Cuerpo
    const pto = puestos.find((x) => x.id === c.puestoId)
    const cand = candidatos.find((x) => x.id === c.candidatoId)
    const error = validar([
      [!pto, 'puestoId', 'Seleccioná un puesto válido.'],
      [!cand, 'candidatoId', 'Seleccioná un candidato válido.'],
      [
        Boolean(pto && cand && postulaciones.some((x) => x.puestoId === pto.id && x.candidatoId === cand.id)),
        'candidatoId',
        'El candidato ya está postulado a este puesto.',
      ],
    ])
    if (error || !pto || !cand) return error!
    const nueva: PostulacionDto = {
      id: nuevoId(),
      puestoId: pto.id,
      puestoTitulo: pto.titulo,
      empresaId: pto.empresaId,
      empresaRazonSocial: pto.empresaRazonSocial,
      candidatoId: cand.id,
      candidatoNombre: cand.nombre ?? '',
      candidatoApellido: cand.apellido ?? '',
      candidatoEmail: cand.email,
      reclutadorId: reclutadores[0].id,
      estado: 'Registrada',
      fechaAlta: new Date().toISOString(),
    }
    postulaciones.push(nueva)
    return { status: 201, cuerpo: nueva }
  },
  'PATCH /api/postulaciones/:id/estado': ({ params, cuerpo }) =>
    buscar(postulaciones, params.id, (post) => {
      const c = cuerpo as Cuerpo
      if (vacio(c.estado)) return validar([[true, 'estado', 'El estado es obligatorio.']])!
      post.estado = String(c.estado)
    }),

  'GET /api/tablero': (p) => {
    const puestoId = p.url.searchParams.get('puestoId')
    const candQ = (p.url.searchParams.get('candidato') ?? '').trim().toLowerCase()
    const etapa = p.url.searchParams.get('etapa')
    const filas: FilaTableroDto[] = postulaciones
      .map((post) => {
        const cand = candidatos.find((c) => c.id === post.candidatoId)
        return {
          postulacionId: post.id,
          puestoId: post.puestoId,
          puestoTitulo: post.puestoTitulo,
          empresaId: post.empresaId,
          empresaRazonSocial: post.empresaRazonSocial,
          candidatoId: post.candidatoId,
          candidatoNombre: post.candidatoNombre,
          candidatoApellido: post.candidatoApellido,
          candidatoEmail: post.candidatoEmail,
          candidatoDocumento: [cand?.tipoDocumento, cand?.numeroDocumento].filter(Boolean).join(' '),
          etapa: post.estado,
          fechaPostulacion: post.fechaAlta,
          evaluacionesTotal: 1,
          evaluacionesAsignadas: post.estado === 'Registrada' ? 1 : 0,
          evaluacionesEnCurso: post.estado === 'EnEvaluacion' ? 1 : 0,
          evaluacionesCorregidas: post.estado === 'Evaluada' || post.estado === 'EnEntrevista' ? 1 : 0,
          ultimaEvaluacionId: 'f0000000-0000-0000-0000-000000000001',
        }
      })
      .filter(
        (f) =>
          (!puestoId || f.puestoId === puestoId) &&
          (!etapa || f.etapa === etapa) &&
          (!candQ ||
            f.candidatoNombre.toLowerCase().includes(candQ) ||
            f.candidatoApellido.toLowerCase().includes(candQ) ||
            f.candidatoEmail.toLowerCase().includes(candQ)),
      )
    return paginar(filas, p)
  },

  'GET /api/reuniones': (p) => {
    const postulacionId = p.url.searchParams.get('postulacionId')
    const lista = postulacionId ? reuniones.filter((r) => r.postulacionId === postulacionId) : reuniones
    return { cuerpo: lista }
  },
  'POST /api/reuniones': ({ cuerpo }) => {
    const c = cuerpo as Cuerpo
    const post = postulaciones.find((x) => x.id === c.postulacionId) ?? postulaciones[0]
    const error = validar([
      [!post, 'postulacionId', 'Seleccioná una postulación.'],
      [vacio(c.fechaHora), 'fechaHora', 'La fecha y hora son obligatorias.'],
      [vacio(c.modalidad), 'modalidad', 'La modalidad es obligatoria.'],
    ])
    if (error || !post) return error!
    const nueva: ReunionDto = {
      id: nuevoId(),
      postulacionId: post.id,
      puestoTitulo: post.puestoTitulo,
      candidatoNombreCompleto: `${post.candidatoApellido}, ${post.candidatoNombre}`,
      fechaHora: String(c.fechaHora),
      modalidad: String(c.modalidad),
      estado: 'Creada',
      participantesUsuarioIds: [],
    }
    reuniones.push(nueva)
    return { status: 201, cuerpo: nueva }
  },
  'PUT /api/reuniones/:id': ({ params, cuerpo }) =>
    buscar(reuniones, params.id, (r) => {
      const c = cuerpo as Cuerpo
      r.fechaHora = String(c.fechaHora ?? r.fechaHora)
      r.modalidad = String(c.modalidad ?? r.modalidad)
      r.estado = 'Modificada'
    }),
  'DELETE /api/reuniones/:id': ({ params }) =>
    buscar(reuniones, params.id, (r) => {
      r.estado = 'Cancelada'
    }),

  'GET /api/solicitudes-derechos': (p) => {
    const estado = p.url.searchParams.get('estado')
    const tipo = p.url.searchParams.get('tipo')
    const filtradas = solicitudesDerechos.filter(
      (s) => (!estado || s.estado === estado) && (!tipo || s.tipo === tipo),
    )
    return paginar(filtradas, p)
  },
  'POST /api/solicitudes-derechos': ({ cuerpo }) => {
    const c = cuerpo as Cuerpo
    const error = validar([[vacio(c.tipo), 'tipo', 'El tipo de solicitud es obligatorio.']])
    if (error) return error
    const ahora = new Date()
    const venc = new Date(ahora.getTime() + 10 * 86400000)
    const nueva: SolicitudDerechosDto = {
      id: nuevoId(),
      candidatoId: candidatos[0].id,
      tipo: String(c.tipo),
      estado: 'Pendiente',
      fechaSolicitud: ahora.toISOString(),
      fechaVencimientoLegal: venc.toISOString(),
      fechaResolucion: null,
      observaciones: String(c.observaciones ?? ''),
    }
    solicitudesDerechos.unshift(nueva)
    return { status: 201, cuerpo: nueva }
  },
  'PATCH /api/solicitudes-derechos/:id': ({ params, cuerpo }) =>
    buscar(solicitudesDerechos, params.id, (s) => {
      const c = cuerpo as Cuerpo
      s.estado = String(c.estado ?? 'Resuelta')
      s.observaciones = String(c.observaciones ?? s.observaciones)
      s.fechaResolucion = new Date().toISOString()
    }),
  'GET /api/mis-datos/exportar': () => {
    const cand = candidatos[0]
    const exp: ExportacionDatosCandidatoDto = {
      candidatoId: cand.id,
      email: cand.email,
      nombre: cand.nombre,
      apellido: cand.apellido,
      tipoDocumento: cand.tipoDocumento,
      numeroDocumento: cand.numeroDocumento,
      telefono: cand.telefono,
      anonimizado: cand.anonimizado,
      fechaExportacion: new Date().toISOString(),
      consentimientos: [
        {
          id: 'con-01',
          versionTexto: '2026.1',
          aceptaTratamientoDatos: true,
          aceptaUsoIA: true,
          fechaHora: '2026-10-10T13:55:00Z',
        },
      ],
      postulaciones: postulaciones
        .filter((p) => p.candidatoId === cand.id)
        .map((p) => ({
          postulacionId: p.id,
          puestoId: p.puestoId,
          puestoTitulo: p.puestoTitulo,
          estado: p.estado,
          fechaAlta: p.fechaAlta,
        })),
      evaluaciones: [],
    }
    return { cuerpo: exp }
  },

  'GET /api/auditoria': (p) => {
    const entidad = p.url.searchParams.get('entidad')
    const filtradas = entidad ? auditoria.filter((a) => a.entidad.toLowerCase().includes(entidad.toLowerCase())) : auditoria
    return paginar(filtradas, p)
  },
}
