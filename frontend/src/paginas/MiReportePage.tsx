import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { obtenerMiReporte, type ReporteCandidatoDto } from '../api/ia'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'long' })

/** IA-07 / RF-11, RNF-02: reporte devolutivo del candidato. Solo se muestra revisado; la API da 404 si no. */
export function MiReportePage() {
  const { id = '' } = useParams()
  const { sesion } = useSesion()
  const [reporte, setReporte] = useState<ReporteCandidatoDto | null>(null)
  const [cargando, setCargando] = useState(true)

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
              <button type="button" className="boton-secundario" onClick={() => window.print()}>
                Descargar / imprimir (guardar como PDF)
              </button>
            </div>
          </article>
        )}
      </main>
    </div>
  )
}
