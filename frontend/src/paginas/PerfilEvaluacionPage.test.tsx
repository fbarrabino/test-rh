import { screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { perfilFicticio } from '../api/mocks/perfilFicticio'
import { CLAVE_SESION } from '../sesion/Sesion'
import { SESION, json, mockFetch, renderApp } from '../test/utilidades'

// Datos ficticios.
const EVALUACION_ID = '00000000-0000-0000-0000-0000000000e1'
const SESION_RECLUTADOR = { ...SESION, usuario: { ...SESION.usuario, rol: 'Reclutador' } }

function abrirPerfil(...respuestas: Response[]) {
  sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_RECLUTADOR))
  const fetchFalso = mockFetch(...respuestas)
  renderApp(`/evaluaciones/${EVALUACION_ID}/perfil`)
  return fetchFalso
}

describe('Perfil vs. requerido y validez (EVA-08)', () => {
  it('pide el perfil de la evaluación al contrato C-6 con el token', async () => {
    const fetchFalso = abrirPerfil(json(perfilFicticio(EVALUACION_ID)))

    await screen.findByRole('heading', { level: 1, name: 'Perfil vs. perfil requerido' })

    const [url, init] = fetchFalso.mock.calls[0]
    expect(url).toBe(`/api/evaluaciones/${EVALUACION_ID}/perfil`)
    expect((init as RequestInit).headers).toMatchObject({ Authorization: 'Bearer token-de-prueba' })
  })

  it('muestra cada dimensión con su estado en texto, su percentil y el rango requerido', async () => {
    abrirPerfil(json(perfilFicticio(EVALUACION_ID)))

    const lista = await screen.findByRole('list', { name: 'Dimensiones' })
    const filas = within(lista).getAllByRole('listitem')
    expect(filas).toHaveLength(4)

    expect(filas[0]).toHaveTextContent('Organización y planificación')
    expect(filas[0]).toHaveTextContent('Dentro del rango requerido')
    expect(filas[0]).toHaveTextContent('Percentil 72 · Consolidado')
    expect(filas[0]).toHaveTextContent('Rango requerido: 60 a 90')

    expect(filas[1]).toHaveTextContent('Fuera del rango requerido (por debajo del mínimo)')
    expect(filas[2]).toHaveTextContent('A profundizar en la entrevista')
    expect(filas[3]).toHaveTextContent('Sin baremo: no se ubica en la escala de percentiles')
    expect(filas[3]).toHaveTextContent('El puesto no define un rango para esta dimensión')
  })

  it('resume cuántas dimensiones hay en cada estado', async () => {
    abrirPerfil(json(perfilFicticio(EVALUACION_ID)))

    const resumen = await screen.findByRole('list', { name: 'Resumen del contraste' })
    expect(resumen).toHaveTextContent('1 dentro del rango')
    expect(resumen).toHaveTextContent('1 fuera del rango')
    expect(resumen).toHaveTextContent('1 a profundizar')
  })

  it('marca el protocolo para revisión cuando un detector supera su umbral', async () => {
    abrirPerfil(json(perfilFicticio(EVALUACION_ID)))

    expect(await screen.findByRole('alert')).toHaveTextContent('Protocolo marcado para revisión')
    const tabla = screen.getByRole('table', { name: 'Detectores de validez' })
    const latencia = within(tabla).getByRole('row', { name: /Latencia por ítem/ })
    expect(latencia).toHaveTextContent('Superó el umbral')
    expect(within(tabla).getByRole('row', { name: /Deseabilidad social/ })).toHaveTextContent('Dentro del umbral')
  })

  it('sin detectores marcados no muestra la alerta', async () => {
    const perfil = perfilFicticio(EVALUACION_ID)
    abrirPerfil(json({ ...perfil, validez: perfil.validez.map((v) => ({ ...v, marcado: false })) }))

    await screen.findByRole('table', { name: 'Detectores de validez' })
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('nunca muestra un veredicto de aptitud', async () => {
    abrirPerfil(json(perfilFicticio(EVALUACION_ID)))

    await screen.findByRole('list', { name: 'Dimensiones' })
    expect(document.body.textContent).not.toMatch(/\b(apto|apta|no apto|idóneo)\b/i)
  })

  it.each([
    [409, 'La evaluación todavía no está corregida'],
    [404, 'No encontramos esta evaluación'],
  ])('ante un %i explica el problema', async (status, mensaje) => {
    abrirPerfil(json({ title: 'Error' }, status))

    expect(await screen.findByRole('alert')).toHaveTextContent(mensaje)
  })
})

describe('Acceso desde el seguimiento de evaluaciones', () => {
  it('las evaluaciones corregidas enlazan a su perfil y las demás no', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_RECLUTADOR))
    const evaluacion = {
      id: EVALUACION_ID,
      postulacionId: 'p1',
      candidatoId: 'c1',
      candidatoNombreCompleto: 'Persona Ficticia',
      candidatoEmail: 'ficticia@example.com',
      bateriaId: 'b1',
      bateriaNombre: 'Batería Ficticia',
      estado: 'Corregida',
      totalItems: 4,
      itemsRespondidos: 4,
      fechaAsignacion: '2026-11-01T10:00:00Z',
      fechaInicio: null,
      fechaEnvio: null,
      fechaCorreccion: '2026-11-02T14:00:00Z',
      puntajeTotal: 21,
      puntajesDimension: [],
    }
    mockFetch(json([]), json([]), json([]), json([evaluacion, { ...evaluacion, id: 'otra', estado: 'Asignada' }]))

    renderApp('/evaluaciones')

    const enlaces = await screen.findAllByRole('link', { name: 'Ver perfil vs. requerido' })
    expect(enlaces).toHaveLength(1)
    expect(enlaces[0]).toHaveAttribute('href', `/evaluaciones/${EVALUACION_ID}/perfil`)
  })
})
