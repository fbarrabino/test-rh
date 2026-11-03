import { screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { CLAVE_SESION } from '../sesion/Sesion'
import { SESION, cuerpoEnviado, json, mockFetch, renderApp } from '../test/utilidades'

// Datos ficticios.
const conRol = (rol: string) =>
  sessionStorage.setItem(CLAVE_SESION, JSON.stringify({ ...SESION, usuario: { ...SESION.usuario, rol } }))

const pagina = <T,>(items: T[], total = items.length, page = 1) => json({ items, total, page, pageSize: 10 })

const EMPRESA = {
  id: 'e1',
  razonSocial: 'Empresa Ficticia S.A.',
  cuit: '30-00000001-0',
  activa: true,
  fechaAlta: '2026-10-01T12:00:00Z',
}
const RECLUTADOR = {
  id: 'r1',
  empresaId: 'e1',
  empresaRazonSocial: 'Empresa Ficticia S.A.',
  nombre: 'Reclutadora',
  apellido: 'Ficticia',
  email: 'reclutadora@example.com',
  activo: true,
}
const PUESTO = {
  id: 'p1',
  empresaId: 'e1',
  empresaRazonSocial: 'Empresa Ficticia S.A.',
  titulo: 'Analista ficticio',
  descripcion: 'Puesto FICTICIO.',
  activo: true,
  dimensionesPerfil: 1,
}
const CANDIDATO = {
  id: 'c1',
  usuarioId: 'u1',
  email: 'candidata@example.com',
  nombre: 'Candidata',
  apellido: 'Ficticia',
  tipoDocumento: 'DNI',
  numeroDocumento: '00000001',
  telefono: null,
  anonimizado: false,
}

const pestanas = () =>
  within(screen.getByRole('navigation', { name: 'Secciones de gestión' }))
    .getAllByRole('link')
    .map((l) => l.textContent)

describe('Gestión por rol (GES-11)', () => {
  it('el Administrador ve las cuatro secciones y entra por Empresas', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(pagina([EMPRESA]))

    renderApp('/gestion')

    expect(await screen.findByRole('cell', { name: 'Empresa Ficticia S.A.' })).toBeInTheDocument()
    expect(pestanas()).toEqual(['Empresas', 'Reclutadores', 'Puestos', 'Candidatos'])
    expect(fetchFalso.mock.calls[0][0]).toBe('/api/empresas?page=1&pageSize=10')
  })

  it('el rol Empresa ve Reclutadores y Puestos; si pide Empresas va a Reclutadores', async () => {
    conRol('Empresa')
    mockFetch(pagina([RECLUTADOR]))

    renderApp('/gestion/empresas')

    expect(await screen.findByRole('cell', { name: 'reclutadora@example.com' })).toBeInTheDocument()
    expect(pestanas()).toEqual(['Reclutadores', 'Puestos'])
  })

  it('el Reclutador solo consulta candidatos, sin editarlos', async () => {
    conRol('Reclutador')
    const fetchFalso = mockFetch(pagina([CANDIDATO]))

    renderApp('/gestion')

    expect(await screen.findByRole('cell', { name: 'Ficticia, Candidata' })).toBeInTheDocument()
    expect(pestanas()).toEqual(['Candidatos'])
    expect(screen.queryByRole('button', { name: 'Editar' })).not.toBeInTheDocument()
    expect(fetchFalso.mock.calls[0][0]).toBe('/api/candidatos?page=1&pageSize=10')
  })
})

