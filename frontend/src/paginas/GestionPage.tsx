import { useCallback, useEffect, useState } from 'react'
import { Link, Navigate, useParams } from 'react-router'
import { ApiError, ERROR_INESPERADO, type Usuario } from '../api/auth'
import {
  cambiarEstadoEmpresa,
  cambiarEstadoPuesto,
  cambiarEstadoReclutador,
  cambiarRolReclutador,
  crearEmpresa,
  crearPuesto,
  crearReclutador,
  editarCandidato,
  editarEmpresa,
  editarPuesto,
  editarReclutador,
  listarCandidatos,
  listarEmpresas,
  listarPuestos,
  listarReclutadores,
  listarReclutadoresIndependientes,
  vincularReclutador,
  type CandidatoDto,
  type EmpresaDto,
  type PuestoDto,
  type ReclutadorDto,
  type ReclutadorIndependienteDto,
} from '../api/gestion'
import { Abm, type CampoAbm } from '../componentes/Abm'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import {
  OPCIONES_ROL_EMPRESA,
  etiquetaRolEmpresa,
  puedeAdministrarRolesEmpresa,
  puedeGestionarEquipoEmpresa,
} from '../sesion/roles'
import { useSesion } from '../sesion/Sesion'
import { errorCuit, errorDocumento, errorEmail, errorPasswordNueva } from './validacion'

type Seccion = 'empresas' | 'reclutadores' | 'puestos' | 'candidatos'

/** Qué ve cada rol. Solo ordena la interfaz: la autorización por rol y empresa la hace el servidor (C-1). */
const SECCIONES: { id: Seccion; titulo: string; permitido: (usuario: Usuario) => boolean }[] = [
  { id: 'empresas', titulo: 'Empresas', permitido: (u) => u.rol === 'Administrador' },
  { id: 'reclutadores', titulo: 'Reclutadores', permitido: puedeGestionarEquipoEmpresa },
  { id: 'puestos', titulo: 'Puestos', permitido: puedeGestionarEquipoEmpresa },
  { id: 'candidatos', titulo: 'Candidatos', permitido: (u) => u.rol === 'Administrador' || u.rol === 'Reclutador' },
]

const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'medium' })

// Ayudas inmediatas en el cliente; la validación que vale es la del servidor (ProblemDetails junto al campo).
const obligatorio = (mensaje: string) => (v: string) => (v.trim() ? undefined : mensaje)
const correo = (v: string) => (v.trim() ? errorEmail(v) : 'Ingresá el correo.')
const documento = (_: string, v: Record<string, string>) => errorDocumento(v.tipoDocumento ?? '', v.numeroDocumento ?? '')
/** Empresas activas para el selector del Administrador. El rol Empresa no elige: la toma el servidor de C-1. */
function useOpcionesEmpresa(token: string, habilitado: boolean) {
  const [opciones, setOpciones] = useState<{ valor: string; texto: string }[]>([])
  useEffect(() => {
    if (!habilitado) return
    // ponytail: una sola página de 100; paginar el selector si alguna vez hay más empresas.
    listarEmpresas(token, 1, '', 100)
      .then((d) => setOpciones(d.items.filter((e) => e.activa).map((e) => ({ valor: e.id, texto: e.razonSocial }))))
      .catch(() => setOpciones([]))
  }, [token, habilitado])
  return opciones
}

/** Selector de empresa del alta (solo Administrador): obligatorio, porque sin empresas activas no hay opciones. */
const campoEmpresa = (opciones: { valor: string; texto: string }[]): CampoAbm => ({
  nombre: 'empresaId',
  etiqueta: 'Empresa',
  tipo: 'select',
  opciones,
  soloAlta: true,
  validar: obligatorio('Elegí la empresa.'),
})

