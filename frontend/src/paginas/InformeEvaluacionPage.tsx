import { useEffect, useRef, useState } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError } from '../api/auth'
import { generarInforme, obtenerInforme, type InformeDto } from '../api/ia'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

export const LIMITE_ESPERA_MS = 30_000
const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'long', timeStyle: 'short' })

export const LEYENDA_NO_VEREDICTO =
  'Este informe lo elabora un sistema de asistencia con IA: evidencia y explica, pero no emite veredictos ni recomienda contratar o descartar. La decisión es del reclutador.'

function Lista({ titulo, items }: { titulo: string; items: string[] }) {
  if (items.length === 0) return null
  return (
    <section className="informe-bloque">
      <h3>{titulo}</h3>
      <ul>{items.map((i) => <li key={i}>{i}</li>)}</ul>
    </section>
  )
}

/** IA-07 / RF-09, RF-10: informe de perfil asistido por IA (C-7), con modo degradado si la IA no está disponible. */
export function InformeEvaluacionPage() {
  const { id = '' } = useParams()
  const { sesion } = useSesion()
  const [informe, setInforme] = useState<InformeDto | null>(null)
  const [cargando, setCargando] = useState(true)
  const [errorCarga, setErrorCarga] = useState(false)
  const [generando, setGenerando] = useState(false)
  const [segundos, setSegundos] = useState(0)
  const [falla, setFalla] = useState<'iaNoDisponible' | 'tiempo' | 'otro' | null>(null)
  const enCurso = useRef(false)

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    obtenerInforme(sesion.token, id)
      .then((i) => vigente && setInforme(i))
      .catch(() => vigente && setErrorCarga(true))
      .finally(() => vigente && setCargando(false))
    return () => {
      vigente = false
    }
  }, [sesion, id])

  useEffect(() => {
    if (!generando) return
    const t = setInterval(() => setSegundos((s) => s + 1), 1000)
    return () => clearInterval(t)
  }, [generando])

  if (!sesion) return null

  async function generar() {
    if (enCurso.current || !sesion) return
    enCurso.current = true
    setGenerando(true)
    setSegundos(0)
    setFalla(null)
    const control = new AbortController()
    let agotado = false
    const temporizador = setTimeout(() => {
      agotado = true
      control.abort()
    }, LIMITE_ESPERA_MS)
    try {
      setInforme(await generarInforme(sesion.token, id, control.signal))
    } catch (e) {
      if (agotado) setFalla('tiempo')
      else if (e instanceof ApiError && e.status === 503) setFalla('iaNoDisponible')
      else setFalla('otro')
    } finally {
      clearTimeout(temporizador)
      enCurso.current = false
      setGenerando(false)
    }
  }

  const c = informe?.contenido
  const hayInforme = informe?.estado === 'Generado' && c
  const textoBoton = generando ? 'Generando…' : hayInforme ? 'Regenerar informe' : falla || informe?.estado === 'NoDisponible' ? 'Reintentar' : 'Generar informe'

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />
      <main className="inicio-contenido">
        <div className="inicio-bienvenida no-imprimir">
          <h1>Informe de perfil (IA)</h1>
          <p><Link to="/evaluaciones">← Volver a evaluaciones</Link></p>
        </div>

        <p className="leyenda-ia" role="note">{LEYENDA_NO_VEREDICTO}</p>

        {cargando && <p>Cargando informe…</p>}
        {errorCarga && (
          <div role="alert" className="aviso-error">
            <p>No pudimos cargar el informe. El resto del sistema sigue disponible.</p>
          </div>
        )}

        {!cargando && !errorCarga && informe?.estado === 'Pendiente' && !falla && (
          <p role="status">Todavía no se generó el informe de esta evaluación.</p>
        )}
        {!cargando && !errorCarga && informe?.estado === 'NoDisponible' && !falla && (
          <div role="alert" className="aviso-error">
            <p>El informe no está disponible: el servicio de IA no respondió. La rendición, la corrección y el contraste con el puesto siguen operativos.</p>
          </div>
        )}
        {falla && (
          <div role="alert" className="aviso-error">
            <p>
              {falla === 'iaNoDisponible' && 'El servicio de IA no está disponible en este momento. Podés reintentar más tarde; el resto del sistema (rendición, corrección y contraste) sigue operativo.'}
              {falla === 'tiempo' && 'La generación superó los 30 segundos y se canceló. Probá de nuevo.'}
              {falla === 'otro' && 'Ocurrió un error al generar el informe. Intentá de nuevo en unos minutos.'}
            </p>
          </div>
        )}

        {!cargando && !errorCarga && (
          <div className="informe-acciones no-imprimir">
            <button type="button" className="boton-primario" onClick={generar} disabled={generando}>
              {textoBoton}
            </button>
            {generando && (
              <span role="status" className="informe-meta">
                Esperando a la IA… {segundos} s de {LIMITE_ESPERA_MS / 1000} s máx.
              </span>
            )}
          </div>
        )}

        {hayInforme && (
          <article aria-label="Informe generado">
            <p className="informe-meta">
              Generado el {formatoFecha.format(new Date(informe.fechaGeneracion ?? ''))} · Modelo {informe.modeloVersion}
            </p>
            <section className="informe-bloque">
              <h2>Resumen</h2>
              <p>{c.resumen}</p>
            </section>
            <section className="informe-bloque">
              <h2>Dimensiones</h2>
              <ul>{c.dimensiones.map((d) => <li key={d.codigo}><strong>{d.nombre}:</strong> {d.descripcion}</li>)}</ul>
            </section>
            <Lista titulo="Coincidencias con el perfil requerido" items={c.coincidencias} />
            <Lista titulo="Brechas" items={c.brechas} />
            <Lista titulo="Aspectos a profundizar" items={c.aspectosAProfundizar} />
            <Lista titulo="Guía de entrevista" items={informe.guiaEntrevista ?? []} />
          </article>
        )}
      </main>
    </div>
  )
}
