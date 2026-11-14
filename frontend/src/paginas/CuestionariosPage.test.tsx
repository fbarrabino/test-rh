import { screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { CLAVE_SESION } from '../sesion/Sesion'
import { SESION, cuerpoEnviado, json, mockFetch, renderApp } from '../test/utilidades'

const SESION_RECLUTADOR = {
  ...SESION,
  usuario: { ...SESION.usuario, rol: 'Reclutador', nombre: 'Reclutadora Ficticia' },
}

const SESION_ADMIN = {
  ...SESION,
  usuario: { ...SESION.usuario, rol: 'Administrador', nombre: 'Admin Ficticio' },
}

const INSTRUMENTO_FICTICIO = {
  id: '11111111-1111-1111-1111-111111111111',
  codigo: 'CPS-FICT',
  nombre: 'Cuestionario Ficticio de Competencias Laborales',
  version: 1,
  tipoCorreccion: 'SumaSimple',
  activo: true,
  cantidadDimensiones: 2,
  cantidadItems: 2,
  usadoEnEvaluaciones: false,
}

const CANDIDATO_FICTICIO = {
  id: '33333333-3333-3333-3333-333333333333',
  usuarioId: '44444444-4444-4444-4444-444444444444',
  nombre: 'Lucía',
  apellido: 'Ficticia',
  email: 'lucia.ficticia@example.com',
}

// Empresa y puesto FICTICIOS (EVA-04): la postulación del candidato a la que se asigna.
const POSTULACION_FICTICIA = {
  id: '66666666-6666-6666-6666-666666666666',
  puestoId: '99999999-9999-9999-9999-999999999999',
  puestoTitulo: 'Analista Ficticio de Operaciones',
  empresaId: '12121212-1212-1212-1212-121212121212',
  empresaRazonSocial: 'Logística Andina S.A. (FICTICIA)',
  candidatoId: CANDIDATO_FICTICIO.id,
  candidatoNombre: 'Lucía',
  candidatoApellido: 'Ficticia',
  candidatoEmail: CANDIDATO_FICTICIO.email,
  reclutadorId: '13131313-1313-1313-1313-131313131313',
  estado: 'EnEvaluacion',
  fechaAlta: '2026-11-13T12:00:00Z',
}

const paginado = <T,>(items: T[]) => ({ items, total: items.length, page: 1, pageSize: 10 })

const bateriaFicticia = (id: string, nombre: string, puestoId: string) => ({
  id,
  puestoId,
  nombre,
  activa: true,
  instrumentos: [
    {
      instrumentoId: INSTRUMENTO_FICTICIO.id,
      codigo: INSTRUMENTO_FICTICIO.codigo,
      nombre: INSTRUMENTO_FICTICIO.nombre,
      version: 1,
      orden: 1,
    },
  ],
  codigoAcceso: 'BAT-FICT',
})

describe('Gestión de cuestionarios y evaluaciones (Reclutador)', () => {
  it('lista los cuestionarios existentes y permite al Administrador crear uno nuevo', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_ADMIN))
    const creadoDetalle = {
      ...INSTRUMENTO_FICTICIO,
      id: '22222222-2222-2222-2222-222222222222',
      codigo: 'LIDER-FICT',
      nombre: 'Cuestionario Ficticio de Liderazgo',
      dimensiones: [{ id: 'd1', codigo: 'DIM1', nombre: 'Organización y autonomía', baremos: [] }],
      items: [],
      umbrales: [],
    }

    const fetchFalso = mockFetch(
      json([INSTRUMENTO_FICTICIO]),
      json([]),
      json(creadoDetalle, 201),
      json([INSTRUMENTO_FICTICIO, { ...INSTRUMENTO_FICTICIO, ...creadoDetalle }]),
      json([]),
    )

    const usuario = renderApp('/instrumentos')

    expect(
      await screen.findByRole('heading', {
        level: 3,
        name: 'Cuestionario Ficticio de Competencias Laborales',
      }),
    ).toBeInTheDocument()

    await usuario.click(screen.getByRole('button', { name: 'Nuevo cuestionario' }))
    await usuario.type(screen.getByLabelText(/Código del cuestionario/i), 'LIDER-FICT')
    await usuario.type(
      screen.getByLabelText('Nombre del cuestionario'),
      'Cuestionario Ficticio de Liderazgo',
    )
    await usuario.type(
      screen.getByLabelText('Enunciado del ítem #1'),
      'Coordino tareas con claridad junto al equipo.',
    )

    await usuario.click(screen.getByRole('button', { name: 'Guardar cuestionario' }))

    expect(await screen.findByRole('status')).toHaveTextContent(
      'Cuestionario "Cuestionario Ficticio de Liderazgo" (LIDER-FICT v1) creado.',
    )
    expect(fetchFalso.mock.calls[2][0]).toBe('/api/instrumentos')
    expect(cuerpoEnviado(fetchFalso, 2).codigo).toBe('LIDER-FICT')

    // Cambiar al apartado separado de Baterías
    await usuario.click(screen.getByRole('tab', { name: /Apartado de Baterías/i }))
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Baterías de evaluación' }),
    ).toBeInTheDocument()
  }, 15000)

  it('permite asignar un cuestionario a un candidato y muestra los puntajes corregidos', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_RECLUTADOR))
    const candidato = {
      id: '33333333-3333-3333-3333-333333333333',
      usuarioId: '44444444-4444-4444-4444-444444444444',
      nombre: 'Lucía',
      apellido: 'Ficticia',
      email: 'lucia.ficticia@example.com',
    }
    const evaluacionCorregida = {
      id: '55555555-5555-5555-5555-555555555555',
      postulacionId: '66666666-6666-6666-6666-666666666666',
      candidatoId: candidato.id,
      candidatoNombreCompleto: 'Lucía Ficticia',
      candidatoEmail: candidato.email,
      bateriaId: '77777777-7777-7777-7777-777777777777',
      bateriaNombre: 'Batería — Cuestionario Ficticio de Competencias Laborales',
      estado: 'Corregida',
      totalItems: 2,
      itemsRespondidos: 2,
      fechaAsignacion: '2026-10-21T15:00:00Z',
      fechaInicio: '2026-10-21T15:05:00Z',
      fechaEnvio: '2026-10-21T15:10:00Z',
      fechaCorreccion: '2026-10-21T15:10:00Z',
      puntajeTotal: 8,
      puntajesDimension: [
        {
          instrumentoId: INSTRUMENTO_FICTICIO.id,
          instrumentoNombre: INSTRUMENTO_FICTICIO.nombre,
          dimensionCodigo: 'ORG',
          dimensionNombre: 'Organización y autonomía',
          valorBruto: 8,
          percentil: 85,
          descriptor: 'Alto',
        },
      ],
    }

    const fetchFalso = mockFetch(
      json([candidato]),
      json([INSTRUMENTO_FICTICIO]),
      json([]),
      json([]),
      json(paginado([POSTULACION_FICTICIA])),
      json(evaluacionCorregida, 201),
      json([candidato]),
      json([INSTRUMENTO_FICTICIO]),
      json([]),
      json([evaluacionCorregida]),
    )

    const usuario = renderApp('/evaluaciones')

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Evaluaciones y asignaciones' }),
    ).toBeInTheDocument()
    expect(
      await screen.findByRole('option', { name: /Analista Ficticio de Operaciones/ }),
    ).toBeInTheDocument()
    expect(fetchFalso.mock.calls[4][0]).toBe(
      `/api/postulaciones?page=1&pageSize=10&candidatoId=${candidato.id}`,
    )

    await usuario.click(screen.getByRole('button', { name: 'Asignar evaluación' }))

    expect(await screen.findByRole('status')).toHaveTextContent(
      'Evaluación "Batería — Cuestionario Ficticio de Competencias Laborales" asignada a Lucía Ficticia.',
    )
    expect(fetchFalso.mock.calls[5][0]).toBe('/api/evaluaciones')
    expect(cuerpoEnviado(fetchFalso, 5)).toEqual({
      candidatoId: candidato.id,
      instrumentoId: INSTRUMENTO_FICTICIO.id,
      postulacionId: POSTULACION_FICTICIA.id,
    })

    expect(await screen.findByText('Organización y autonomía')).toBeInTheDocument()
    expect(screen.getByText('P85')).toBeInTheDocument()
    expect(screen.getByText('Alto')).toBeInTheDocument()
  })

  it('con una postulación elegida solo ofrece las baterías de su puesto y la envía junto a la batería', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_RECLUTADOR))
    const delPuesto = bateriaFicticia(
      '14141414-1414-1414-1414-141414141414',
      'Batería Ficticia de Operaciones',
      POSTULACION_FICTICIA.puestoId,
    )
    const deOtroPuesto = bateriaFicticia(
      '15151515-1515-1515-1515-151515151515',
      'Batería Ficticia de Ventas',
      '16161616-1616-1616-1616-161616161616',
    )

    const fetchFalso = mockFetch(
      json([CANDIDATO_FICTICIO]),
      json([INSTRUMENTO_FICTICIO]),
      json([delPuesto, deOtroPuesto]),
      json([]),
      json(paginado([POSTULACION_FICTICIA])),
      // La respuesta de la asignación no importa acá: solo se verifica el cuerpo enviado.
      json({ title: 'Error ficticio', errors: { '': ['Error ficticio.'] } }, 400),
    )

    const usuario = renderApp('/evaluaciones')
    expect(
      await screen.findByRole('option', { name: /Analista Ficticio de Operaciones/ }),
    ).toBeInTheDocument()

    await usuario.selectOptions(screen.getByLabelText('Tipo de asignación'), 'bateria')
    const selectorBateria = screen.getByLabelText('Batería a asignar')
    expect(
      within(selectorBateria).getByRole('option', { name: 'Batería Ficticia de Operaciones' }),
    ).toBeInTheDocument()
    expect(
      within(selectorBateria).queryByRole('option', { name: 'Batería Ficticia de Ventas' }),
    ).not.toBeInTheDocument()

    // Sin postulación (puesto general) vuelven a ofrecerse todas las baterías activas.
    await usuario.selectOptions(screen.getByLabelText('Postulación'), '')
    expect(
      within(screen.getByLabelText('Batería a asignar')).getByRole('option', {
        name: 'Batería Ficticia de Ventas',
      }),
    ).toBeInTheDocument()

    await usuario.selectOptions(screen.getByLabelText('Postulación'), POSTULACION_FICTICIA.id)
    await usuario.click(screen.getByRole('button', { name: 'Asignar evaluación' }))

    await waitFor(() => expect(fetchFalso.mock.calls.length).toBeGreaterThanOrEqual(6))
    expect(fetchFalso.mock.calls[5][0]).toBe('/api/evaluaciones')
    expect(cuerpoEnviado(fetchFalso, 5)).toEqual({
      candidatoId: CANDIDATO_FICTICIO.id,
      bateriaId: delPuesto.id,
      postulacionId: POSTULACION_FICTICIA.id,
    })
  })

  it('al apretar "Nuevo cuestionario" como Administrador muestra las opciones "Crear uno desde cero" y "Usar plantilla"', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_ADMIN))
    const instaladoIpv = {
      id: 'aaaa9999-9999-9999-9999-999999999999',
      codigo: 'IPV-VENTAS',
      nombre: 'Inventario Situacional de Perfil Comercial y Persuasión',
      version: 1,
      tipoCorreccion: 'SumaSimple',
      activo: true,
      usadoEnEvaluaciones: false,
      dimensiones: [],
      items: [],
      umbrales: [],
    }

    const fetchFalso = mockFetch(
      json([]),
      json([]),
      json(instaladoIpv, 201),
      json([
        {
          id: instaladoIpv.id,
          codigo: instaladoIpv.codigo,
          nombre: instaladoIpv.nombre,
          version: 1,
          tipoCorreccion: 'SumaSimple',
          activo: true,
          cantidadDimensiones: 4,
          cantidadItems: 8,
          usadoEnEvaluaciones: false,
        },
      ]),
      json([]),
    )

    const usuario = renderApp('/instrumentos')

    await usuario.click(await screen.findByRole('button', { name: 'Nuevo cuestionario' }))

    expect(screen.getByRole('button', { name: 'Crear uno desde cero' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Usar plantilla' })).toBeInTheDocument()

    await usuario.click(screen.getByRole('button', { name: 'Usar plantilla' }))

    expect(
      screen.getByRole('heading', {
        level: 3,
        name: 'Inventario Situacional de Perfil Comercial y Persuasión',
      }),
    ).toBeInTheDocument()

    await usuario.click(screen.getByRole('button', { name: 'Ver preguntas (8)' }))
    expect(
      screen.getByText(/B\.\.\. tiene un proyecto importante para la promoción de un nuevo servicio/i),
    ).toBeInTheDocument()

    const botonesHabilitar = screen.getAllByRole('button', {
      name: 'Habilitar plantilla directo',
    })
    await usuario.click(botonesHabilitar[0])

    expect(await screen.findByRole('status')).toHaveTextContent(
      'Plantilla "Inventario Situacional de Perfil Comercial y Persuasión" creada y habilitada en tu catálogo (código para candidatos: IPV-VENTAS).',
    )
    expect(fetchFalso.mock.calls[2][0]).toBe('/api/instrumentos/predeterminados/IPV-VENTAS')
  })

  it('como Reclutador muestra el catálogo en modo lectura sin botones de edición', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_RECLUTADOR))
    mockFetch(json([INSTRUMENTO_FICTICIO]), json([]))

    renderApp('/instrumentos')

    expect(
      await screen.findByRole('heading', {
        level: 3,
        name: 'Cuestionario Ficticio de Competencias Laborales',
      }),
    ).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Nuevo cuestionario' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Importar desde JSON' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Ver / Editar' })).toBeNull()
  })
})

