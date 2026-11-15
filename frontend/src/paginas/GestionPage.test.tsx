import { screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { SIN_CONEXION } from '../api/auth'
import { CLAVE_SESION } from '../sesion/Sesion'
import { SESION, cuerpoEnviado, json, mockFetch, renderApp } from '../test/utilidades'

// Datos ficticios.
const conRol = (rol: string) => {
  const sesion = { ...SESION, usuario: { ...SESION.usuario, rol } }
  sessionStorage.setItem(CLAVE_SESION, JSON.stringify(sesion))
  return sesion
}

const pagina = <T,>(items: T[], total = items.length, page = 1) => json({ items, total, page, pageSize: 10 })
const problema = (errors: Record<string, string[]>) => json({ title: 'Datos inválidos', status: 400, errors }, 400)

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
    expect(screen.getByRole('link', { name: 'Ficticia, Candidata' })).toHaveAttribute('href', '/candidatos/c1')
    expect(screen.queryByRole('note')).not.toBeInTheDocument()
    expect(pestanas()).toEqual(['Candidatos'])
    expect(screen.queryByRole('button', { name: 'Editar' })).not.toBeInTheDocument()
    expect(fetchFalso.mock.calls[0][0]).toBe('/api/candidatos?page=1&pageSize=10')
  })

  it('un Candidato no ve la pantalla de Gestión: vuelve al inicio sin pedir datos de gestión', async () => {
    const sesion = conRol('Candidato')
    const fetchFalso = mockFetch(json(sesion.usuario))

    renderApp('/gestion/empresas')

    expect(await screen.findByRole('heading', { name: /Hola,/ })).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Gestión' })).not.toBeInTheDocument()
    expect(fetchFalso.mock.calls.map((c) => c[0])).toEqual(['/api/auth/usuario-actual'])
  })

  it('un Reclutador no ve el editor del perfil requerido del puesto', async () => {
    const sesion = conRol('Reclutador')
    const fetchFalso = mockFetch(json(sesion.usuario))

    renderApp('/gestion/puestos/p1/perfil')

    expect(await screen.findByRole('heading', { name: /Hola,/ })).toBeInTheDocument()
    expect(screen.queryByRole('form', { name: 'Perfil requerido' })).not.toBeInTheDocument()
    expect(fetchFalso.mock.calls.map((c) => c[0])).toEqual(['/api/auth/usuario-actual'])
  })
})

