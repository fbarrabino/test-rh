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

  it('una empresa puede supervisar evaluaciones pero si entra a auditoría vuelve al inicio', async () => {
    const sesion = iniciarComo('Empresa')
    mockFetch(json(sesion.usuario))

    renderApp('/auditoria')

    expect(await screen.findByRole('heading', { name: /Hola,/ })).toBeInTheDocument()
  })

  it('una empresa accede a la supervisión de evaluaciones sin pedir candidatos globales', async () => {
    iniciarComo('Empresa')
    mockFetch(json([]), json([]), json([]))

    renderApp('/evaluaciones')

    expect(
      await screen.findByRole('heading', { name: 'Supervisión de evaluaciones' }),
    ).toBeInTheDocument()
  })

  it('sin sesión cualquier ruta protegida lleva al login', async () => {
    renderApp('/evaluaciones')

    expect(await screen.findByRole('button', { name: /ingresar/i })).toBeInTheDocument()
  })
})
