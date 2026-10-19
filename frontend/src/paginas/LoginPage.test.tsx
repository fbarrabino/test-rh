import { screen, waitFor } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { SIN_CONEXION } from '../api/auth'
import { CLAVE_SESION } from '../sesion/Sesion'
import { SESION, cuerpoEnviado, json, mockFetch, renderApp } from '../test/utilidades'

const titulo = (nombre: string) => screen.findByRole('heading', { level: 1, name: nombre })

describe('Login', () => {
  it('sin sesión, una ruta protegida lleva al login', async () => {
    renderApp('/inicio')

    expect(await titulo('Iniciar sesión')).toBeInTheDocument()
  })

  it('valida los campos vacíos sin llamar a la API', async () => {
    const fetchFalso = mockFetch()
    const usuario = renderApp('/login')

    await usuario.click(screen.getByRole('button', { name: 'Ingresar' }))

    expect(screen.getByText('Ingresá tu correo.')).toBeInTheDocument()
    expect(screen.getByText('Ingresá tu contraseña.')).toBeInTheDocument()
    expect(screen.getByLabelText('Correo electrónico')).toHaveAttribute('aria-invalid', 'true')
    expect(fetchFalso).not.toHaveBeenCalled()
  })

  it('con credenciales válidas guarda la sesión recordada y muestra el inicio', async () => {
    const fetchFalso = mockFetch(json(SESION), json(SESION.usuario))
    const usuario = renderApp('/login')

    await usuario.type(screen.getByLabelText('Correo electrónico'), '  ficticia@example.com ')
    await usuario.type(screen.getByLabelText('Contraseña'), 'Prueba123')
    await usuario.click(screen.getByLabelText('Mantener la sesión iniciada en este dispositivo'))
    await usuario.click(screen.getByRole('button', { name: 'Ingresar' }))

    expect(await titulo('Hola, Ficticia')).toBeInTheDocument()
    await waitFor(() => expect(fetchFalso).toHaveBeenCalledTimes(2))
    expect(fetchFalso.mock.calls[0][0]).toBe('/api/auth/login')
    expect(cuerpoEnviado(fetchFalso)).toEqual({ email: 'ficticia@example.com', password: 'Prueba123' })
    expect(fetchFalso.mock.calls[1][1]).toEqual({ headers: { Authorization: 'Bearer token-de-prueba' } })
    expect(JSON.parse(localStorage.getItem(CLAVE_SESION)!)).toEqual(SESION)
    expect(sessionStorage.getItem(CLAVE_SESION)).toBeNull()
  })

  it('sin "mantener la sesión" la guarda solo para esta pestaña', async () => {
    mockFetch(json(SESION), json(SESION.usuario))
    const usuario = renderApp('/login')

    await usuario.type(screen.getByLabelText('Correo electrónico'), 'ficticia@example.com')
    await usuario.type(screen.getByLabelText('Contraseña'), 'Prueba123')
    await usuario.click(screen.getByRole('button', { name: 'Ingresar' }))

    await titulo('Hola, Ficticia')
    expect(sessionStorage.getItem(CLAVE_SESION)).not.toBeNull()
    expect(localStorage.getItem(CLAVE_SESION)).toBeNull()
  })

  it('muestra el mensaje del servidor ante credenciales inválidas', async () => {
    mockFetch(json({ status: 401, detail: 'Correo o contraseña incorrectos.' }, 401))
    const usuario = renderApp('/login')

    await usuario.type(screen.getByLabelText('Correo electrónico'), 'ficticia@example.com')
    await usuario.type(screen.getByLabelText('Contraseña'), 'Incorrecta1')
    await usuario.click(screen.getByRole('button', { name: 'Ingresar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Correo o contraseña incorrectos.')
    expect(screen.getByRole('button', { name: 'Ingresar' })).toBeEnabled()
    expect(localStorage.getItem(CLAVE_SESION)).toBeNull()
  })

  it('avisa si no hay conexión con el servidor', async () => {
    mockFetch(new TypeError('Failed to fetch'))
    const usuario = renderApp('/login')

    await usuario.type(screen.getByLabelText('Correo electrónico'), 'ficticia@example.com')
    await usuario.type(screen.getByLabelText('Contraseña'), 'Prueba123')
    await usuario.click(screen.getByRole('button', { name: 'Ingresar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent(SIN_CONEXION)
  })

  it('el botón Mostrar revela la contraseña', async () => {
    const usuario = renderApp('/login')
    const campo = screen.getByLabelText('Contraseña')

    await usuario.click(screen.getByRole('button', { name: 'Mostrar contraseña' }))

    expect(campo).toHaveAttribute('type', 'text')
  })
})

describe('Sesión iniciada', () => {
  it('con una sesión guardada vigente entra directo al inicio', async () => {
    localStorage.setItem(CLAVE_SESION, JSON.stringify(SESION))
    mockFetch(json(SESION.usuario))

    renderApp('/login')

    expect(await titulo('Hola, Ficticia')).toBeInTheDocument()
  })

  it('descarta una sesión guardada vencida', async () => {
    localStorage.setItem(CLAVE_SESION, JSON.stringify({ ...SESION, expiraEn: '2000-01-01T00:00:00Z' }))

    renderApp('/inicio')

    expect(await titulo('Iniciar sesión')).toBeInTheDocument()
    expect(localStorage.getItem(CLAVE_SESION)).toBeNull()
  })

  it('si el servidor rechaza el token, cierra la sesión', async () => {
    localStorage.setItem(CLAVE_SESION, JSON.stringify(SESION))
    mockFetch(new Response(null, { status: 401 }))

    renderApp('/inicio')

    expect(await titulo('Iniciar sesión')).toBeInTheDocument()
    expect(localStorage.getItem(CLAVE_SESION)).toBeNull()
  })

  it('Cerrar sesión borra la sesión y vuelve al login', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION))
    mockFetch(json(SESION.usuario))
    const usuario = renderApp('/inicio')

    await usuario.click(await screen.findByRole('button', { name: 'Cerrar sesión' }))

    expect(await titulo('Iniciar sesión')).toBeInTheDocument()
    expect(sessionStorage.getItem(CLAVE_SESION)).toBeNull()
  })

  it('muestra el panel de selección cuando el usuario tiene rol Reclutador', async () => {
    const sesionReclutador = {
      ...SESION,
      usuario: { ...SESION.usuario, rol: 'Reclutador' },
    }
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(sesionReclutador))
    mockFetch(json(sesionReclutador.usuario))

    renderApp('/inicio')

    expect(await titulo('Hola, Ficticia')).toBeInTheDocument()
    expect(screen.getByRole('heading', { level: 2, name: 'Panel de selección y evaluación' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { level: 3, name: 'Tablero de procesos' })).toBeInTheDocument()
  })

  it('muestra las secciones del candidato cuando el usuario tiene rol Candidato', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION))
    mockFetch(json(SESION.usuario))

    renderApp('/inicio')

    expect(await titulo('Hola, Ficticia')).toBeInTheDocument()
    expect(screen.getByRole('heading', { level: 2, name: 'Tu proceso de evaluación' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { level: 3, name: 'Mis evaluaciones asignadas' })).toBeInTheDocument()
  })
})
