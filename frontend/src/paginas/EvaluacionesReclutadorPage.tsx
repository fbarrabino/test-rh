import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { ApiError } from '../api/auth'
import { listarPostulaciones, type PostulacionDto } from '../api/gestion'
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
  // Postulaciones del candidato visibles para quien asigna (EVA-04). '' = sin postulación (puesto general).
  const [postulaciones, setPostulaciones] = useState<PostulacionDto[]>([])
  const [postulacionId, setPostulacionId] = useState('')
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
    async (token: string, esEmpresa: boolean) => {
      const [cands, insts, bats, evals] = await Promise.all([
        esEmpresa ? Promise.resolve([] as CandidatoAsignableDto[]) : listarCandidatosAsignables(token),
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
    const esEmpresa = sesion.usuario.rol === 'Empresa'
    Promise.all([
      esEmpresa ? Promise.resolve([] as CandidatoAsignableDto[]) : listarCandidatosAsignables(sesion.token),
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

  useEffect(() => {
    if (!sesion || !candidatoId || sesion.usuario.rol === 'Empresa') return
    let vigente = true
    listarPostulaciones(sesion.token, 1, { candidatoId })
      .then((p) => {
        if (!vigente) return
        setPostulaciones(p.items)
        setPostulacionId(p.items[0]?.id ?? '')
      })
      .catch(() => {
        if (!vigente) return
        setPostulaciones([])
        setPostulacionId('')
      })
    return () => {
      vigente = false
    }
  }, [sesion, candidatoId])

  // Con postulación, solo las baterías de su puesto (la API rechaza las de otro puesto).
  const postulacionElegida = postulaciones.find((p) => p.id === postulacionId)
  const bateriasDisponibles = useMemo(
    () =>
      postulacionElegida
        ? baterias.filter((b) => b.puestoId === postulacionElegida.puestoId)
        : baterias,
    [baterias, postulacionElegida],
  )
  const bateriaElegida = bateriasDisponibles.some((b) => b.id === bateriaId)
    ? bateriaId
    : (bateriasDisponibles[0]?.id ?? '')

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
    if (modoAsignacion === 'bateria' && !bateriaElegida) {
      setErrores(['Seleccioná una batería activa del puesto de la postulación.'])
      return
    }

    setAsignando(true)
    try {
      const creada = await asignarEvaluacion(sesion.token, {
        candidatoId,
        instrumentoId: modoAsignacion === 'instrumento' ? instrumentoId : undefined,
        bateriaId: modoAsignacion === 'bateria' ? bateriaElegida : undefined,
        postulacionId: postulacionId || undefined,
      })
      setMensajeExito(
        `Evaluación "${creada.bateriaNombre}" asignada a ${creada.candidatoNombreCompleto}.`,
      )
      await cargarDatos(sesion.token, sesion.usuario.rol === 'Empresa')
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
          <h1>
            {sesion.usuario.rol === 'Empresa'
              ? 'Supervisión de evaluaciones'
              : 'Evaluaciones y asignaciones'}
          </h1>
          <p>
            {sesion.usuario.rol === 'Empresa'
              ? 'Consultá el estado de avance, los puntajes por dimensión y los informes de todas las evaluaciones de tu empresa.'
              : 'Asigná cuestionarios o baterías a los candidatos de tus postulaciones y consultá el estado de avance y los puntajes corregidos por dimensión.'}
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

        {sesion.usuario.rol === 'Empresa' ? (
          <aside className="aviso-versionado" role="note">
            Consultá las evaluaciones, puntajes, contrastes contra el perfil del puesto e informes
            IA de tu organización.
          </aside>
        ) : (
        <section className="panel-bloque" aria-label="Asignar evaluación">
          <h2 className="inicio-subtitulo">Asignar evaluación a un candidato</h2>

          {candidatos.length === 0 && !cargando ? (
            <p className="texto-secundario">
              Todavía no tenés candidatos para asignar. Aparecen acá los que tienen una postulación
              tuya o de tu empresa: dalos de alta desde{' '}
              <Link to="/postulaciones">Postulaciones</Link>, o compartiles el código de acceso de
              una batería de tu puesto para que la desbloqueen.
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
                  <label htmlFor="select-postulacion">Postulación</label>
                  <div className="campo-control">
                    <select
                      id="select-postulacion"
                      className="campo-select"
                      value={postulacionId}
                      onChange={(e) => setPostulacionId(e.target.value)}
                    >
                      {postulaciones.map((p) => (
                        <option key={p.id} value={p.id}>
                          {p.puestoTitulo} ({p.empresaRazonSocial})
                        </option>
                      ))}
                      <option value="">Sin postulación (puesto general)</option>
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
                        value={bateriaElegida}
                        onChange={(e) => setBateriaId(e.target.value)}
                      >
                        {bateriasDisponibles.length === 0 && (
                          <option value="">No hay baterías activas de este puesto</option>
                        )}
                        {bateriasDisponibles.map((b) => (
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
        )}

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
                        {sesion.usuario.rol !== 'Empresa' && ev.candidatoId ? (
                          <Link to={`/candidatos/${ev.candidatoId}`} className="enlace-candidato">
                            {ev.candidatoNombreCompleto}
                          </Link>
                        ) : (
                          ev.candidatoNombreCompleto
                        )}{' '}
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
                      {' · '}
                      <Link to={`/evaluaciones/${ev.id}/informe`}>Informe de perfil (IA)</Link>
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
