import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { ApiError } from '../api/auth'
import {
  desbloquearEvaluacionPorCodigo,
  listarMisEvaluaciones,
  type EvaluacionCandidatoResumenDto,
} from '../api/psicometria'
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
  const [mensajeExito, setMensajeExito] = useState<string | null>(null)
  const [codigoIngreso, setCodigoIngreso] = useState('')
  const [desbloqueando, setDesbloqueando] = useState(false)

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

  async function manejarDesbloqueo(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion) return
    setErrores([])
    setMensajeExito(null)

    const limpio = codigoIngreso.trim().toUpperCase()
    if (!limpio) {
      setErrores(['Ingresá el código de acceso que te compartió el reclutador.'])
      return
    }

    setDesbloqueando(true)
    try {
      const desbloqueada = await desbloquearEvaluacionPorCodigo(sesion.token, limpio)
      setEvaluaciones((prev) => {
        const sinEsta = prev.filter((e) => e.id !== desbloqueada.id)
        return [desbloqueada, ...sinEsta]
      })
      setCodigoIngreso('')
      setMensajeExito(
        `¡Evaluación "${desbloqueada.titulo}" desbloqueada! Ya podés comenzar a responderla.`,
      )
    } catch (e) {
      setErrores(
        e instanceof ApiError ? e.mensajes : ['No se pudo desbloquear la evaluación con ese código.'],
      )
    } finally {
      setDesbloqueando(false)
    }
  }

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

        {mensajeExito && (
          <div role="status" className="aviso-exito">
            {mensajeExito}
          </div>
        )}

        <section className="panel-bloque" aria-label="Desbloquear evaluación con código">
          <div>
            <h2 className="inicio-subtitulo">¿Tenés un código de evaluación?</h2>
            <p className="texto-secundario">
              Si el equipo de selección te compartió el código de un cuestionario o batería (por
              ejemplo <strong>CPS-FICT</strong>), ingresalo acá para habilitar el test en tu cuenta.
            </p>
          </div>

          <form className="fila-desbloqueo" onSubmit={manejarDesbloqueo} noValidate>
            <div className="campo campo-codigo-desbloqueo">
              <label htmlFor="codigo-evaluacion">Código de acceso al test</label>
              <div className="campo-control">
                <input
                  id="codigo-evaluacion"
                  type="text"
                  placeholder="Ej. CPS-FICT"
                  value={codigoIngreso}
                  onChange={(e) => setCodigoIngreso(e.target.value.toUpperCase())}
                />
              </div>
            </div>
            <button type="submit" className="boton-primario" disabled={desbloqueando}>
              Desbloquear test
            </button>
          </form>
        </section>

        <section aria-label="Listado de evaluaciones del candidato">
          <h2 className="inicio-subtitulo">Tus cuestionarios habilitados ({evaluaciones.length})</h2>
          {cargando ? (
            <p>Cargando tus evaluaciones...</p>
          ) : evaluaciones.length === 0 ? (
            <article className="inicio-tarjeta">
              <h3>No tenés evaluaciones pendientes</h3>
              <p>
                Podés desbloquear un test ingresando el código arriba o esperar a que el equipo de
                selección te asigne una evaluación directamente.
              </p>
            </article>
          ) : (
            <div className="inicio-grilla">
              {evaluaciones.map((ev) => {
                const finalizada = ev.estado === 'Corregida' || ev.estado === 'Completada'
                const acento = finalizada
                  ? 'esmeralda'
                  : ev.estado === 'EnCurso'
                    ? 'cielo'
                    : 'turquesa'
                return (
                  <article key={ev.id} className={`inicio-tarjeta acento-${acento}`}>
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
                        <>
                          <span className="texto-completado">
                            Evaluación enviada correctamente
                          </span>
                          <Link to={`/mis-evaluaciones/${ev.id}/reporte`} className="boton-enlace-secundario">
                            Mi reporte
                          </Link>
                        </>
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
