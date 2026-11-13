import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { ApiError } from '../api/auth'
import { consultarAuditoria, TAMANO_PAGINA, type EntradaAuditoriaDto } from '../api/gestion'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

const formatoFechaHora = new Intl.DateTimeFormat('es-AR', {
  dateStyle: 'short',
  timeStyle: 'medium',
})

export function AuditoriaPage() {
  const { sesion } = useSesion()
  const [entradas, setEntradas] = useState<EntradaAuditoriaDto[]>([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [entidad, setEntidad] = useState('')
  const [cargando, setCargando] = useState(true)
  const [errores, setErrores] = useState<string[]>([])

  const cargar = useCallback(async (token: string, pagina: number, filtroEntidad = '') => {
    setCargando(true)
    setErrores([])
    try {
      const res = await consultarAuditoria(token, pagina, {
        entidad: filtroEntidad.trim() || undefined,
      })
      setEntradas(res.items)
      setTotal(res.total)
      setPage(res.page)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo consultar la bitácora de auditoría.'])
    } finally {
      setCargando(false)
    }
  }, [])

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    consultarAuditoria(sesion.token, 1)
      .then((res) => {
        if (!vigente) return
        setEntradas(res.items)
        setTotal(res.total)
        setPage(res.page)
      })
      .catch((e) => {
        if (vigente) {
          setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo consultar la bitácora de auditoría.'])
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

  async function manejarFiltro(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion) return
    await cargar(sesion.token, 1, entidad)
  }

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="inicio-bienvenida">
          <h1>Bitácora de auditoría</h1>
          <p>
            Registro de solo lectura de operaciones sobre entidades sensibles de la plataforma, sin
            exposición de datos identificatorios en el detalle técnico.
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

        <section className="panel-bloque" aria-label="Filtros de auditoría">
          <form onSubmit={manejarFiltro} className="formulario-tres-columnas">
            <div className="campo">
              <label htmlFor="aud-entidad">Entidad</label>
              <select
                id="aud-entidad"
                className="campo-select"
                value={entidad}
                onChange={(e) => setEntidad(e.target.value)}
              >
                <option value="">Todas las entidades</option>
                <option value="Empresa">Empresa</option>
                <option value="Reclutador">Reclutador</option>
                <option value="Puesto">Puesto</option>
                <option value="Candidato">Candidato</option>
                <option value="Postulacion">Postulacion</option>
                <option value="ConsentimientoInformado">ConsentimientoInformado</option>
                <option value="SolicitudDerechos">SolicitudDerechos</option>
                <option value="Reunion">Reunion</option>
              </select>
            </div>
            <div className="abm-acciones">
              <button type="submit" className="boton-primario boton-chico">
                Filtrar
              </button>
            </div>
          </form>
        </section>

        <section className="panel-bloque" aria-label="Registros de auditoría">
          <h2 className="inicio-subtitulo">Eventos registrados ({total})</h2>
          {cargando ? (
            <p className="texto-secundario">Consultando bitácora...</p>
          ) : entradas.length === 0 ? (
            <p className="texto-secundario">No hay eventos registrados con ese filtro.</p>
          ) : (
            <div className="tabla-contenedor">
              <table className="tabla-puntajes">
                <thead>
                  <tr>
                    <th>Fecha y hora (UTC)</th>
                    <th>Acción</th>
                    <th>Entidad</th>
                    <th>Id entidad</th>
                    <th>Detalle técnico</th>
                  </tr>
                </thead>
                <tbody>
                  {entradas.map((a) => (
                    <tr key={a.id}>
                      <td>{formatoFechaHora.format(new Date(a.fechaHora))}</td>
                      <td>
                        <span className="pastilla-acento pastilla-esmeralda">{a.accion}</span>
                      </td>
                      <td>{a.entidad}</td>
                      <td className="codigo-json">{a.entidadId.slice(0, 8)}...</td>
                      <td>{a.detalle}</td>
                    </tr>
                  ))}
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
                onClick={() => cargar(sesion.token, page - 1, entidad)}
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
                onClick={() => cargar(sesion.token, page + 1, entidad)}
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
