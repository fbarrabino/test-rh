import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router'
import { ApiError } from '../api/auth'
import {
  cancelarReunion,
  crearReunion,
  listarPostulaciones,
  listarReuniones,
  reprogramarReunion,
  type PostulacionDto,
  type ReunionDto,
} from '../api/gestion'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

const formatoFechaHora = new Intl.DateTimeFormat('es-AR', {
  dateStyle: 'medium',
  timeStyle: 'short',
})

function aInputDateTimeLocal(iso: string): string {
  const d = new Date(iso)
  if (Number.isNaN(d.getTime())) return ''
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
}

export function ReunionesPage() {
  const { sesion } = useSesion()
  const [searchParams] = useSearchParams()
  const postulacionQuery = searchParams.get('postulacionId') ?? ''

  const [reuniones, setReuniones] = useState<ReunionDto[]>([])
  const [postulaciones, setPostulaciones] = useState<PostulacionDto[]>([])
  const [cargando, setCargando] = useState(true)
  const [errores, setErrores] = useState<string[]>([])
  const [mensajeExito, setMensajeExito] = useState<string | null>(null)

  const [postulacionId, setPostulacionId] = useState(postulacionQuery)
  const [fechaHora, setFechaHora] = useState('')
  const [modalidad, setModalidad] = useState('Virtual')
  const [guardando, setGuardando] = useState(false)

  // Reprogramación
  const [editandoId, setEditandoId] = useState<string | null>(null)
  const [editFechaHora, setEditFechaHora] = useState('')
  const [editModalidad, setEditModalidad] = useState('Virtual')

  const esGestion = sesion?.usuario.rol !== 'Candidato'

  const recargar = useCallback(
    async (token: string) => {
      const lista = await listarReuniones(token, postulacionQuery || undefined)
      setReuniones(lista)
    },
    [postulacionQuery],
  )

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    const pedidos: [Promise<ReunionDto[]>, Promise<{ items: PostulacionDto[] }>] = [
      listarReuniones(sesion.token, postulacionQuery || undefined),
      esGestion ? listarPostulaciones(sesion.token, 1) : Promise.resolve({ items: [] }),
    ]

    Promise.all(pedidos)
      .then(([listaReuniones, postsPag]) => {
        if (!vigente) return
        setReuniones(listaReuniones)
        const listaPosts = postsPag.items ?? []
        setPostulaciones(listaPosts)
        if (listaPosts.length > 0) {
          setPostulacionId((prev) => prev || listaPosts[0].id)
        }
      })
      .catch((e) => {
        if (vigente) setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo cargar la agenda de reuniones.'])
      })
      .finally(() => {
        if (vigente) setCargando(false)
      })
    return () => {
      vigente = false
    }
  }, [sesion, esGestion, postulacionQuery])

  if (!sesion) return null

  async function manejarCrear(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion) return
    setErrores([])
    setMensajeExito(null)

    if (!postulacionId || !fechaHora) {
      setErrores(['Seleccioná una postulación y una fecha y hora futuras.'])
      return
    }

    setGuardando(true)
    try {
      await crearReunion(sesion.token, {
        postulacionId,
        fechaHora: new Date(fechaHora).toISOString(),
        modalidad,
      })
      setFechaHora('')
      setMensajeExito('Reunión agendada. Se notificó a los participantes.')
      await recargar(sesion.token)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo agendar la reunión.'])
    } finally {
      setGuardando(false)
    }
  }

  async function manejarReprogramar(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion || !editandoId || !editFechaHora) return
    setErrores([])
    setMensajeExito(null)
    setGuardando(true)
    try {
      await reprogramarReunion(sesion.token, editandoId, {
        fechaHora: new Date(editFechaHora).toISOString(),
        modalidad: editModalidad,
      })
      setEditandoId(null)
      setMensajeExito('Reunión reprogramada y notificación enviada.')
      await recargar(sesion.token)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo reprogramar la reunión.'])
    } finally {
      setGuardando(false)
    }
  }

  async function manejarCancelar(id: string) {
    if (!sesion) return
    if (!window.confirm('¿Confirmás cancelar esta reunión? Se notificará a las partes.')) return
    setErrores([])
    setMensajeExito(null)
    try {
      await cancelarReunion(sesion.token, id)
      setMensajeExito('Reunión cancelada.')
      await recargar(sesion.token)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo cancelar la reunión.'])
    }
  }

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="inicio-bienvenida">
          <h1>Agenda de reuniones</h1>
          <p>
            {esGestion
              ? 'Programá, reprogramá o cancelá entrevistas vinculadas a cada postulación con aviso automático a las partes.'
              : 'Consultá las fechas, horarios y modalidad de tus entrevistas programadas.'}
          </p>
        </div>

        {errores.length > 0 && (
          <div role="alert" className="aviso-error">
            <ul>
              {errores.map((m) => (
                <li key={m}>{m}</li>
              ))}
            </ul>
          </div>
        )}

        {mensajeExito && (
          <div role="status" className="aviso-exito">
            {mensajeExito}
          </div>
        )}

        {esGestion && (
          <section className="panel-bloque" aria-label="Agendar nueva reunión">
            <h2 className="inicio-subtitulo">Agendar entrevista</h2>
            {!cargando && postulaciones.length === 0 && (
              <aside className="aviso-versionado" role="note">
                Todavía no hay postulaciones en tu empresa para agendar entrevistas. Primero{' '}
                <Link to="/postulaciones">registrá una postulación</Link> (con un candidato nuevo
                o existente) y después volvé acá para coordinar la reunión.
              </aside>
            )}
            <form onSubmit={manejarCrear} className="formulario-tres-columnas">
              <div className="campo">
                <label htmlFor="reu-postulacion">Postulación</label>
                <select
                  id="reu-postulacion"
                  className="campo-select"
                  value={postulacionId}
                  onChange={(e) => setPostulacionId(e.target.value)}
                >
                  <option value="">Seleccionar postulación</option>
                  {postulaciones.map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.candidatoApellido}, {p.candidatoNombre} — {p.puestoTitulo}
                    </option>
                  ))}
                </select>
              </div>
              <div className="campo">
                <label htmlFor="reu-fecha">Fecha y hora</label>
                <input
                  id="reu-fecha"
                  type="datetime-local"
                  value={fechaHora}
                  onChange={(e) => setFechaHora(e.target.value)}
                  required
                />
              </div>
              <div className="campo">
                <label htmlFor="reu-modalidad">Modalidad</label>
                <select
                  id="reu-modalidad"
                  className="campo-select"
                  value={modalidad}
                  onChange={(e) => setModalidad(e.target.value)}
                >
                  <option value="Virtual">Virtual</option>
                  <option value="Presencial">Presencial</option>
                </select>
              </div>
              <div className="abm-acciones">
                <button type="submit" className="boton-primario boton-chico" disabled={guardando}>
                  {guardando ? 'Agendando...' : 'Agendar reunión'}
                </button>
              </div>
            </form>
          </section>
        )}

        {editandoId && (
          <section className="panel-bloque" aria-label="Reprogramar reunión">
            <h2 className="inicio-subtitulo">Reprogramar reunión</h2>
            <form onSubmit={manejarReprogramar} className="formulario-tres-columnas">
              <div className="campo">
                <label htmlFor="edit-reu-fecha">Nueva fecha y hora</label>
                <input
                  id="edit-reu-fecha"
                  type="datetime-local"
                  value={editFechaHora}
                  onChange={(e) => setEditFechaHora(e.target.value)}
                  required
                />
              </div>
              <div className="campo">
                <label htmlFor="edit-reu-mod">Modalidad</label>
                <select
                  id="edit-reu-mod"
                  className="campo-select"
                  value={editModalidad}
                  onChange={(e) => setEditModalidad(e.target.value)}
                >
                  <option value="Virtual">Virtual</option>
                  <option value="Presencial">Presencial</option>
                </select>
              </div>
              <div className="abm-acciones">
                <button type="submit" className="boton-primario boton-chico" disabled={guardando}>
                  Guardar cambios
                </button>
                <button
                  type="button"
                  className="boton-secundario boton-chico"
                  onClick={() => setEditandoId(null)}
                >
                  Cancelar edición
                </button>
              </div>
            </form>
          </section>
        )}

        <section className="panel-bloque" aria-label="Listado de reuniones">
          <h2 className="inicio-subtitulo">Entrevistas registradas ({reuniones.length})</h2>
          {cargando ? (
            <p className="texto-secundario">Cargando agenda...</p>
          ) : reuniones.length === 0 ? (
            <p className="texto-secundario">No hay reuniones programadas.</p>
          ) : (
            <div className="tabla-contenedor">
              <table className="tabla-puntajes">
                <thead>
                  <tr>
                    <th>Candidato</th>
                    <th>Puesto</th>
                    <th>Fecha y hora</th>
                    <th>Modalidad</th>
                    <th>Estado</th>
                    {esGestion && <th>Acciones</th>}
                  </tr>
                </thead>
                <tbody>
                  {reuniones.map((r) => (
                    <tr key={r.id}>
                      <td>{r.candidatoNombreCompleto}</td>
                      <td>{r.puestoTitulo}</td>
                      <td>{formatoFechaHora.format(new Date(r.fechaHora))}</td>
                      <td>{r.modalidad}</td>
                      <td>
                        <span
                          className={
                            r.estado === 'Cancelada'
                              ? 'pastilla-acento pastilla-coral'
                              : 'pastilla-acento pastilla-esmeralda'
                          }
                        >
                          {r.estado}
                        </span>
                      </td>
                      {esGestion && (
                        <td>
                          {r.estado !== 'Cancelada' && (
                            <div className="abm-acciones">
                              <button
                                type="button"
                                className="boton-secundario boton-chico"
                                onClick={() => {
                                  setEditandoId(r.id)
                                  setEditFechaHora(aInputDateTimeLocal(r.fechaHora))
                                  setEditModalidad(r.modalidad)
                                }}
                              >
                                Reprogramar
                              </button>
                              <button
                                type="button"
                                className="boton-enlace-peligro"
                                onClick={() => manejarCancelar(r.id)}
                              >
                                Cancelar
                              </button>
                            </div>
                          )}
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      </main>
    </div>
  )
}
