import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError } from '../api/auth'
import {
  obtenerPerfilEvaluacion,
  obtenerValidezEvaluacion,
  type PerfilEvaluacionDto,
  type ResultadoValidezDto,
  type ValidezEvaluacionDto,
} from '../api/psicometria'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { aspectosAProfundizar, claveDimension, ORDEN_POSICIONES, POSICIONES, posicionDe } from '../componentes/contrastePerfil'
import { GraficoPerfil, TablaPerfil } from '../componentes/GraficoPerfil'
import { useSesion } from '../sesion/Sesion'

function mensajesDeError(e: unknown): string[] {
  if (!(e instanceof ApiError)) return ['Ocurrió un error inesperado. Intentá de nuevo en unos minutos.']
  if (e.status === 409) return ['La evaluación todavía no está corregida: el perfil se calcula sobre puntajes ya corregidos.']
  if (e.status === 404) return ['No encontramos esta evaluación o no tenés acceso a ella.']
  return e.mensajes
}

const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'long', timeStyle: 'short' })

/** Nombres legibles de los códigos de detector de EVA-05 (CodigosDetectorValidez). Un código nuevo se muestra tal cual. */
const DETECTORES: Record<string, string> = {
  DESEABILIDAD_SOCIAL: 'Deseabilidad social',
  LATENCIA: 'Latencia de respuesta',
  PATRON_MECANICO: 'Patrón mecánico de respuesta',
  CONSISTENCIA_INTERNA: 'Consistencia interna',
}

const NO_EVALUABLE = 'No evaluable:'

function resultadoDetector(r: ResultadoValidezDto) {
  if (r.marcado) return { icono: '⚑', texto: 'Superó el umbral: para revisión profesional' }
  if (r.detalle.includes(NO_EVALUABLE)) return { icono: '–', texto: 'No evaluable' }
  return { icono: '✓', texto: 'Dentro del umbral' }
}

/** EVA-08: perfil calculado vs. perfil requerido (RF-06) y panel de validez del protocolo (RF-07). */
export function PerfilEvaluacionPage() {
  const { id = '' } = useParams()
  const { sesion } = useSesion()
  const [perfil, setPerfil] = useState<PerfilEvaluacionDto | null>(null)
  const [errores, setErrores] = useState<string[]>([])
  const [validez, setValidez] = useState<ValidezEvaluacionDto | null>(null)
  const [erroresValidez, setErroresValidez] = useState<string[]>([])

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    obtenerPerfilEvaluacion(sesion.token, id)
      .then((p) => vigente && setPerfil(p))
      .catch((e: unknown) => vigente && setErrores(mensajesDeError(e)))
    if (sesion.usuario.rol !== 'Empresa') {
      obtenerValidezEvaluacion(sesion.token, id)
        .then((v) => vigente && setValidez(v))
        .catch((e: unknown) => vigente && setErroresValidez(mensajesDeError(e)))
    }
    return () => {
      vigente = false
    }
  }, [sesion, id])

  if (!sesion) return null

  const contar = (posicion: string) => perfil?.dimensiones.filter((d) => posicionDe(d) === posicion).length ?? 0
  const aspectos = perfil ? aspectosAProfundizar(perfil.dimensiones) : []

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
            Cada dimensión ubica el percentil del candidato en una escala de 0 a 100 frente al rango que requiere el
            puesto.
            {perfil && <> Evaluación corregida el {formatoFecha.format(new Date(perfil.fechaCorreccion))}.</>}
          </p>
        </div>

        <aside className="inicio-principio" aria-label="Principio rector">
          <strong>La decisión es del reclutador.</strong> El contraste muestra coincidencias, brechas y aspectos a
          profundizar para preparar la entrevista; no es un veredicto sobre la persona.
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
                {ORDEN_POSICIONES.map((p) => (
                  <li key={p} className={`acento-${POSICIONES[p].acento}`}>
                    <span aria-hidden="true">{POSICIONES[p].icono}</span> {POSICIONES[p].texto}: {contar(p)}
                  </li>
                ))}
              </ul>
              <GraficoPerfil dimensiones={perfil.dimensiones} />
              <h3 className="perfil-subtitulo">Tabla equivalente</h3>
              <TablaPerfil dimensiones={perfil.dimensiones} />
            </section>

            <section className="panel-bloque" aria-label="Aspectos a profundizar">
              <h2 className="inicio-subtitulo">Aspectos a profundizar en la entrevista</h2>
              {aspectos.length === 0 ? (
                <p className="texto-secundario">No hay brechas ni dimensiones señaladas para profundizar.</p>
              ) : (
                <>
                  <p className="texto-secundario">Ordenados de mayor a menor brecha respecto del rango requerido.</p>
                  <ol className="perfil-aspectos" aria-label="Aspectos a profundizar">
                    {aspectos.map((a) => (
                      <li key={claveDimension(a.dimension)}>
                        <strong>{a.dimension.dimensionNombre}</strong>: {a.texto}
                      </li>
                    ))}
                  </ol>
                </>
              )}
            </section>
          </>
        )}

        {errores.length === 0 && sesion.usuario.rol !== 'Empresa' && (
        <section className="panel-bloque" aria-label="Validez del protocolo">
          <h2 className="inicio-subtitulo">Validez del protocolo</h2>
          {erroresValidez.length > 0 && (
            <div role="alert" className="aviso-error">
              <ul>
                {erroresValidez.map((m) => (
                  <li key={m}>{m}</li>
                ))}
              </ul>
            </div>
          )}
          {!validez && erroresValidez.length === 0 && <p>Cargando validez...</p>}
          {validez?.tieneMarcasValidez && (
            <div role="alert" className="aviso-versionado">
              <strong>
                <span aria-hidden="true">⚑ </span>Protocolo marcado para revisión profesional:
              </strong>{' '}
              {validez.resultados.filter((r) => r.marcado).length === 1
                ? 'un detector superó su umbral.'
                : `${validez.resultados.filter((r) => r.marcado).length} detectores superaron su umbral.`}{' '}
              Revisá los resultados con la profesional antes de la entrevista.
            </div>
          )}
          {validez && validez.resultados.length === 0 && (
            <p className="texto-secundario">Todavía no hay resultados de validez para esta evaluación.</p>
          )}
          {validez && validez.resultados.length > 0 && (
            <div className="tabla-contenedor">
              <table className="tabla-puntajes" aria-label="Detectores de validez">
                <thead>
                  <tr>
                    <th scope="col">Detector</th>
                    <th scope="col">Resultado</th>
                    <th scope="col">Valor</th>
                    <th scope="col">Umbral</th>
                    <th scope="col">Detalle</th>
                  </tr>
                </thead>
                <tbody>
                  {validez.resultados.map((r, i) => {
                    const res = resultadoDetector(r)
                    return (
                      <tr key={`${r.detector}-${i}`} className={r.marcado ? 'fila-marcada' : undefined}>
                        <th scope="row">{DETECTORES[r.detector] ?? r.detector}</th>
                        <td>
                          <span aria-hidden="true">{res.icono}</span> {res.texto}
                        </td>
                        <td>{r.valor}</td>
                        <td>{r.umbral}</td>
                        <td>{r.detalle}</td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          )}
          {validez && <p className="texto-secundario">{validez.aviso}</p>}
        </section>
        )}
      </main>
    </div>
  )
}
