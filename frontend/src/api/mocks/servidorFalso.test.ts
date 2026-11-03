import { describe, expect, it, vi } from 'vitest'
import { crearFetchFalso } from './servidorFalso'

// Datos ficticios.
const fetchRealQueNoDebeUsarse = () => vi.fn<typeof fetch>().mockRejectedValue(new Error('no debía llamarse'))

describe('crearFetchFalso (INF-02)', () => {
  it('responde con el JSON del manejador y le pasa los parámetros de la ruta', async () => {
    const fetchFalso = crearFetchFalso(
      { 'GET /api/empresas/:id': ({ params }) => ({ cuerpo: { id: params.id, nombre: 'Empresa Ficticia' } }) },
      fetchRealQueNoDebeUsarse(),
    )

    const respuesta = await fetchFalso('/api/empresas/abc')

    expect(respuesta.status).toBe(200)
    expect(await respuesta.json()).toEqual({ id: 'abc', nombre: 'Empresa Ficticia' })
  })

  it('le pasa al manejador el cuerpo JSON y respeta el status que devuelve', async () => {
    const fetchFalso = crearFetchFalso(
      { 'POST /api/empresas': ({ cuerpo }) => ({ status: 201, cuerpo: { recibido: cuerpo } }) },
      fetchRealQueNoDebeUsarse(),
    )

    const respuesta = await fetchFalso('/api/empresas', {
      method: 'POST',
      body: JSON.stringify({ nombre: 'Empresa Ficticia' }),
    })

    expect(respuesta.status).toBe(201)
    expect(await respuesta.json()).toEqual({ recibido: { nombre: 'Empresa Ficticia' } })
  })

  it('ignora la query string al buscar la ruta y la deja disponible en la url', async () => {
    const fetchFalso = crearFetchFalso(
      { 'GET /api/candidatos': ({ url }) => ({ cuerpo: { puesto: url.searchParams.get('puesto') } }) },
      fetchRealQueNoDebeUsarse(),
    )

    const respuesta = await fetchFalso('/api/candidatos?puesto=p1')

    expect(await respuesta.json()).toEqual({ puesto: 'p1' })
  })

  it('delega en el fetch real lo que no está registrado, incluido otro método', async () => {
    const fetchReal = vi.fn<typeof fetch>().mockResolvedValue(new Response('{}'))
    const fetchFalso = crearFetchFalso({ 'GET /api/empresas': () => ({ cuerpo: [] }) }, fetchReal)
    const init = { method: 'DELETE' }

    await fetchFalso('/api/auth/me')
    await fetchFalso('/api/empresas', init)

    expect(fetchReal).toHaveBeenNthCalledWith(1, '/api/auth/me', undefined)
    expect(fetchReal).toHaveBeenNthCalledWith(2, '/api/empresas', init)
  })
})
