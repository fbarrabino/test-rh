import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { ApiError } from '../api/auth'
import { consultarSolicitudesIA, type SolicitudIADto, type ResumenSolicitudesIADto } from '../api/ia'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

const RESULTADOS = [
  'Exitosa',
  'Error',
  'Timeout',
  'ProveedorNoDisponible',
  'BloqueadaAnonimizacion',
  'RechazadaGuardarrail',
]

const formatoFechaHora = new Intl.DateTimeFormat('es-AR', {
  dateStyle: 'short',
  timeStyle: 'medium',
})

/** RF-10 / IA-05: consulta de metadatos de solicitudes al proveedor de IA (solo Administrador). */
export function SolicitudesIAPage() {
  const { sesion } = useSesion()
  const [items, setItems] = useState<SolicitudIADto[]>([])
  const [resumen, setResumen] = useState<ResumenSolicitudesIADto | null>(null)
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [desde, setDesde] = useState('')
  const [hasta, setHasta] = useState('')
  const [resultado, setResultado] = useState('')
  const [cargando, setCargando] = useState(true)
  const [errores, setErrores] = useState<string[]>([])

  const pageSize = 20

  const cargar = useCallback(
    async (
      token: string,
      pagina: number,
      filtro: { desde?: string; hasta?: string; resultado?: string },
    ) => {
      setCargando(true)
      setErrores([])
      try {
        const res = await consultarSolicitudesIA(token, {
          desde: filtro.desde ? new Date(`${filtro.desde}T00:00:00Z`).toISOString() : undefined,
          hasta: filtro.hasta ? new Date(`${filtro.hasta}T23:59:59Z`).toISOString() : undefined,
          resultado: filtro.resultado || undefined,
          page: pagina,
          pageSize,
        })
        setItems(res.items)
        setResumen(res.resumen)
        setTotal(res.total)
        setPage(res.page)
      } catch (e) {
        setErrores(
          e instanceof ApiError
            ? e.mensajes
            : ['No pudimos consultar las solicitudes al proveedor de IA.'],
        )
      } finally {
        setCargando(false)
      }
    },
    [],
  )

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    consultarSolicitudesIA(sesion.token, { page: 1, pageSize })
      .then((res) => {
        if (!vigente) return
        setItems(res.items)
        setResumen(res.resumen)
        setTotal(res.total)
        setPage(res.page)
      })
      .catch((e) => {
        if (!vigente) return
        setErrores(
          e instanceof ApiError
            ? e.mensajes
            : ['No pudimos consultar las solicitudes al proveedor de IA.'],
        )
      })
      .finally(() => {
        if (vigente) setCargando(false)
      })
    return () => {
      vigente = false
    }
  }, [sesion, pageSize])

  if (!sesion) return null

  const totalPaginas = Math.max(1, Math.ceil(total / pageSize))

  async function manejarFiltro(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion) return
    await cargar(sesion.token, 1, { desde, hasta, resultado })
  }

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="inicio-bienvenida">
          <h1>Solicitudes al proveedor de IA</h1>
          <p>
            Registro técnico de llamadas al adaptador de IA (fecha, resultado, versión del modelo y
            duración). Nunca almacena prompts, respuestas ni datos identificatorios.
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

        {resumen && (
          <section className="inicio-grilla" aria-label="Resumen de solicitudes IA">
            <article className="inicio-tarjeta acento-turquesa">
              <span className="pastilla-acento pastilla-turquesa">Volumen</span>
              <h3>{resumen.cantidad}</h3>
              <p>Solicitudes en el filtro aplicado</p>
            </article>
            <article className="inicio-tarjeta acento-indigo">
              <span className="pastilla-acento pastilla-indigo">Latencia media</span>
              <h3>{resumen.duracionPromedioMs} ms</h3>
              <p>Tiempo promedio de respuesta del proveedor</p>
            </article>
            <article className="inicio-tarjeta acento-ambar">
              <span className="pastilla-acento pastilla-ambar">Tasa de error</span>
              <h3>{(resumen.tasaError * 100).toFixed(2)} %</h3>
              <p>Proporción de intentos no exitosos</p>
            </article>
          </section>
        )}

        <section className="panel-bloque" aria-label="Filtros de solicitudes IA">
          <form onSubmit={manejarFiltro} className="formulario-tres-columnas">
            <div className="campo">
              <label htmlFor="ia-desde">Desde (UTC)</label>
              <input
                id="ia-desde"
                type="date"
                className="campo-input"
                value={desde}
                onChange={(e) => setDesde(e.target.value)}
              />
            </div>
            <div className="campo">
              <label htmlFor="ia-hasta">Hasta (UTC)</label>
              <input
                id="ia-hasta"
                type="date"
                className="campo-input"
                value={hasta}
                onChange={(e) => setHasta(e.target.value)}
              />
            </div>
            <div className="campo">
              <label htmlFor="ia-resultado">Resultado</label>
              <select
                id="ia-resultado"
                className="campo-select"
                value={resultado}
                onChange={(e) => setResultado(e.target.value)}
              >
                <option value="">Todos los resultados</option>
                {RESULTADOS.map((r) => (
                  <option key={r} value={r}>
                    {r}
                  </option>
                ))}
              </select>
            </div>
            <div className="abm-acciones">
              <button type="submit" className="boton-primario boton-chico">
                Filtrar
              </button>
            </div>
          </form>
        </section>

        <section className="panel-bloque" aria-label="Listado de solicitudes IA">
          <h2 className="inicio-subtitulo">Intentos registrados ({total})</h2>
          {cargando ? (
            <p className="texto-secundario">Consultando solicitudes...</p>
          ) : items.length === 0 ? (
            <p className="texto-secundario">No hay solicitudes registradas con ese filtro.</p>
          ) : (
            <div className="tabla-contenedor">
              <table className="tabla-puntajes">
                <thead>
                  <tr>
                    <th>Fecha y hora</th>
                    <th>Tipo</th>
                    <th>Resultado</th>
                    <th>Modelo</th>
                    <th>Duración</th>
                    <th>Evaluación</th>
                  </tr>
                </thead>
                <tbody>
                  {items.map((s) => (
                    <tr key={s.id}>
                      <td>{formatoFechaHora.format(new Date(s.fechaHora))}</td>
                      <td>{s.tipo}</td>
                      <td>
                        <span
                          className={
                            s.resultado === 'Exitosa'
                              ? 'pastilla-acento pastilla-esmeralda'
                              : 'pastilla-acento pastilla-ambar'
                          }
                        >
                          {s.resultado}
                        </span>
                      </td>
                      <td>{s.modeloVersion}</td>
                      <td>{s.duracionMs} ms</td>
                      <td className="codigo-json">{s.evaluacionId.slice(0, 8)}...</td>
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
                onClick={() => cargar(sesion.token, page - 1, { desde, hasta, resultado })}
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
                onClick={() => cargar(sesion.token, page + 1, { desde, hasta, resultado })}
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
