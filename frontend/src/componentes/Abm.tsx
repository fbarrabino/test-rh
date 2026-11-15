import { useEffect, useRef, useState, type FormEvent, type ReactNode } from 'react'
import { ApiError, ERROR_INESPERADO } from '../api/auth'
import { TAMANO_PAGINA, type Paginado } from '../api/gestion'

export type CampoAbm = {
  nombre: string
  etiqueta: string
  tipo?: 'text' | 'email' | 'password' | 'textarea' | 'select'
  opciones?: { valor: string; texto: string }[]
  /** Solo se pide al dar de alta (correo, contraseña inicial, empresa). */
  soloAlta?: boolean
  /** Validación inmediata en el cliente; la que vale es la del servidor. */
  validar?: (valor: string, valores: Record<string, string>) => string | undefined
}

export type ColumnaAbm<T> = { titulo: string; valor: (fila: T) => ReactNode }

type Formulario<T> = { fila: T | null; valores: Record<string, string> }
type Confirmacion<T> = { fila: T; activar: boolean }
/** Resultado del último listado pedido; `clave` identifica página, búsqueda y recarga. */
type Carga = { clave: string; error: string[] | null }

type Props<T extends { id: string }> = {
  /** Nombre de la sección, por ejemplo «Empresas». */
  titulo: string
  /** Texto del botón de alta, por ejemplo «Nueva empresa». Sin él no hay alta. */
  textoNuevo?: string
  columnas: ColumnaAbm<T>[]
  campos: CampoAbm[]
  listar: (page: number, busqueda: string, incluirInactivos?: boolean) => Promise<Paginado<T>>
  permitirInactivos?: boolean
  crear?: (valores: Record<string, string>) => Promise<unknown>
  editar?: (fila: T, valores: Record<string, string>) => Promise<unknown>
  /** Valores del formulario de edición; sin él no hay modificación. */
  aFormulario?: (fila: T) => Record<string, string>
  activo?: (fila: T) => boolean
  cambiarEstado?: (fila: T, activo: boolean) => Promise<unknown>
  /** Cómo nombrar la fila en la confirmación de baja, por ejemplo la razón social. */
  describir?: (fila: T) => string
  accionesExtra?: (fila: T) => ReactNode
}

const mensajes = (e: unknown) => (e instanceof ApiError ? e.mensajes : [ERROR_INESPERADO])
const claveDe = (pagina: number, busqueda: string, incluirInactivos: boolean, recargas: number) =>
  `${pagina}|${busqueda}|${incluirInactivos}|${recargas}`
/** «Cuit», «$.cuit» o «cuit» de ProblemDetails apuntan al mismo campo. */
const normalizar = (clave: string) => clave.replace(/^\$\./, '').toLowerCase()

/** Reparte los `errors` de ProblemDetails entre los campos del formulario; lo que no es de un campo va al aviso general. */
function repartirErrores(e: unknown, campos: CampoAbm[]) {
  const porCampo: Record<string, string> = {}
  const generales: string[] = []
  if (!(e instanceof ApiError) || Object.keys(e.errores).length === 0) return { porCampo, generales: mensajes(e) }
  for (const [clave, lista] of Object.entries(e.errores)) {
    const campo = campos.find((c) => c.nombre.toLowerCase() === normalizar(clave))
    if (campo) porCampo[campo.nombre] = lista.join(' ')
    else generales.push(...lista)
  }
  return { porCampo, generales }
}

