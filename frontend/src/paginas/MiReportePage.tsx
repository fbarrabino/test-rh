import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { descargarMiReporteTexto, obtenerMiReporte, type ReporteCandidatoDto } from '../api/ia'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'long' })

/** IA-07 / RF-11, RNF-02: reporte devolutivo del candidato. Solo se muestra revisado; la API da 404 si no. */
export function MiReportePage() {
  const { id = '' } = useParams()
  const { sesion } = useSesion()
  const [reporte, setReporte] = useState<ReporteCandidatoDto | null>(null)
  const [cargando, setCargando] = useState(true)
  const [descargando, setDescargando] = useState(false)
  const [errorDescarga, setErrorDescarga] = useState(false)

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    obtenerMiReporte(sesion.token, id)
      .then((r) => vigente && setReporte(r))
      .catch(() => vigente && setReporte(null))
      .finally(() => vigente && setCargando(false))
    return () => {
      vigente = false
    }
  }, [sesion, id])

  if (!sesion) return null

  async function descargarTxt() {
    if (!sesion || descargando) return
    setDescargando(true)
    setErrorDescarga(false)
    try {
      const { nombreArchivo, texto } = await descargarMiReporteTexto(sesion.token, id)
      const blob = new Blob([texto], { type: 'text/plain;charset=utf-8' })
      const url = URL.createObjectURL(blob)
      const enlace = document.createElement('a')
      enlace.href = url
      enlace.download = nombreArchivo
      document.body.appendChild(enlace)
      enlace.click()
      enlace.remove()
      URL.revokeObjectURL(url)
    } catch {
      setErrorDescarga(true)
    } finally {
      setDescargando(false)
    }
  }

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />
      <main className="inicio-contenido">
        <div className="inicio-bienvenida">
          <h1>Mi reporte</h1>
          <p className="no-imprimir"><Link to="/mis-evaluaciones">← Volver a mis evaluaciones</Link></p>
        </div>

        {cargando && <p>Cargando tu reporte…</p>}
        {!cargando && !reporte && (
          <p role="status" className="leyenda-ia">
            Tu reporte todavía está en revisión por una profesional. Cuando esté listo vas a poder verlo acá.
          </p>
        )}
        {reporte && (
          <article aria-label="Reporte devolutivo">
            <p className="leyenda-ia" role="note">{reporte.avisoIA}</p>
            <p className="informe-meta">Fecha: {formatoFecha.format(new Date(reporte.fechaGeneracion))}</p>
            <section className="informe-bloque">
              <h2>Tus fortalezas</h2>
              <ul>{reporte.contenido.fortalezas.map((f) => <li key={f}>{f}</li>)}</ul>
            </section>
            <section className="informe-bloque">
              <h2>Tu estilo de trabajo</h2>
              <p>{reporte.contenido.estiloDeTrabajo}</p>
            </section>
            <section className="informe-bloque">
              <h2>Roles afines</h2>
              <ul>{reporte.contenido.rolesAfines.map((r) => <li key={r}>{r}</li>)}</ul>
            </section>
            <div className="informe-acciones no-imprimir">
              <button type="button" className="boton-primario" onClick={descargarTxt} disabled={descargando}>
                {descargando ? 'Descargando…' : 'Descargar texto (.txt)'}
              </button>
              <button type="button" className="boton-secundario" onClick={() => window.print()}>
                Descargar / imprimir (guardar como PDF)
              </button>
            </div>
            {errorDescarga && (
              <p role="alert" className="aviso-error">
                No pudimos descargar el archivo de texto en este momento.
              </p>
            )}
          </article>
        )}
      </main>
    </div>
  )
}
