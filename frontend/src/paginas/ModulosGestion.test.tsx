import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { CLAVE_SESION } from '../sesion/Sesion'
import { SESION, cuerpoEnviado, json, mockFetch, renderApp } from '../test/utilidades'

const conRol = (rol: string) =>
  sessionStorage.setItem(CLAVE_SESION, JSON.stringify({ ...SESION, usuario: { ...SESION.usuario, rol } }))

const pagina = <T,>(items: T[], total = items.length, page = 1) =>
  json({ items, total, page, pageSize: 10 })

describe('Pantallas operativas de Gestión (GES-04, GES-06, GES-07, GES-08, GES-09)', () => {
  it('tablero consolida filas y aplica filtros combinados por puesto, candidato y etapa', async () => {
    conRol('Reclutador')
    const puesto = {
      id: 'p1',
      empresaId: 'e1',
      empresaRazonSocial: 'Empresa Ficticia',
      titulo: 'Analista QA',
      descripcion: 'Desc',
      activo: true,
      dimensionesPerfil: 2,
    }
    const fila = {
      postulacionId: 'a1',
      puestoId: 'p1',
      puestoTitulo: 'Analista QA',
      empresaId: 'e1',
      empresaRazonSocial: 'Empresa Ficticia',
      candidatoId: 'c1',
      candidatoNombre: 'Ana',
      candidatoApellido: 'Gomez',
      candidatoEmail: 'ana@example.com',
      candidatoDocumento: 'DNI 123',
      etapa: 'EnEvaluacion',
      fechaPostulacion: '2026-11-01T10:00:00Z',
      evaluacionesTotal: 2,
      evaluacionesAsignadas: 1,
      evaluacionesEnCurso: 1,
      evaluacionesCorregidas: 0,
      ultimaEvaluacionId: null,
    }
    const fetchFalso = mockFetch(pagina([puesto]), pagina([fila]), pagina([fila]))

    const usuario = renderApp('/tablero')
    expect(await screen.findByText('Gomez, Ana')).toBeInTheDocument()

    await usuario.selectOptions(screen.getByLabelText('Puesto'), 'p1')
    await usuario.type(screen.getByLabelText('Candidato (nombre o correo)'), 'Ana')
    await usuario.selectOptions(screen.getByLabelText('Etapa'), 'EnEvaluacion')
    await usuario.click(screen.getByRole('button', { name: 'Filtrar' }))

    expect(fetchFalso.mock.calls[2][0]).toContain('/api/tablero?page=1&pageSize=10&puestoId=p1&candidato=Ana&etapa=EnEvaluacion')
  })

  it('postulaciones permite alta atómica de candidato y primera postulación', async () => {
    conRol('Reclutador')
    const puesto = {
      id: 'p1',
      empresaId: 'e1',
      empresaRazonSocial: 'Empresa Ficticia',
      titulo: 'Desarrollador',
      descripcion: 'Desc',
      activo: true,
      dimensionesPerfil: 1,
    }
    const fetchFalso = mockFetch(
      pagina([puesto]),
      pagina([]),
      pagina([]),
      json({ id: 'c2', usuarioId: 'u2', email: 'nuevo@example.com', anonimizado: false }, 201),
      pagina([]),
      pagina([]),
    )

    const usuario = renderApp('/postulaciones')
    await usuario.click(await screen.findByRole('button', { name: 'Alta rápida de candidato + postulación' }))
    await usuario.type(screen.getByLabelText('Nombre'), 'Juan')
    await usuario.type(screen.getByLabelText('Apellido'), 'Perez')
    await usuario.type(screen.getByLabelText('Correo electrónico'), 'nuevo@example.com')
    await usuario.click(screen.getByRole('button', { name: 'Registrar postulación' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Candidato creado y vinculado')
    expect(fetchFalso.mock.calls[3][0]).toBe('/api/candidatos')
    expect(cuerpoEnviado(fetchFalso, 3)).toMatchObject({
      nombre: 'Juan',
      apellido: 'Perez',
      email: 'nuevo@example.com',
      puestoId: 'p1',
    })
  })

  it('postulaciones permite alta rápida en Puesto general a un reclutador independiente sin puestos', async () => {
    conRol('Reclutador')
    const fetchFalso = mockFetch(
      pagina([]),
      pagina([]),
      pagina([]),
      json({ id: 'c3', usuarioId: 'u3', email: 'indep-cand@example.com', anonimizado: false }, 201),
      pagina([]),
      pagina([]),
    )

    const usuario = renderApp('/postulaciones')
    await usuario.type(await screen.findByLabelText('Nombre'), 'Bruno')
    await usuario.type(screen.getByLabelText('Apellido'), 'Silva')
    await usuario.type(screen.getByLabelText('Correo electrónico'), 'indep-cand@example.com')
    await usuario.click(screen.getByRole('button', { name: 'Registrar postulación' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Puesto general')
    const cuerpo = cuerpoEnviado(fetchFalso, 3) as Record<string, unknown>
    expect(cuerpo).toMatchObject({
      nombre: 'Bruno',
      apellido: 'Silva',
      email: 'indep-cand@example.com',
    })
    expect(cuerpo.puestoId).toBeUndefined()
  })

  it('reuniones lista entrevistas y permite agendar una nueva', async () => {
    conRol('Reclutador')
    const postulacion = {
      id: 'a1',
      puestoId: 'p1',
      puestoTitulo: 'Analista',
      empresaId: 'e1',
      empresaRazonSocial: 'Empresa',
      candidatoId: 'c1',
      candidatoNombre: 'Ana',
      candidatoApellido: 'Gomez',
      candidatoEmail: 'ana@example.com',
      reclutadorId: 'r1',
      estado: 'Evaluada',
      fechaAlta: '2026-11-01T10:00:00Z',
    }
    const reunion = {
      id: 'm1',
      postulacionId: 'a1',
      puestoTitulo: 'Analista',
      candidatoNombreCompleto: 'Gomez, Ana',
      fechaHora: '2026-12-01T14:00:00Z',
      modalidad: 'Virtual',
      estado: 'Creada',
      participantesUsuarioIds: [],
    }
    const fetchFalso = mockFetch(json([]), pagina([postulacion]), json(reunion, 201), json([reunion]))

    const usuario = renderApp('/reuniones')
    await screen.findByRole('heading', { name: 'Agenda de reuniones' })
    await usuario.type(screen.getByLabelText('Fecha y hora'), '2026-12-01T14:00')
    await usuario.click(screen.getByRole('button', { name: 'Agendar reunión' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Reunión agendada')
    expect(await screen.findByText('Gomez, Ana')).toBeInTheDocument()
    expect(fetchFalso.mock.calls[2][0]).toBe('/api/reuniones')
  })

  it('mis datos permite al candidato exportar y enviar una solicitud de acceso', async () => {
    conRol('Candidato')
    const exportacion = {
      candidatoId: 'c1',
      email: 'cand@example.com',
      nombre: 'Cand',
      apellido: 'Fict',
      tipoDocumento: 'DNI',
      numeroDocumento: '11111111',
      telefono: null,
      anonimizado: false,
      fechaExportacion: '2026-11-12T10:00:00Z',
      consentimientos: [],
      postulaciones: [],
      evaluaciones: [],
    }
    const fetchFalso = mockFetch(
      json(exportacion),
      pagina([]),
      json({ id: 's1', candidatoId: 'c1', tipo: 'Acceso', estado: 'Pendiente', fechaSolicitud: '2026-11-12T10:00:00Z', fechaVencimientoLegal: '2026-11-22T10:00:00Z', fechaResolucion: null, observaciones: '' }, 201),
      pagina([]),
    )

    const usuario = renderApp('/mis-datos')
    expect(await screen.findByText('cand@example.com')).toBeInTheDocument()
    await usuario.click(screen.getByRole('button', { name: 'Enviar solicitud' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Solicitud registrada')
    expect(fetchFalso.mock.calls[2][0]).toBe('/api/solicitudes-derechos')
  })

  it('mis datos ofrece opciones DNI y CUIL en Tipo de documento al solicitar rectificacion', async () => {
    conRol('Candidato')
    const exportacion = {
      candidatoId: 'c1',
      email: 'cand@example.com',
      nombre: 'Cand',
      apellido: 'Fict',
      tipoDocumento: 'DNI',
      numeroDocumento: '11111111',
      telefono: null,
      anonimizado: false,
      fechaExportacion: '2026-11-12T10:00:00Z',
      consentimientos: [],
      postulaciones: [],
      evaluaciones: [],
    }
    const fetchFalso = mockFetch(
      json(exportacion),
      pagina([]),
      json({ id: 's2', candidatoId: 'c1', tipo: 'Rectificacion', estado: 'Pendiente', fechaSolicitud: '2026-11-12T10:00:00Z', fechaVencimientoLegal: '2026-11-19T10:00:00Z', fechaResolucion: null, observaciones: '' }, 201),
      pagina([]),
    )

    const usuario = renderApp('/mis-datos')
    await screen.findByText('cand@example.com')
    await usuario.selectOptions(screen.getByLabelText('Tipo de solicitud'), 'Rectificacion')

    const selectorDoc = screen.getByLabelText('Tipo de documento') as HTMLSelectElement
    expect(Array.from(selectorDoc.options).map((o) => o.value)).toEqual(['', 'DNI', 'CUIL'])

    await usuario.selectOptions(selectorDoc, 'CUIL')
    await usuario.click(screen.getByRole('button', { name: 'Enviar solicitud' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Solicitud registrada')
    expect(cuerpoEnviado(fetchFalso, 2)).toMatchObject({
      tipo: 'Rectificacion',
      rectificacion: { tipoDocumento: 'CUIL', numeroDocumento: '11111111' },
    })
  })

  it('auditoria muestra eventos solo lectura para Administrador con filtro por entidad', async () => {
    conRol('Administrador')
    const entrada = {
      id: 'b1',
      usuarioId: 'u1',
      fechaHora: '2026-11-12T10:00:00Z',
      accion: 'CREACION',
      entidad: 'Postulacion',
      entidadId: 'a0000000-0000-0000-0000-000000000001',
      detalle: 'Alta de postulacion sin PII.',
    }
    const fetchFalso = mockFetch(pagina([entrada]), pagina([entrada]))

    const usuario = renderApp('/auditoria')
    expect(await screen.findByText('Alta de postulacion sin PII.')).toBeInTheDocument()
    await usuario.selectOptions(screen.getByLabelText('Entidad'), 'Postulacion')
    await usuario.click(screen.getByRole('button', { name: 'Filtrar' }))

    expect(fetchFalso.mock.calls[1][0]).toBe('/api/auditoria?page=1&pageSize=10&entidad=Postulacion')
  })
})
