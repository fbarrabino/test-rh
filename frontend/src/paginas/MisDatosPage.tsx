import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { ApiError } from '../api/auth'
import {
  crearSolicitudDerechos,
  exportarMisDatos,
  listarSolicitudesDerechos,
  TAMANO_PAGINA,
  type ExportacionDatosCandidatoDto,
  type SolicitudDerechosDto,
} from '../api/gestion'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'medium', timeStyle: 'short' })

function claseEstadoSolicitud(estado: string): string {
  if (estado === 'Pendiente') return 'pastilla-acento pastilla-ambar'
  if (estado === 'EnProceso') return 'pastilla-acento pastilla-cielo'
  if (estado === 'Resuelta') return 'pastilla-acento pastilla-esmeralda'
  if (estado === 'Rechazada') return 'pastilla-acento pastilla-coral'
  return 'pastilla-acento'
}

export function MisDatosPage() {
  const { sesion } = useSesion()
  const [exportacion, setExportacion] = useState<ExportacionDatosCandidatoDto | null>(null)
  const [solicitudes, setSolicitudes] = useState<SolicitudDerechosDto[]>([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [cargando, setCargando] = useState(true)
  const [errores, setErrores] = useState<string[]>([])
  const [mensajeExito, setMensajeExito] = useState<string | null>(null)

  const [tipo, setTipo] = useState<'Acceso' | 'Rectificacion' | 'Supresion'>('Acceso')
  const [observaciones, setObservaciones] = useState('')
  const [nombre, setNombre] = useState('')
  const [apellido, setApellido] = useState('')
  const [tipoDocumento, setTipoDocumento] = useState('')
  const [numeroDocumento, setNumeroDocumento] = useState('')
  const [telefono, setTelefono] = useState('')
  const [enviando, setEnviando] = useState(false)

  const recargarSolicitudes = useCallback(async (token: string, pagina: number) => {
    const res = await listarSolicitudesDerechos(token, pagina)
    setSolicitudes(res.items)
    setTotal(res.total)
    setPage(res.page)
  }, [])

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    Promise.all([exportarMisDatos(sesion.token), listarSolicitudesDerechos(sesion.token, 1)])
      .then(([datos, sols]) => {
        if (!vigente) return
        setExportacion(datos)
        setNombre(datos.nombre ?? '')
        setApellido(datos.apellido ?? '')
        setTipoDocumento(datos.tipoDocumento ?? '')
        setNumeroDocumento(datos.numeroDocumento ?? '')
        setTelefono(datos.telefono ?? '')
        setSolicitudes(sols.items)
        setTotal(sols.total)
        setPage(sols.page)
      })
      .catch((e) => {
        if (vigente) setErrores(e instanceof ApiError ? e.mensajes : ['No se pudieron cargar tus datos personales.'])
      })
      .finally(() => {
        if (vigente) setCargando(false)
      })
    return () => {
      vigente = false
    }
  }, [sesion])

  if (!sesion) return null

  const totalPaginas = Math.max(1, Math.ceil(total / TAMANO_PAGINA))

  function descargarJson() {
    if (!exportacion) return
    const blob = new Blob([JSON.stringify(exportacion, null, 2)], { type: 'application/json' })
    const url = URL.createObjectURL(blob)
    const enlace = document.createElement('a')
    enlace.href = url
    enlace.download = 'mis-datos-personales.json'
    enlace.click()
    URL.revokeObjectURL(url)
  }

  async function manejarSolicitud(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion) return
    setErrores([])
    setMensajeExito(null)

    if (tipo === 'Rectificacion' && (!nombre.trim() || !apellido.trim())) {
      setErrores(['Para rectificar tus datos debés completar nombre y apellido.'])
      return
    }
    if (tipo === 'Rectificacion' && Boolean(tipoDocumento.trim()) !== Boolean(numeroDocumento.trim())) {
      setErrores(['Si informás documento, debés indicar tanto el tipo (DNI o CUIL) como el número.'])
      return
    }

    setEnviando(true)
    try {
      await crearSolicitudDerechos(sesion.token, {
        tipo,
        observaciones: observaciones.trim() || undefined,
        rectificacion:
          tipo === 'Rectificacion'
            ? {
                nombre: nombre.trim(),
                apellido: apellido.trim(),
                tipoDocumento: tipoDocumento.trim() || undefined,
                numeroDocumento: numeroDocumento.trim() || undefined,
                telefono: telefono.trim() || undefined,
              }
            : undefined,
      })
      setObservaciones('')
      setMensajeExito('Solicitud registrada. Podés seguir su estado y el plazo de respuesta en esta página.')
      await recargarSolicitudes(sesion.token, 1)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo registrar la solicitud.'])
    } finally {
      setEnviando(false)
    }
  }

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="inicio-bienvenida">
          <h1>Privacidad y mis datos</h1>
          <p>
            Consultá y descargá la información asociada a tu perfil, revisá tus consentimientos y
            gestioná solicitudes de acceso, rectificación o supresión de datos.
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

        <section className="panel-bloque" aria-label="Resumen de datos personales">
          <div className="abm-cabecera">
            <h2 className="inicio-subtitulo">Resumen de datos almacenados</h2>
            <button
              type="button"
              className="boton-primario boton-chico"
              disabled={!exportacion}
              onClick={descargarJson}
            >
              Descargar copia en JSON
            </button>
          </div>

          {cargando || !exportacion ? (
            <p className="texto-secundario">Cargando resumen...</p>
          ) : (
            <div className="formulario-tres-columnas">
              <div>
                <strong>Identidad</strong>
                <p className="texto-secundario">
                  {[exportacion.apellido, exportacion.nombre].filter(Boolean).join(', ') || 'Sin completar'}
                </p>
                <p className="texto-secundario">{exportacion.email}</p>
              </div>
              <div>
                <strong>Contacto y documento</strong>
                <p className="texto-secundario">
                  {[exportacion.tipoDocumento, exportacion.numeroDocumento].filter(Boolean).join(' ') || 'Sin documento'}
                </p>
                <p className="texto-secundario">{exportacion.telefono ?? 'Sin teléfono'}</p>
              </div>
              <div>
                <strong>Registros vinculados</strong>
                <p className="texto-secundario">
                  Consentimientos: {exportacion.consentimientos.length} · Postulaciones:{' '}
                  {exportacion.postulaciones.length} · Evaluaciones: {exportacion.evaluaciones.length}
                </p>
              </div>
            </div>
          )}
        </section>

        <section className="panel-bloque" aria-label="Nueva solicitud sobre mis datos">
          <h2 className="inicio-subtitulo">Nueva solicitud</h2>
          <form onSubmit={manejarSolicitud} className="formulario">
            <div className="formulario-tres-columnas">
              <div className="campo">
                <label htmlFor="sol-tipo">Tipo de solicitud</label>
                <select
                  id="sol-tipo"
                  className="campo-select"
                  value={tipo}
                  onChange={(e) => setTipo(e.target.value as 'Acceso' | 'Rectificacion' | 'Supresion')}
                >
                  <option value="Acceso">Acceso a mis datos</option>
                  <option value="Rectificacion">Rectificación de datos</option>
                  <option value="Supresion">Supresión por anonimización</option>
                </select>
              </div>
              <div className="campo">
                <label htmlFor="sol-obs">Motivo o aclaración (opcional)</label>
                <input
                  id="sol-obs"
                  type="text"
                  placeholder="Detalle breve de tu pedido"
                  value={observaciones}
                  onChange={(e) => setObservaciones(e.target.value)}
                />
              </div>
            </div>

            {tipo === 'Supresion' && (
              <div className="aviso-versionado">
                La supresión se ejecuta mediante anonimización irreversible: se eliminan tus datos
                identificatorios y se deshabilita el acceso a la cuenta, preservando métricas estadísticas
                sin vínculo con tu identidad.
              </div>
            )}

            {tipo === 'Rectificacion' && (
              <div className="formulario-tres-columnas">
                <div className="campo">
                  <label htmlFor="rect-nombre">Nombre</label>
                  <input
                    id="rect-nombre"
                    type="text"
                    value={nombre}
                    onChange={(e) => setNombre(e.target.value)}
                    required
                  />
                </div>
                <div className="campo">
                  <label htmlFor="rect-apellido">Apellido</label>
                  <input
                    id="rect-apellido"
                    type="text"
                    value={apellido}
                    onChange={(e) => setApellido(e.target.value)}
                    required
                  />
                </div>
                <div className="campo">
                  <label htmlFor="rect-tdoc">Tipo de documento</label>
                  <select
                    id="rect-tdoc"
                    className="campo-select"
                    value={tipoDocumento}
                    onChange={(e) => setTipoDocumento(e.target.value)}
                  >
                    <option value="">Sin especificar</option>
                    <option value="DNI">DNI</option>
                    <option value="CUIL">CUIL</option>
                  </select>
                </div>
                <div className="campo">
                  <label htmlFor="rect-ndoc">Número de documento</label>
                  <input
                    id="rect-ndoc"
                    type="text"
                    value={numeroDocumento}
                    onChange={(e) => setNumeroDocumento(e.target.value)}
                  />
                </div>
                <div className="campo">
                  <label htmlFor="rect-tel">Teléfono</label>
                  <input
                    id="rect-tel"
                    type="text"
                    value={telefono}
                    onChange={(e) => setTelefono(e.target.value)}
                  />
                </div>
              </div>
            )}

            <div>
              <button type="submit" className="boton-primario boton-chico" disabled={enviando}>
                {enviando ? 'Enviando...' : 'Enviar solicitud'}
              </button>
            </div>
          </form>
        </section>

        <section className="panel-bloque" aria-label="Historial de solicitudes">
          <h2 className="inicio-subtitulo">Mis solicitudes registradas ({total})</h2>
          {solicitudes.length === 0 ? (
            <p className="texto-secundario">Aún no registraste solicitudes.</p>
          ) : (
            <div className="tabla-contenedor">
              <table className="tabla-puntajes">
                <thead>
                  <tr>
                    <th>Tipo</th>
                    <th>Estado</th>
                    <th>Solicitada</th>
                    <th>Vencimiento de respuesta</th>
                    <th>Observaciones</th>
                  </tr>
                </thead>
                <tbody>
                  {solicitudes.map((s) => (
                    <tr key={s.id}>
                      <td>{s.tipo}</td>
                      <td>
                        <span className={claseEstadoSolicitud(s.estado)}>{s.estado}</span>
                      </td>
                      <td>{formatoFecha.format(new Date(s.fechaSolicitud))}</td>
                      <td>{formatoFecha.format(new Date(s.fechaVencimientoLegal))}</td>
                      <td>{s.observaciones || '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          {totalPaginas > 1 && (
            <div className="abm-paginacion">
              <button
                type="button"
                className="boton-secundario boton-chico"
                disabled={page <= 1}
                onClick={() => recargarSolicitudes(sesion.token, page - 1)}
              >
                Anterior
              </button>
              <span className="texto-secundario">
                Página {page} de {totalPaginas}
              </span>
              <button
                type="button"
                className="boton-secundario boton-chico"
                disabled={page >= totalPaginas}
                onClick={() => recargarSolicitudes(sesion.token, page + 1)}
              >
                Siguiente
              </button>
            </div>
          )}
        </section>
      </main>
    </div>
  )
}
