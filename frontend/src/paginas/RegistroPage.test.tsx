import { screen } from '@testing-library/react'
import type { UserEvent } from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { CLAVE_SESION } from '../sesion/Sesion'
import { SESION, cuerpoEnviado, json, mockFetch, renderApp } from '../test/utilidades'

// Datos ficticios.
async function completar(usuario: UserEvent, password = 'Prueba123', repetir = password) {
  await usuario.type(screen.getByLabelText('Nombre'), ' Ficticia ')
  await usuario.type(screen.getByLabelText('Apellido'), 'Prueba')
  await usuario.type(screen.getByLabelText('Correo electrónico'), 'ficticia@example.com')
  await usuario.type(screen.getByLabelText('Contraseña'), password)
  await usuario.type(screen.getByLabelText('Repetir contraseña'), repetir)
}

const crearCuenta = (usuario: UserEvent) => usuario.click(screen.getByRole('button', { name: 'Crear cuenta' }))

describe('Registro', () => {
  it('se llega desde el login', async () => {
    const usuario = renderApp('/login')

    await usuario.click(screen.getByRole('link', { name: 'Registrate' }))

    expect(screen.getByRole('heading', { level: 1, name: 'Crear cuenta' })).toBeInTheDocument()
  })

  it('exige términos y contraseñas iguales sin llamar a la API', async () => {
    const fetchFalso = mockFetch()
    const usuario = renderApp('/registro')

    await completar(usuario, 'Prueba123', 'Prueba124')
    await crearCuenta(usuario)

    expect(screen.getByText('Las contraseñas no coinciden.')).toBeInTheDocument()
    expect(screen.getByText('Para crear la cuenta tenés que aceptar los términos.')).toBeInTheDocument()
    expect(fetchFalso).not.toHaveBeenCalled()
  })

  it.each([
    ['Corta1', 'La contraseña debe tener al menos 8 caracteres.'],
    ['sinmayuscula1', 'La contraseña debe incluir al menos una mayúscula.'],
    ['SINMINUSCULA1', 'La contraseña debe incluir al menos una minúscula.'],
    ['SinNumeroAca', 'La contraseña debe incluir al menos un número.'],
  ])('rechaza la contraseña "%s"', async (password, mensaje) => {
    const usuario = renderApp('/registro')

    await completar(usuario, password)
    await crearCuenta(usuario)

    expect(screen.getByText(mensaje)).toBeInTheDocument()
  })

  it('crea la cuenta, inicia sesión y muestra el inicio', async () => {
    const fetchFalso = mockFetch(json(SESION, 201), json(SESION.usuario))
    const usuario = renderApp('/registro')

    await completar(usuario)
    await usuario.click(screen.getByLabelText(/Acepto los términos/))
    await crearCuenta(usuario)

    expect(await screen.findByRole('heading', { level: 1, name: 'Hola, Ficticia' })).toBeInTheDocument()
    expect(fetchFalso.mock.calls[0][0]).toBe('/api/auth/registro')
    expect(cuerpoEnviado(fetchFalso)).toEqual({
      nombre: 'Ficticia',
      apellido: 'Prueba',
      email: 'ficticia@example.com',
      password: 'Prueba123',
      aceptaTerminos: true,
    })
    expect(sessionStorage.getItem(CLAVE_SESION)).not.toBeNull()
  })

  it('muestra los errores de validación del servidor', async () => {
    mockFetch(json({ status: 400, errors: { '': ['Ya existe una cuenta con ese correo.'] } }, 400))
    const usuario = renderApp('/registro')

    await completar(usuario)
    await usuario.click(screen.getByLabelText(/Acepto los términos/))
    await crearCuenta(usuario)

    expect(await screen.findByRole('alert')).toHaveTextContent('Ya existe una cuenta con ese correo.')
    expect(screen.getByRole('heading', { level: 1, name: 'Crear cuenta' })).toBeInTheDocument()
  })

  it('permite crear una cuenta de reclutador y muestra el panel de selección', async () => {
    const sesionReclutador = {
      ...SESION,
      usuario: { ...SESION.usuario, rol: 'Reclutador' },
    }
    const fetchFalso = mockFetch(json(sesionReclutador, 201), json(sesionReclutador.usuario))
    const usuario = renderApp('/registro')

    await usuario.click(screen.getByRole('button', { name: 'Soy reclutador' }))
    await completar(usuario)
    await usuario.click(screen.getByLabelText(/Acepto los términos/))
    await crearCuenta(usuario)

    expect(await screen.findByRole('heading', { level: 2, name: 'Panel de selección y evaluación' })).toBeInTheDocument()
    expect(cuerpoEnviado(fetchFalso)).toEqual({
      nombre: 'Ficticia',
      apellido: 'Prueba',
      email: 'ficticia@example.com',
      password: 'Prueba123',
      aceptaTerminos: true,
      rol: 'Reclutador',
    })
  })

  it('permite crear una cuenta de empresa con razón social y CUIT', async () => {
    const sesionEmpresa = {
      ...SESION,
      usuario: { ...SESION.usuario, rol: 'Empresa', empresaId: 'emp-1', nombre: 'Talento Sur S.A.' },
    }
    const fetchFalso = mockFetch(json(sesionEmpresa, 201), json(sesionEmpresa.usuario))
    const usuario = renderApp('/registro')

    await usuario.click(screen.getByRole('button', { name: 'Soy reclutador' }))
    await usuario.click(screen.getByRole('button', { name: 'Crear mi empresa (Dueño)' }))
    await usuario.type(screen.getByLabelText(/Razón social/i), 'Talento Sur S.A.')
    await usuario.type(screen.getByLabelText(/CUIT/i), '30-71234567-1')
    await completar(usuario)
    await usuario.click(screen.getByLabelText(/Acepto los términos/))
    await crearCuenta(usuario)

    expect(await screen.findByRole('link', { name: 'Invitaciones' })).toBeInTheDocument()
    expect(cuerpoEnviado(fetchFalso)).toEqual({
      nombre: 'Ficticia',
      apellido: 'Prueba',
      email: 'ficticia@example.com',
      password: 'Prueba123',
      aceptaTerminos: true,
      rol: 'Reclutador',
      razonSocial: 'Talento Sur S.A.',
      cuit: '30-71234567-1',
    })
  })

  it('precarga la invitación desde ?invitacion= al registrar un reclutador', async () => {
    const sesionVinculada = {
      ...SESION,
      usuario: { ...SESION.usuario, rol: 'Reclutador', empresaId: 'emp-1', reclutadorId: 'rec-1' },
    }
    const fetchFalso = mockFetch(json(sesionVinculada, 201), json(sesionVinculada.usuario))
    const usuario = renderApp('/registro?invitacion=INV-DEMO2026')

    const campoCodigo = screen.getByLabelText(/Código de invitación/i)
    expect(campoCodigo).toHaveValue('INV-DEMO2026')

    await completar(usuario)
    await usuario.click(screen.getByLabelText(/Acepto los términos/))
    await crearCuenta(usuario)

    expect(await screen.findByRole('heading', { level: 2, name: 'Panel de selección y evaluación' })).toBeInTheDocument()
    expect(cuerpoEnviado(fetchFalso)).toEqual({
      nombre: 'Ficticia',
      apellido: 'Prueba',
      email: 'ficticia@example.com',
      password: 'Prueba123',
      aceptaTerminos: true,
      rol: 'Reclutador',
      codigoInvitacion: 'INV-DEMO2026',
    })
  })
})
