import { screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import {
  AVISO_VALIDEZ,
  ESCENARIOS_PERFIL,
  perfilFicticio,
  validezFicticia,
  type EscenarioPerfil,
} from '../api/mocks/perfilFicticio'
import { CLAVE_SESION } from '../sesion/Sesion'
import { SESION, json, mockFetch, renderApp } from '../test/utilidades'

// Datos ficticios.
const EVALUACION_ID = ESCENARIOS_PERFIL.conBrechas
const SESION_RECLUTADOR = { ...SESION, usuario: { ...SESION.usuario, rol: 'Reclutador' } }

function abrirPerfil(evaluacionId: string, ...respuestas: Response[]) {
  sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_RECLUTADOR))
  const fetchFalso = mockFetch(...respuestas)
  renderApp(`/evaluaciones/${evaluacionId}/perfil`)
  return fetchFalso
}

const abrirEscenario = (escenario: EscenarioPerfil) => {
  const id = ESCENARIOS_PERFIL[escenario]
  return abrirPerfil(id, json(perfilFicticio(id)), json(validezFicticia(id)))
}

const tablaEquivalente = () => screen.findByRole('table', { name: 'Tabla equivalente del gráfico' })

/** Filas del cuerpo de la tabla con sus celdas: [percentil, rango, estado, brecha, bruto, descriptor]. */
async function filasTabla() {
  const tabla = await tablaEquivalente()
  return within(tabla)
    .getAllByRole('row')
    .slice(1)
    .map((fila) => ({ fila, celdas: within(fila).getAllByRole('cell').map((c) => c.textContent ?? '') }))
}

const ESTADOS_ESPERADOS: Record<EscenarioPerfil, Record<string, string>> = {
  coincide: { ORG: 'Coincide', PRES: 'Coincide', EQUIPO: 'Coincide', COM: 'Coincide' },
  conBrechas: { ORG: 'Coincide', PRES: 'Por debajo', EQUIPO: 'Coincide', DET: 'Por encima', ADAP: 'Por debajo' },
  noEvaluadas: { ORG: 'Coincide', PRES: 'Por debajo', COM: 'No evaluada', LID: 'No evaluada', CREA: 'No evaluada' },
}

const ESCENARIOS = Object.keys(ESCENARIOS_PERFIL) as EscenarioPerfil[]