describe('Listado: carga, vacío, error, búsqueda y tarjetas', () => {
  it('muestra «Cargando...» y después el aviso de listado vacío', async () => {
    conRol('Administrador')
    mockFetch(pagina([]))

    renderApp('/gestion/empresas')

    expect(screen.getByText('Cargando...')).toBeInTheDocument()
    expect(await screen.findByText('Todavía no hay registros.')).toBeInTheDocument()
    expect(screen.queryByText('Cargando...')).not.toBeInTheDocument()
  })

  it('si el listado falla muestra el error y permite reintentar', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(new TypeError('sin red'), pagina([EMPRESA]))

    const usuario = renderApp('/gestion/empresas')

    expect(await screen.findByRole('alert')).toHaveTextContent(SIN_CONEXION)
    await usuario.click(screen.getByRole('button', { name: 'Reintentar' }))

    expect(await screen.findByRole('cell', { name: 'Empresa Ficticia S.A.' })).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(fetchFalso).toHaveBeenCalledTimes(2)
  })

  it('busca desde la página 1 con el parámetro q y avisa si no hay resultados', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(pagina([EMPRESA], 12), pagina([]))

    const usuario = renderApp('/gestion/empresas')
    await screen.findByRole('cell', { name: 'Empresa Ficticia S.A.' })
    await usuario.type(screen.getByRole('searchbox', { name: 'Buscar en Empresas' }), 'Dos S.R.L.')
    await usuario.click(screen.getByRole('button', { name: 'Buscar' }))

    expect(await screen.findByText('No hay resultados para «Dos S.R.L.».')).toBeInTheDocument()
    expect(fetchFalso.mock.calls[1][0]).toBe('/api/empresas?page=1&pageSize=10&q=Dos%20S.R.L.')
  })

  it('cada celda lleva la etiqueta de su columna para verse como tarjeta en móvil', async () => {
    conRol('Administrador')
    mockFetch(pagina([EMPRESA]))

    renderApp('/gestion/empresas')

    expect(await screen.findByRole('cell', { name: 'Empresa Ficticia S.A.' })).toHaveAttribute('data-etiqueta', 'Razón social')
    expect(screen.getByRole('cell', { name: '30-00000001-0' })).toHaveAttribute('data-etiqueta', 'CUIT')
    expect(screen.getByRole('cell', { name: 'Activo' })).toHaveAttribute('data-etiqueta', 'Estado')
    expect(screen.getByRole('table', { name: 'Empresas' })).toHaveClass('tabla-abm')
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

  it('valida razón social y formato de CUIT en el cliente, junto a cada campo, sin llamar a la API', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(pagina([EMPRESA]))

    const usuario = renderApp('/gestion/empresas')
    await usuario.click(await screen.findByRole('button', { name: 'Nueva empresa' }))
    await usuario.type(screen.getByLabelText('CUIT (00-00000000-0)'), '30000000010')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(screen.getByLabelText('Razón social')).toHaveAccessibleDescription('Ingresá la razón social.')
    expect(screen.getByLabelText('CUIT (00-00000000-0)')).toHaveAccessibleDescription(
      'El CUIT debe tener el formato 00-00000000-0.',
    )
    expect(screen.getByLabelText('CUIT (00-00000000-0)')).toBeInvalid()
    expect(fetchFalso).toHaveBeenCalledTimes(1)
  })

  it('muestra el error de validación del servidor junto al campo y deja el formulario abierto', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(pagina([EMPRESA]), problema({ Cuit: ['Ya existe una empresa con ese CUIT.'] }))

    const usuario = renderApp('/gestion/empresas')
    await usuario.click(await screen.findByRole('button', { name: 'Nueva empresa' }))
    await usuario.type(screen.getByLabelText('Razón social'), 'Ficticia')
    await usuario.type(screen.getByLabelText('CUIT (00-00000000-0)'), '30-00000001-0')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    await waitFor(() =>
      expect(screen.getByLabelText('CUIT (00-00000000-0)')).toHaveAccessibleDescription('Ya existe una empresa con ese CUIT.'),
    )
    expect(screen.getByRole('form', { name: 'Alta en Empresas' })).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(fetchFalso).toHaveBeenCalledTimes(2)
  })

  it('un error del servidor que no es de un campo va al aviso general', async () => {
    conRol('Administrador')
    mockFetch(pagina([EMPRESA]), json({ title: 'Conflicto', status: 409, detail: 'La empresa ya no existe.' }, 409))

    const usuario = renderApp('/gestion/empresas')
    await usuario.click(await screen.findByRole('button', { name: 'Editar' }))
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('La empresa ya no existe.')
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

  it('pide confirmación antes de la baja lógica y, al confirmar, envía el PATCH de estado', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(pagina([EMPRESA]), json({ ...EMPRESA, activa: false }), pagina([{ ...EMPRESA, activa: false }]))

    const usuario = renderApp('/gestion/empresas')
    await usuario.click(await screen.findByRole('button', { name: 'Dar de baja' }))

    const dialogo = screen.getByRole('alertdialog', { name: '¿Dar de baja «Empresa Ficticia S.A.»?' })
    expect(within(dialogo).getByRole('button', { name: 'Cancelar' })).toHaveFocus()
    expect(fetchFalso).toHaveBeenCalledTimes(1)
    await usuario.click(within(dialogo).getByRole('button', { name: 'Confirmar baja' }))

    expect(await screen.findByRole('button', { name: 'Reactivar' })).toBeInTheDocument()
    expect(screen.getByRole('cell', { name: 'De baja' })).toBeInTheDocument()
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
    expect(fetchFalso.mock.calls[1][0]).toBe('/api/empresas/e1/estado')
    expect((fetchFalso.mock.calls[1][1] as RequestInit).method).toBe('PATCH')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({ activa: false })
  })

  it('cancelar la baja no llama a la API', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(pagina([EMPRESA]))

    const usuario = renderApp('/gestion/empresas')
    await usuario.click(await screen.findByRole('button', { name: 'Dar de baja' }))
    await usuario.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Cancelar' }))

    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
    expect(screen.getByRole('cell', { name: 'Activo' })).toBeInTheDocument()
    expect(fetchFalso).toHaveBeenCalledTimes(1)
  })

  it('Escape también cancela la baja sin llamar a la API', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(pagina([EMPRESA]))

    const usuario = renderApp('/gestion/empresas')
    await usuario.click(await screen.findByRole('button', { name: 'Dar de baja' }))
    await usuario.keyboard('{Escape}')

    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
    expect(fetchFalso).toHaveBeenCalledTimes(1)
  })

  it('la reactivación también se confirma', async () => {
    conRol('Administrador')
    const deBaja = { ...EMPRESA, activa: false }
    const fetchFalso = mockFetch(pagina([deBaja]), json(EMPRESA), pagina([EMPRESA]))

    const usuario = renderApp('/gestion/empresas')
    await usuario.click(await screen.findByRole('button', { name: 'Reactivar' }))
    await usuario.click(
      within(screen.getByRole('alertdialog', { name: '¿Reactivar «Empresa Ficticia S.A.»?' })).getByRole('button', {
        name: 'Confirmar reactivación',
      }),
    )

    expect(await screen.findByRole('status')).toHaveTextContent('Reactivación registrada.')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({ activa: true })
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

  it('al marcar Mostrar de baja pide incluirInactivas=true para poder reactivar empresas', async () => {
    conRol('Administrador')
    const deBaja = { ...EMPRESA, id: 'e-baja', razonSocial: 'Inactiva S.A.', activa: false }
    const fetchFalso = mockFetch(pagina([EMPRESA]), pagina([EMPRESA, deBaja]))

    const usuario = renderApp('/gestion/empresas')
    expect(await screen.findByRole('cell', { name: 'Empresa Ficticia S.A.' })).toBeInTheDocument()
    await usuario.click(screen.getByLabelText('Mostrar de baja'))

    expect(await screen.findByRole('cell', { name: 'Inactiva S.A.' })).toBeInTheDocument()
    expect(fetchFalso.mock.calls[1][0]).toBe('/api/empresas?page=1&pageSize=10&incluirInactivas=true')
  })

  it('permite crear empresa junto con su cuenta de acceso opcional', async () => {
    conRol('Administrador')
    const nueva = { ...EMPRESA, id: 'e3', razonSocial: 'Con Cuenta S.A.', cuit: '30-00000003-0' }
    const fetchFalso = mockFetch(pagina([EMPRESA]), json(nueva, 201), pagina([EMPRESA, nueva]))

    const usuario = renderApp('/gestion/empresas')
    await usuario.click(await screen.findByRole('button', { name: 'Nueva empresa' }))
    await usuario.type(screen.getByLabelText('Razón social'), 'Con Cuenta S.A.')
    await usuario.type(screen.getByLabelText('CUIT (00-00000000-0)'), '30-00000003-0')
    await usuario.type(screen.getByLabelText('Correo de acceso empresa (opcional)'), 'contacto@concuenta.test')
    await usuario.type(screen.getByLabelText('Contraseña inicial empresa (opcional)'), 'ClaveEmpresa123')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Alta registrada.')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({
      razonSocial: 'Con Cuenta S.A.',
      cuit: '30-00000003-0',
      emailCuenta: 'contacto@concuenta.test',
      passwordCuenta: 'ClaveEmpresa123',
    })
  })
})