function SeccionEmpresas({ token }: { token: string }) {
  const listar = useCallback(
    (p: number, q: string, incluirInactivas?: boolean) => listarEmpresas(token, p, q, undefined, incluirInactivas),
    [token],
  )
  const crearDatos = (v: Record<string, string>) => {
    const emailCuenta = v.emailCuenta?.trim()
    return {
      razonSocial: v.razonSocial,
      cuit: v.cuit,
      ...(emailCuenta ? { emailCuenta, passwordCuenta: v.passwordCuenta } : {}),
    }
  }
  const validarEmailCuenta = (v: string, todos: Record<string, string>) => {
    if (v.trim()) return errorEmail(v)
    if (todos.passwordCuenta?.trim()) return 'Ingresá el correo para crear la cuenta de acceso.'
    return undefined
  }
  const validarPasswordCuenta = (v: string, todos: Record<string, string>) =>
    todos.emailCuenta?.trim() || v.trim() ? errorPasswordNueva(v) : undefined

  return (
    <Abm<EmpresaDto>
      titulo="Empresas"
      textoNuevo="Nueva empresa"
      listar={listar}
      permitirInactivos
      columnas={[
        { titulo: 'Razón social', valor: (e) => e.razonSocial },
        { titulo: 'CUIT', valor: (e) => e.cuit },
        { titulo: 'Alta', valor: (e) => formatoFecha.format(new Date(e.fechaAlta)) },
      ]}
      campos={[
        { nombre: 'razonSocial', etiqueta: 'Razón social', validar: obligatorio('Ingresá la razón social.') },
        { nombre: 'cuit', etiqueta: 'CUIT (00-00000000-0)', validar: errorCuit },
        {
          nombre: 'emailCuenta',
          etiqueta: 'Correo de acceso empresa (opcional)',
          tipo: 'email',
          soloAlta: true,
          validar: validarEmailCuenta,
        },
        {
          nombre: 'passwordCuenta',
          etiqueta: 'Contraseña inicial empresa (opcional)',
          tipo: 'password',
          soloAlta: true,
          validar: validarPasswordCuenta,
        },
      ]}
      describir={(e) => e.razonSocial}
      crear={(v) => crearEmpresa(token, crearDatos(v))}
      editar={(e, v) => editarEmpresa(token, e.id, { razonSocial: v.razonSocial, cuit: v.cuit })}
      aFormulario={(e) => ({ razonSocial: e.razonSocial, cuit: e.cuit })}
      activo={(e) => e.activa}
      cambiarEstado={(e, activa) => cambiarEstadoEmpresa(token, e.id, activa)}
    />
  )
}

