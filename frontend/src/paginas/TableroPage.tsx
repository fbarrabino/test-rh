import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { ApiError } from '../api/auth'
import {
  consultarTablero,
  listarPuestos,
  TAMANO_PAGINA,
  type FilaTableroDto,
  type PuestoDto,
} from '../api/gestion'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

const ETAPAS = [
  { valor: '', etiqueta: 'Todas las etapas' },
  { valor: 'Registrada', etiqueta: 'Registrada' },
  { valor: 'EnEvaluacion', etiqueta: 'En evaluación' },
  { valor: 'Evaluada', etiqueta: 'Evaluada' },
  { valor: 'EnEntrevista', etiqueta: 'En entrevista' },
  { valor: 'Cerrada', etiqueta: 'Cerrada' },
]

function claseEtapa(etapa: string): string {
  if (etapa === 'Registrada') return 'pastilla-acento pastilla-cielo'
  if (etapa === 'EnEvaluacion') return 'pastilla-acento pastilla-ambar'
  if (etapa === 'Evaluada') return 'pastilla-acento pastilla-turquesa'
  if (etapa === 'EnEntrevista') return 'pastilla-acento pastilla-indigo'
  if (etapa === 'Cerrada') return 'pastilla-acento pastilla-esmeralda'
  return 'pastilla-acento'
}

function textoEtapa(etapa: string): string {
  return ETAPAS.find((e) => e.valor === etapa)?.etiqueta ?? etapa
}

const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'medium' })

