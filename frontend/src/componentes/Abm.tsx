import { useEffect, useState, type FormEvent, type ReactNode } from 'react'
import { ApiError, ERROR_INESPERADO } from '../api/auth'
import { TAMANO_PAGINA, type Paginado } from '../api/gestion'

export type CampoAbm = {
  nombre: string
  etiqueta: string
  tipo?: 'text' | 'email' | 'password' | 'textarea' | 'select'
  opciones?: { valor: string; texto: string }[]
  /** Solo se pide al dar de alta (correo, contraseña inicial, empresa). */
  soloAlta?: boolean
}

export type ColumnaAbm<T> = { titulo: string; valor: (fila: T) => ReactNode }

type Formulario<T> = { fila: T | null; valores: Record<string, string> }

type Props<T extends { id: string }> = {
  /** Nombre de la sección, por ejemplo «Empresas». */
  titulo: string
  /** Texto del botón de alta, por ejemplo «Nueva empresa». Sin él no hay alta. */
  textoNuevo?: string
  columnas: ColumnaAbm<T>[]
  campos: CampoAbm[]
  listar: (page: number) => Promise<Paginado<T>>
  crear?: (valores: Record<string, string>) => Promise<unknown>
  editar?: (fila: T, valores: Record<string, string>) => Promise<unknown>
  /** Valores del formulario de edición; sin él no hay modificación. */
  aFormulario?: (fila: T) => Record<string, string>
  activo?: (fila: T) => boolean
  cambiarEstado?: (fila: T, activo: boolean) => Promise<unknown>
  accionesExtra?: (fila: T) => ReactNode
}

const mensajes = (e: unknown) => (e instanceof ApiError ? e.mensajes : [ERROR_INESPERADO])

/** Alta, baja lógica, modificación y consulta paginada (RF-02) sobre un recurso de C-9. */
export function Abm<T extends { id: string }>(props: Props<T>) {
  const { titulo, textoNuevo, columnas, campos, listar, crear, editar, aFormulario, activo, cambiarEstado, accionesExtra } = props
  const [pagina, setPagina] = useState(1)
  const [datos, setDatos] = useState<Paginado<T> | null>(null)
  const [recargas, setRecargas] = useState(0)
  const [errores, setErrores] = useState<string[]>([])
  const [exito, setExito] = useState('')
  const [formulario, setFormulario] = useState<Formulario<T> | null>(null)
  const [guardando, setGuardando] = useState(false)

  useEffect(() => {
    let vigente = true
    listar(pagina)
      .then((d) => vigente && setDatos(d))
      .catch((e: unknown) => vigente && setErrores(mensajes(e)))
    return () => {
      vigente = false
    }
  }, [listar, pagina, recargas])

  const totalPaginas = datos ? Math.max(1, Math.ceil(datos.total / TAMANO_PAGINA)) : 1
  const camposVisibles = campos.filter((c) => !(formulario?.fila && c.soloAlta))
  const conAcciones = Boolean(editar || cambiarEstado || accionesExtra)

  async function ejecutar(accion: () => Promise<unknown>, mensajeExito: string) {
    setGuardando(true)
    setErrores([])
    setExito('')
    try {
      await accion()
      setExito(mensajeExito)
      setFormulario(null)
      setRecargas((r) => r + 1)
    } catch (e) {
      setErrores(mensajes(e))
    } finally {
      setGuardando(false)
    }
  }

  function enviar(e: FormEvent) {
    e.preventDefault()
    if (!formulario) return
    const { fila, valores } = formulario
    void ejecutar(() => (fila ? editar!(fila, valores) : crear!(valores)), fila ? 'Cambios guardados.' : 'Alta registrada.')
  }

  const abrirAlta = () =>
    setFormulario({ fila: null, valores: Object.fromEntries(campos.map((c) => [c.nombre, c.opciones?.[0]?.valor ?? ''])) })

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

      {formulario && (
        <form className="formulario" onSubmit={enviar} aria-label={formulario.fila ? `Editar en ${titulo}` : `Alta en ${titulo}`}>
          <div className="formulario-tres-columnas">
            {camposVisibles.map((c) => {
              const id = `abm-${c.nombre}`
              const valor = formulario.valores[c.nombre] ?? ''
              const cambiar = (v: string) => setFormulario({ ...formulario, valores: { ...formulario.valores, [c.nombre]: v } })
              return (
                <div key={c.nombre} className="campo">
                  <label htmlFor={id}>{c.etiqueta}</label>
                  <div className="campo-control">
                    {c.tipo === 'select' ? (
                      <select id={id} className="campo-select" value={valor} onChange={(e) => cambiar(e.target.value)}>
                        {c.opciones?.map((o) => (
                          <option key={o.valor} value={o.valor}>
                            {o.texto}
                          </option>
                        ))}
                      </select>
                    ) : c.tipo === 'textarea' ? (
                      <textarea id={id} value={valor} onChange={(e) => cambiar(e.target.value)} />
                    ) : (
                      <input id={id} type={c.tipo ?? 'text'} value={valor} onChange={(e) => cambiar(e.target.value)} />
                    )}
                  </div>
                </div>
              )
            })}
          </div>
          <div className="abm-botones">
            <button type="submit" className="boton-primario" disabled={guardando}>
              Guardar
            </button>
            <button type="button" className="boton-secundario" onClick={() => setFormulario(null)}>
              Cancelar
            </button>
          </div>
        </form>
      )}

      {!datos && errores.length === 0 && <p>Cargando...</p>}
      {datos && datos.items.length === 0 && <p className="texto-secundario">Todavía no hay registros.</p>}
      {datos && datos.items.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla-puntajes" aria-label={titulo}>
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
                    <td key={c.titulo}>{c.valor(fila)}</td>
                  ))}
                  {activo && <td>{activo(fila) ? 'Activo' : 'De baja'}</td>}
                  {conAcciones && (
                    <td className="abm-acciones">
                      {editar && aFormulario && (
                        <button
                          type="button"
                          className="boton-secundario boton-chico"
                          onClick={() => setFormulario({ fila, valores: aFormulario(fila) })}
                        >
                          Editar
                        </button>
                      )}
                      {cambiarEstado && activo && (
                        <button
                          type="button"
                          className="boton-secundario boton-chico"
                          disabled={guardando}
                          onClick={() =>
                            void ejecutar(
                              () => cambiarEstado(fila, !activo(fila)),
                              activo(fila) ? 'Baja registrada.' : 'Reactivación registrada.',
                            )
                          }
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

      {datos && totalPaginas > 1 && (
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
