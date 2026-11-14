import { screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { crearFetchFalso } from '../api/mocks/servidorFalso'
import { ESCENARIOS_IA, rutasIA } from '../api/mocks/iaFicticia'
import { renderApp, SESION } from '../test/utilidades'

function iniciar(ruta: string, rol = 'Reclutador') {
  localStorage.setItem('testrh.sesion', JSON.stringify({ ...SESION, usuario: { ...SESION.usuario, rol } }))
  sessionStorage.setItem('testrh.sesion', JSON.stringify({ ...SESION, usuario: { ...SESION.usuario, rol } }))
  vi.stubGlobal('fetch', crearFetchFalso(rutasIA, vi.fn()))
  return renderApp(ruta)
}
afterEach(() => vi.unstubAllGlobals())

describe('IA-07', () => {
  it('informe generado con leyenda de no veredicto', async () => {
    iniciar(`/evaluaciones/${ESCENARIOS_IA.generado}/informe`)
    expect(await screen.findByText(/Guía de entrevista/)).toBeInTheDocument()
    expect(screen.getByRole('note')).toHaveTextContent(/no emite veredictos/)
  })
  it('informe no disponible ofrece reintentar', async () => {
    iniciar(`/evaluaciones/${ESCENARIOS_IA.noDisponible}/informe`)
    expect(await screen.findByRole('button', { name: 'Reintentar' })).toBeEnabled()
  })
  it('reporte sin revisar no muestra contenido', async () => {
    iniciar(`/mis-evaluaciones/${ESCENARIOS_IA.reporteSinRevisar}/reporte`, 'Candidato')
    expect(await screen.findByText(/en revisión/)).toBeInTheDocument()
    expect(screen.queryByText(/fortalezas/i)).toBeNull()
  })
  it('reporte revisado muestra aviso de IA, sin veredicto y botón de descarga', async () => {
    iniciar(`/mis-evaluaciones/${ESCENARIOS_IA.reporteRevisado}/reporte`, 'Candidato')
    await waitFor(() => expect(screen.getByRole('note')).toHaveTextContent(/inteligencia artificial/))
    expect(document.body.textContent).not.toMatch(/\bapto\b|no apto|puesto/i)
    expect(screen.getByRole('button', { name: /Descargar texto/i })).toBeEnabled()
  })
  it('administrador genera y marca como revisado el reporte devolutivo', async () => {
    const usuario = iniciar(`/evaluaciones/${ESCENARIOS_IA.generado}/informe`, 'Administrador')
    expect(await screen.findByText(/Reporte devolutivo al candidato/)).toBeInTheDocument()
    const botonGenerar = await screen.findByRole('button', { name: /(Regenerar|Generar) reporte devolutivo/ })
    await usuario.click(botonGenerar)
    expect(await screen.findByRole('button', { name: /Aprobar y habilitar/ })).toBeEnabled()
    await usuario.click(screen.getByRole('button', { name: /Aprobar y habilitar/ }))
    expect(await screen.findByText(/Revisado y habilitado/)).toBeInTheDocument()
  })
  it('administrador consulta solicitudes enviadas al proveedor IA', async () => {
    iniciar('/ia/solicitudes', 'Administrador')
    expect(await screen.findByRole('heading', { name: /Solicitudes al proveedor de IA/i })).toBeInTheDocument()
    expect(await screen.findByText(/InformePerfil/)).toBeInTheDocument()
  })
})
