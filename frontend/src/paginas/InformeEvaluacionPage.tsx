import { useEffect, useRef, useState } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError } from '../api/auth'
import {
  generarInforme,
  generarReporteRevision,
  marcarReporteRevisado,
  obtenerInforme,
  obtenerReporteRevision,
  type InformeDto,
  type ReporteRevisionDto,
} from '../api/ia'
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

/** IA-07 / RF-09, RF-10, RF-11: informe de perfil con IA y revisión del reporte devolutivo (C-7). */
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

  const esAdmin = sesion?.usuario.rol === 'Administrador'
  const [reporte, setReporte] = useState<ReporteRevisionDto | null>(null)
  const [cargandoReporte, setCargandoReporte] = useState(
    () => sesion?.usuario.rol === 'Administrador',
  )
  const [generandoReporte, setGenerandoReporte] = useState(false)
  const [aprobandoReporte, setAprobandoReporte] = useState(false)
  const [fallaReporte, setFallaReporte] = useState<string | null>(null)
  const [mensajeReporte, setMensajeReporte] = useState<string | null>(null)

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    obtenerInforme(sesion.token, id)
      .then((i) => vigente && setInforme(i))
      .catch(() => vigente && setErrorCarga(true))
      .finally(() => vigente && setCargando(false))
    if (sesion.usuario.rol === 'Administrador') {
      obtenerReporteRevision(sesion.token, id)
        .then((r) => vigente && setReporte(r))
        .catch((e) => {
          if (vigente && e instanceof ApiError && e.status !== 404) {
            setFallaReporte('No pudimos consultar el reporte devolutivo.')
          }
        })
        .finally(() => vigente && setCargandoReporte(false))
    }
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

  async function generarReporte() {
    if (!sesion || generandoReporte) return
    setGenerandoReporte(true)
    setFallaReporte(null)
    setMensajeReporte(null)
    try {
      const r = await generarReporteRevision(sesion.token, id)
      setReporte(r)
      setMensajeReporte('Borrador de reporte devolutivo generado. Revisalo antes de habilitarlo.')
    } catch (e) {
      if (e instanceof ApiError && e.status === 503) {
        setFallaReporte('El servicio de IA no está disponible para generar el reporte devolutivo.')
      } else {
        setFallaReporte(
          e instanceof ApiError ? e.mensajes.join(' ') : 'No se pudo generar el reporte devolutivo.',
        )
      }
    } finally {
      setGenerandoReporte(false)
    }
  }

  async function aprobarReporte() {
    if (!sesion || aprobandoReporte) return
    setAprobandoReporte(true)
    setFallaReporte(null)
    setMensajeReporte(null)
    try {
      await marcarReporteRevisado(sesion.token, id)
      setReporte((prev) => (prev ? { ...prev, revisadoPorProfesional: true } : prev))
      setMensajeReporte('Reporte marcado como revisado y habilitado para el candidato.')
    } catch (e) {
      setFallaReporte(
        e instanceof ApiError ? e.mensajes.join(' ') : 'No se pudo marcar el reporte como revisado.',
      )
    } finally {
      setAprobandoReporte(false)
    }
  }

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

        {esAdmin && (
          <section className="panel-bloque" aria-label="Reporte devolutivo al candidato">
            <div className="cabecera-seccion">
              <div>
                <h2 className="inicio-subtitulo">Reporte devolutivo al candidato (RF-11)</h2>
                <p className="texto-secundario">
                  Generá el borrador de autoconocimiento y aprobalo para habilitar su visualización y descarga al candidato.
                </p>
              </div>
              {reporte && (
                <span
                  className={
                    reporte.revisadoPorProfesional
                      ? 'inicio-tarjeta-estado estado-activo'
                      : 'inicio-tarjeta-estado'
                  }
                >
                  {reporte.revisadoPorProfesional
                    ? 'Revisado y habilitado'
                    : 'Pendiente de revisión'}
                </span>
              )}
            </div>

            {fallaReporte && (
              <div role="alert" className="aviso-error">
                <p>{fallaReporte}</p>
              </div>
            )}
            {mensajeReporte && (
              <div role="status" className="aviso-exito">
                <p>{mensajeReporte}</p>
              </div>
            )}

            <div className="informe-acciones no-imprimir">
              <button
                type="button"
                className="boton-primario"
                onClick={generarReporte}
                disabled={generandoReporte || cargandoReporte}
              >
                {generandoReporte
                  ? 'Generando reporte…'
                  : reporte?.contenido
                    ? 'Regenerar reporte devolutivo'
                    : 'Generar reporte devolutivo'}
              </button>
              {reporte?.contenido && !reporte.revisadoPorProfesional && (
                <button
                  type="button"
                  className="boton-secundario"
                  onClick={aprobarReporte}
                  disabled={aprobandoReporte}
                >
                  {aprobandoReporte ? 'Aprobando…' : 'Aprobar y habilitar para el candidato'}
                </button>
              )}
            </div>

            {cargandoReporte ? (
              <p>Cargando estado del reporte devolutivo…</p>
            ) : !reporte ? (
              <p className="texto-secundario">
                Todavía no se generó el reporte devolutivo de esta evaluación.
              </p>
            ) : reporte.contenido ? (
              <article aria-label="Borrador de reporte devolutivo">
                <Lista titulo="Fortalezas" items={reporte.contenido.fortalezas} />
                <section className="informe-bloque">
                  <h3>Estilo de trabajo</h3>
                  <p>{reporte.contenido.estiloDeTrabajo}</p>
                </section>
                <Lista titulo="Roles afines" items={reporte.contenido.rolesAfines} />
              </article>
            ) : (
              <p className="texto-secundario">Estado del reporte: {reporte.estado}.</p>
            )}
          </section>
        )}
      </main>
    </div>
  )
}
