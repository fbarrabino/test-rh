import { screen, within } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { CLAVE_SESION } from '../sesion/Sesion'
import { SESION, cuerpoEnviado, json, mockFetch, renderApp } from '../test/utilidades'

const SESION_EMPRESA = {
  ...SESION,
  usuario: {
    ...SESION.usuario,
    rol: 'Empresa',
    nombre: 'Empresa Norte S.A.',
    empresaId: 'emp-1',
  },
}

const SESION_ADMIN = {
  ...SESION,
  usuario: {
    ...SESION.usuario,
    rol: 'Administrador',
    nombre: 'Admin Plataforma',
  },
}

const INV_PENDIENTE = {
  id: 'inv-1',
  empresaId: 'emp-1',
  empresaRazonSocial: 'Empresa Norte S.A.',
  email: 'nuevo.rec@gmail.com',
  nombreSugerido: 'Lucía',
  apellidoSugerido: 'Gómez',
  codigo: 'INV-AB12CD34',
  estado: 'Pendiente',
  fechaCreacionUtc: '2026-11-15T12:00:00Z',
  fechaExpiracionUtc: '2026-11-29T12:00:00Z',
  fechaRespuestaUtc: null,
}

describe('Navegación lateral por secciones y roles', () => {
  it('agrupa enlaces en Principal, Psicometría y Gestión con un único botón Cerrar sesión', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_EMPRESA))
    mockFetch(json([INV_PENDIENTE]))

    const usuario = renderApp('/invitaciones')

    const nav = await screen.findByRole('navigation', { name: 'Navegación principal' })
    expect(within(nav).getByText('Principal')).toBeInTheDocument()
    expect(within(nav).getByText('Psicometría')).toBeInTheDocument()
    expect(within(nav).getByText('Gestión')).toBeInTheDocument()
    expect(within(nav).queryByText('Administración')).not.toBeInTheDocument()

    expect(within(nav).getByRole('link', { name: 'Evaluaciones' })).toHaveAttribute('href', '/evaluaciones')
    expect(within(nav).getByRole('link', { name: 'Invitaciones' })).toHaveAttribute('href', '/invitaciones')

    const botonesSalir = screen.getAllByRole('button', { name: 'Cerrar sesión' })
    expect(botonesSalir).toHaveLength(1)

    const toggleMovil = screen.getByRole('button', { name: 'Menú' })
    await usuario.click(toggleMovil)
    expect(toggleMovil).toHaveAttribute('aria-expanded', 'true')
  })

  it('muestra la sección Administración para Administrador y los módulos de Gestión', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_ADMIN))
    mockFetch(json([]), json({ items: [], total: 0, page: 1, pageSize: 100 }))

    renderApp('/invitaciones')

    const nav = await screen.findByRole('navigation', { name: 'Navegación principal' })
    expect(within(nav).getByText('Administración')).toBeInTheDocument()
    expect(within(nav).getByRole('link', { name: 'Auditoría' })).toHaveAttribute('href', '/auditoria')
    expect(within(nav).getByRole('link', { name: 'Solicitudes ARCO' })).toHaveAttribute('href', '/solicitudes-derechos')
    expect(within(nav).getByRole('link', { name: 'Empresas' })).toHaveAttribute('href', '/gestion/empresas')
  })
})

