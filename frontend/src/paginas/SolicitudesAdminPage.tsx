import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { ApiError } from '../api/auth'
import {
  listarSolicitudesDerechos,
  resolverSolicitudDerechos,
  TAMANO_PAGINA,
  type SolicitudDerechosDto,
} from '../api/gestion'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'medium', timeStyle: 'short' })

export function SolicitudesAdminPage() {
  const { sesion } = useSesion()
  const [solicitudes, setSolicitudes] = useState<SolicitudDerechosDto[]>([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [filtroEstado, setFiltroEstado] = useState('')
  const [filtroTipo, setFiltroTipo] = useState('')
  const [cargando, setCargando] = useState(true)
  const [errores, setErrores] = useState<string[]>([])
  const [mensajeExito, setMensajeExito] = useState<string | null>(null)
  const [observacionActiva, setObservacionActiva] = useState('')
  const [marcaTiempoActual, setMarcaTiempoActual] = useState(() => Date.now())

  const cargar = useCallback(async (token: string, pagina: number, estado = '', tipo = '') => {
    setCargando(true)
    try {
      const res = await listarSolicitudesDerechos(token, pagina, {
        estado: estado || undefined,
        tipo: tipo || undefined,
      })
      setSolicitudes(res.items)
      setTotal(res.total)
      setPage(res.page)
      setMarcaTiempoActual(Date.now())
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudieron cargar las solicitudes.'])
    } finally {
      setCargando(false)
    }
  }, [])

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    listarSolicitudesDerechos(sesion.token, 1)
      .then((res) => {
        if (!vigente) return
        setSolicitudes(res.items)
        setTotal(res.total)
        setPage(res.page)
        setMarcaTiempoActual(Date.now())
      })
      .catch((e) => {
        if (vigente) {
          setErrores(e instanceof ApiError ? e.mensajes : ['No se pudieron cargar las solicitudes.'])
        }
      })
      .finally(() => {
        if (vigente) setCargando(false)
      })
    return () => {
      vigente = false
    }
  }, [sesion])

  if (!sesion) return null

  const totalPaginas = Math.max(1, Math.ceil(total / TAMANO_PAGINA))

  async function manejarFiltrar(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion) return
    await cargar(sesion.token, 1, filtroEstado, filtroTipo)
  }

  async function manejarResolver(sol: SolicitudDerechosDto, estado: 'EnProceso' | 'Resuelta' | 'Rechazada') {
    if (!sesion) return
    setErrores([])
    setMensajeExito(null)
    if (estado === 'Resuelta' && sol.tipo === 'Supresion') {
      if (!window.confirm('Al resolver la supresión se anonimizarán de forma irreversible los datos del candidato. ¿Continuar?')) {
        return
      }
    }
    try {
      await resolverSolicitudDerechos(sesion.token, sol.id, {
        estado,
        observaciones: observacionActiva.trim() || undefined,
      })
      setObservacionActiva('')
      setMensajeExito(`Solicitud actualizada a "${estado}".`)
      await cargar(sesion.token, page, filtroEstado, filtroTipo)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo actualizar la solicitud.'])
    }
  }

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="inicio-bienvenida">
          <h1>Solicitudes sobre datos personales</h1>
          <p>
            Bandeja de atención de pedidos de acceso, rectificación y supresión por anonimización
            con seguimiento de vencimiento.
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

        <section className="panel-bloque" aria-label="Filtros y nota de resolución">
          <form onSubmit={manejarFiltrar} className="formulario-tres-columnas">
            <div className="campo">
              <label htmlFor="adm-sol-estado">Estado</label>
              <select
                id="adm-sol-estado"
                className="campo-select"
                value={filtroEstado}
                onChange={(e) => setFiltroEstado(e.target.value)}
              >
                <option value="">Todos</option>
                <option value="Pendiente">Pendiente</option>
                <option value="EnProceso">En proceso</option>
                <option value="Resuelta">Resuelta</option>
                <option value="Rechazada">Rechazada</option>
              </select>
            </div>
            <div className="campo">
              <label htmlFor="adm-sol-tipo">Tipo</label>
              <select
                id="adm-sol-tipo"
                className="campo-select"
                value={filtroTipo}
                onChange={(e) => setFiltroTipo(e.target.value)}
              >
                <option value="">Todos</option>
                <option value="Acceso">Acceso</option>
                <option value="Rectificacion">Rectificación</option>
                <option value="Supresion">Supresión</option>
              </select>
            </div>
            <div className="campo">
              <label htmlFor="adm-sol-obs">Nota de resolución (opcional)</label>
              <input
                id="adm-sol-obs"
                type="text"
                placeholder="Motivo o comentario al resolver/rechazar"
                value={observacionActiva}
                onChange={(e) => setObservacionActiva(e.target.value)}
              />
            </div>
            <div className="abm-acciones">
              <button type="submit" className="boton-primario boton-chico">
                Filtrar
              </button>
            </div>
          </form>
        </section>

        <section className="panel-bloque" aria-label="Listado de solicitudes">
          <h2 className="inicio-subtitulo">Solicitudes ({total})</h2>
          {cargando ? (
            <p className="texto-secundario">Cargando bandeja...</p>
          ) : solicitudes.length === 0 ? (
            <p className="texto-secundario">No hay solicitudes con esos filtros.</p>
          ) : (
            <div className="tabla-contenedor">
              <table className="tabla-puntajes">
                <thead>
                  <tr>
                    <th>Tipo</th>
                    <th>Estado</th>
                    <th>Fecha</th>
                    <th>Vencimiento</th>
                    <th>Observaciones</th>
                    <th>Acciones</th>
                  </tr>
                </thead>
                <tbody>
                  {solicitudes.map((s) => {
                    const vencida =
                      (s.estado === 'Pendiente' || s.estado === 'EnProceso') &&
                      new Date(s.fechaVencimientoLegal).getTime() < marcaTiempoActual
                    return (
                      <tr key={s.id}>
                        <td>{s.tipo}</td>
                        <td>
                          <span className="pastilla-acento pastilla-indigo">{s.estado}</span>{' '}
                          {vencida && <span className="pastilla-acento pastilla-coral">Vencida</span>}
                        </td>
                        <td>{formatoFecha.format(new Date(s.fechaSolicitud))}</td>
                        <td>{formatoFecha.format(new Date(s.fechaVencimientoLegal))}</td>
                        <td>{s.observaciones || '—'}</td>
                        <td>
                          {(s.estado === 'Pendiente' || s.estado === 'EnProceso') && (
                            <div className="abm-acciones">
                              {s.estado === 'Pendiente' && (
                                <button
                                  type="button"
                                  className="boton-secundario boton-chico"
                                  onClick={() => manejarResolver(s, 'EnProceso')}
                                >
                                  Tomar
                                </button>
                              )}
                              <button
                                type="button"
                                className="boton-primario boton-chico"
                                onClick={() => manejarResolver(s, 'Resuelta')}
                              >
                                Resolver
                              </button>
                              <button
                                type="button"
                                className="boton-enlace-peligro"
                                onClick={() => manejarResolver(s, 'Rechazada')}
                              >
                                Rechazar
                              </button>
                            </div>
                          )}
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          )}

          {totalPaginas > 1 && (
            <div className="abm-paginacion">
              <button
                type="button"
                className="boton-secundario boton-chico"
                disabled={page <= 1}
                onClick={() => cargar(sesion.token, page - 1, filtroEstado, filtroTipo)}
              >
                Anterior
              </button>
              <span className="texto-secundario">
                Página {page} de {totalPaginas}
              </span>
              <button
                type="button"
                className="boton-secundario boton-chico"
                disabled={page >= totalPaginas}
                onClick={() => cargar(sesion.token, page + 1, filtroEstado, filtroTipo)}
              >
                Siguiente
              </button>
            </div>
          )}
        </section>
      </main>
    </div>
  )
}
