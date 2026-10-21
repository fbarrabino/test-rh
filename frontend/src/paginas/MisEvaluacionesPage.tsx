import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { ApiError } from '../api/auth'
import { listarMisEvaluaciones, type EvaluacionCandidatoResumenDto } from '../api/psicometria'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

function etiquetaEstado(estado: string): string {
  if (estado === 'Asignada') return 'Pendiente de inicio'
  if (estado === 'EnCurso') return 'En curso'
  if (estado === 'Corregida' || estado === 'Completada') return 'Finalizada'
  return estado
}

export function MisEvaluacionesPage() {
  const { sesion } = useSesion()
  const [evaluaciones, setEvaluaciones] = useState<EvaluacionCandidatoResumenDto[]>([])
  const [cargando, setCargando] = useState(true)
  const [errores, setErrores] = useState<string[]>([])

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    listarMisEvaluaciones(sesion.token)
      .then((lista) => {
        if (vigente) setEvaluaciones(lista)
      })
      .catch((e) => {
        if (vigente) {
          setErrores(
            e instanceof ApiError ? e.mensajes : ['No se pudieron cargar tus evaluaciones.'],
          )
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

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="inicio-bienvenida">
          <h1>Mis evaluaciones asignadas</h1>
          <p>
            Podés responder a tu ritmo desde cualquier dispositivo. Tus respuestas se guardan ítem
            por ítem para que puedas pausar y retomar la sesión cuando lo necesites.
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

        <section aria-label="Listado de evaluaciones del candidato">
          {cargando ? (
            <p>Cargando tus evaluaciones...</p>
          ) : evaluaciones.length === 0 ? (
            <article className="inicio-tarjeta">
              <h3>No tenés evaluaciones pendientes</h3>
              <p>
                Cuando el equipo de selección te asigne una batería o cuestionario psicométrico, lo
                vas a encontrar en esta sección listo para comenzar.
              </p>
            </article>
          ) : (
            <div className="inicio-grilla">
              {evaluaciones.map((ev) => {
                const finalizada = ev.estado === 'Corregida' || ev.estado === 'Completada'
                return (
                  <article key={ev.id} className="inicio-tarjeta">
                    <div className="inicio-tarjeta-cabecera">
                      <h3>{ev.titulo}</h3>
                      <span
                        className={
                          finalizada
                            ? 'inicio-tarjeta-estado estado-activo'
                            : 'inicio-tarjeta-estado'
                        }
                      >
                        {etiquetaEstado(ev.estado)}
                      </span>
                    </div>

                    <p>
                      Cuestionarios incluidos: <strong>{ev.instrumentos.join(', ')}</strong>
                    </p>
                    <p>
                      Progreso:{' '}
                      <strong>
                        {ev.itemsRespondidos} de {ev.totalItems} ítems respondidos
                      </strong>
                    </p>

                    <div className="inicio-tarjeta-pie">
                      {!finalizada ? (
                        <Link to={`/mis-evaluaciones/${ev.id}`} className="boton-enlace">
                          {ev.estado === 'Asignada' ? 'Comenzar evaluación' : 'Retomar evaluación'}
                        </Link>
                      ) : (
                        <span className="texto-completado">
                          Evaluación enviada correctamente
                        </span>
                      )}
                    </div>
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