describe('Perfil vs. requerido y validez (EVA-08)', () => {
  it('pide el perfil (C-6) y la validez (EVA-05) de la evaluación con el token', async () => {
    const fetchFalso = abrirEscenario('conBrechas')

    await screen.findByRole('heading', { level: 1, name: 'Perfil vs. perfil requerido' })

    expect(fetchFalso.mock.calls.map(([url]) => url)).toEqual([
      `/api/evaluaciones/${EVALUACION_ID}/perfil`,
      `/api/evaluaciones/${EVALUACION_ID}/validez`,
    ])
    for (const [, init] of fetchFalso.mock.calls) {
      expect((init as RequestInit).headers).toMatchObject({ Authorization: 'Bearer token-de-prueba' })
    }
  })

  it.each(ESCENARIOS)('escenario «%s»: cada dimensión muestra su estado en texto e ícono', async (escenario) => {
    abrirEscenario(escenario)

    const filas = await filasTabla()
    const esperados = ESTADOS_ESPERADOS[escenario]
    expect(filas).toHaveLength(Object.keys(esperados).length)
    for (const { fila, celdas } of filas) {
      const codigo = fila.getAttribute('data-dimension')!.replace('CPS-FICT-', '')
      expect(celdas[2]).toContain(esperados[codigo])
    }

    const resumen = screen.getByRole('list', { name: 'Resumen del contraste' })
    const cuenta = (estado: string) => Object.values(esperados).filter((e) => e === estado).length
    for (const estado of ['Coincide', 'Por debajo', 'Por encima', 'No evaluada']) {
      expect(resumen).toHaveTextContent(`${estado}: ${cuenta(estado)}`)
    }
  })

  it('las dimensiones no evaluadas explican por qué no se contrastan', async () => {
    abrirEscenario('noEvaluadas')

    const tabla = await tablaEquivalente()
    expect(within(tabla).getByRole('row', { name: /Comunicación/ })).toHaveTextContent('La batería no evaluó esta dimensión')
    expect(within(tabla).getByRole('row', { name: /Liderazgo/ })).toHaveTextContent('Sin baremo')
    expect(within(tabla).getByRole('row', { name: /Creatividad/ })).toHaveTextContent('El puesto no define un rango')
  })

  it.each(ESCENARIOS)('escenario «%s»: la tabla equivalente muestra los mismos valores que el gráfico', async (escenario) => {
    abrirEscenario(escenario)

    const filas = await filasTabla()
    const radar = document.querySelectorAll('.perfil-radar [data-dimension]')
    const barras = document.querySelectorAll('.perfil-barras [data-dimension]')
    expect(radar).toHaveLength(filas.length)
    expect(barras).toHaveLength(filas.length)

    filas.forEach(({ fila, celdas }, i) => {
      const clave = fila.getAttribute('data-dimension')!
      const [percentil, rango, estado] = celdas
      for (const grafico of [radar[i], barras[i]]) {
        expect(grafico.getAttribute('data-dimension')).toBe(clave)
        expect(grafico.getAttribute('data-percentil') || '—').toBe(percentil)
        const minimo = grafico.getAttribute('data-minimo')
        const maximo = grafico.getAttribute('data-maximo')
        expect(minimo && maximo ? `${minimo} a ${maximo}` : 'Sin rango definido').toBe(rango)
        expect(estado).toContain(
          { Coincide: 'Coincide', PorDebajo: 'Por debajo', PorEncima: 'Por encima', NoEvaluada: 'No evaluada' }[
            grafico.getAttribute('data-posicion')!
          ],
        )
      }

      // La barra dibuja exactamente esos valores sobre la escala 0 a 100.
      const marca = barras[i].querySelector<HTMLElement>('.perfil-marca')
      const banda = barras[i].querySelector<HTMLElement>('.perfil-rango')
      expect(marca?.style.left ?? '—').toBe(percentil === '—' ? '—' : `${percentil}%`)
      if (rango !== 'Sin rango definido') {
        const [min, max] = rango.split(' a ').map(Number)
        expect(banda?.style.left).toBe(`${min}%`)
        expect(banda?.style.width).toBe(`${max - min}%`)
      } else {
        expect(banda).toBeNull()
      }
    })
  })

  it('en el radar el estado no depende del color: cada posición tiene su forma', async () => {
    abrirEscenario('conBrechas')

    await tablaEquivalente()
    const forma = (codigo: string) =>
      document.querySelector(`.perfil-radar [data-dimension="CPS-FICT-${codigo}"] .perfil-marcador`)
    expect(forma('ORG')?.tagName).toBe('circle')
    expect(forma('PRES')).toHaveClass('forma-por-debajo')
    expect(forma('DET')).toHaveClass('forma-por-encima')
  })

  it('usa radar en escritorio y barras en móvil; con menos de tres dimensiones, solo barras', async () => {
    const id = ESCENARIOS_PERFIL.coincide
    const perfil = perfilFicticio(id)
    abrirPerfil(id, json({ ...perfil, dimensiones: perfil.dimensiones.slice(0, 2) }), json(validezFicticia(id)))

    await tablaEquivalente()
    expect(screen.queryByRole('img', { name: /Radar/ })).not.toBeInTheDocument()
    expect(document.querySelector('.perfil-barras')).toHaveClass('perfil-barras-siempre')
  })

  it('con tres o más dimensiones dibuja el radar y deja las barras para móvil', async () => {
    abrirEscenario('coincide')

    await tablaEquivalente()
    expect(screen.getByRole('img', { name: /Radar/ })).toHaveClass('perfil-radar')
    expect(document.querySelector('.perfil-barras')).not.toHaveClass('perfil-barras-siempre')
  })

  it('lista los aspectos a profundizar de mayor a menor brecha', async () => {
    abrirEscenario('conBrechas')

    const lista = await screen.findByRole('list', { name: 'Aspectos a profundizar' })
    const items = within(lista).getAllByRole('listitem')
    expect(items.map((li) => li.querySelector('strong')?.textContent)).toEqual([
      'Atención al detalle',
      'Tolerancia a la presión',
      'Adaptación al cambio',
      'Trabajo en equipo',
    ])
    expect(items[0]).toHaveTextContent('23 puntos de percentil por encima del máximo')
    expect(items[1]).toHaveTextContent('15 puntos de percentil por debajo del mínimo')
    expect(items[2]).toHaveTextContent('3 puntos de percentil por debajo del mínimo')
    expect(items[3]).toHaveTextContent('el contraste la señala para profundizar')
  })

  it('las dimensiones requeridas sin contrastar van al final de los aspectos', async () => {
    abrirEscenario('noEvaluadas')

    const lista = await screen.findByRole('list', { name: 'Aspectos a profundizar' })
    expect(within(lista).getAllByRole('listitem').map((li) => li.querySelector('strong')?.textContent)).toEqual([
      'Tolerancia a la presión',
      'Comunicación',
      'Liderazgo',
    ])
  })

  it('si todo coincide no hay aspectos a profundizar', async () => {
    abrirEscenario('coincide')

    await tablaEquivalente()
    expect(screen.getByText('No hay brechas ni dimensiones señaladas para profundizar.')).toBeInTheDocument()
  })

  it('con marcas de validez muestra el aviso de revisión profesional y un renglón por detector', async () => {
    abrirEscenario('conBrechas')

    expect(await screen.findByRole('alert')).toHaveTextContent('Protocolo marcado para revisión profesional')
    const tabla = screen.getByRole('table', { name: 'Detectores de validez' })
    expect(within(tabla).getAllByRole('row')).toHaveLength(1 + validezFicticia(EVALUACION_ID).resultados.length)
    expect(within(tabla).getByRole('row', { name: /Latencia de respuesta/ })).toHaveTextContent(
      'Superó el umbral: para revisión profesional',
    )
    expect(within(tabla).getByRole('row', { name: /Deseabilidad social/ })).toHaveTextContent('Dentro del umbral')
    expect(within(tabla).getByRole('row', { name: /Consistencia interna/ })).toHaveTextContent('No evaluable')
    expect(screen.getByText(AVISO_VALIDEZ)).toBeInTheDocument()
  })

  it('sin marcas de validez no muestra el aviso de revisión', async () => {
    abrirEscenario('coincide')

    await screen.findByRole('table', { name: 'Detectores de validez' })
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(screen.queryByText(/Protocolo marcado/)).not.toBeInTheDocument()
  })

  it('sin resultados de validez lo dice', async () => {
    const id = ESCENARIOS_PERFIL.coincide
    abrirPerfil(
      id,
      json(perfilFicticio(id)),
      json({ ...validezFicticia(id), tieneMarcasValidez: false, resultados: [] }),
    )

    expect(await screen.findByText('Todavía no hay resultados de validez para esta evaluación.')).toBeInTheDocument()
  })

  it('siempre recuerda que la decisión es del reclutador', async () => {
    abrirEscenario('coincide')

    await tablaEquivalente()
    expect(screen.getByRole('complementary', { name: 'Principio rector' })).toHaveTextContent(
      'La decisión es del reclutador.',
    )
  })

  it.each(ESCENARIOS)('escenario «%s»: nunca muestra un veredicto ni una recomendación de contratación', async (escenario) => {
    abrirEscenario(escenario)

    await screen.findByRole('table', { name: 'Detectores de validez' })
    await tablaEquivalente()
    const texto = document.body.textContent ?? ''
    expect(texto).not.toMatch(/\b(apto|apta|aptos|no apto|no apta|idóneo|idónea)\b/i)
    expect(texto).not.toMatch(/recomend\w* (de )?contrat|contratar/i)
  })

  it.each([
    [409, 'La evaluación todavía no está corregida'],
    [404, 'No encontramos esta evaluación'],
  ])('ante un %i explica el problema', async (status, mensaje) => {
    abrirPerfil(EVALUACION_ID, json({ title: 'Error' }, status), json({ title: 'Error' }, status))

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

  it('el rol Empresa supervisa el perfil sin pedir la validez psicométrica', async () => {
    const sesionEmpresa = { ...SESION, usuario: { ...SESION.usuario, rol: 'Empresa' } }
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(sesionEmpresa))
    const fetchFalso = mockFetch(json(perfilFicticio(EVALUACION_ID)))

    renderApp(`/evaluaciones/${EVALUACION_ID}/perfil`)

    await screen.findByRole('heading', { level: 1, name: 'Perfil vs. perfil requerido' })
    expect(fetchFalso.mock.calls.map(([url]) => url)).toEqual([
      `/api/evaluaciones/${EVALUACION_ID}/perfil`,
    ])
  })
})
