import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { ApiError, ERROR_INESPERADO } from '../api/auth'
import {
  crearInvitacionReclutador,
  listarEmpresas,
  listarInvitacionesReclutador,
  revocarInvitacionReclutador,
  type EmpresaDto,
  type InvitacionReclutadorDto,
} from '../api/gestion'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { AvisoError, Campo } from '../componentes/Campo'
import { etiquetaRolEmpresa, OPCIONES_ROL_EMPRESA, puedeAdministrarRolesEmpresa } from '../sesion/roles'
import { useSesion } from '../sesion/Sesion'
import { errorEmail } from './validacion'

const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'medium' })

function construirEnlaceInvitacion(codigo: string) {
  if (typeof window === 'undefined') return `/registro?invitacion=${encodeURIComponent(codigo)}`
  return `${window.location.origin}/registro?invitacion=${encodeURIComponent(codigo)}`
}

async function copiarAlPortapapeles(texto: string) {
  if (typeof navigator !== 'undefined' && navigator.clipboard?.writeText) {
    await navigator.clipboard.writeText(texto)
    return true
  }
  return false
}

/** GES-12: Invitación de reclutadores por enlace o código desde Dirección de empresa o Administración. */
export function InvitacionesPage() {
  const { sesion } = useSesion()
  const [invitaciones, setInvitaciones] = useState<InvitacionReclutadorDto[]>([])
  const [empresas, setEmpresas] = useState<EmpresaDto[]>([])
  const [cargando, setCargando] = useState(true)
  const [errores, setErrores] = useState<string[]>([])
  const [mensaje, setMensaje] = useState<string | null>(null)

  const [empresaId, setEmpresaId] = useState('')
  const [email, setEmail] = useState('')
  const [nombre, setNombre] = useState('')
  const [apellido, setApellido] = useState('')
  const [rolEnEmpresa, setRolEnEmpresa] = useState('Reclutador')
  const [errorEmailCampo, setErrorEmailCampo] = useState<string | undefined>()
  const [enviando, setEnviando] = useState(false)
  const [revocandoId, setRevocandoId] = useState<string | null>(null)
  const [reciente, setReciente] = useState<InvitacionReclutadorDto | null>(null)

  const token = sesion?.token ?? ''
  const esAdmin = sesion?.usuario.rol === 'Administrador'
  const puedeElegirRol = sesion ? puedeAdministrarRolesEmpresa(sesion.usuario) : false

  useEffect(() => {
    if (!token) return
    let vigente = true
    Promise.all([
      listarInvitacionesReclutador(token),
      esAdmin ? listarEmpresas(token, 1, '', 100) : Promise.resolve(null),
    ])
      .then(([lista, resEmp]) => {
        if (!vigente) return
        setInvitaciones(lista)
        if (resEmp) {
          const activas = resEmp.items.filter((e) => e.activa)
          setEmpresas(activas)
          setEmpresaId((prev) => prev || activas[0]?.id || '')
        }
      })
      .catch((e) => {
        if (vigente) setErrores(e instanceof ApiError ? e.mensajes : [ERROR_INESPERADO])
      })
      .finally(() => {
        if (vigente) setCargando(false)
      })
    return () => {
      vigente = false
    }
  }, [token, esAdmin])

  if (!sesion) return null

  async function emitirInvitacion(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    setErrores([])
    setMensaje(null)
    const errCorreo = email.trim() ? errorEmail(email) : 'Ingresá el correo de la persona a invitar.'
    setErrorEmailCampo(errCorreo)
    if (errCorreo) return
    if (esAdmin && !empresaId) {
      setErrores(['Elegí una empresa activa para emitir la invitación.'])
      return
    }

    setEnviando(true)
    try {
      const creada = await crearInvitacionReclutador(token, {
        ...(esAdmin ? { empresaId } : {}),
        email: email.trim(),
        ...(nombre.trim() ? { nombre: nombre.trim() } : {}),
        ...(apellido.trim() ? { apellido: apellido.trim() } : {}),
        ...(puedeElegirRol && rolEnEmpresa !== 'Reclutador' ? { rolEnEmpresa } : {}),
      })
      setReciente(creada)
      setInvitaciones((prev) => [creada, ...prev])
      setEmail('')
      setNombre('')
      setApellido('')
      setRolEnEmpresa('Reclutador')
      setMensaje(`Invitación ${creada.codigo} generada para ${creada.email}.`)
    } catch (err) {
      setErrores(err instanceof ApiError ? err.mensajes : [ERROR_INESPERADO])
    } finally {
      setEnviando(false)
    }
  }

  async function revocar(inv: InvitacionReclutadorDto) {
    setErrores([])
    setMensaje(null)
    setRevocandoId(inv.id)
    try {
      const actualizada = await revocarInvitacionReclutador(token, inv.id)
      setInvitaciones((prev) => prev.map((x) => (x.id === inv.id ? actualizada : x)))
      setMensaje(`Se revocó la invitación para ${inv.email}.`)
    } catch (err) {
      setErrores(err instanceof ApiError ? err.mensajes : [ERROR_INESPERADO])
    } finally {
      setRevocandoId(null)
    }
  }

  async function copiar(texto: string, etiqueta: string) {
    const ok = await copiarAlPortapapeles(texto)
    setMensaje(ok ? `${etiqueta} copiado al portapapeles.` : `${etiqueta}: ${texto}`)
  }

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="cabecera-seccion">
          <div className="inicio-bienvenida">
            <h1>Invitaciones de reclutadores</h1>
            <p>
              Generá códigos o enlaces de acceso para sumar reclutadores a{' '}
              {esAdmin ? 'una empresa activa' : sesion.usuario.nombre || 'tu empresa'}. Pueden unirse
              al crear su cuenta o desde su panel si ya trabajan de forma independiente.
            </p>
          </div>
          <Link to="/gestion/reclutadores" className="boton-secundario boton-enlace">
            Ver equipo activo
          </Link>
        </div>

        <AvisoError mensajes={errores} />

        {mensaje && (
          <div role="status" className="aviso-exito">
            {mensaje}
          </div>
        )}

        <section className="panel-bloque" aria-label="Emitir invitación de reclutador">
          <h2 className="inicio-subtitulo">Invitar nuevo reclutador</h2>
          <form className="formulario" onSubmit={emitirInvitacion} noValidate>
            <div className="formulario-tres-columnas">
              {esAdmin && (
                <div className="campo">
                  <label htmlFor="inv-empresa">Empresa</label>
                  <div className="campo-control">
                    <select
                      id="inv-empresa"
                      className="campo-select"
                      value={empresaId}
                      onChange={(e) => setEmpresaId(e.target.value)}
                    >
                      <option value="">Elegí una empresa activa</option>
                      {empresas.map((emp) => (
                        <option key={emp.id} value={emp.id}>
                          {emp.razonSocial}
                        </option>
                      ))}
                    </select>
                  </div>
                </div>
              )}
              <Campo
                etiqueta="Correo de la persona invitada"
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                error={errorEmailCampo}
                placeholder="reclutador@gmail.com"
              />
              <Campo
                etiqueta="Nombre sugerido (opcional)"
                value={nombre}
                onChange={(e) => setNombre(e.target.value)}
              />
              <Campo
                etiqueta="Apellido sugerido (opcional)"
                value={apellido}
                onChange={(e) => setApellido(e.target.value)}
              />
              {puedeElegirRol && (
                <div className="campo">
                  <label htmlFor="inv-rol">Rol en la empresa</label>
                  <div className="campo-control">
                    <select
                      id="inv-rol"
                      className="campo-select"
                      value={rolEnEmpresa}
                      onChange={(e) => setRolEnEmpresa(e.target.value)}
                    >
                      {OPCIONES_ROL_EMPRESA.map((op) => (
                        <option key={op.valor} value={op.valor}>
                          {op.etiqueta}
                        </option>
                      ))}
                    </select>
                  </div>
                </div>
              )}
            </div>
            <div>
              <button type="submit" className="boton-primario" disabled={enviando}>
                {enviando ? 'Generando invitación...' : 'Generar invitación'}
              </button>
            </div>
          </form>

          {reciente && (
            <div className="aviso-exito invitacion-destacada" role="region" aria-label="Última invitación generada">
              <div>
                <strong>Código:</strong> <code>{reciente.codigo}</code> ·{' '}
                <strong>Enlace de registro:</strong>{' '}
                <code>{construirEnlaceInvitacion(reciente.codigo)}</code>
              </div>
              <div className="acciones-fila">
                <button
                  type="button"
                  className="boton-secundario boton-chico"
                  onClick={() => void copiar(reciente.codigo, 'Código')}
                >
                  Copiar código
                </button>
                <button
                  type="button"
                  className="boton-secundario boton-chico"
                  onClick={() => void copiar(construirEnlaceInvitacion(reciente.codigo), 'Enlace de registro')}
                >
                  Copiar enlace
                </button>
              </div>
            </div>
          )}
        </section>

        <section className="panel-bloque" aria-label="Invitaciones emitidas">
          <h2 className="inicio-subtitulo">Historial de invitaciones ({invitaciones.length})</h2>
          {cargando ? (
            <p aria-live="polite">Cargando invitaciones...</p>
          ) : invitaciones.length === 0 ? (
            <div className="estado-vacio">
              <p className="texto-secundario">Todavía no emitiste invitaciones de reclutadores.</p>
            </div>
          ) : (
            <div className="tabla-contenedor">
              <table className="tabla-puntajes tabla-abm" aria-label="Invitaciones de reclutadores">
                <thead>
                  <tr>
                    {esAdmin && <th>Empresa</th>}
                    <th>Correo</th>
                    <th>Persona sugerida</th>
                    <th>Rol</th>
                    <th>Código</th>
                    <th>Estado</th>
                    <th>Vencimiento</th>
                    <th>Acciones</th>
                  </tr>
                </thead>
                <tbody>
                  {invitaciones.map((inv) => {
                    const nombreCompleto = [inv.apellidoSugerido, inv.nombreSugerido]
                      .filter(Boolean)
                      .join(', ')
                    return (
                      <tr key={inv.id}>
                        {esAdmin && <td data-etiqueta="Empresa">{inv.empresaRazonSocial}</td>}
                        <td data-etiqueta="Correo">{inv.email}</td>
                        <td data-etiqueta="Persona sugerida">{nombreCompleto || '—'}</td>
                        <td data-etiqueta="Rol">{etiquetaRolEmpresa(inv.rolEnEmpresa)}</td>
                        <td data-etiqueta="Código">
                          <code>{inv.codigo}</code>
                        </td>
                        <td data-etiqueta="Estado">
                          <span
                            className={`abm-estado ${
                              inv.estado === 'Aceptada'
                                ? 'activo'
                                : inv.estado === 'Pendiente'
                                  ? 'pendiente'
                                  : 'inactivo'
                            }`}
                          >
                            {inv.estado}
                          </span>
                        </td>
                        <td data-etiqueta="Vencimiento">
                          {formatoFecha.format(new Date(inv.fechaExpiracionUtc))}
                        </td>
                        <td className="abm-acciones" data-etiqueta="Acciones">
                          {inv.estado === 'Pendiente' ? (
                            <>
                              <button
                                type="button"
                                className="boton-secundario boton-chico"
                                onClick={() =>
                                  void copiar(construirEnlaceInvitacion(inv.codigo), 'Enlace de invitación')
                                }
                              >
                                Copiar enlace
                              </button>
                              <button
                                type="button"
                                className="boton-peligro boton-chico"
                                disabled={revocandoId === inv.id}
                                onClick={() => void revocar(inv)}
                              >
                                {revocandoId === inv.id ? 'Revocando...' : 'Revocar'}
                              </button>
                            </>
                          ) : (
                            <span className="texto-secundario">—</span>
                          )}
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          )}
        </section>
      </main>
    </div>
  )
}