/** Alta, baja lógica, modificación y consulta paginada con búsqueda (RF-02) sobre un recurso de C-9. */
export function Abm<T extends { id: string }>(props: Props<T>) {
  const {
    titulo,
    textoNuevo,
    columnas,
    campos,
    listar,
    permitirInactivos = false,
    crear,
    editar,
    aFormulario,
    activo,
    cambiarEstado,
    describir,
    accionesExtra,
  } = props
  const [pagina, setPagina] = useState(1)
  const [busqueda, setBusqueda] = useState('')
  const [textoBusqueda, setTextoBusqueda] = useState('')
  const [incluirInactivos, setIncluirInactivos] = useState(false)
  const [datos, setDatos] = useState<Paginado<T> | null>(null)
  const [carga, setCarga] = useState<Carga | null>(null)
  const [recargas, setRecargas] = useState(0)
  const [errores, setErrores] = useState<string[]>([])
  const [erroresCampo, setErroresCampo] = useState<Record<string, string>>({})
  const [exito, setExito] = useState('')
  const [formulario, setFormulario] = useState<Formulario<T> | null>(null)
  const [confirmando, setConfirmando] = useState<Confirmacion<T> | null>(null)
  const [guardando, setGuardando] = useState(false)
  const cancelarBaja = useRef<HTMLButtonElement>(null)

  // Al pedir confirmación, el foco va a «Cancelar»: la opción segura.
  useEffect(() => {
    if (confirmando) cancelarBaja.current?.focus()
  }, [confirmando])

  useEffect(() => {
    let vigente = true
    const clave = claveDe(pagina, busqueda, incluirInactivos, recargas)
    listar(pagina, busqueda, incluirInactivos)
      .then((d) => {
        if (!vigente) return
        setDatos(d)
        setCarga({ clave, error: null })
      })
      .catch((e: unknown) => vigente && setCarga({ clave, error: mensajes(e) }))
    return () => {
      vigente = false
    }
  }, [listar, pagina, busqueda, incluirInactivos, recargas])

  const claveActual = claveDe(pagina, busqueda, incluirInactivos, recargas)
  const cargando = carga?.clave !== claveActual
  const errorListado = !cargando ? carga?.error : null
  const totalPaginas = datos ? Math.max(1, Math.ceil(datos.total / TAMANO_PAGINA)) : 1
  const camposVisibles = campos.filter((c) => !(formulario?.fila && c.soloAlta))
  const conAcciones = Boolean(editar || cambiarEstado || accionesExtra)

  function limpiarAvisos() {
    setErrores([])
    setErroresCampo({})
    setExito('')
  }

  async function ejecutar(accion: () => Promise<unknown>, mensajeExito: string) {
    setGuardando(true)
    limpiarAvisos()
    try {
      await accion()
      setExito(mensajeExito)
      setFormulario(null)
      setConfirmando(null)
      setRecargas((r) => r + 1)
    } catch (e) {
      const { porCampo, generales } = repartirErrores(e, formulario ? camposVisibles : [])
      setErroresCampo(porCampo)
      setErrores(generales)
    } finally {
      setGuardando(false)
    }
  }

  function enviar(e: FormEvent) {
    e.preventDefault()
    if (!formulario) return
    const { fila, valores } = formulario
    const invalidos: Record<string, string> = {}
    for (const c of camposVisibles) {
      const error = c.validar?.(valores[c.nombre] ?? '', valores)
      if (error) invalidos[c.nombre] = error
    }
    limpiarAvisos()
    setErroresCampo(invalidos)
    if (Object.keys(invalidos).length > 0) return
    void ejecutar(() => (fila ? editar!(fila, valores) : crear!(valores)), fila ? 'Cambios guardados.' : 'Alta registrada.')
  }

  function buscar(e: FormEvent) {
    e.preventDefault()
    setBusqueda(textoBusqueda.trim())
    setPagina(1)
  }

  const abrir = (fila: T | null, valores: Record<string, string>) => {
    limpiarAvisos()
    setConfirmando(null)
    setFormulario({ fila, valores })
  }
  const abrirAlta = () => abrir(null, Object.fromEntries(campos.map((c) => [c.nombre, c.opciones?.[0]?.valor ?? ''])))
  const cerrarFormulario = () => {
    setErroresCampo({})
    setFormulario(null)
  }

  const nombreFila = (fila: T) => (describir ? `«${describir(fila)}»` : 'este registro')

  return (
    <section className="panel-bloque" aria-label={titulo}>
      <div className="abm-cabecera">
        <h2 className="inicio-subtitulo">
          {titulo} {datos && `(${datos.total})`}
        </h2>
        {crear && textoNuevo && !formulario && (
          <button type="button" className="boton-primario" onClick={abrirAlta}>
            {textoNuevo}
          </button>
        )}
      </div>

      <div className="abm-filtros">
        <form className="abm-busqueda" role="search" aria-label={`Buscar en ${titulo}`} onSubmit={buscar}>
          <label htmlFor={`buscar-${titulo}`} className="solo-lectores">
            Buscar en {titulo}
          </label>
          <input
            id={`buscar-${titulo}`}
            type="search"
            placeholder="Buscar..."
            value={textoBusqueda}
            onChange={(e) => setTextoBusqueda(e.target.value)}
          />
          <button type="submit" className="boton-secundario boton-chico">
            Buscar
          </button>
          {busqueda && (
            <button
              type="button"
              className="boton-secundario boton-chico"
              onClick={() => {
                setTextoBusqueda('')
                setBusqueda('')
                setPagina(1)
              }}
            >
              Limpiar
            </button>
          )}
        </form>
        {permitirInactivos && (
          <label className="casilla">
            <input
              type="checkbox"
              checked={incluirInactivos}
              onChange={(e) => {
                setIncluirInactivos(e.target.checked)
                setPagina(1)
              }}
            />
            Mostrar de baja
          </label>
        )}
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
      {exito && (
        <div role="status" className="aviso-exito">
          {exito}
        </div>
      )}

      {confirmando && (
        <div
          role="alertdialog"
          aria-labelledby="abm-confirmacion-titulo"
          aria-describedby="abm-confirmacion-texto"
          className="abm-confirmacion"
          onKeyDown={(e) => e.key === 'Escape' && setConfirmando(null)}
        >
          <p id="abm-confirmacion-titulo" className="abm-confirmacion-titulo">
            {confirmando.activar ? `¿Reactivar ${nombreFila(confirmando.fila)}?` : `¿Dar de baja ${nombreFila(confirmando.fila)}?`}
          </p>
          <p id="abm-confirmacion-texto">
            {confirmando.activar
              ? 'Vuelve a quedar habilitado.'
              : 'Es una baja lógica: deja de estar habilitado, se conserva su historial y se puede reactivar.'}
          </p>
          <div className="abm-botones">
            <button
              type="button"
              className="boton-primario"
              disabled={guardando}
              onClick={() => {
                const { fila, activar } = confirmando
                void ejecutar(() => cambiarEstado!(fila, activar), activar ? 'Reactivación registrada.' : 'Baja registrada.')
              }}
            >
              {confirmando.activar ? 'Confirmar reactivación' : 'Confirmar baja'}
            </button>
            <button type="button" className="boton-secundario" ref={cancelarBaja} onClick={() => setConfirmando(null)}>
              Cancelar
            </button>
          </div>
        </div>
      )}

      {formulario && (
        <form
          className="formulario abm-formulario-caja"
          onSubmit={enviar}
          noValidate
          aria-label={formulario.fila ? `Editar en ${titulo}` : `Alta en ${titulo}`}
        >
          <div className="formulario-tres-columnas">
            {camposVisibles.map((c) => {
              const id = `abm-${c.nombre}`
              const idError = `${id}-error`
              const error = erroresCampo[c.nombre]
              const valor = formulario.valores[c.nombre] ?? ''
              const cambiar = (v: string) => setFormulario({ ...formulario, valores: { ...formulario.valores, [c.nombre]: v } })
              const accesible = { 'aria-invalid': error ? true : undefined, 'aria-describedby': error ? idError : undefined }
              return (
                <div key={c.nombre} className="campo">
                  <label htmlFor={id}>{c.etiqueta}</label>
                  <div className="campo-control">
                    {c.tipo === 'select' ? (
                      <select id={id} className="campo-select" value={valor} onChange={(e) => cambiar(e.target.value)} {...accesible}>
                        {c.opciones?.map((o) => (
                          <option key={o.valor} value={o.valor}>
                            {o.texto}
                          </option>
                        ))}
                      </select>
                    ) : c.tipo === 'textarea' ? (
                      <textarea id={id} className="campo-textarea" value={valor} onChange={(e) => cambiar(e.target.value)} {...accesible} />
                    ) : (
                      <input id={id} type={c.tipo ?? 'text'} value={valor} onChange={(e) => cambiar(e.target.value)} {...accesible} />
                    )}
                  </div>
                  {error && (
                    <p id={idError} className="campo-error">
                      {error}
                    </p>
                  )}
                </div>
              )
            })}
          </div>
          <div className="abm-botones">
            <button type="submit" className="boton-primario" disabled={guardando}>
              Guardar
            </button>
            <button type="button" className="boton-secundario" onClick={cerrarFormulario}>
              Cancelar
            </button>
          </div>
        </form>
      )}

      {errorListado && (
        <div role="alert" className="aviso-error">
          <p>No pudimos cargar {titulo.toLowerCase()}.</p>
          <ul>
            {errorListado.map((m) => (
              <li key={m}>{m}</li>
            ))}
          </ul>
          <button type="button" className="boton-secundario boton-chico" onClick={() => setRecargas((r) => r + 1)}>
            Reintentar
          </button>
        </div>
      )}
      {!datos && cargando && <p aria-live="polite">Cargando...</p>}
      {datos && !errorListado && datos.items.length === 0 && (
        <div className="estado-vacio">
          <p className="texto-secundario">
            {busqueda ? `No hay resultados para «${busqueda}».` : 'Todavía no hay registros.'}
          </p>
        </div>
      )}
      {datos && !errorListado && datos.items.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla-puntajes tabla-abm" aria-label={titulo} aria-busy={cargando}>
            <thead>
              <tr>
                {columnas.map((c) => (
                  <th key={c.titulo}>{c.titulo}</th>
                ))}
                {activo && <th>Estado</th>}
                {conAcciones && <th>Acciones</th>}
              </tr>
            </thead>
            <tbody>
              {datos.items.map((fila) => (
                <tr key={fila.id}>
                  {columnas.map((c) => (
                    <td key={c.titulo} data-etiqueta={c.titulo}>
                      {c.valor(fila)}
                    </td>
                  ))}
                  {activo && (
                    <td data-etiqueta="Estado">
                      <span
                        className={
                          activo(fila) ? 'pastilla-acento pastilla-esmeralda' : 'pastilla-acento pastilla-coral'
                        }
                      >
                        {activo(fila) ? 'Activo' : 'De baja'}
                      </span>
                    </td>
                  )}
                  {conAcciones && (
                    <td className="abm-acciones" data-etiqueta="Acciones">
                      {editar && aFormulario && (
                        <button type="button" className="boton-secundario boton-chico" onClick={() => abrir(fila, aFormulario(fila))}>
                          Editar
                        </button>
                      )}
                      {cambiarEstado && activo && (
                        <button
                          type="button"
                          className="boton-secundario boton-chico"
                          disabled={guardando}
                          onClick={() => {
                            limpiarAvisos()
                            setFormulario(null)
                            setConfirmando({ fila, activar: !activo(fila) })
                          }}
                        >
                          {activo(fila) ? 'Dar de baja' : 'Reactivar'}
                        </button>
                      )}
                      {accionesExtra?.(fila)}
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {datos && !errorListado && totalPaginas > 1 && (
        <nav className="abm-paginacion" aria-label={`Páginas de ${titulo}`}>
          <button type="button" className="boton-secundario boton-chico" disabled={pagina <= 1} onClick={() => setPagina(pagina - 1)}>
            Anterior
          </button>
          <span>
            Página {pagina} de {totalPaginas}
          </span>
          <button
            type="button"
            className="boton-secundario boton-chico"
            disabled={pagina >= totalPaginas}
            onClick={() => setPagina(pagina + 1)}
          >
            Siguiente
          </button>
        </nav>
      )}
    </section>
  )
}