describe('ABM de reclutadores', () => {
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

  it('valida correo y contraseña inicial en el cliente sin llamar a la API', async () => {
    conRol('Empresa')
    const fetchFalso = mockFetch(pagina([]))

    const usuario = renderApp('/gestion/reclutadores')
    await usuario.click(await screen.findByRole('button', { name: 'Nuevo reclutador' }))
    await usuario.type(screen.getByLabelText('Nombre'), 'Reclutadora')
    await usuario.type(screen.getByLabelText('Correo'), 'sin-arroba.example.com')
    await usuario.type(screen.getByLabelText('Contraseña inicial'), 'corta')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(screen.getByLabelText('Apellido')).toHaveAccessibleDescription('Ingresá el apellido.')
    expect(screen.getByLabelText('Correo')).toHaveAccessibleDescription('El correo no es válido.')
    expect(screen.getByLabelText('Contraseña inicial')).toHaveAccessibleDescription(
      'La contraseña debe tener al menos 8 caracteres.',
    )
    expect(fetchFalso).toHaveBeenCalledTimes(1)
  })

  it('muestra junto al correo el rechazo del servidor', async () => {
    conRol('Empresa')
    mockFetch(pagina([]), problema({ email: ['Ya existe una cuenta con ese correo.'] }))

    const usuario = renderApp('/gestion/reclutadores')
    await usuario.click(await screen.findByRole('button', { name: 'Nuevo reclutador' }))
    await usuario.type(screen.getByLabelText('Nombre'), 'Reclutadora')
    await usuario.type(screen.getByLabelText('Apellido'), 'Ficticia')
    await usuario.type(screen.getByLabelText('Correo'), 'reclutadora@example.com')
    await usuario.type(screen.getByLabelText('Contraseña inicial'), 'Prueba123')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    await waitFor(() =>
      expect(screen.getByLabelText('Correo')).toHaveAccessibleDescription('Ya existe una cuenta con ese correo.'),
    )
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

  it('la baja del reclutador nombra a la persona en la confirmación', async () => {
    conRol('Empresa')
    mockFetch(pagina([RECLUTADOR]))

    const usuario = renderApp('/gestion/reclutadores')
    await usuario.click(await screen.findByRole('button', { name: 'Dar de baja' }))

    expect(screen.getByRole('alertdialog', { name: '¿Dar de baja «Reclutadora Ficticia»?' })).toBeInTheDocument()
  })

  it('un Reclutador con rol Dueño gestiona el equipo y cambia el rol de un miembro', async () => {
    const sesionDueno = {
      ...SESION,
      usuario: {
        ...SESION.usuario,
        rol: 'Reclutador',
        rolEnEmpresa: 'Dueno',
        empresaId: 'e1',
        reclutadorId: 'r-dueno',
      },
    }
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(sesionDueno))
    const miembro = { ...RECLUTADOR, id: 'r2', nombre: 'Marcos', apellido: 'Paz', rolEnEmpresa: 'Reclutador' }
    const miembroActualizado = { ...miembro, rolEnEmpresa: 'Coordinador' }
    const fetchFalso = mockFetch(pagina([miembro]), json(miembroActualizado), pagina([miembroActualizado]))

    const usuario = renderApp('/gestion/reclutadores')
    const selectRol = await screen.findByLabelText('Rol de Marcos Paz')
    await usuario.selectOptions(selectRol, 'Coordinador')

    await waitFor(() => expect(fetchFalso).toHaveBeenCalledTimes(3))
    expect(fetchFalso.mock.calls[1][0]).toBe('/api/reclutadores/r2/rol')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({ rolEnEmpresa: 'Coordinador' })
  })

  it('el Administrador ve reclutadores independientes, valida selección y los vincula a una empresa', async () => {
    conRol('Administrador')
    const independiente = {
      usuarioId: 'u-indep-1',
      email: 'sofia.indep@example.com',
      nombre: 'Sofía',
      apellido: 'Méndez',
    }
    const vinculado = {
      id: 'rec-vinc-1',
      empresaId: EMPRESA.id,
      empresaRazonSocial: EMPRESA.razonSocial,
      nombre: 'Sofía',
      apellido: 'Méndez',
      email: 'sofia.indep@example.com',
      activo: true,
    }
    const fetchFalso = mockFetch(
      pagina([]),
      pagina([independiente]),
      pagina([EMPRESA]),
      json(vinculado, 201),
      pagina([vinculado]),
    )

    const usuario = renderApp('/gestion/reclutadores')
    expect(await screen.findByRole('cell', { name: 'sofia.indep@example.com' })).toBeInTheDocument()

    // Sin elegir empresa avisa inline sin llamar a la API
    await usuario.click(screen.getByRole('button', { name: 'Vincular a empresa' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Elegí una empresa activa para vincular')
    expect(fetchFalso).toHaveBeenCalledTimes(3)

    // Elige empresa y vincula
    await usuario.selectOptions(screen.getByLabelText('Empresa para sofia.indep@example.com'), EMPRESA.id)
    await usuario.click(screen.getByRole('button', { name: 'Vincular a empresa' }))

    expect(await screen.findByRole('status')).toHaveTextContent(
      'Sofía Méndez quedó vinculado a Empresa Ficticia S.A..',
    )
    expect(fetchFalso.mock.calls[3][0]).toBe('/api/reclutadores/vincular')
    expect(cuerpoEnviado(fetchFalso, 3)).toEqual({ usuarioId: 'u-indep-1', empresaId: EMPRESA.id })
    expect(await screen.findByRole('cell', { name: 'Méndez, Sofía' })).toBeInTheDocument()
  })
})

describe('ABM de puestos', () => {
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

  it('valida título y descripción en el cliente sin llamar a la API', async () => {
    conRol('Empresa')
    const fetchFalso = mockFetch(pagina([]))

    const usuario = renderApp('/gestion/puestos')
    await usuario.click(await screen.findByRole('button', { name: 'Nuevo puesto' }))
    await usuario.type(screen.getByLabelText('Título'), '   ')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(screen.getByLabelText('Título')).toHaveAccessibleDescription('Ingresá el título.')
    expect(screen.getByLabelText('Descripción')).toHaveAccessibleDescription('Ingresá la descripción.')
    expect(fetchFalso).toHaveBeenCalledTimes(1)
  })

  it('muestra junto al título el rechazo del servidor', async () => {
    conRol('Empresa')
    mockFetch(pagina([PUESTO]), problema({ titulo: ['Ya existe un puesto con ese título.'] }))

    const usuario = renderApp('/gestion/puestos')
    await usuario.click(await screen.findByRole('button', { name: 'Editar' }))
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    await waitFor(() =>
      expect(screen.getByLabelText('Título')).toHaveAccessibleDescription('Ya existe un puesto con ese título.'),
    )
    expect(screen.getByRole('form', { name: 'Editar en Puestos' })).toBeInTheDocument()
  })
})

describe('Candidatos (datos de identificación)', () => {
  it('el Administrador edita los datos del candidato', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(pagina([CANDIDATO]), json({ ...CANDIDATO, telefono: '000-1111' }), pagina([CANDIDATO]))

    const usuario = renderApp('/gestion/candidatos')
    await usuario.click(await screen.findByRole('button', { name: 'Editar' }))
    await usuario.type(screen.getByLabelText('Teléfono'), '000-1111')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Cambios guardados.')
    expect(fetchFalso.mock.calls[1][0]).toBe('/api/candidatos/c1')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({
      nombre: 'Candidata',
      apellido: 'Ficticia',
      tipoDocumento: 'DNI',
      numeroDocumento: '00000001',
      telefono: '000-1111',
    })
  })

  it('valida el documento en el cliente sin llamar a la API', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(pagina([CANDIDATO]))

    const usuario = renderApp('/gestion/candidatos')
    await usuario.click(await screen.findByRole('button', { name: 'Editar' }))
    const numero = screen.getByLabelText('Número de documento')
    await usuario.clear(numero)
    await usuario.type(numero, '12.345.678')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))
    expect(numero).toHaveAccessibleDescription('El DNI lleva 7 u 8 dígitos, sin puntos.')

    const tipo = screen.getByLabelText('Tipo de documento')
    expect(within(tipo).getAllByRole('option').map((o) => o.getAttribute('value'))).toEqual(['', 'DNI', 'CUIL'])
    await usuario.selectOptions(tipo, '')
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))
    expect(numero).toHaveAccessibleDescription('Completá el tipo y el número de documento, o dejá los dos vacíos.')
    expect(fetchFalso).toHaveBeenCalledTimes(1)
  })

  it('muestra junto al documento el rechazo del servidor', async () => {
    conRol('Administrador')
    mockFetch(pagina([CANDIDATO]), problema({ numeroDocumento: ['Ya existe un candidato con ese documento.'] }))

    const usuario = renderApp('/gestion/candidatos')
    await usuario.click(await screen.findByRole('button', { name: 'Editar' }))
    await usuario.click(screen.getByRole('button', { name: 'Guardar' }))

    await waitFor(() =>
      expect(screen.getByLabelText('Número de documento')).toHaveAccessibleDescription(
        'Ya existe un candidato con ese documento.',
      ),
    )
  })
})

