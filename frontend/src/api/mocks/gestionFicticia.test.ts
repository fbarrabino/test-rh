import { describe, expect, it, vi } from 'vitest'
import { rutasGestion } from './gestionFicticia'
import { crearFetchFalso } from './servidorFalso'

// Datos ficticios.
const fetchFalso = crearFetchFalso(rutasGestion, vi.fn())
const pedir = async (ruta: string, method = 'GET', cuerpo?: unknown) => {
  const r = await fetchFalso(ruta, { method, body: cuerpo === undefined ? undefined : JSON.stringify(cuerpo) })
  return { status: r.status, cuerpo: await r.json() }
}

describe('Rutas falsas de Gestión (contratos-gestion.md)', () => {
  it('pagina con items, total, page y pageSize', async () => {
    const { cuerpo } = await pedir('/api/empresas?page=1&pageSize=1')

    expect(cuerpo).toMatchObject({ page: 1, pageSize: 1 })
    expect(cuerpo.items).toHaveLength(1)
    expect(cuerpo.total).toBeGreaterThanOrEqual(2)
  })

  it('rechaza un alta inválida con ProblemDetails por campo', async () => {
    const { status, cuerpo } = await pedir('/api/empresas', 'POST', { razonSocial: '', cuit: '123' })

    expect(status).toBe(400)
    expect(Object.keys(cuerpo.errors)).toEqual(['razonSocial', 'cuit'])
  })

  it('crea un puesto y actualiza la cantidad de dimensiones al guardar su perfil', async () => {
    const { status, cuerpo: puesto } = await pedir('/api/puestos', 'POST', { titulo: 'Puesto ficticio', descripcion: 'FICTICIO.' })
    const perfil = [{ instrumentoCodigo: 'CPS-FICT', dimensionCodigo: 'ORG', valorMin: 40, valorMax: 70 }]
    const guardado = await pedir(`/api/puestos/${puesto.id}/perfil`, 'PUT', perfil)
    const invalido = await pedir(`/api/puestos/${puesto.id}/perfil`, 'PUT', [{ ...perfil[0], valorMin: 80 }])
    const { cuerpo: lista } = await pedir('/api/puestos?page=1&pageSize=100')

    expect(status).toBe(201)
    expect(guardado.cuerpo).toEqual(perfil)
    expect(invalido.status).toBe(400)
    expect(lista.items.find((p: { id: string }) => p.id === puesto.id).dimensionesPerfil).toBe(1)
  })

  it('sin page, candidatos responde como el endpoint actual de asignación', async () => {
    const { cuerpo } = await pedir('/api/candidatos')

    expect(Array.isArray(cuerpo)).toBe(true)
    expect(Object.keys(cuerpo[0]).sort()).toEqual(['apellido', 'email', 'id', 'nombre', 'usuarioId'])
  })

  it('devuelve 404 para un recurso inexistente', async () => {
    expect((await pedir('/api/puestos/no-existe/estado', 'PATCH', { activo: false })).status).toBe(404)
  })

  it('filtra el listado con q sin distinguir mayúsculas y el total cuenta solo lo filtrado', async () => {
    const { cuerpo } = await pedir('/api/empresas?page=1&pageSize=10&q=ficticia%20dos')

    expect(cuerpo.total).toBe(1)
    expect(cuerpo.items[0].razonSocial).toBe('Empresa Ficticia Dos S.R.L.')
  })

  it('sirve el catálogo C-8 con los códigos que usan los perfiles ficticios', async () => {
    const { cuerpo } = await pedir('/api/instrumentos/catalogo')
    const cps = cuerpo.find((i: { codigo: string }) => i.codigo === 'CPS-FICT')

    expect(cps.dimensiones.map((d: { codigo: string }) => d.codigo)).toEqual(
      expect.arrayContaining(['TRAB_EQUIPO', 'ORIENT_RES']),
    )
  })

  it('rechaza un documento repetido o incompleto del candidato junto al campo', async () => {
    const base = { nombre: 'Candidato', apellido: 'Ficticio', telefono: '' }
    const repetido = await pedir('/api/candidatos/c0000000-0000-0000-0000-000000000002', 'PUT', {
      ...base,
      tipoDocumento: 'DNI',
      numeroDocumento: '00000001',
    })
    const incompleto = await pedir('/api/candidatos/c0000000-0000-0000-0000-000000000002', 'PUT', {
      ...base,
      tipoDocumento: 'DNI',
      numeroDocumento: '',
    })

    expect(repetido.status).toBe(400)
    expect(repetido.cuerpo.errors.numeroDocumento).toEqual(['Ya existe un candidato con ese documento.'])
    expect(incompleto.status).toBe(400)
    expect(Object.keys(incompleto.cuerpo.errors)).toEqual(['numeroDocumento'])
  })
})
