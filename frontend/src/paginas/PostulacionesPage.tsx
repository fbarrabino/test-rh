import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { ApiError } from '../api/auth'
import {
  cambiarEstadoPostulacion,
  crearCandidato,
  crearPostulacion,
  listarCandidatos,
  listarPostulaciones,
  listarPuestos,
  TAMANO_PAGINA,
  type CandidatoDto,
  type PostulacionDto,
  type PuestoDto,
} from '../api/gestion'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import {
  ESTADOS_POSTULACION_SIGUIENTES as ESTADOS_SIGUIENTES,
  ETIQUETAS_ESTADO_POSTULACION as ETIQUETAS_ESTADO,
} from '../sesion/postulaciones'
import { puedeGestionarEquipoEmpresa } from '../sesion/roles'
import { useSesion } from '../sesion/Sesion'

const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'medium' })

export function PostulacionesPage() {
  const { sesion } = useSesion()
  const [postulaciones, setPostulaciones] = useState<PostulacionDto[]>([])
  const [puestos, setPuestos] = useState<PuestoDto[]>([])
  const [candidatos, setCandidatos] = useState<CandidatoDto[]>([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [filtroPuestoId, setFiltroPuestoId] = useState('')
  const [filtroEstado, setFiltroEstado] = useState('')
  const [cargando, setCargando] = useState(true)
  const [errores, setErrores] = useState<string[]>([])
  const [mensajeExito, setMensajeExito] = useState<string | null>(null)

  // Alta
  const [modoAlta, setModoAlta] = useState<'existente' | 'nuevoCandidato'>('existente')
  const [puestoAltaId, setPuestoAltaId] = useState('')
  const [candidatoAltaId, setCandidatoAltaId] = useState('')
  const [nuevoNombre, setNuevoNombre] = useState('')
  const [nuevoApellido, setNuevoApellido] = useState('')
  const [nuevoEmail, setNuevoEmail] = useState('')
  const [nuevoTipoDoc, setNuevoTipoDoc] = useState('')
  const [nuevoNroDoc, setNuevoNroDoc] = useState('')
  const [nuevoTelefono, setNuevoTelefono] = useState('')
  const [guardando, setGuardando] = useState(false)

  const puedeElegirCandidato = sesion?.usuario.rol === 'Administrador' || sesion?.usuario.rol === 'Reclutador'

  const cargarLista = useCallback(
    async (token: string, pagina: number, puestoId = '', estado = '') => {
      const res = await listarPostulaciones(token, pagina, {
        puestoId: puestoId || undefined,
        estado: estado || undefined,
      })
      setPostulaciones(res.items)
      setTotal(res.total)
      setPage(res.page)
    },
    [],
  )

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    const pedidos: [
      Promise<{ items: PuestoDto[] }>,
      Promise<{ items: PostulacionDto[]; total: number; page: number }>,
      Promise<{ items: CandidatoDto[] }>,
    ] = [
      listarPuestos(sesion.token, 1, '', 100),
      listarPostulaciones(sesion.token, 1),
      puedeElegirCandidato ? listarCandidatos(sesion.token, 1, '', 100) : Promise.resolve({ items: [] }),
    ]

    Promise.all(pedidos)
      .then(([puestosPag, postPag, candsPag]) => {
        if (!vigente) return
        const activos = puestosPag.items.filter((p) => p.activo)
        setPuestos(activos)
        if (activos.length > 0) setPuestoAltaId(activos[0].id)
        setCandidatos(candsPag.items)
        if (candsPag.items.length > 0) setCandidatoAltaId(candsPag.items[0].id)
        else setModoAlta('nuevoCandidato')
        setPostulaciones(postPag.items)
        setTotal(postPag.total)
        setPage(postPag.page)
      })
      .catch((e) => {
        if (vigente) setErrores(e instanceof ApiError ? e.mensajes : ['No se pudieron cargar las postulaciones.'])
      })
      .finally(() => {
        if (vigente) setCargando(false)
      })
    return () => {
      vigente = false
    }
  }, [sesion, puedeElegirCandidato])

  if (!sesion) return null

  const totalPaginas = Math.max(1, Math.ceil(total / TAMANO_PAGINA))

  async function manejarAlta(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion) return
    setErrores([])
    setMensajeExito(null)

    setGuardando(true)
    try {
      if (modoAlta === 'existente') {
        if (!puestoAltaId) {
          setErrores([
            puestos.length === 0
              ? 'No hay puestos de empresa disponibles. Usá «Alta rápida de candidato + postulación» para registrar candidatos independientes.'
              : 'Seleccioná un puesto activo.',
          ])
          setGuardando(false)
          return
        }
        if (!candidatoAltaId) {
          setErrores(['Seleccioná un candidato existente o cambiá al alta con candidato nuevo.'])
          setGuardando(false)
          return
        }
        await crearPostulacion(sesion.token, { puestoId: puestoAltaId, candidatoId: candidatoAltaId })
        setMensajeExito('Postulación registrada correctamente.')
      } else {
        if (puestos.length > 0 && !puestoAltaId) {
          setErrores(['Seleccioná un puesto activo.'])
          setGuardando(false)
          return
        }
        if (Boolean(nuevoTipoDoc.trim()) !== Boolean(nuevoNroDoc.trim())) {
          setErrores(['Si informás documento, debés indicar tanto el tipo (DNI o CUIL) como el número.'])
          setGuardando(false)
          return
        }
        await crearCandidato(sesion.token, {
          nombre: nuevoNombre.trim(),
          apellido: nuevoApellido.trim(),
          email: nuevoEmail.trim(),
          tipoDocumento: nuevoTipoDoc.trim() || undefined,
          numeroDocumento: nuevoNroDoc.trim() || undefined,
          telefono: nuevoTelefono.trim() || undefined,
          puestoId: puestoAltaId || undefined,
        })
        setNuevoNombre('')
        setNuevoApellido('')
        setNuevoEmail('')
        setNuevoTipoDoc('')
        setNuevoNroDoc('')
        setNuevoTelefono('')
        const [cands] = await Promise.all([
          puedeElegirCandidato ? listarCandidatos(sesion.token, 1, '', 100) : Promise.resolve({ items: [] }),
        ])
        if (puedeElegirCandidato) {
          setCandidatos(cands.items)
        }
        setMensajeExito(
          puestoAltaId
            ? 'Candidato creado y vinculado al puesto en una misma operación.'
            : 'Candidato creado y vinculado a Puesto general (proceso independiente).',
        )
      }
      await cargarLista(sesion.token, 1, filtroPuestoId, filtroEstado)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo registrar la postulación.'])
    } finally {
      setGuardando(false)
    }
  }

  async function manejarCambioEstado(postulacion: PostulacionDto, nuevoEstado: string) {
    if (!sesion || !nuevoEstado) return
    setErrores([])
    setMensajeExito(null)
    try {
      await cambiarEstadoPostulacion(sesion.token, postulacion.id, nuevoEstado)
      setMensajeExito(`Estado actualizado a "${ETIQUETAS_ESTADO[nuevoEstado] ?? nuevoEstado}".`)
      await cargarLista(sesion.token, page, filtroPuestoId, filtroEstado)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo actualizar el estado de la postulación.'])
    }
  }

  async function manejarFiltro(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion) return
    setErrores([])
    await cargarLista(sesion.token, 1, filtroPuestoId, filtroEstado)
  }

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="cabecera-seccion">
          <div className="inicio-bienvenida">
            <h1>Postulaciones</h1>
            <p>
              Vinculá candidatos a puestos activos, registrá nuevas incorporaciones atómicas y
              actualizá la etapa del proceso.
            </p>
          </div>
          <div className="acciones-cabecera">
            <Link to="/tablero" className="boton-enlace-secundario boton-chico">
              Ver tablero consolidado
            </Link>
          </div>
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

        {puedeElegirCandidato && (
          <section className="panel-bloque" aria-label="Nueva postulación">
            <div className="abm-cabecera">
              <h2 className="inicio-subtitulo">Registrar postulación</h2>
              <div className="abm-botones">
                <button
                  type="button"
                  className={modoAlta === 'existente' ? 'boton-primario boton-chico' : 'boton-secundario boton-chico'}
                  onClick={() => setModoAlta('existente')}
                >
                  Candidato existente
                </button>
                <button
                  type="button"
                  className={modoAlta === 'nuevoCandidato' ? 'boton-primario boton-chico' : 'boton-secundario boton-chico'}
                  onClick={() => setModoAlta('nuevoCandidato')}
                >
                  Alta rápida de candidato + postulación
                </button>
              </div>
            </div>

            {!cargando && puestos.length === 0 && (
              <aside className="aviso-versionado" role="note">
                {puedeGestionarEquipoEmpresa(sesion.usuario) ? (
                  <>
                    Todavía no hay puestos activos creados. Podés crear uno desde{' '}
                    <Link to="/gestion/puestos">Gestión → Puestos</Link> o incorporar candidatos
                    directamente con <strong>«Alta rápida de candidato + postulación»</strong>.
                  </>
                ) : (
                  <>
                    Todavía no hay puestos activos asignados. Podés incorporar candidatos igualmente
                    con <strong>«Alta rápida de candidato + postulación»</strong> en{' '}
                    <em>Puesto general</em>.
                  </>
                )}
              </aside>
            )}

            <form onSubmit={manejarAlta} className="formulario">
              <div className="formulario-tres-columnas">
                <div className="campo">
                  <label htmlFor="post-puesto">Puesto activo</label>
                  <select
                    id="post-puesto"
                    className="campo-select"
                    value={puestoAltaId}
                    onChange={(e) => setPuestoAltaId(e.target.value)}
                  >
                    <option value="">
                      {puestos.length === 0 && modoAlta === 'nuevoCandidato'
                        ? 'Puesto general (sin empresa / proceso independiente)'
                        : 'Seleccionar puesto'}
                    </option>
                    {puestos.map((p) => (
                      <option key={p.id} value={p.id}>
                        {p.titulo} ({p.empresaRazonSocial})
                      </option>
                    ))}
                  </select>
                </div>

                {modoAlta === 'existente' && (
                  <div className="campo">
                    <label htmlFor="post-candidato">Candidato</label>
                    <select
                      id="post-candidato"
                      className="campo-select"
                      value={candidatoAltaId}
                      onChange={(e) => setCandidatoAltaId(e.target.value)}
                    >
                      <option value="">Seleccionar candidato</option>
                      {candidatos.map((c) => (
                        <option key={c.id} value={c.id}>
                          {[c.apellido, c.nombre].filter(Boolean).join(', ') || c.email} ({c.email})
                        </option>
                      ))}
                    </select>
                  </div>
                )}
              </div>

              {modoAlta === 'nuevoCandidato' && (
                <div className="formulario-tres-columnas">
                  <div className="campo">
                    <label htmlFor="cand-nombre">Nombre</label>
                    <input
                      id="cand-nombre"
                      type="text"
                      value={nuevoNombre}
                      onChange={(e) => setNuevoNombre(e.target.value)}
                      required
                    />
                  </div>
                  <div className="campo">
                    <label htmlFor="cand-apellido">Apellido</label>
                    <input
                      id="cand-apellido"
                      type="text"
                      value={nuevoApellido}
                      onChange={(e) => setNuevoApellido(e.target.value)}
                      required
                    />
                  </div>
                  <div className="campo">
                    <label htmlFor="cand-email">Correo electrónico</label>
                    <input
                      id="cand-email"
                      type="email"
                      value={nuevoEmail}
                      onChange={(e) => setNuevoEmail(e.target.value)}
                      required
                    />
                  </div>
                  <div className="campo">
                    <label htmlFor="cand-tdoc">Tipo de documento</label>
                    <select
                      id="cand-tdoc"
                      className="campo-select"
                      value={nuevoTipoDoc}
                      onChange={(e) => setNuevoTipoDoc(e.target.value)}
                    >
                      <option value="">Sin especificar</option>
                      <option value="DNI">DNI</option>
                      <option value="CUIL">CUIL</option>
                    </select>
                  </div>
                  <div className="campo">
                    <label htmlFor="cand-ndoc">Número de documento</label>
                    <input
                      id="cand-ndoc"
                      type="text"
                      value={nuevoNroDoc}
                      onChange={(e) => setNuevoNroDoc(e.target.value)}
                    />
                  </div>
                  <div className="campo">
                    <label htmlFor="cand-tel">Teléfono</label>
                    <input
                      id="cand-tel"
                      type="text"
                      value={nuevoTelefono}
                      onChange={(e) => setNuevoTelefono(e.target.value)}
                    />
                  </div>
                </div>
              )}

              <div>
                <button type="submit" className="boton-primario boton-chico" disabled={guardando}>
                  {guardando ? 'Guardando...' : 'Registrar postulación'}
                </button>
              </div>
            </form>
          </section>
        )}

        <section className="panel-bloque" aria-label="Listado de postulaciones">
          <form onSubmit={manejarFiltro} className="formulario-tres-columnas">
            <div className="campo">
              <label htmlFor="filtro-post-puesto">Filtrar por puesto</label>
              <select
                id="filtro-post-puesto"
                className="campo-select"
                value={filtroPuestoId}
                onChange={(e) => setFiltroPuestoId(e.target.value)}
              >
                <option value="">Todos</option>
                {puestos.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.titulo}
                  </option>
                ))}
              </select>
            </div>
            <div className="campo">
              <label htmlFor="filtro-post-estado">Filtrar por estado</label>
              <select
                id="filtro-post-estado"
                className="campo-select"
                value={filtroEstado}
                onChange={(e) => setFiltroEstado(e.target.value)}
              >
                <option value="">Todos</option>
                {Object.entries(ETIQUETAS_ESTADO).map(([k, v]) => (
                  <option key={k} value={k}>
                    {v}
                  </option>
                ))}
              </select>
            </div>
            <div className="abm-acciones">
              <button type="submit" className="boton-secundario boton-chico">
                Aplicar filtros
              </button>
            </div>
          </form>

          {cargando ? (
            <p className="texto-secundario">Cargando postulaciones...</p>
          ) : postulaciones.length === 0 ? (
            <p className="texto-secundario">No hay postulaciones registradas con los filtros aplicados.</p>
          ) : (
            <div className="tabla-contenedor">
              <table className="tabla-puntajes">
                <thead>
                  <tr>
                    <th>Candidato</th>
                    <th>Puesto</th>
                    <th>Estado</th>
                    <th>Alta</th>
                    <th>Avanzar estado / Agenda</th>
                  </tr>
                </thead>
                <tbody>
                  {postulaciones.map((p) => {
                    const siguientes = ESTADOS_SIGUIENTES[p.estado] ?? []
                    return (
                      <tr key={p.id}>
                        <td>
                          {sesion.usuario.rol !== 'Empresa' ? (
                            <Link to={`/candidatos/${p.candidatoId}`} className="enlace-candidato">
                              <strong>
                                {p.candidatoApellido}, {p.candidatoNombre}
                              </strong>
                            </Link>
                          ) : (
                            <strong>
                              {p.candidatoApellido}, {p.candidatoNombre}
                            </strong>
                          )}
                          <div className="texto-secundario">{p.candidatoEmail}</div>
                        </td>
                        <td>{p.puestoTitulo}</td>
                        <td>
                          <span className="pastilla-acento pastilla-turquesa">
                            {ETIQUETAS_ESTADO[p.estado] ?? p.estado}
                          </span>
                        </td>
                        <td>{formatoFecha.format(new Date(p.fechaAlta))}</td>
                        <td>
                          <div className="abm-acciones">
                            {siguientes.map((sig) => (
                              <button
                                key={sig}
                                type="button"
                                className="boton-secundario boton-chico"
                                onClick={() => manejarCambioEstado(p, sig)}
                              >
                                {sig === 'Cerrada'
                                  ? 'Cerrar postulación'
                                  : `Pasar a ${ETIQUETAS_ESTADO[sig] ?? sig}`}
                              </button>
                            ))}
                            <Link to={`/reuniones?postulacionId=${p.id}`} className="boton-secundario boton-chico">
                              Reuniones
                            </Link>
                          </div>
                        </td>
                      </tr>
                    )
                  })}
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
                onClick={() => cargarLista(sesion.token, page - 1, filtroPuestoId, filtroEstado)}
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
                onClick={() => cargarLista(sesion.token, page + 1, filtroPuestoId, filtroEstado)}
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