describe('ABM de empresas', () => {
  it('da de alta una empresa y vuelve a listar', async () => {
    conRol('Administrador')
    const nueva = { ...EMPRESA, id: 'e2', razonSocial: 'Otra Ficticia S.R.L.', cuit: '30-00000002-0' }
    const fetchFalso = mockFetch(pagina([EMPRESA]), json(nueva, 201), pagina([EMPRESA, nueva]))

    const usuario = renderApp('/gestion/empresas')
    await usuario.click(await screen.findByRole('button', { name: 'Nueva empresa' }))
    await usuario.type(screen.getByLabelText('Razón social'), 'Otra Ficticia S.R.L.')
    await usuario.type(screen.getByLabelText('CUIT (00-00000000-0)'), '30-00000002-0')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Alta registrada.')
    expect(await screen.findByRole('cell', { name: 'Otra Ficticia S.R.L.' })).toBeInTheDocument()
    expect(fetchFalso.mock.calls[1][0]).toBe('/api/empresas')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({ razonSocial: 'Otra Ficticia S.R.L.', cuit: '30-00000002-0' })
  })

  it('muestra los errores de validación del servidor y deja el formulario abierto', async () => {
    conRol('Administrador')
    mockFetch(
      pagina([EMPRESA]),
      json({ title: 'Datos inválidos', errors: { cuit: ['El CUIT debe tener el formato 00-00000000-0.'] } }, 400),
    )

    const usuario = renderApp('/gestion/empresas')
    await usuario.click(await screen.findByRole('button', { name: 'Nueva empresa' }))
    await usuario.type(screen.getByLabelText('Razón social'), 'Ficticia')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('El CUIT debe tener el formato 00-00000000-0.')
    expect(screen.getByRole('form', { name: 'Alta en Empresas' })).toBeInTheDocument()
  })

  it('edita una empresa con los valores actuales precargados', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(pagina([EMPRESA]), json({ ...EMPRESA, razonSocial: 'Renombrada S.A.' }), pagina([EMPRESA]))

    const usuario = renderApp('/gestion/empresas')
    await usuario.click(await screen.findByRole('button', { name: 'Editar' }))
    const razon = screen.getByLabelText('Razón social')
    expect(razon).toHaveValue('Empresa Ficticia S.A.')
    await usuario.clear(razon)
    await usuario.type(razon, 'Renombrada S.A.')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    await screen.findByRole('status')
    expect(fetchFalso.mock.calls[1][0]).toBe('/api/empresas/e1')
    expect((fetchFalso.mock.calls[1][1] as RequestInit).method).toBe('PUT')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({ razonSocial: 'Renombrada S.A.', cuit: '30-00000001-0' })
  })

  it('da de baja lógica con PATCH de estado', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(pagina([EMPRESA]), json({ ...EMPRESA, activa: false }), pagina([{ ...EMPRESA, activa: false }]))

    const usuario = renderApp('/gestion/empresas')
    await usuario.click(await screen.findByRole('button', { name: 'Dar de baja' }))

    expect(await screen.findByRole('button', { name: 'Reactivar' })).toBeInTheDocument()
    expect(screen.getByRole('cell', { name: 'De baja' })).toBeInTheDocument()
    expect(fetchFalso.mock.calls[1][0]).toBe('/api/empresas/e1/estado')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({ activa: false })
  })

  it('pagina de a 10 registros', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(pagina([EMPRESA], 12), pagina([{ ...EMPRESA, id: 'e11', razonSocial: 'Ficticia Once' }], 12, 2))

    const usuario = renderApp('/gestion/empresas')
    expect(await screen.findByText('Página 1 de 2')).toBeInTheDocument()
    await usuario.click(screen.getByRole('button', { name: 'Siguiente' }))

    expect(await screen.findByRole('cell', { name: 'Ficticia Once' })).toBeInTheDocument()
    expect(fetchFalso.mock.calls[1][0]).toBe('/api/empresas?page=2&pageSize=10')
    expect(screen.getByRole('button', { name: 'Siguiente' })).toBeDisabled()
  })
})

describe('ABM de reclutadores y puestos', () => {
  it('el rol Empresa da de alta un reclutador sin elegir empresa y con contraseña inicial', async () => {
    conRol('Empresa')
    const fetchFalso = mockFetch(pagina([]), json(RECLUTADOR, 201), pagina([RECLUTADOR]))

    const usuario = renderApp('/gestion/reclutadores')
    await usuario.click(await screen.findByRole('button', { name: 'Nuevo reclutador' }))
    expect(screen.queryByLabelText('Empresa')).not.toBeInTheDocument()
    await usuario.type(screen.getByLabelText('Nombre'), 'Reclutadora')
    await usuario.type(screen.getByLabelText('Apellido'), 'Ficticia')
    await usuario.type(screen.getByLabelText('Correo'), 'reclutadora@example.com')
    await usuario.type(screen.getByLabelText('Contraseña inicial'), 'Prueba123')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    await screen.findByRole('status')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({
      nombre: 'Reclutadora',
      apellido: 'Ficticia',
      email: 'reclutadora@example.com',
      password: 'Prueba123',
    })
  })

  it('al editar un reclutador no pide correo ni contraseña', async () => {
    conRol('Empresa')
    mockFetch(pagina([RECLUTADOR]))

    const usuario = renderApp('/gestion/reclutadores')
    await usuario.click(await screen.findByRole('button', { name: 'Editar' }))

    expect(screen.getByLabelText('Nombre')).toHaveValue('Reclutadora')
    expect(screen.queryByLabelText('Correo')).not.toBeInTheDocument()
    expect(screen.queryByLabelText('Contraseña inicial')).not.toBeInTheDocument()
  })

  it('el Administrador elige la empresa del puesto entre las activas', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(
      pagina([]),
      pagina([EMPRESA, { ...EMPRESA, id: 'e9', razonSocial: 'De baja S.A.', activa: false }]),
      json(PUESTO, 201),
      pagina([PUESTO]),
    )

    const usuario = renderApp('/gestion/puestos')
    await waitFor(() => expect(fetchFalso).toHaveBeenCalledTimes(2))
    await usuario.click(await screen.findByRole('button', { name: 'Nuevo puesto' }))
    const empresa = screen.getByLabelText('Empresa')
    expect(within(empresa).getAllByRole('option').map((o) => o.textContent)).toEqual(['Empresa Ficticia S.A.'])
    await usuario.type(screen.getByLabelText('Título'), 'Analista ficticio')
    await usuario.type(screen.getByLabelText('Descripción'), 'Puesto FICTICIO.')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    await screen.findByRole('link', { name: 'Perfil requerido' })
    expect(fetchFalso.mock.calls[1][0]).toBe('/api/empresas?page=1&pageSize=100')
    expect(cuerpoEnviado(fetchFalso, 2)).toEqual({ empresaId: 'e1', titulo: 'Analista ficticio', descripcion: 'Puesto FICTICIO.' })
  })
})