function PanelVincularIndependientes({
  token,
  empresas,
  alVincular,
}: {
  token: string
  empresas: { valor: string; texto: string }[]
  alVincular: () => void
}) {
  const [pendientes, setPendientes] = useState<ReclutadorIndependienteDto[] | null>(null)
  const [errorCarga, setErrorCarga] = useState<string | null>(null)
  const [seleccionEmpresa, setSeleccionEmpresa] = useState<Record<string, string>>({})
  const [vinculandoId, setVinculandoId] = useState<string | null>(null)
  const [errorAccion, setErrorAccion] = useState<string | null>(null)
  const [exito, setExito] = useState<string | null>(null)
  const [recargas, setRecargas] = useState(0)

  useEffect(() => {
    let cancelado = false
    listarReclutadoresIndependientes(token, 1)
      .then((d) => {
        if (cancelado) return
        setPendientes(d.items)
        setErrorCarga(null)
      })
      .catch((e) => {
        if (cancelado) return
        setErrorCarga(e instanceof ApiError ? e.mensajes.join(' ') : ERROR_INESPERADO)
      })
    return () => {
      cancelado = true
    }
  }, [token, recargas])

  async function vincular(r: ReclutadorIndependienteDto) {
    const empresaId = seleccionEmpresa[r.usuarioId] ?? ''
    if (!empresaId) {
      setExito(null)
      setErrorAccion(`Elegí una empresa activa para vincular a ${r.nombre || r.email}.`)
      return
    }
    setErrorAccion(null)
    setExito(null)
    setVinculandoId(r.usuarioId)
    try {
      const vinculado = await vincularReclutador(token, { usuarioId: r.usuarioId, empresaId })
      setPendientes((prev) => (prev ? prev.filter((x) => x.usuarioId !== r.usuarioId) : prev))
      setExito(`${vinculado.nombre} ${vinculado.apellido} quedó vinculado a ${vinculado.empresaRazonSocial}.`)
      alVincular()
    } catch (e) {
      setErrorAccion(e instanceof ApiError ? e.mensajes.join(' ') : ERROR_INESPERADO)
    } finally {
      setVinculandoId(null)
    }
  }

  return (
    <section className="panel-bloque panel-vinculacion" aria-label="Reclutadores independientes sin empresa">
      <h2 className="inicio-subtitulo">Reclutadores independientes sin empresa</h2>
      <p className="texto-secundario">
        Quienes se registraron por su cuenta pueden vincularse a una empresa activa manteniendo sus candidatos previos.
      </p>

      {errorAccion && (
        <div role="alert" className="aviso-error">
          {errorAccion}
        </div>
      )}
      {exito && (
        <div role="status" className="aviso-exito">
          {exito}
        </div>
      )}

      {errorCarga && (
        <div role="alert" className="aviso-error">
          <p>{errorCarga}</p>
          <button type="button" className="boton-secundario boton-chico" onClick={() => setRecargas((n) => n + 1)}>
            Reintentar
          </button>
        </div>
      )}
      {!pendientes && !errorCarga && <p aria-live="polite">Cargando reclutadores independientes...</p>}
      {pendientes && !errorCarga && pendientes.length === 0 && (
        <div className="estado-vacio">
          <p className="texto-secundario">No hay reclutadores independientes pendientes de vinculación.</p>
        </div>
      )}
      {pendientes && !errorCarga && pendientes.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla-puntajes tabla-abm" aria-label="Reclutadores independientes">
            <thead>
              <tr>
                <th>Nombre</th>
                <th>Correo</th>
                <th>Empresa</th>
                <th>Acciones</th>
              </tr>
            </thead>
            <tbody>
              {pendientes.map((r) => (
                <tr key={r.usuarioId}>
                  <td data-etiqueta="Nombre">{[r.apellido, r.nombre].filter(Boolean).join(', ') || '—'}</td>
                  <td data-etiqueta="Correo">{r.email}</td>
                  <td data-etiqueta="Empresa">
                    <select
                      className="campo-select campo-select-inline"
                      aria-label={`Empresa para ${r.email}`}
                      value={seleccionEmpresa[r.usuarioId] ?? ''}
                      onChange={(e) =>
                        setSeleccionEmpresa((prev) => ({
                          ...prev,
                          [r.usuarioId]: e.target.value,
                        }))
                      }
                    >
                      <option value="">Elegí una empresa</option>
                      {empresas.map((emp) => (
                        <option key={emp.valor} value={emp.valor}>
                          {emp.texto}
                        </option>
                      ))}
                    </select>
                  </td>
                  <td className="abm-acciones" data-etiqueta="Acciones">
                    <button
                      type="button"
                      className="boton-secundario boton-chico"
                      disabled={vinculandoId === r.usuarioId || empresas.length === 0}
                      onClick={() => void vincular(r)}
                    >
                      {vinculandoId === r.usuarioId ? 'Vinculando...' : 'Vincular a empresa'}
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}

function SeccionReclutadores({
  token,
  esAdmin,
  puedeCambiarRoles,
}: {
  token: string
  esAdmin: boolean
  puedeCambiarRoles: boolean
}) {
  const [revision, setRevision] = useState(0)
  const [cambiandoRolId, setCambiandoRolId] = useState<string | null>(null)
  const [errorRol, setErrorRol] = useState<string | null>(null)
  const listar = useCallback(
    (p: number, q: string, incluirInactivos?: boolean) => listarReclutadores(token, p, q, incluirInactivos),
    [token],
  )
  const empresas = useOpcionesEmpresa(token, esAdmin)

  async function actualizarRol(r: ReclutadorDto, nuevoRol: string) {
    setErrorRol(null)
    setCambiandoRolId(r.id)
    try {
      await cambiarRolReclutador(token, r.id, nuevoRol)
      setRevision((n) => n + 1)
    } catch (e) {
      setErrorRol(e instanceof ApiError ? e.mensajes.join(' ') : ERROR_INESPERADO)
    } finally {
      setCambiandoRolId(null)
    }
  }

  const campos: CampoAbm[] = [
    ...(esAdmin ? [campoEmpresa(empresas)] : []),
    { nombre: 'nombre', etiqueta: 'Nombre', validar: obligatorio('Ingresá el nombre.') },
    { nombre: 'apellido', etiqueta: 'Apellido', validar: obligatorio('Ingresá el apellido.') },
    { nombre: 'email', etiqueta: 'Correo', tipo: 'email', soloAlta: true, validar: correo },
    { nombre: 'password', etiqueta: 'Contraseña inicial', tipo: 'password', soloAlta: true, validar: errorPasswordNueva },
    ...(puedeCambiarRoles
      ? [
          {
            nombre: 'rolEnEmpresa',
            etiqueta: 'Rol en la empresa',
            tipo: 'select' as const,
            soloAlta: true,
            opciones: OPCIONES_ROL_EMPRESA.map((o) => ({ valor: o.valor, texto: o.etiqueta })),
          },
        ]
      : []),
  ]
  return (
    <>
      {errorRol && (
        <div role="alert" className="aviso-error">
          <p>{errorRol}</p>
        </div>
      )}
      <Abm<ReclutadorDto>
        key={revision}
        titulo="Reclutadores"
        textoNuevo="Nuevo reclutador"
        listar={listar}
        permitirInactivos
        columnas={[
          { titulo: 'Nombre', valor: (r) => `${r.apellido}, ${r.nombre}` },
          { titulo: 'Correo', valor: (r) => r.email },
          ...(esAdmin ? [{ titulo: 'Empresa', valor: (r: ReclutadorDto) => r.empresaRazonSocial }] : []),
          {
            titulo: 'Rol',
            valor: (r: ReclutadorDto) =>
              puedeCambiarRoles && r.activo ? (
                <select
                  aria-label={`Rol de ${r.nombre} ${r.apellido}`}
                  className="campo-select campo-select-chico"
                  value={r.rolEnEmpresa || 'Reclutador'}
                  disabled={cambiandoRolId === r.id}
                  onChange={(e) => void actualizarRol(r, e.target.value)}
                >
                  {OPCIONES_ROL_EMPRESA.map((op) => (
                    <option key={op.valor} value={op.valor}>
                      {op.etiqueta}
                    </option>
                  ))}
                </select>
              ) : (
                <span className="rol-insignia">{etiquetaRolEmpresa(r.rolEnEmpresa)}</span>
              ),
          },
        ]}
        campos={campos}
        crear={(v) =>
          crearReclutador(token, {
            empresaId: esAdmin ? v.empresaId : undefined,
            nombre: v.nombre,
            apellido: v.apellido,
            email: v.email,
            password: v.password,
            ...(puedeCambiarRoles && v.rolEnEmpresa && v.rolEnEmpresa !== 'Reclutador'
              ? { rolEnEmpresa: v.rolEnEmpresa }
              : {}),
          })
        }
        editar={(r, v) => editarReclutador(token, r.id, { nombre: v.nombre, apellido: v.apellido })}
        aFormulario={(r) => ({ nombre: r.nombre, apellido: r.apellido })}
        activo={(r) => r.activo}
        cambiarEstado={(r, activo) => cambiarEstadoReclutador(token, r.id, activo)}
        describir={(r) => `${r.nombre} ${r.apellido}`}
      />
      <section className="panel-bloque panel-vinculacion" aria-label="Invitaciones a reclutadores">
        <div className="cabecera-seccion">
          <div>
            <h2 className="inicio-subtitulo">Invitaciones por enlace o código</h2>
            <p className="texto-secundario">
              Generá enlaces y códigos de acceso para que nuevos reclutadores o reclutadores
              independientes se incorporen a la empresa creando su propia contraseña.
            </p>
          </div>
          <Link to="/invitaciones" className="boton-primario boton-enlace">
            Invitar y ver historial
          </Link>
        </div>
      </section>
      {esAdmin && (
        <PanelVincularIndependientes
          token={token}
          empresas={empresas}
          alVincular={() => setRevision((n) => n + 1)}
        />
      )}
    </>
  )
}

function SeccionPuestos({ token, esAdmin }: { token: string; esAdmin: boolean }) {
  const listar = useCallback(
    (p: number, q: string, incluirInactivos?: boolean) => listarPuestos(token, p, q, undefined, incluirInactivos),
    [token],
  )
  const empresas = useOpcionesEmpresa(token, esAdmin)
  return (
    <Abm<PuestoDto>
      titulo="Puestos"
      textoNuevo="Nuevo puesto"
      listar={listar}
      permitirInactivos
      columnas={[
        { titulo: 'Título', valor: (p) => p.titulo },
        ...(esAdmin ? [{ titulo: 'Empresa', valor: (p: PuestoDto) => p.empresaRazonSocial }] : []),
        {
          titulo: 'Perfil requerido',
          valor: (p) => (p.dimensionesPerfil === 1 ? '1 dimensión' : `${p.dimensionesPerfil} dimensiones`),
        },
      ]}
      campos={[
        ...(esAdmin ? [campoEmpresa(empresas)] : []),
        { nombre: 'titulo', etiqueta: 'Título', validar: obligatorio('Ingresá el título.') },
        { nombre: 'descripcion', etiqueta: 'Descripción', tipo: 'textarea', validar: obligatorio('Ingresá la descripción.') },
      ]}
      describir={(p) => p.titulo}
      crear={(v) =>
        crearPuesto(token, { empresaId: esAdmin ? v.empresaId : undefined, titulo: v.titulo, descripcion: v.descripcion })
      }
      editar={(p, v) => editarPuesto(token, p.id, { titulo: v.titulo, descripcion: v.descripcion })}
      aFormulario={(p) => ({ titulo: p.titulo, descripcion: p.descripcion })}
      activo={(p) => p.activo}
      cambiarEstado={(p, activo) => cambiarEstadoPuesto(token, p.id, activo)}
      accionesExtra={(p) => (
        <Link className="boton-secundario boton-chico" to={`/gestion/puestos/${p.id}/perfil`} state={{ titulo: p.titulo }}>
          Perfil requerido
        </Link>
      )}
    />
  )
}

function SeccionCandidatos({ token, puedeEditar }: { token: string; puedeEditar: boolean }) {
  const listar = useCallback((p: number, q: string) => listarCandidatos(token, p, q), [token])
  const texto = (v: string | null) => v ?? ''
  return (
    <Abm<CandidatoDto>
      titulo="Candidatos"
      listar={listar}
      columnas={[
        {
          titulo: 'Nombre',
          valor: (c) =>
            c.anonimizado ? (
              'Datos suprimidos'
            ) : (
              <Link to={`/candidatos/${c.id}`} className="enlace-candidato">
                {[c.apellido, c.nombre].filter(Boolean).join(', ') || '—'}
              </Link>
            ),
        },
        { titulo: 'Correo', valor: (c) => c.email },
        { titulo: 'Documento', valor: (c) => [c.tipoDocumento, c.numeroDocumento].filter(Boolean).join(' ') || '—' },
        { titulo: 'Teléfono', valor: (c) => c.telefono ?? '—' },
      ]}
      campos={[
        { nombre: 'nombre', etiqueta: 'Nombre', validar: obligatorio('Ingresá el nombre.') },
        { nombre: 'apellido', etiqueta: 'Apellido', validar: obligatorio('Ingresá el apellido.') },
        {
          nombre: 'tipoDocumento',
          etiqueta: 'Tipo de documento',
          tipo: 'select',
          opciones: [
            { valor: '', texto: 'Sin especificar' },
            { valor: 'DNI', texto: 'DNI' },
            { valor: 'CUIL', texto: 'CUIL' },
          ],
        },
        { nombre: 'numeroDocumento', etiqueta: 'Número de documento', validar: documento },
        { nombre: 'telefono', etiqueta: 'Teléfono' },
      ]}
      editar={
        puedeEditar
          ? (c, v) =>
              editarCandidato(token, c.id, {
                nombre: v.nombre,
                apellido: v.apellido,
                tipoDocumento: v.tipoDocumento,
                numeroDocumento: v.numeroDocumento,
                telefono: v.telefono,
              })
          : undefined
      }
      aFormulario={(c) => ({
        nombre: texto(c.nombre),
        apellido: texto(c.apellido),
        tipoDocumento: texto(c.tipoDocumento),
        numeroDocumento: texto(c.numeroDocumento),
        telefono: texto(c.telefono),
      })}
    />
  )
}

/** GES-11: ABMC de empresas, reclutadores, candidatos y puestos (RF-02), según el rol. */
export function GestionPage() {
  const { seccion } = useParams()
  const { sesion } = useSesion()
  if (!sesion) return null

  const { rol } = sesion.usuario
  const permitidas = SECCIONES.filter((s) => s.permitido(sesion.usuario))
  const actual = permitidas.find((s) => s.id === seccion)
  if (!actual) return <Navigate to={permitidas.length ? `/gestion/${permitidas[0].id}` : '/inicio'} replace />

  const esAdmin = rol === 'Administrador'
  const puedeCambiarRoles = puedeAdministrarRolesEmpresa(sesion.usuario)
  const { token } = sesion

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="inicio-bienvenida">
          <h1>Gestión</h1>
          <p>Altas, consultas, modificaciones y bajas de la organización y de los puestos con su perfil requerido.</p>
        </div>

        <nav className="gestion-secciones" aria-label="Secciones de gestión">
          {permitidas.map((s) => (
            <Link
              key={s.id}
              to={`/gestion/${s.id}`}
              className={s.id === actual.id ? 'gestion-pestana activa' : 'gestion-pestana'}
              aria-current={s.id === actual.id ? 'page' : undefined}
            >
              {s.titulo}
            </Link>
          ))}
        </nav>

        {actual.id === 'empresas' && <SeccionEmpresas token={token} />}
        {actual.id === 'reclutadores' && (
          <SeccionReclutadores token={token} esAdmin={esAdmin} puedeCambiarRoles={puedeCambiarRoles} />
        )}
        {actual.id === 'puestos' && <SeccionPuestos token={token} esAdmin={esAdmin} />}
        {actual.id === 'candidatos' && <SeccionCandidatos token={token} puedeEditar={esAdmin} />}
      </main>
    </div>
  )
}
