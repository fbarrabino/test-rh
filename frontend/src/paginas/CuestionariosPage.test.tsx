import { screen, waitFor } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { CLAVE_SESION } from '../sesion/Sesion'
import { SESION, cuerpoEnviado, json, mockFetch, renderApp } from '../test/utilidades'

const SESION_RECLUTADOR = {
  ...SESION,
  usuario: { ...SESION.usuario, rol: 'Reclutador', nombre: 'Reclutadora Ficticia' },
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

describe('Gestión de cuestionarios y evaluaciones (Reclutador)', () => {
  it('lista los cuestionarios existentes y permite crear uno nuevo', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_RECLUTADOR))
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

    await usuario.click(screen.getByRole('button', { name: 'Asignar evaluación' }))

    expect(await screen.findByRole('status')).toHaveTextContent(
      'Evaluación "Batería — Cuestionario Ficticio de Competencias Laborales" asignada a Lucía Ficticia.',
    )
    expect(fetchFalso.mock.calls[4][0]).toBe('/api/evaluaciones')
    expect(cuerpoEnviado(fetchFalso, 4)).toEqual({
      candidatoId: candidato.id,
      instrumentoId: INSTRUMENTO_FICTICIO.id,
    })

    expect(await screen.findByText('Organización y autonomía')).toBeInTheDocument()
    expect(screen.getByText('P85')).toBeInTheDocument()
    expect(screen.getByText('Alto')).toBeInTheDocument()
  })

  it('al apretar "Nuevo cuestionario" muestra las opciones "Crear uno desde cero" y "Usar plantilla"', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_RECLUTADOR))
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

    // Responder ítem 2 -> habilita el envío final
    await usuario.click(screen.getByRole('radio', { name: /Siempre/i }))

    const botonEnviar = screen.getByRole('button', { name: 'Enviar evaluación finalizada' })
    await waitFor(() => expect(botonEnviar).toBeEnabled())
    await usuario.click(botonEnviar)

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