describe('Perfil requerido del puesto', () => {
  const INSTRUMENTO = { id: 'i1', codigo: 'CPS-FICT', nombre: 'Cuestionario Ficticio', version: 1, activo: true }
  const DETALLE = {
    ...INSTRUMENTO,
    dimensiones: [
      { id: 'd1', codigo: 'TRAB_EQUIPO', nombre: 'Trabajo en equipo', baremos: [] },
      { id: 'd2', codigo: 'ORIENT_RES', nombre: 'Orientación a resultados', baremos: [] },
    ],
  }

  it('carga el perfil, agrega una dimensión y guarda el perfil completo', async () => {
    conRol('Empresa')
    const guardado = [
      { instrumentoCodigo: 'CPS-FICT', dimensionCodigo: 'TRAB_EQUIPO', valorMin: 50, valorMax: 85 },
      { instrumentoCodigo: 'CPS-FICT', dimensionCodigo: 'ORIENT_RES', valorMin: 60, valorMax: 90 },
    ]
    const fetchFalso = mockFetch(json([guardado[0]]), json([INSTRUMENTO]), json(DETALLE), json(guardado))

    const usuario = renderApp('/gestion/puestos/p1/perfil')
    expect(await screen.findByLabelText('Mínimo de la fila 1')).toHaveValue(50)
    await usuario.click(screen.getByRole('button', { name: 'Agregar dimensión' }))
    await usuario.selectOptions(screen.getByLabelText('Dimensión de la fila 2'), 'ORIENT_RES')
    await usuario.type(screen.getByLabelText('Mínimo de la fila 2'), '60')
    await usuario.type(screen.getByLabelText('Máximo de la fila 2'), '90')
    await usuario.click(screen.getByRole('button', { name: 'Guardar perfil' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Perfil requerido guardado.')
    expect(fetchFalso.mock.calls[0][0]).toBe('/api/puestos/p1/perfil')
    expect(fetchFalso.mock.calls[3][0]).toBe('/api/puestos/p1/perfil')
    expect((fetchFalso.mock.calls[3][1] as RequestInit).method).toBe('PUT')
    expect(cuerpoEnviado(fetchFalso, 3)).toEqual(guardado)
  })

  it('quita una dimensión y muestra el rechazo del servidor', async () => {
    conRol('Administrador')
    const fila = { instrumentoCodigo: 'CPS-FICT', dimensionCodigo: 'TRAB_EQUIPO', valorMin: 90, valorMax: 50 }
    mockFetch(
      json([fila, { ...fila, dimensionCodigo: 'ORIENT_RES' }]),
      json([INSTRUMENTO]),
      json(DETALLE),
      json({ errors: { 'perfil[0]': ['Fila 1: el rango tiene que estar entre 0 y 100 y el mínimo no puede superar al máximo.'] } }, 400),
    )

    const usuario = renderApp('/gestion/puestos/p1/perfil')
    await usuario.click(await screen.findByRole('button', { name: 'Quitar dimensión 2' }))
    expect(screen.queryByLabelText('Dimensión de la fila 2')).not.toBeInTheDocument()
    await usuario.click(screen.getByRole('button', { name: 'Guardar perfil' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('el mínimo no puede superar al máximo')
  })
})