describe('Invitaciones de reclutadores (GES-12)', () => {
  it('emite invitaciones con código/enlace copiable y revoca invitaciones pendientes', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_EMPRESA))
    const invCreada = {
      ...INV_PENDIENTE,
      id: 'inv-2',
      email: 'carlos.paz@gmail.com',
      nombreSugerido: 'Carlos',
      apellidoSugerido: 'Paz',
      codigo: 'INV-99ZZ88AA',
    }
    const invRevocada = { ...INV_PENDIENTE, estado: 'Revocada' }

    const fetchFalso = mockFetch(
      json([INV_PENDIENTE]),
      json(invCreada, 201),
      json(invRevocada),
    )

    const usuario = renderApp('/invitaciones')
    const writeText = vi.spyOn(navigator.clipboard, 'writeText')

    expect(await screen.findByText('INV-AB12CD34')).toBeInTheDocument()

    await usuario.type(screen.getByLabelText('Correo de la persona invitada'), 'carlos.paz@gmail.com')
    await usuario.type(screen.getByLabelText('Nombre sugerido (opcional)'), 'Carlos')
    await usuario.type(screen.getByLabelText('Apellido sugerido (opcional)'), 'Paz')
    await usuario.click(screen.getByRole('button', { name: 'Generar invitación' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Invitación INV-99ZZ88AA generada')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({
      email: 'carlos.paz@gmail.com',
      nombre: 'Carlos',
      apellido: 'Paz',
    })

    const destacada = screen.getByRole('region', { name: 'Última invitación generada' })
    await usuario.click(within(destacada).getByRole('button', { name: 'Copiar código' }))
    expect(writeText).toHaveBeenCalledWith('INV-99ZZ88AA')
    expect(await screen.findByRole('status')).toHaveTextContent('Código copiado al portapapeles.')

    await usuario.click(within(destacada).getByRole('button', { name: 'Copiar enlace' }))
    expect(writeText).toHaveBeenLastCalledWith(expect.stringContaining('/registro?invitacion=INV-99ZZ88AA'))
    expect(await screen.findByRole('status')).toHaveTextContent('Enlace de registro copiado al portapapeles.')

    const botonesRevocar = screen.getAllByRole('button', { name: 'Revocar' })
    await usuario.click(botonesRevocar[1])

    expect(await screen.findByRole('status')).toHaveTextContent('Se revocó la invitación para nuevo.rec@gmail.com')
    expect(screen.getByText('Revocada')).toBeInTheDocument()
  })

  it('el Reclutador Dueño ve Gestión e Invitaciones y elige rol Coordinador al invitar', async () => {
    const sesionDueno = {
      ...SESION,
      usuario: {
        ...SESION.usuario,
        rol: 'Reclutador',
        rolEnEmpresa: 'Dueno',
        empresaId: 'emp-1',
        reclutadorId: 'rec-dueno',
      },
    }
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(sesionDueno))
    const invCreada = {
      ...INV_PENDIENTE,
      id: 'inv-coord',
      email: 'coord.nuevo@gmail.com',
      codigo: 'INV-COORD1',
      rolEnEmpresa: 'Coordinador',
    }
    const fetchFalso = mockFetch(json([]), json(invCreada, 201))

    const usuario = renderApp('/invitaciones')
    const nav = await screen.findByRole('navigation', { name: 'Navegación principal' })
    expect(within(nav).getByText('Gestión')).toBeInTheDocument()
    expect(within(nav).getByRole('link', { name: 'Equipo y reclutadores' })).toBeInTheDocument()
    expect(within(nav).getByRole('link', { name: 'Candidatos' })).toBeInTheDocument()

    await usuario.type(screen.getByLabelText('Correo de la persona invitada'), 'coord.nuevo@gmail.com')
    await usuario.selectOptions(screen.getByLabelText('Rol en la empresa'), 'Coordinador')
    await usuario.click(screen.getByRole('button', { name: 'Generar invitación' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Invitación INV-COORD1 generada')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({
      email: 'coord.nuevo@gmail.com',
      rolEnEmpresa: 'Coordinador',
    })
  })
})

describe('Inicio según rol e invitaciones pendientes', () => {
  it('muestra Supervisión de evaluaciones en /inicio para el rol Empresa', async () => {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(SESION_EMPRESA))
    mockFetch()

    renderApp('/inicio')

    expect(await screen.findByRole('heading', { level: 3, name: 'Supervisión de evaluaciones' })).toBeInTheDocument()
  })

  it('permite a un reclutador independiente aceptar su invitación pendiente y actualizar la sesión en vivo', async () => {
    const sesionIndep = {
      ...SESION,
      usuario: {
        ...SESION.usuario,
        rol: 'Reclutador',
        nombre: 'Sofía Méndez',
        empresaId: null,
        reclutadorId: null,
        invitacionesPendientes: [
          {
            id: 'inv-demo',
            empresaId: 'emp-demo',
            empresaRazonSocial: 'Empresa Demo S.A.',
            email: 'independientedemo@gmail.com',
            codigo: 'INV-DEMO2026',
            fechaExpiracionUtc: '2026-11-30T00:00:00Z',
          },
        ],
      },
    }
    const sesionActualizada = {
      ...SESION,
      token: 'token-renovado-empresa',
      usuario: {
        ...sesionIndep.usuario,
        empresaId: 'emp-demo',
        reclutadorId: 'rec-vinculado',
        invitacionesPendientes: [],
      },
    }

    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(sesionIndep))
    const fetchFalso = mockFetch(json(sesionIndep.usuario), json(sesionActualizada))

    const usuario = renderApp('/inicio')

    expect(await screen.findByText(/Empresa Demo S\.A\./)).toBeInTheDocument()
    await usuario.click(screen.getByRole('button', { name: 'Aceptar y unirme' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Ya formás parte de la empresa')
    expect(cuerpoEnviado(fetchFalso, 1)).toEqual({ codigo: 'INV-DEMO2026' })
    expect(JSON.parse(sessionStorage.getItem(CLAVE_SESION)!).token).toBe('token-renovado-empresa')
  })
})
