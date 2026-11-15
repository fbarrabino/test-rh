import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError, ERROR_INESPERADO } from '../api/auth'
import {
  cambiarEstadoPostulacion,
  editarCandidato,
  listarPostulaciones,
  listarReuniones,
  obtenerCandidato,
  type CandidatoDto,
  type PostulacionDto,
  type ReunionDto,
} from '../api/gestion'
import {
  listarEvaluacionesReclutador,
  type EvaluacionResumenReclutadorDto,
} from '../api/psicometria'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { ESTADOS_POSTULACION_SIGUIENTES, ETIQUETAS_ESTADO_POSTULACION } from '../sesion/postulaciones'
import { useSesion } from '../sesion/Sesion'
import { errorDocumento, soloErrores } from './validacion'

const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'medium' })
const formatoFechaHora = new Intl.DateTimeFormat('es-AR', { dateStyle: 'medium', timeStyle: 'short' })

type FormCandidato = {
  nombre: string
  apellido: string
  tipoDocumento: string
  numeroDocumento: string
  telefono: string
}

type ErroresEdicion = Partial<Record<keyof FormCandidato, string>>

export function CandidatoPerfilPage() {
  const { id } = useParams()
  const { sesion } = useSesion()
  const [candidato, setCandidato] = useState<CandidatoDto | null>(null)
  const [postulaciones, setPostulaciones] = useState<PostulacionDto[]>([])
  const [evaluaciones, setEvaluaciones] = useState<EvaluacionResumenReclutadorDto[]>([])
  const [reuniones, setReuniones] = useState<ReunionDto[]>([])
  const [cargando, setCargando] = useState(true)
  const [erroresCarga, setErroresCarga] = useState<string[]>([])

  const [editando, setEditando] = useState(false)
  const [form, setForm] = useState<FormCandidato>({
    nombre: '',
    apellido: '',
    tipoDocumento: '',
    numeroDocumento: '',
    telefono: '',
  })
  const [erroresForm, setErroresForm] = useState<ErroresEdicion>({})
  const [erroresAccion, setErroresAccion] = useState<string[]>([])
  const [guardando, setGuardando] = useState(false)
  const [mensajeExito, setMensajeExito] = useState<string | null>(null)

  const [revision, setRevision] = useState(0)

  const aplicarPerfil = useCallback(async (token: string, candidatoId: string) => {
    const [cand, postPag, evals, reuns] = await Promise.all([
      obtenerCandidato(token, candidatoId),
      listarPostulaciones(token, 1, { candidatoId, pageSize: 50 }),
      listarEvaluacionesReclutador(token, candidatoId),
      listarReuniones(token),
    ])
    const postIds = new Set(postPag.items.map((p) => p.id))
    return { cand, postPag, evals, reuns: reuns.filter((r) => postIds.has(r.postulacionId)) }
  }, [])

  useEffect(() => {
    if (!sesion || !id) return
    let vigente = true
    aplicarPerfil(sesion.token, id)
      .then(({ cand, postPag, evals, reuns }) => {
        if (!vigente) return
        setErroresCarga([])
        setCandidato(cand)
        setPostulaciones(postPag.items)
        setEvaluaciones(evals)
        setReuniones(reuns)
        setForm({
          nombre: cand.nombre ?? '',
          apellido: cand.apellido ?? '',
          tipoDocumento: cand.tipoDocumento ?? '',
          numeroDocumento: cand.numeroDocumento ?? '',
          telefono: cand.telefono ?? '',
        })
      })
      .catch((e) => {
        if (vigente) setErroresCarga(e instanceof ApiError ? e.mensajes : [ERROR_INESPERADO])
      })
      .finally(() => {
        if (vigente) setCargando(false)
      })
    return () => {
      vigente = false
    }
  }, [sesion, id, revision, aplicarPerfil])

  const recargar = () => {
    setErroresCarga([])
    setCargando(true)
    setRevision((n) => n + 1)
  }

  if (!sesion) return null

  const token = sesion.token
  const nombreCompleto = candidato
    ? candidato.anonimizado
      ? 'Datos suprimidos'
      : [candidato.apellido, candidato.nombre].filter(Boolean).join(', ') || candidato.email
    : 'Perfil del candidato'

  async function guardarDatos(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    if (!candidato) return
    setErroresAccion([])
    setMensajeExito(null)

    const validacion: ErroresEdicion = soloErrores({
      nombre: form.nombre.trim() ? undefined : 'Ingresá el nombre.',
      apellido: form.apellido.trim() ? undefined : 'Ingresá el apellido.',
      numeroDocumento: errorDocumento(form.tipoDocumento, form.numeroDocumento),
    })
    setErroresForm(validacion)
    if (Object.keys(validacion).length > 0) return

    setGuardando(true)
    try {
      const actualizado = await editarCandidato(token, candidato.id, {
        nombre: form.nombre.trim(),
        apellido: form.apellido.trim(),
        tipoDocumento: form.tipoDocumento.trim(),
        numeroDocumento: form.numeroDocumento.trim(),
        telefono: form.telefono.trim(),
      })
      setCandidato(actualizado)
      setEditando(false)
      setMensajeExito('Datos del candidato actualizados.')
    } catch (err) {
      setErroresAccion(err instanceof ApiError ? err.mensajes : [ERROR_INESPERADO])
    } finally {
      setGuardando(false)
    }
  }

  async function avanzarEstado(postulacionId: string, nuevoEstado: string) {
    setErroresAccion([])
    setMensajeExito(null)
    try {
      await cambiarEstadoPostulacion(token, postulacionId, nuevoEstado)
      setMensajeExito(
        `Postulación actualizada a "${ETIQUETAS_ESTADO_POSTULACION[nuevoEstado] ?? nuevoEstado}".`,
      )
      recargar()
    } catch (err) {
      setErroresAccion(err instanceof ApiError ? err.mensajes : [ERROR_INESPERADO])
    }
  }

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="perfil-migas">
          <Link to="/gestion/candidatos" className="boton-secundario boton-chico">
            ← Volver a candidatos
          </Link>
        </div>

        {cargando && <p aria-live="polite">Cargando perfil del candidato…</p>}

        {erroresCarga.length > 0 && (
          <div role="alert" className="aviso-error">
            <p>No pudimos cargar el perfil del candidato.</p>
            <ul>
              {erroresCarga.map((m) => (
                <li key={m}>{m}</li>
              ))}
            </ul>
            <button type="button" className="boton-secundario boton-chico" onClick={recargar}>
              Reintentar
            </button>
          </div>
        )}

        {candidato && !cargando && (
          <>
            <header className="inicio-bienvenida">
              <span className="hero-etiqueta">Perfil del candidato</span>
              <h1>{nombreCompleto}</h1>
              <p className="texto-secundario">{candidato.email}</p>
            </header>

            {mensajeExito && (
              <div role="status" className="aviso-exito">
                <p>{mensajeExito}</p>
              </div>
            )}

            {erroresAccion.length > 0 && (
              <div role="alert" className="aviso-error">
                <ul>
                  {erroresAccion.map((m) => (
                    <li key={m}>{m}</li>
                  ))}
                </ul>
              </div>
            )}

            <section className="panel-bloque" aria-label="Datos personales">
              <div className="cabecera-seccion">
                <h2 className="inicio-subtitulo">Datos de identificación</h2>
                {!candidato.anonimizado && !editando && (
                  <button
                    type="button"
                    className="boton-secundario boton-chico"
                    onClick={() => {
                      setErroresForm({})
                      setErroresAccion([])
                      setEditando(true)
                    }}
                  >
                    Editar datos
                  </button>
                )}
              </div>

              {candidato.anonimizado && (
                <p className="texto-secundario">
                  Los datos identificatorios de esta persona fueron suprimidos tras una solicitud de supresión.
                </p>
              )}

              {!editando ? (
                <dl className="perfil-datos-grilla">
                  <div>
                    <dt>Nombre</dt>
                    <dd>{candidato.anonimizado ? 'Suprimido' : candidato.nombre ?? '—'}</dd>
                  </div>
                  <div>
                    <dt>Apellido</dt>
                    <dd>{candidato.anonimizado ? 'Suprimido' : candidato.apellido ?? '—'}</dd>
                  </div>
                  <div>
                    <dt>Correo</dt>
                    <dd>{candidato.email}</dd>
                  </div>
                  <div>
                    <dt>Documento</dt>
                    <dd>
                      {[candidato.tipoDocumento, candidato.numeroDocumento].filter(Boolean).join(' ') || '—'}
                    </dd>
                  </div>
                  <div>
                    <dt>Teléfono</dt>
                    <dd>{candidato.telefono || '—'}</dd>
                  </div>
                </dl>
              ) : (
                <form className="formulario abm-formulario-caja" onSubmit={guardarDatos} noValidate>
                  <div className="formulario-tres-columnas">
                    <div className="campo">
                      <label htmlFor="cand-nombre">Nombre</label>
                      <input
                        id="cand-nombre"
                        value={form.nombre}
                        onChange={(e) => setForm((f) => ({ ...f, nombre: e.target.value }))}
                        aria-invalid={erroresForm.nombre ? true : undefined}
                        aria-describedby={erroresForm.nombre ? 'cand-nombre-err' : undefined}
                      />
                      {erroresForm.nombre && (
                        <p id="cand-nombre-err" className="campo-error">
                          {erroresForm.nombre}
                        </p>
                      )}
                    </div>
                    <div className="campo">
                      <label htmlFor="cand-apellido">Apellido</label>
                      <input
                        id="cand-apellido"
                        value={form.apellido}
                        onChange={(e) => setForm((f) => ({ ...f, apellido: e.target.value }))}
                        aria-invalid={erroresForm.apellido ? true : undefined}
                        aria-describedby={erroresForm.apellido ? 'cand-apellido-err' : undefined}
                      />
                      {erroresForm.apellido && (
                        <p id="cand-apellido-err" className="campo-error">
                          {erroresForm.apellido}
                        </p>
                      )}
                    </div>
                    <div className="campo">
                      <label htmlFor="cand-tipo-doc">Tipo de documento</label>
                      <select
                        id="cand-tipo-doc"
                        className="campo-select"
                        value={form.tipoDocumento}
                        onChange={(e) => setForm((f) => ({ ...f, tipoDocumento: e.target.value }))}
                      >
                        <option value="">Sin especificar</option>
                        <option value="DNI">DNI</option>
                        <option value="CUIL">CUIL</option>
                      </select>
                    </div>
                    <div className="campo">
                      <label htmlFor="cand-num-doc">Número de documento</label>
                      <input
                        id="cand-num-doc"
                        value={form.numeroDocumento}
                        onChange={(e) => setForm((f) => ({ ...f, numeroDocumento: e.target.value }))}
                        aria-invalid={erroresForm.numeroDocumento ? true : undefined}
                        aria-describedby={erroresForm.numeroDocumento ? 'cand-num-doc-err' : undefined}
                      />
                      {erroresForm.numeroDocumento && (
                        <p id="cand-num-doc-err" className="campo-error">
                          {erroresForm.numeroDocumento}
                        </p>
                      )}
                    </div>
                    <div className="campo">
                      <label htmlFor="cand-tel">Teléfono</label>
                      <input
                        id="cand-tel"
                        value={form.telefono}
                        onChange={(e) => setForm((f) => ({ ...f, telefono: e.target.value }))}
                      />
                    </div>
                  </div>
                  <div className="abm-botones">
                    <button type="submit" className="boton-primario" disabled={guardando}>
                      {guardando ? 'Guardando…' : 'Guardar cambios'}
                    </button>
                    <button type="button" className="boton-secundario" onClick={() => setEditando(false)}>
                      Cancelar
                    </button>
                  </div>
                </form>
              )}
            </section>

            <section className="panel-bloque" aria-label="Postulaciones del candidato">
              <div className="cabecera-seccion">
                <h2 className="inicio-subtitulo">Postulaciones ({postulaciones.length})</h2>
                <Link to="/postulaciones" className="boton-secundario boton-chico">
                  Ir a postulaciones
                </Link>
              </div>
              {postulaciones.length === 0 ? (
                <p className="texto-secundario">
                  Este candidato todavía no tiene postulaciones registradas en tus procesos.
                </p>
              ) : (
                <div className="tabla-contenedor">
                  <table className="tabla-puntajes" aria-label="Postulaciones del candidato">
                    <thead>
                      <tr>
                        <th>Puesto</th>
                        <th>Empresa</th>
                        <th>Estado</th>
                        <th>Fecha</th>
                        <th>Acciones</th>
                      </tr>
                    </thead>
                    <tbody>
                      {postulaciones.map((p) => {
                        const siguientes = ESTADOS_POSTULACION_SIGUIENTES[p.estado] ?? []
                        return (
                          <tr key={p.id}>
                            <td data-etiqueta="Puesto">{p.puestoTitulo}</td>
                            <td data-etiqueta="Empresa">{p.empresaRazonSocial}</td>
                            <td data-etiqueta="Estado">
                              <span
                                className={
                                  p.estado === 'Cerrada'
                                    ? 'pastilla-acento pastilla-coral'
                                    : 'pastilla-acento pastilla-esmeralda'
                                }
                              >
                                {ETIQUETAS_ESTADO_POSTULACION[p.estado] ?? p.estado}
                              </span>
                            </td>
                            <td data-etiqueta="Fecha">{formatoFecha.format(new Date(p.fechaAlta))}</td>
                            <td className="abm-acciones" data-etiqueta="Acciones">
                              {siguientes.map((sig) => (
                                <button
                                  key={sig}
                                  type="button"
                                  className="boton-secundario boton-chico"
                                  onClick={() => void avanzarEstado(p.id, sig)}
                                >
                                  {sig === 'Cerrada'
                                    ? 'Cerrar proceso'
                                    : `Pasar a ${ETIQUETAS_ESTADO_POSTULACION[sig] ?? sig}`}
                                </button>
                              ))}
                              <Link
                                to={`/reuniones?postulacionId=${p.id}`}
                                className="boton-secundario boton-chico"
                              >
                                Entrevista
                              </Link>
                            </td>
                          </tr>
                        )
                      })}
                    </tbody>
                  </table>
                </div>
              )}
            </section>

            <section className="panel-bloque" aria-label="Evaluaciones del candidato">
              <div className="cabecera-seccion">
                <h2 className="inicio-subtitulo">Evaluaciones ({evaluaciones.length})</h2>
                <Link to="/evaluaciones" className="boton-secundario boton-chico">
                  Asignar o ver evaluaciones
                </Link>
              </div>
              {evaluaciones.length === 0 ? (
                <p className="texto-secundario">No hay evaluaciones asignadas a este candidato.</p>
              ) : (
                <div className="lista-evaluaciones">
                  {evaluaciones.map((ev) => (
                    <article key={ev.id} className="tarjeta-evaluacion">
                      <div className="tarjeta-evaluacion-encabezado">
                        <div>
                          <h3>{ev.bateriaNombre}</h3>
                          <p className="texto-secundario">
                            Estado: <strong>{ev.estado}</strong> · Progreso: {ev.itemsRespondidos}/
                            {ev.totalItems} · Asignada el{' '}
                            {formatoFecha.format(new Date(ev.fechaAsignacion))}
                            {ev.puntajeTotal != null ? ` · Puntaje total: ${ev.puntajeTotal}` : ''}
                          </p>
                        </div>
                        <div className="acciones-fila">
                          <Link
                            to={`/evaluaciones/${ev.id}/perfil`}
                            className="boton-secundario boton-chico"
                          >
                            Contraste con puesto
                          </Link>
                          <Link
                            to={`/evaluaciones/${ev.id}/informe`}
                            className="boton-primario boton-chico"
                          >
                            Informe IA
                          </Link>
                        </div>
                      </div>
                      {ev.puntajesDimension.length > 0 && (
                        <ul className="perfil-dimensiones-lista" aria-label="Puntajes por dimensión">
                          {ev.puntajesDimension.map((d) => (
                            <li
                              key={`${ev.id}-${d.instrumentoId}-${d.dimensionCodigo}`}
                              className="dimension-chip"
                            >
                              <strong>{d.dimensionNombre}:</strong>{' '}
                              {d.percentil != null ? `P${d.percentil}` : `${d.valorBruto} pts`}
                            </li>
                          ))}
                        </ul>
                      )}
                    </article>
                  ))}
                </div>
              )}
            </section>

            <section className="panel-bloque" aria-label="Reuniones y entrevistas">
              <div className="cabecera-seccion">
                <h2 className="inicio-subtitulo">Entrevistas y reuniones ({reuniones.length})</h2>
                <Link to="/reuniones" className="boton-secundario boton-chico">
                  Ver agenda completa
                </Link>
              </div>
              {reuniones.length === 0 ? (
                <p className="texto-secundario">
                  No hay entrevistas programadas para las postulaciones de este candidato.
                </p>
              ) : (
                <div className="tabla-contenedor">
                  <table className="tabla-puntajes" aria-label="Reuniones del candidato">
                    <thead>
                      <tr>
                        <th>Puesto</th>
                        <th>Fecha y hora</th>
                        <th>Modalidad</th>
                        <th>Estado</th>
                        <th>Acciones</th>
                      </tr>
                    </thead>
                    <tbody>
                      {reuniones.map((r) => (
                        <tr key={r.id}>
                          <td data-etiqueta="Puesto">{r.puestoTitulo}</td>
                          <td data-etiqueta="Fecha y hora">
                            {formatoFechaHora.format(new Date(r.fechaHora))}
                          </td>
                          <td data-etiqueta="Modalidad">{r.modalidad}</td>
                          <td data-etiqueta="Estado">{r.estado}</td>
                          <td data-etiqueta="Acciones">
                            <Link
                              to={`/reuniones?postulacionId=${r.postulacionId}`}
                              className="boton-secundario boton-chico"
                            >
                              Abrir en agenda
                            </Link>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </section>
          </>
        )}
      </main>
    </div>
  )
}