describe('Perfil requerido del puesto', () => {
  const CATALOGO = [
    {
      id: 'i1',
      codigo: 'CPS-FICT',
      nombre: 'Cuestionario Ficticio',
      version: 1,
      dimensiones: [
        { codigo: 'TRAB_EQUIPO', nombre: 'Trabajo en equipo' },
        { codigo: 'ORIENT_RES', nombre: 'Orientación a resultados' },
      ],
    },
  ]
  const FILA = { instrumentoCodigo: 'CPS-FICT', dimensionCodigo: 'TRAB_EQUIPO', valorMin: 50, valorMax: 85 }

  it('carga el perfil y el catálogo C-8, agrega una dimensión y guarda el perfil completo', async () => {
    conRol('Empresa')
    const guardado = [FILA, { instrumentoCodigo: 'CPS-FICT', dimensionCodigo: 'ORIENT_RES', valorMin: 60, valorMax: 90 }]
    const fetchFalso = mockFetch(json([FILA]), json(CATALOGO), json(guardado))

    const usuario = renderApp('/gestion/puestos/p1/perfil')
    expect(await screen.findByLabelText('Mínimo de la fila 1')).toHaveValue(50)
    await usuario.click(screen.getByRole('button', { name: 'Agregar dimensión' }))
    await usuario.selectOptions(screen.getByLabelText('Dimensión de la fila 2'), 'ORIENT_RES')
    await usuario.type(screen.getByLabelText('Mínimo de la fila 2'), '60')
    await usuario.type(screen.getByLabelText('Máximo de la fila 2'), '90')
    await usuario.click(screen.getByRole('button', { name: 'Guardar perfil' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Perfil requerido guardado.')
    expect(fetchFalso.mock.calls[0][0]).toBe('/api/puestos/p1/perfil')
    expect(fetchFalso.mock.calls[1][0]).toBe('/api/instrumentos/catalogo')
    expect(fetchFalso.mock.calls[2][0]).toBe('/api/puestos/p1/perfil')
    expect((fetchFalso.mock.calls[2][1] as RequestInit).method).toBe('PUT')
    expect(cuerpoEnviado(fetchFalso, 2)).toEqual(guardado)
  })

  it('impide guardar con el mínimo mayor que el máximo y no llama a la API', async () => {
    conRol('Empresa')
    const fetchFalso = mockFetch(json([FILA]), json(CATALOGO))

    const usuario = renderApp('/gestion/puestos/p1/perfil')
    const minimo = await screen.findByLabelText('Mínimo de la fila 1')
    await usuario.clear(minimo)
    await usuario.type(minimo, '90')
    await usuario.click(screen.getByRole('button', { name: 'Guardar perfil' }))

    expect(minimo).toHaveAccessibleDescription('El mínimo no puede superar al máximo.')
    expect(minimo).toBeInvalid()
    expect(screen.getByRole('alert')).toHaveTextContent('Revisá las filas marcadas antes de guardar.')
    expect(fetchFalso).toHaveBeenCalledTimes(2)
  })

  it('valida el rango de 0 a 100 y la dimensión repetida sin llamar a la API', async () => {
    conRol('Administrador')
    const fetchFalso = mockFetch(json([FILA]), json(CATALOGO))

    const usuario = renderApp('/gestion/puestos/p1/perfil')
    await screen.findByLabelText('Mínimo de la fila 1')
    await usuario.click(screen.getByRole('button', { name: 'Agregar dimensión' }))
    await usuario.type(screen.getByLabelText('Máximo de la fila 2'), '120')
    await usuario.click(screen.getByRole('button', { name: 'Guardar perfil' }))

    expect(screen.getByLabelText('Dimensión de la fila 2')).toHaveAccessibleDescription('Esta dimensión ya está en el perfil.')
    expect(screen.getByLabelText('Mínimo de la fila 2')).toHaveAccessibleDescription('Ingresá un valor entre 0 y 100.')
    expect(screen.getByLabelText('Máximo de la fila 2')).toHaveAccessibleDescription('Ingresá un valor entre 0 y 100.')
    expect(fetchFalso).toHaveBeenCalledTimes(2)
  })

  it('quita una dimensión y muestra en su fila el rechazo del servidor', async () => {
    conRol('Administrador')
    mockFetch(
      json([FILA, { ...FILA, dimensionCodigo: 'ORIENT_RES' }]),
      json(CATALOGO),
      problema({ 'perfil[0]': ['Fila 1: la dimensión no está en el catálogo vigente.'] }),
    )

    const usuario = renderApp('/gestion/puestos/p1/perfil')
    await usuario.click(await screen.findByRole('button', { name: 'Quitar dimensión 2' }))
    expect(screen.queryByLabelText('Dimensión de la fila 2')).not.toBeInTheDocument()
    await usuario.click(screen.getByRole('button', { name: 'Guardar perfil' }))

    expect(
      await within(screen.getByRole('group', { name: 'Dimensión 1' })).findByText(
        'Fila 1: la dimensión no está en el catálogo vigente.',
      ),
    ).toBeInTheDocument()
  })

  it('si no carga el perfil muestra el error', async () => {
    conRol('Empresa')
    mockFetch(json({ title: 'No encontrado', status: 404, detail: 'El puesto no existe.' }, 404), json(CATALOGO))

    renderApp('/gestion/puestos/no-existe/perfil')

    expect(await screen.findByRole('alert')).toHaveTextContent('El puesto no existe.')
    expect(screen.queryByText('Cargando perfil...')).not.toBeInTheDocument()
  })
})
