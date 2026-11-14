import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { CLAVE_SESION } from './Sesion'
import { SESION, json, mockFetch, renderApp } from '../test/utilidades'

const conRol = (rol: string) => ({ ...SESION, usuario: { ...SESION.usuario, rol } })

function iniciarComo(rol: string) {
  const sesion = conRol(rol)
  sessionStorage.setItem(CLAVE_SESION, JSON.stringify(sesion))
  return sesion
}

describe('Rutas por rol (INF-02)', () => {
  it('un candidato que entra a una ruta de gestión vuelve al inicio', async () => {
    const sesion = iniciarComo('Candidato')
    mockFetch(json(sesion.usuario))

    renderApp('/instrumentos')

    expect(await screen.findByRole('heading', { name: /Hola,/ })).toBeInTheDocument()
  })

  it('un reclutador que entra a la ruta del candidato vuelve al inicio', async () => {
    const sesion = iniciarComo('Reclutador')
    mockFetch(json(sesion.usuario))

    renderApp('/mis-evaluaciones')

    expect(await screen.findByRole('heading', { name: /Hola,/ })).toBeInTheDocument()
  })

  it('un reclutador accede a las rutas de gestión', async () => {
    iniciarComo('Reclutador')
    mockFetch(json([]), json([]), json([]), json([]))

    renderApp('/evaluaciones')

    expect(
      await screen.findByRole('heading', { name: 'Evaluaciones y asignaciones' }),
    ).toBeInTheDocument()
  })

  it('una empresa que entra a evaluaciones o instrumentos vuelve al inicio', async () => {
    const sesion = iniciarComo('Empresa')
    mockFetch(json(sesion.usuario))

    renderApp('/evaluaciones')

    expect(await screen.findByRole('heading', { name: /Hola,/ })).toBeInTheDocument()
  })

  it('sin sesión cualquier ruta protegida lleva al login', async () => {
    renderApp('/evaluaciones')

    expect(await screen.findByRole('button', { name: /ingresar/i })).toBeInTheDocument()
  })
})