export function TableroPage() {
  const { sesion } = useSesion()
  const [puestos, setPuestos] = useState<PuestoDto[]>([])
  const [filas, setFilas] = useState<FilaTableroDto[]>([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [puestoId, setPuestoId] = useState('')
  const [candidato, setCandidato] = useState('')
  const [etapa, setEtapa] = useState('')
  const [cargando, setCargando] = useState(true)
  const [errores, setErrores] = useState<string[]>([])

  const cargarTablero = useCallback(
    async (token: string, pagina: number, filtros: { puestoId?: string; candidato?: string; etapa?: string }) => {
      setCargando(true)
      setErrores([])
      try {
        const res = await consultarTablero(token, pagina, {
          puestoId: filtros.puestoId || undefined,
          candidato: filtros.candidato?.trim() || undefined,
          etapa: filtros.etapa || undefined,
        })
        setFilas(res.items)
        setTotal(res.total)
        setPage(res.page)
      } catch (e) {
        setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo consultar el tablero de procesos.'])
      } finally {
        setCargando(false)
      }
    },
    [],
  )

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    Promise.all([listarPuestos(sesion.token, 1, '', 100), consultarTablero(sesion.token, 1)])
      .then(([puestosPag, tableroPag]) => {
        if (!vigente) return
        setPuestos(puestosPag.items)
        setFilas(tableroPag.items)
        setTotal(tableroPag.total)
        setPage(tableroPag.page)
      })
      .catch((e) => {
        if (vigente) setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo cargar el tablero.'])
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

  async function aplicarFiltros(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion) return
    await cargarTablero(sesion.token, 1, { puestoId, candidato, etapa })
  }

  async function limpiarFiltros() {
    if (!sesion) return
    setPuestoId('')
    setCandidato('')
    setEtapa('')
    await cargarTablero(sesion.token, 1, {})
  }

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="cabecera-seccion">
          <div className="inicio-bienvenida">
            <h1>Tablero de procesos</h1>
            <p>
              Seguimiento consolidado de postulaciones, etapas y avance de las evaluaciones asignadas.
            </p>
          </div>
          <div className="acciones-cabecera">
            <Link to="/postulaciones" className="boton-enlace">
              Gestionar postulaciones
            </Link>
            <Link to="/reuniones" className="boton-enlace-secundario boton-chico">
              Agenda de reuniones
            </Link>
          </div>
        </div>

        <aside className="inicio-principio">
          <strong>Principio rector:</strong> el tablero resume avances objetivos para acompañar tu
          criterio profesional; no emite recomendaciones automáticas de contratación o descarte.
        </aside>

        {errores.length > 0 && (
          <div role="alert" className="aviso-error">
            <ul>
              {errores.map((m) => (
                <li key={m}>{m}</li>
              ))}
            </ul>
          </div>
        )}

        <section className="panel-bloque" aria-label="Filtros del tablero">
          <form onSubmit={aplicarFiltros} className="formulario-tres-columnas">
            <div className="campo">
              <label htmlFor="tablero-puesto">Puesto</label>
              <select
                id="tablero-puesto"
                className="campo-select"
                value={puestoId}
                onChange={(e) => setPuestoId(e.target.value)}
              >
                <option value="">Todos los puestos</option>
                {puestos.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.titulo}
                  </option>
                ))}
              </select>
            </div>

            <div className="campo">
              <label htmlFor="tablero-candidato">Candidato (nombre o correo)</label>
              <input
                id="tablero-candidato"
                type="text"
                placeholder="Buscar por nombre, apellido o correo"
                value={candidato}
                onChange={(e) => setCandidato(e.target.value)}
              />
            </div>

            <div className="campo">
              <label htmlFor="tablero-etapa">Etapa</label>
              <select
                id="tablero-etapa"
                className="campo-select"
                value={etapa}
                onChange={(e) => setEtapa(e.target.value)}
              >
                {ETAPAS.map((opt) => (
                  <option key={opt.valor} value={opt.valor}>
                    {opt.etiqueta}
                  </option>
                ))}
              </select>
            </div>

            <div className="abm-acciones">
              <button type="submit" className="boton-primario boton-chico">
                Filtrar
              </button>
              <button type="button" className="boton-secundario boton-chico" onClick={limpiarFiltros}>
                Limpiar
              </button>
            </div>
          </form>
        </section>

        <section className="panel-bloque" aria-label="Resultados del tablero">
          <div className="abm-cabecera">
            <h2 className="inicio-subtitulo">Postulaciones ({total})</h2>
          </div>

          {cargando ? (
            <p className="texto-secundario">Consultando tablero...</p>
          ) : filas.length === 0 ? (
            <p className="texto-secundario">No hay procesos que coincidan con los filtros seleccionados.</p>
          ) : (
            <div className="tabla-contenedor">
              <table className="tabla-puntajes">
                <thead>
                  <tr>
                    <th>Candidato</th>
                    <th>Puesto</th>
                    <th>Etapa</th>
                    <th>Evaluaciones</th>
                    <th>Alta</th>
                    <th>Acciones</th>
                  </tr>
                </thead>
                <tbody>
                  {filas.map((f) => (
                    <tr key={f.postulacionId}>
                      <td>
                        {sesion.usuario.rol !== 'Empresa' ? (
                          <Link to={`/candidatos/${f.candidatoId}`} className="enlace-candidato">
                            <strong>
                              {[f.candidatoApellido, f.candidatoNombre].filter(Boolean).join(', ') || 'Sin nombre'}
                            </strong>
                          </Link>
                        ) : (
                          <strong>
                            {[f.candidatoApellido, f.candidatoNombre].filter(Boolean).join(', ') || 'Sin nombre'}
                          </strong>
                        )}
                        <div className="texto-secundario">{f.candidatoEmail}</div>
                      </td>
                      <td>{f.puestoTitulo}</td>
                      <td>
                        <span className={claseEtapa(f.etapa)}>{textoEtapa(f.etapa)}</span>
                      </td>
                      <td>
                        <span className="texto-secundario">
                          Total: <strong>{f.evaluacionesTotal}</strong> · Asignadas: {f.evaluacionesAsignadas} · En
                          curso: {f.evaluacionesEnCurso} · Corregidas: {f.evaluacionesCorregidas}
                        </span>
                      </td>
                      <td>{formatoFecha.format(new Date(f.fechaPostulacion))}</td>
                      <td>
                        <div className="abm-acciones">
                          <Link
                            to="/evaluaciones"
                            className="boton-secundario boton-chico"
                          >
                            Evaluaciones
                          </Link>
                          <Link
                            to={`/reuniones?postulacionId=${f.postulacionId}`}
                            className="boton-secundario boton-chico"
                          >
                            Reuniones
                          </Link>
                        </div>
                      </td>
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
                disabled={page <= 1 || cargando}
                onClick={() => cargarTablero(sesion.token, page - 1, { puestoId, candidato, etapa })}
              >
                Anterior
              </button>
              <span className="texto-secundario">
                Página {page} de {totalPaginas}
              </span>
              <button
                type="button"
                className="boton-secundario boton-chico"
                disabled={page >= totalPaginas || cargando}
                onClick={() => cargarTablero(sesion.token, page + 1, { puestoId, candidato, etapa })}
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