describe('Rendición de cuestionarios (Candidato)', () => {
  it('exige consentimiento informado, retoma en el ítem pendiente, registra latencia y envía la evaluación', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION))
    const evalId = '88888888-8888-8888-8888-888888888888'
    const item1Id = 'aaaa1111-1111-1111-1111-111111111111'
    const item2Id = 'bbbb2222-2222-2222-2222-222222222222'
    const op1Id = 'cccc1111-1111-1111-1111-111111111111'
    const op2Id = 'dddd2222-2222-2222-2222-222222222222'

    const estadoInicial = {
      id: evalId,
      titulo: 'Batería Inicial de Competencias (Ficticia)',
      estado: 'Asignada',
      consentimientoAceptado: false,
      textoConsentimiento: 'Texto ficticio de consentimiento informado.',
      items: [
        {
          id: item1Id,
          instrumentoId: INSTRUMENTO_FICTICIO.id,
          instrumentoNombre: INSTRUMENTO_FICTICIO.nombre,
          ordenGlobal: 1,
          ordenEnInstrumento: 1,
          enunciado: 'Planifico mis actividades semanales con anticipación.',
          opciones: [
            { id: op1Id, orden: 1, texto: 'Nunca' },
            { id: op2Id, orden: 2, texto: 'Siempre' },
          ],
        },
        {
          id: item2Id,
          instrumentoId: INSTRUMENTO_FICTICIO.id,
          instrumentoNombre: INSTRUMENTO_FICTICIO.nombre,
          ordenGlobal: 2,
          ordenEnInstrumento: 2,
          enunciado: 'Escucho activamente las propuestas del equipo.',
          opciones: [
            { id: op1Id, orden: 1, texto: 'Nunca' },
            { id: op2Id, orden: 2, texto: 'Siempre' },
          ],
        },
      ],
      respuestas: [],
      siguienteItemId: item1Id,
    }

    const estadoEnCurso = {
      ...estadoInicial,
      estado: 'EnCurso',
      consentimientoAceptado: true,
    }

    const fetchFalso = mockFetch(
      json(estadoInicial),
      json(estadoEnCurso),
      json({ itemId: item1Id, opcionRespuestaId: op2Id, latenciaMs: 120 }),
      json({ itemId: item2Id, opcionRespuestaId: op2Id, latenciaMs: 95 }),
      json({
        id: evalId,
        titulo: estadoInicial.titulo,
        instrumentos: [INSTRUMENTO_FICTICIO.nombre],
        estado: 'Corregida',
        totalItems: 2,
        itemsRespondidos: 2,
        fechaAsignacion: '2026-10-21T15:00:00Z',
        fechaInicio: '2026-10-21T15:01:00Z',
        fechaEnvio: '2026-10-21T15:02:00Z',
      }),
    )

    const usuario = renderApp(`/mis-evaluaciones/${evalId}`)

    expect(
      await screen.findByText('Texto ficticio de consentimiento informado.'),
    ).toBeInTheDocument()

    const casillas = screen.getAllByRole('checkbox')
    await usuario.click(casillas[0])
    await usuario.click(casillas[1])
    await usuario.click(screen.getByRole('button', { name: 'Aceptar y comenzar cuestionario' }))

    expect(
      await screen.findByRole('heading', {
        level: 2,
        name: '1. Planifico mis actividades semanales con anticipación.',
      }),
    ).toBeInTheDocument()

    // Responder ítem 1 -> avanza automáticamente al ítem 2
    await usuario.click(screen.getByRole('radio', { name: /Siempre/i }))

    expect(
      await screen.findByRole('heading', {
        level: 2,
        name: '2. Escucho activamente las propuestas del equipo.',
      }),
    ).toBeInTheDocument()

    const cuerpoResp1 = cuerpoEnviado(fetchFalso, 2)
    expect(cuerpoResp1.itemId).toBe(item1Id)
    expect(cuerpoResp1.opcionRespuestaId).toBe(op2Id)
    expect(cuerpoResp1.latenciaMs).toBeGreaterThanOrEqual(1)

    // Responder ítem 2 -> habilita la revisión antes del envío
    await usuario.click(screen.getByRole('radio', { name: /Siempre/i }))

    const botonRevisar = screen.getByRole('button', { name: 'Revisar y enviar' })
    await waitFor(() => expect(botonRevisar).toBeEnabled())
    await usuario.click(botonRevisar)

    // Revisión: muestra cada respuesta y pide confirmar; todavía no envió nada.
    const revision = await screen.findByRole('region', { name: 'Revisión antes del envío' })
    expect(within(revision).getAllByText('Siempre')).toHaveLength(2)
    expect(within(revision).getByText(/ya no vas a poder modificar tus respuestas/)).toBeInTheDocument()
    expect(fetchFalso).toHaveBeenCalledTimes(4)

    // Volver a una pregunta desde la revisión y regresar.
    await usuario.click(within(revision).getByRole('button', { name: 'Cambiar la respuesta del ítem 1' }))
    expect(
      await screen.findByRole('heading', {
        level: 2,
        name: '1. Planifico mis actividades semanales con anticipación.',
      }),
    ).toBeInTheDocument()
    await usuario.click(screen.getByRole('button', { name: 'Revisar y enviar' }))

    await usuario.click(await screen.findByRole('button', { name: 'Confirmar envío definitivo' }))
    expect(fetchFalso.mock.calls[4][0]).toBe(`/api/mis-evaluaciones/${evalId}/enviar`)

    expect(
      await screen.findByRole('heading', {
        level: 1,
        name: '¡Gracias por completar tu evaluación!',
      }),
    ).toBeInTheDocument()
  })

  it('permite al candidato desbloquear un test ingresando el código compartido por el reclutador', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION))
    const evaluacionDesbloqueada = {
      id: '99999999-9999-9999-9999-999999999999',
      titulo: 'Cuestionario Ficticio de Competencias Laborales',
      instrumentos: ['Cuestionario Ficticio de Competencias Laborales'],
      estado: 'Asignada',
      totalItems: 4,
      itemsRespondidos: 0,
      fechaAsignacion: '2026-10-21T18:00:00Z',
      fechaInicio: null,
      fechaEnvio: null,
    }

    const fetchFalso = mockFetch(json([]), json(evaluacionDesbloqueada, 201))
    const usuario = renderApp('/mis-evaluaciones')

    expect(
      await screen.findByRole('heading', { level: 3, name: 'No tenés evaluaciones pendientes' }),
    ).toBeInTheDocument()

    await usuario.type(screen.getByLabelText('Código de acceso al test'), 'cps-fict')
    await usuario.click(screen.getByRole('button', { name: 'Desbloquear test' }))

    expect(await screen.findByRole('status')).toHaveTextContent(
      '¡Evaluación "Cuestionario Ficticio de Competencias Laborales" desbloqueada! Ya podés comenzar a responderla.',
    )
    expect(fetchFalso.mock.calls[1][0]).toBe('/api/mis-evaluaciones/desbloquear')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({ codigo: 'CPS-FICT' })
    expect(screen.getByRole('link', { name: 'Comenzar evaluación' })).toBeInTheDocument()
  })
})
