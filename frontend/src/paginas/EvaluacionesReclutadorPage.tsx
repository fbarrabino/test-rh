import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { ApiError } from '../api/auth'
import {
  asignarEvaluacion,
  listarBaterias,
  listarCandidatosAsignables,
  listarEvaluacionesReclutador,
  listarInstrumentos,
  type BateriaDto,
  type CandidatoAsignableDto,
  type EvaluacionResumenReclutadorDto,
  type InstrumentoResumenDto,
} from '../api/psicometria'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

export function EvaluacionesReclutadorPage() {
  const { sesion } = useSesion()
  const [candidatos, setCandidatos] = useState<CandidatoAsignableDto[]>([])
  const [instrumentos, setInstrumentos] = useState<InstrumentoResumenDto[]>([])
  const [baterias, setBaterias] = useState<BateriaDto[]>([])
  const [evaluaciones, setEvaluaciones] = useState<EvaluacionResumenReclutadorDto[]>([])
  const [cargando, setCargando] = useState(true)
  const [errores, setErrores] = useState<string[]>([])
  const [mensajeExito, setMensajeExito] = useState<string | null>(null)

  const [candidatoId, setCandidatoId] = useState('')
  const [modoAsignacion, setModoAsignacion] = useState<'instrumento' | 'bateria'>('instrumento')
  const [instrumentoId, setInstrumentoId] = useState('')
  const [bateriaId, setBateriaId] = useState('')
  const [asignando, setAsignando] = useState(false)

  const aplicarDatos = useCallback(
    (
      cands: CandidatoAsignableDto[],
      insts: InstrumentoResumenDto[],
      bats: BateriaDto[],
      evals: EvaluacionResumenReclutadorDto[],
    ) => {
      const instActivos = insts.filter((i) => i.activo)
      const batActivas = bats.filter((b) => b.activa)
      setCandidatos(cands)
      setInstrumentos(instActivos)
      setBaterias(batActivas)
      setEvaluaciones(evals)
      if (cands.length > 0) setCandidatoId((prev) => prev || cands[0].id)
      if (instActivos.length > 0) setInstrumentoId((prev) => prev || instActivos[0].id)
      if (batActivas.length > 0) setBateriaId((prev) => prev || batActivas[0].id)
    },
    [],
  )

  const cargarDatos = useCallback(
    async (token: string) => {
      const [cands, insts, bats, evals] = await Promise.all([
        listarCandidatosAsignables(token),
        listarInstrumentos(token),
        listarBaterias(token),
        listarEvaluacionesReclutador(token),
      ])
      aplicarDatos(cands, insts, bats, evals)
    },
    [aplicarDatos],
  )

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    Promise.all([
      listarCandidatosAsignables(sesion.token),
      listarInstrumentos(sesion.token),
      listarBaterias(sesion.token),
      listarEvaluacionesReclutador(sesion.token),
    ])
      .then(([cands, insts, bats, evals]) => {
        if (vigente) aplicarDatos(cands, insts, bats, evals)
      })
      .catch((e) => {
        if (vigente) {
          setErrores(
            e instanceof ApiError ? e.mensajes : ['No se pudieron cargar las evaluaciones.'],
          )
        }
      })
      .finally(() => {
        if (vigente) setCargando(false)
      })
    return () => {
      vigente = false
    }
  }, [sesion, aplicarDatos])

  if (!sesion) return null

  async function manejarAsignacion(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion) return
    setErrores([])
    setMensajeExito(null)

    if (!candidatoId) {
      setErrores(['Seleccioná un candidato para asignar la evaluación.'])
      return
    }
    if (modoAsignacion === 'instrumento' && !instrumentoId) {
      setErrores(['Seleccioná un cuestionario activo.'])
      return
    }
    if (modoAsignacion === 'bateria' && !bateriaId) {
      setErrores(['Seleccioná una batería activa.'])
      return
    }

    setAsignando(true)
    try {
      const creada = await asignarEvaluacion(sesion.token, {
        candidatoId,
        instrumentoId: modoAsignacion === 'instrumento' ? instrumentoId : undefined,
        bateriaId: modoAsignacion === 'bateria' ? bateriaId : undefined,
      })
      setMensajeExito(
        `Evaluación "${creada.bateriaNombre}" asignada a ${creada.candidatoNombreCompleto}.`,
      )
      await cargarDatos(sesion.token)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo asignar la evaluación.'])
    } finally {
      setAsignando(false)
    }
  }

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="inicio-bienvenida">
          <h1>Evaluaciones y asignaciones</h1>
          <p>
            Asigná cuestionarios o baterías a los candidatos registrados y consultá el estado de
            avance y los puntajes corregidos por dimensión.
          </p>
        </div>

        <aside className="inicio-principio" aria-label="Principio rector">
          <strong>Principio rector:</strong> los puntajes brutos, percentiles y descriptores son
          evidencia objetiva para acompañar la entrevista. Ninguna salida emite un veredicto «apto /
          no apto».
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

        {mensajeExito && (
          <div role="status" className="aviso-exito">
            {mensajeExito}
          </div>
        )}

        <section className="panel-bloque" aria-label="Asignar evaluación">
          <h2 className="inicio-subtitulo">Asignar evaluación a un candidato</h2>

          {candidatos.length === 0 && !cargando ? (
            <p className="texto-secundario">
              Todavía no hay candidatos registrados. Cuando un candidato cree su cuenta aparecerá en
              este selector para que puedas asignarle cuestionarios.
            </p>
          ) : (
            <form className="formulario" onSubmit={manejarAsignacion}>
              <div className="formulario-tres-columnas">
                <div className="campo">
                  <label htmlFor="select-candidato">Candidato</label>
                  <div className="campo-control">
                    <select
                      id="select-candidato"
                      className="campo-select"
                      value={candidatoId}
                      onChange={(e) => setCandidatoId(e.target.value)}
                    >
                      {candidatos.map((c) => (
                        <option key={c.id} value={c.id}>
                          {c.nombre} {c.apellido} ({c.email})
                        </option>
                      ))}
                    </select>
                  </div>
                </div>

                <div className="campo">
                  <label htmlFor="select-modo">Tipo de asignación</label>
                  <div className="campo-control">
                    <select
                      id="select-modo"
                      className="campo-select"
                      value={modoAsignacion}
                      onChange={(e) =>
                        setModoAsignacion(e.target.value as 'instrumento' | 'bateria')
                      }
                    >
                      <option value="instrumento">Cuestionario individual</option>
                      <option value="bateria">Batería completa</option>
                    </select>
                  </div>
                </div>

                {modoAsignacion === 'instrumento' ? (
                  <div className="campo">
                    <label htmlFor="select-instrumento">Cuestionario a asignar</label>
                    <div className="campo-control">
                      <select
                        id="select-instrumento"
                        className="campo-select"
                        value={instrumentoId}
                        onChange={(e) => setInstrumentoId(e.target.value)}
                      >
                        {instrumentos.map((i) => (
                          <option key={i.id} value={i.id}>
                            {i.nombre} ({i.codigo} v{i.version})
                          </option>
                        ))}
                      </select>
                    </div>
                  </div>
                ) : (
                  <div className="campo">
                    <label htmlFor="select-bateria">Batería a asignar</label>
                    <div className="campo-control">
                      <select
                        id="select-bateria"
                        className="campo-select"
                        value={bateriaId}
                        onChange={(e) => setBateriaId(e.target.value)}
                      >
                        {baterias.map((b) => (
                          <option key={b.id} value={b.id}>
                            {b.nombre}
                          </option>
                        ))}
                      </select>
                    </div>
                  </div>
                )}
              </div>

              <div>
                <button type="submit" className="boton-primario" disabled={asignando}>
                  Asignar evaluación
                </button>
              </div>
            </form>
          )}
        </section>

        <section aria-label="Seguimiento de evaluaciones">
          <h2 className="inicio-subtitulo">
            Seguimiento de evaluaciones ({evaluaciones.length})
          </h2>

          {cargando ? (
            <p>Cargando evaluaciones...</p>
          ) : evaluaciones.length === 0 ? (
            <p>No hay evaluaciones asignadas todavía.</p>
          ) : (
            <div className="lista-evaluaciones">
              {evaluaciones.map((ev) => {
                const acento =
                  ev.estado === 'Corregida'
                    ? 'esmeralda'
                    : ev.estado === 'EnCurso'
                      ? 'cielo'
                      : 'ambar'
                return (
                  <article
                    key={ev.id}
                    className={`inicio-tarjeta tarjeta-evaluacion acento-${acento}`}
                  >
                  <div className="inicio-tarjeta-cabecera">
                    <div>
                      <span className="codigo-pastilla">{ev.bateriaNombre}</span>
                      <h3>
                        {ev.candidatoNombreCompleto}{' '}
                        <span className="inicio-correo">({ev.candidatoEmail})</span>
                      </h3>
                    </div>
                    <span
                      className={
                        ev.estado === 'Corregida'
                          ? 'inicio-tarjeta-estado estado-activo'
                          : 'inicio-tarjeta-estado'
                      }
                    >
                      {ev.estado}
                    </span>
                  </div>

                  <p>
                    Avance:{' '}
                    <strong>
                      {ev.itemsRespondidos} / {ev.totalItems} ítems respondidos
                    </strong>
                    {ev.puntajeTotal !== null && (
                      <>
                        {' '}
                        · Puntaje total bruto: <strong>{ev.puntajeTotal}</strong>
                      </>
                    )}
                  </p>

                  {ev.estado === 'Corregida' && (
                    <p>
                      <Link to={`/evaluaciones/${ev.id}/perfil`}>Ver perfil vs. requerido</Link>
                    </p>
                  )}

                  {ev.puntajesDimension.length > 0 && (
                    <div className="tabla-contenedor">
                      <table className="tabla-puntajes">
                        <thead>
                          <tr>
                            <th>Dimensión</th>
                            <th>Cuestionario</th>
                            <th>Puntaje bruto</th>
                            <th>Percentil</th>
                            <th>Descriptor</th>
                          </tr>
                        </thead>
                        <tbody>
                          {ev.puntajesDimension.map((p) => (
                            <tr key={`${p.instrumentoId}-${p.dimensionCodigo}`}>
                              <td>
                                <strong>{p.dimensionNombre}</strong> ({p.dimensionCodigo})
                              </td>
                              <td>{p.instrumentoNombre}</td>
                              <td>{p.valorBruto}</td>
                              <td>{p.percentil !== null ? `P${p.percentil}` : '—'}</td>
                              <td>{p.descriptor ?? '—'}</td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  )}
                </article>
                )
              })}
            </div>
          )}
        </section>
      </main>
    </div>
  )
}
