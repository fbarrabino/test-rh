import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError } from '../api/auth'
import { obtenerPerfilEvaluacion, type PerfilEvaluacionDto } from '../api/psicometria'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { GraficoPerfil } from '../componentes/GraficoPerfil'
import { useSesion } from '../sesion/Sesion'

function mensajesDeError(e: unknown): string[] {
  if (!(e instanceof ApiError)) return ['Ocurrió un error inesperado. Intentá de nuevo en unos minutos.']
  if (e.status === 409) return ['La evaluación todavía no está corregida: el perfil se calcula sobre puntajes ya corregidos.']
  if (e.status === 404) return ['No encontramos esta evaluación o no tenés acceso a ella.']
  return e.mensajes
}

const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'long', timeStyle: 'short' })

/** EVA-08: perfil calculado vs. perfil requerido (RF-06) y panel de validez del protocolo (RF-07). */
export function PerfilEvaluacionPage() {
  const { id = '' } = useParams()
  const { sesion } = useSesion()
  const [perfil, setPerfil] = useState<PerfilEvaluacionDto | null>(null)
  const [errores, setErrores] = useState<string[]>([])

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    obtenerPerfilEvaluacion(sesion.token, id)
      .then((p) => vigente && setPerfil(p))
      .catch((e: unknown) => vigente && setErrores(mensajesDeError(e)))
    return () => {
      vigente = false
    }
  }, [sesion, id])

  if (!sesion) return null

  const contar = (estado: string) => perfil?.dimensiones.filter((d) => d.estado === estado).length ?? 0
  const marcados = perfil?.validez.filter((v) => v.marcado) ?? []

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <p>
          <Link to="/evaluaciones">← Volver a evaluaciones</Link>
        </p>

        <div className="inicio-bienvenida">
          <h1>Perfil vs. perfil requerido</h1>
          <p>
            Cada barra ubica el percentil del candidato en una escala de 0 a 100; la franja muestra el rango que
            requiere el puesto.
            {perfil && <> Evaluación corregida el {formatoFecha.format(new Date(perfil.fechaCorreccion))}.</>}
          </p>
        </div>

        <aside className="inicio-principio" aria-label="Principio rector">
          <strong>Principio rector:</strong> el contraste muestra coincidencias, brechas y aspectos a profundizar
          para preparar la entrevista. No es un veredicto: decide el reclutador.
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

        {!perfil && errores.length === 0 && <p>Cargando perfil...</p>}

        {perfil && (
          <>
            <section className="panel-bloque" aria-label="Contraste con el perfil requerido">
              <h2 className="inicio-subtitulo">Contraste con el perfil requerido</h2>
              <ul className="perfil-resumen" aria-label="Resumen del contraste">
                <li className="acento-esmeralda">{contar('Coincide')} dentro del rango</li>
                <li className="acento-coral">{contar('Brecha')} fuera del rango</li>
                <li className="acento-ambar">{contar('AProfundizar')} a profundizar</li>
              </ul>
              <GraficoPerfil dimensiones={perfil.dimensiones} />
            </section>

            <section className="panel-bloque" aria-label="Validez del protocolo">
              <h2 className="inicio-subtitulo">Validez del protocolo</h2>
              {marcados.length > 0 && (
                <div role="alert" className="aviso-versionado">
                  <strong>Protocolo marcado para revisión:</strong>{' '}
                  {marcados.length === 1 ? 'un detector superó' : `${marcados.length} detectores superaron`} su umbral.
                  Leé los resultados con cautela y revisalos con la profesional antes de la entrevista.
                </div>
              )}
              {perfil.validez.length === 0 ? (
                <p className="texto-secundario">Todavía no hay resultados de validez para esta evaluación.</p>
              ) : (
                <div className="tabla-contenedor">
                  <table className="tabla-puntajes" aria-label="Detectores de validez">
                    <thead>
                      <tr>
                        <th>Detector</th>
                        <th>Valor</th>
                        <th>Umbral</th>
                        <th>Resultado</th>
                        <th>Detalle</th>
                      </tr>
                    </thead>
                    <tbody>
                      {perfil.validez.map((v) => (
                        <tr key={v.detector}>
                          <td>
                            <strong>{v.detector}</strong>
                          </td>
                          <td>{v.valor}</td>
                          <td>{v.umbral}</td>
                          <td>{v.marcado ? 'Superó el umbral' : 'Dentro del umbral'}</td>
                          <td>{v.detalle}</td>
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
