import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { ApiError } from '../api/auth'
import {
  enviarMiEvaluacion,
  guardarRespuestaEvaluacion,
  iniciarMiEvaluacion,
  obtenerMiEvaluacion,
  type EvaluacionParaRendirDto,
} from '../api/psicometria'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

function marcaTiempoMs(): number {
  return Math.round(performance.now())
}

export function RendirEvaluacionPage() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const { sesion } = useSesion()

  const [evaluacion, setEvaluacion] = useState<EvaluacionParaRendirDto | null>(null)
  const [cargando, setCargando] = useState(true)
  const [errores, setErrores] = useState<string[]>([])
  const [procesando, setProcesando] = useState(false)
  const [enviadaConExito, setEnviadaConExito] = useState(false)
  // Revisión antes del envío definitivo (EVA-04): resumen de respuestas y confirmación final.
  const [revisando, setRevisando] = useState(false)

  // Consentimiento informado
  const [aceptaTratamiento, setAceptaTratamiento] = useState(false)
  const [aceptaIA, setAceptaIA] = useState(false)

  // Navegación entre ítems
  const [indiceActual, setIndiceActual] = useState(0)
  const inicioItemMs = useRef<number>(0)

  const posicionarEnSiguienteItem = useCallback((ev: EvaluacionParaRendirDto) => {
    inicioItemMs.current = marcaTiempoMs()
    if (ev.siguienteItemId) {
      const idx = ev.items.findIndex((i) => i.id === ev.siguienteItemId)
      if (idx >= 0) {
        setIndiceActual(idx)
        return
      }
    }
    setIndiceActual(0)
  }, [])

  useEffect(() => {
    if (!sesion || !id) return
    let vigente = true
    obtenerMiEvaluacion(sesion.token, id)
      .then((ev) => {
        if (vigente) {
          setEvaluacion(ev)
          posicionarEnSiguienteItem(ev)
        }
      })
      .catch((e) => {
        if (vigente) {
          setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo cargar la evaluación.'])
        }
      })
      .finally(() => {
        if (vigente) setCargando(false)
      })
    return () => {
      vigente = false
    }
  }, [sesion, id, posicionarEnSiguienteItem])

  if (!sesion) return null

  async function manejarInicioConConsentimiento(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion || !id) return
    setErrores([])

    if (!aceptaTratamiento || !aceptaIA) {
      setErrores([
        'Debés aceptar el consentimiento informado y la notificación sobre asistencia analítica para iniciar la evaluación.',
      ])
      return
    }

    setProcesando(true)
    try {
      const iniciada = await iniciarMiEvaluacion(sesion.token, id, {
        aceptaTratamientoDatos: aceptaTratamiento,
        aceptaUsoIA: aceptaIA,
      })
      setEvaluacion(iniciada)
      posicionarEnSiguienteItem(iniciada)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo iniciar la evaluación.'])
    } finally {
      setProcesando(false)
    }
  }

  async function seleccionarOpcion(itemId: string, opcionRespuestaId: string) {
    if (!sesion || !id || !evaluacion) return
    setErrores([])
    const latenciaMs = Math.max(1, marcaTiempoMs() - inicioItemMs.current)

    setProcesando(true)
    try {
      const guardada = await guardarRespuestaEvaluacion(sesion.token, id, {
        itemId,
        opcionRespuestaId,
        latenciaMs,
      })

      setEvaluacion((prev) => {
        if (!prev) return prev
        const otras = prev.respuestas.filter((r) => r.itemId !== itemId)
        return {
          ...prev,
          respuestas: [...otras, guardada],
        }
      })

      if (indiceActual < evaluacion.items.length - 1) {
        setIndiceActual((i) => i + 1)
        inicioItemMs.current = marcaTiempoMs()
      }
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo guardar la respuesta.'])
    } finally {
      setProcesando(false)
    }
  }

  function irAItem(nuevoIndice: number) {
    setRevisando(false)
    setIndiceActual(nuevoIndice)
    inicioItemMs.current = marcaTiempoMs()
  }

  async function manejarEnvioFinal() {
    if (!sesion || !id) return
    setErrores([])
    setProcesando(true)
    try {
      await enviarMiEvaluacion(sesion.token, id)
      setEnviadaConExito(true)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo enviar la evaluación.'])
    } finally {
      setProcesando(false)
    }
  }

  const itemActual = evaluacion?.items[indiceActual]
  const respuestaActual = evaluacion?.respuestas.find((r) => r.itemId === itemActual?.id)
  const totalItems = evaluacion?.items.length ?? 0
  const totalRespondidos = evaluacion?.respuestas.length ?? 0
  const todosRespondidos = totalItems > 0 && totalRespondidos >= totalItems

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        {cargando ? (
          <p>Cargando evaluación...</p>
        ) : !evaluacion ? (
          <div className="panel-bloque">
            <h1>Evaluación no disponible</h1>
            {errores.length > 0 && (
              <div role="alert" className="aviso-error">
                <ul>
                  {errores.map((m) => (
                    <li key={m}>{m}</li>
                  ))}
                </ul>
              </div>
            )}
            <Link to="/mis-evaluaciones" className="boton-enlace">
              Volver a mis evaluaciones
            </Link>
          </div>
        ) : enviadaConExito ||
          evaluacion.estado === 'Corregida' ||
          evaluacion.estado === 'Completada' ? (
          <section className="panel-bloque" aria-label="Evaluación completada">
            <h1>¡Gracias por completar tu evaluación!</h1>
            <p className="texto-secundario">
              Tus respuestas en <strong>{evaluacion.titulo}</strong> fueron registradas y procesadas
              correctamente. El equipo de selección las revisará junto con tu entrevista.
            </p>
            <div>
              <Link to="/mis-evaluaciones" className="boton-enlace">
                Volver a mis evaluaciones
              </Link>
            </div>
          </section>
        ) : evaluacion.estado === 'Asignada' || !evaluacion.consentimientoAceptado ? (
          <section className="panel-bloque" aria-label="Consentimiento informado">
            <div className="inicio-bienvenida">
              <span className="codigo-pastilla">Paso previo obligatorio</span>
              <h1>{evaluacion.titulo}</h1>
              <p>
                Antes de comenzar a responder los cuestionarios, leé y confirmá los términos de
                confidencialidad y tratamiento de tus respuestas.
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

            <div className="caja-consentimiento">
              <p>{evaluacion.textoConsentimiento}</p>
            </div>

            <form className="formulario" onSubmit={manejarInicioConConsentimiento}>
              <label className="casilla">
                <input
                  type="checkbox"
                  checked={aceptaTratamiento}
                  onChange={(e) => setAceptaTratamiento(e.target.checked)}
                />
                <span>
                  Acepto participar de la evaluación y el tratamiento confidencial de mis respuestas
                  para este proceso de selección.
                </span>
              </label>

              <label className="casilla">
                <input
                  type="checkbox"
                  checked={aceptaIA}
                  onChange={(e) => setAceptaIA(e.target.checked)}
                />
                <span>
                  Comprendo que el sistema brinda asistencia analítica sobre datos anonimizados y
                  que la decisión final siempre corresponde a un profesional reclutador.
                </span>
              </label>

              <div className="acciones-fila">
                <button type="submit" className="boton-primario" disabled={procesando}>
                  Aceptar y comenzar cuestionario
                </button>
                <Link to="/mis-evaluaciones" className="boton-enlace-secundario">
                  Volver
                </Link>
              </div>
            </form>
          </section>
        ) : (
          <section className="panel-bloque" aria-label="Cuestionario en curso">
            <div className="cabecera-seccion">
              <div>
                <span className="codigo-pastilla">{itemActual?.instrumentoNombre}</span>
                <h1>{evaluacion.titulo}</h1>
              </div>
              <button
                type="button"
                className="boton-secundario"
                onClick={() => navigate('/mis-evaluaciones')}
              >
                Guardar y salir
              </button>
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

            <div className="barra-progreso-bloque">
              <div className="barra-progreso-texto">
                <span>
                  Ítem {indiceActual + 1} de {totalItems}
                </span>
                <span>
                  {totalRespondidos} de {totalItems} respondidos
                </span>
              </div>
              <div
                className="barra-progreso-pista"
                role="progressbar"
                aria-valuenow={totalRespondidos}
                aria-valuemin={0}
                aria-valuemax={totalItems}
              >
                <div
                  className="barra-progreso-relleno"
                  style={{
                    width: `${totalItems > 0 ? Math.round((totalRespondidos / totalItems) * 100) : 0}%`,
                  }}
                />
              </div>

              <div className="indice-items" aria-label="Navegador de ítems">
                {evaluacion.items.map((it, idx) => {
                  const respondido = evaluacion.respuestas.some((r) => r.itemId === it.id)
                  const esActual = idx === indiceActual
                  return (
                    <button
                      key={it.id}
                      type="button"
                      className={`pastilla-item ${esActual ? 'actual' : ''} ${respondido ? 'respondido' : ''}`}
                      onClick={() => irAItem(idx)}
                      aria-label={`Ir al ítem ${idx + 1}`}
                    >
                      {idx + 1}
                    </button>
                  )
                })}
              </div>
            </div>

            {!revisando && itemActual && (
              <div className="tarjeta-pregunta">
                <h2 className="enunciado-pregunta">
                  {indiceActual + 1}. {itemActual.enunciado}
                </h2>

                <div
                  className="lista-opciones-rendir"
                  role="radiogroup"
                  aria-label="Opciones de respuesta"
                >
                  {itemActual.opciones.map((op) => {
                    const seleccionada = respuestaActual?.opcionRespuestaId === op.id
                    return (
                      <button
                        key={op.id}
                        type="button"
                        role="radio"
                        aria-checked={seleccionada}
                        disabled={procesando}
                        className={
                          seleccionada ? 'boton-opcion-rendir seleccionada' : 'boton-opcion-rendir'
                        }
                        onClick={() => void seleccionarOpcion(itemActual.id, op.id)}
                      >
                        <span className="indicador-opcion">{op.orden}</span>
                        <span>{op.texto}</span>
                      </button>
                    )
                  })}
                </div>

                <div className="navegacion-pregunta">
                  <button
                    type="button"
                    className="boton-secundario"
                    disabled={indiceActual === 0 || procesando}
                    onClick={() => irAItem(indiceActual - 1)}
                  >
                    Anterior
                  </button>

                  {indiceActual < totalItems - 1 && (
                    <button
                      type="button"
                      className="boton-secundario"
                      disabled={procesando}
                      onClick={() => irAItem(indiceActual + 1)}
                    >
                      Siguiente
                    </button>
                  )}
                </div>
              </div>
            )}

            {revisando ? (
              <section className="revision-respuestas" aria-label="Revisión antes del envío">
                <h2 className="inicio-subtitulo">Revisá tus respuestas antes de enviar</h2>
                <ol className="lista-revision">
                  {evaluacion.items.map((it, idx) => {
                    const respuesta = evaluacion.respuestas.find((r) => r.itemId === it.id)
                    const opcion = it.opciones.find((o) => o.id === respuesta?.opcionRespuestaId)
                    return (
                      <li key={it.id} className="fila-revision">
                        <div>
                          <p className="enunciado-revision">{it.enunciado}</p>
                          <p className="texto-secundario">
                            Tu respuesta: <strong>{opcion?.texto ?? 'Sin responder'}</strong>
                          </p>
                        </div>
                        <button
                          type="button"
                          className="boton-secundario"
                          onClick={() => irAItem(idx)}
                          aria-label={`Cambiar la respuesta del ítem ${idx + 1}`}
                        >
                          Cambiar
                        </button>
                      </li>
                    )
                  })}
                </ol>
                <p className="aviso-envio" role="note">
                  Al confirmar, la evaluación se envía y se corrige. Después ya no vas a poder
                  modificar tus respuestas.
                </p>
                <div className="pie-envio-evaluacion">
                  <button
                    type="button"
                    className="boton-secundario"
                    disabled={procesando}
                    onClick={() => setRevisando(false)}
                  >
                    Volver a las preguntas
                  </button>
                  <button
                    type="button"
                    className="boton-primario"
                    disabled={!todosRespondidos || procesando}
                    onClick={() => void manejarEnvioFinal()}
                  >
                    Confirmar envío definitivo
                  </button>
                </div>
              </section>
            ) : (
              <div className="pie-envio-evaluacion">
                <p className="texto-secundario">
                  {todosRespondidos
                    ? 'Ya respondiste todos los ítems. Revisá tus respuestas antes de enviar la evaluación.'
                    : `Faltan responder ${totalItems - totalRespondidos} ítem(s) para habilitar el envío final. Tus respuestas se guardan al elegirlas: podés salir y retomar más tarde.`}
                </p>
                <button
                  type="button"
                  className="boton-primario"
                  disabled={!todosRespondidos || procesando}
                  onClick={() => setRevisando(true)}
                >
                  Revisar y enviar
                </button>
              </div>
            )}
          </section>
        )}
      </main>
    </div>
  )
}
