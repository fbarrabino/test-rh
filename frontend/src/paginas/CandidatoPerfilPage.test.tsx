import { screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { CLAVE_SESION } from '../sesion/Sesion'
import { SESION, cuerpoEnviado, json, mockFetch, renderApp } from '../test/utilidades'

const CANDIDATO = {
  id: 'c1',
  usuarioId: 'u-c1',
  email: 'lucas.gomez@gmail.com',
  nombre: 'Lucas',
  apellido: 'Gómez',
  tipoDocumento: 'DNI',
  numeroDocumento: '38111222',
  telefono: '11-5555-0101',
  anonimizado: false,
}

const POSTULACION = {
  id: 'post-1',
  puestoId: 'p1',
  puestoTitulo: 'Analista QA',
  empresaId: 'e1',
  empresaRazonSocial: 'Empresa Demo S.A.',
  candidatoId: 'c1',
  candidatoNombre: 'Lucas',
  candidatoApellido: 'Gómez',
  candidatoEmail: 'lucas.gomez@gmail.com',
  reclutadorId: 'r1',
  estado: 'Registrada',
  fechaAlta: '2026-11-10T10:00:00Z',
}

const EVALUACION = {
  id: 'ev-1',
  postulacionId: 'post-1',
  candidatoId: 'c1',
  candidatoNombreCompleto: 'Lucas Gómez',
  candidatoEmail: 'lucas.gomez@gmail.com',
  bateriaId: 'bat-1',
  bateriaNombre: 'Batería Analista',
  estado: 'Corregida',
  totalItems: 10,
  itemsRespondidos: 10,
  fechaAsignacion: '2026-11-11T10:00:00Z',
  fechaInicio: '2026-11-11T11:00:00Z',
  fechaEnvio: '2026-11-11T11:15:00Z',
  fechaCorreccion: '2026-11-11T11:15:05Z',
  puntajeTotal: 82,
  puntajesDimension: [
    {
      instrumentoId: 'inst-1',
      instrumentoNombre: 'Situacional',
      dimensionCodigo: 'AUT',
      dimensionNombre: 'Autonomía',
      valorBruto: 82,
      percentil: 75,
    },
  ],
}

const REUNION = {
  id: 'reu-1',
  postulacionId: 'post-1',
  puestoTitulo: 'Analista QA',
  candidatoNombreCompleto: 'Lucas Gómez',
  fechaHora: '2026-11-20T15:00:00Z',
  modalidad: 'Virtual',
  estado: 'Programada',
  participantesUsuarioIds: ['u-r1', 'u-c1'],
}

function conReclutador() {
  sessionStorage.setItem(
    CLAVE_SESION,
    JSON.stringify({
      ...SESION,
      usuario: {
        ...SESION.usuario,
        rol: 'Reclutador',
        rolEnEmpresa: 'Dueno',
        empresaId: 'e1',
        reclutadorId: 'r1',
      },
    }),
  )
}

describe('Perfil de candidato (/candidatos/:id)', () => {
  it('muestra datos personales, postulaciones, evaluaciones y reuniones del candidato', async () => {
    conReclutador()
    const fetchFalso = mockFetch(
      json(CANDIDATO),
      json({ items: [POSTULACION], total: 1, page: 1, pageSize: 50 }),
      json([EVALUACION]),
      json([REUNION, { ...REUNION, id: 'reu-ajena', postulacionId: 'post-otra' }]),
    )

    renderApp('/candidatos/c1')

    expect(await screen.findByRole('heading', { level: 1, name: 'Gómez, Lucas' })).toBeInTheDocument()
    expect(screen.getByText('DNI 38111222')).toBeInTheDocument()
    expect(screen.getByText('Batería Analista')).toBeInTheDocument()
    expect(screen.getByText(/Autonomía:/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Contraste con puesto' })).toHaveAttribute('href', '/evaluaciones/ev-1/perfil')
    expect(screen.getByRole('link', { name: 'Informe IA' })).toHaveAttribute('href', '/evaluaciones/ev-1/informe')

    const tablaReuniones = screen.getByRole('table', { name: 'Reuniones del candidato' })
    expect(within(tablaReuniones).getAllByRole('row')).toHaveLength(2)
    expect(fetchFalso.mock.calls[2][0]).toBe('/api/evaluaciones?candidatoId=c1')
  })

  it('permite editar datos del candidato y avanzar el estado de la postulación', async () => {
    conReclutador()
    const candEditado = { ...CANDIDATO, telefono: '11-9999-8888' }
    const postActualizada = { ...POSTULACION, estado: 'EnEvaluacion' }
    const fetchFalso = mockFetch(
      json(CANDIDATO),
      json({ items: [POSTULACION], total: 1, page: 1, pageSize: 50 }),
      json([]),
      json([]),
      json(candEditado),
      json(postActualizada),
      json(candEditado),
      json({ items: [postActualizada], total: 1, page: 1, pageSize: 50 }),
      json([]),
      json([]),
    )

    const usuario = renderApp('/candidatos/c1')
    await usuario.click(await screen.findByRole('button', { name: 'Editar datos' }))
    const telInput = screen.getByLabelText('Teléfono')
    await usuario.clear(telInput)
    await usuario.type(telInput, '11-9999-8888')
    await usuario.click(screen.getByRole('button', { name: 'Guardar cambios' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Datos del candidato actualizados.')
    expect(fetchFalso.mock.calls[4][0]).toBe('/api/candidatos/c1')
    expect(cuerpoEnviado(fetchFalso, 4)).toEqual({
      nombre: 'Lucas',
      apellido: 'Gómez',
      tipoDocumento: 'DNI',
      numeroDocumento: '38111222',
      telefono: '11-9999-8888',
    })

    await usuario.click(screen.getByRole('button', { name: 'Pasar a En evaluación' }))
    expect(await screen.findByRole('status')).toHaveTextContent('Postulación actualizada a "En evaluación".')
    expect(fetchFalso.mock.calls[5][0]).toBe('/api/postulaciones/post-1/estado')
    expect(cuerpoEnviado(fetchFalso, 5)).toEqual({ estado: 'EnEvaluacion' })
  })
})
