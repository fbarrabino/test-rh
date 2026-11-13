import { useEffect, useState, type FormEvent } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { ApiError, ERROR_INESPERADO } from '../api/auth'
import { guardarPerfilPuesto, obtenerPerfilPuesto, type PuestoDimensionDto } from '../api/gestion'
import { listarInstrumentos, obtenerInstrumento } from '../api/psicometria'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

type Fila = { instrumentoCodigo: string; dimensionCodigo: string; valorMin: string; valorMax: string }
/** Dimensiones por código de instrumento (C-8): el perfil se vincula por código, no por versión (ADR 0002). */
type Catalogo = Record<string, { nombre: string; dimensiones: { codigo: string; nombre: string }[] }>

const mensajes = (e: unknown) => (e instanceof ApiError ? e.mensajes : [ERROR_INESPERADO])
const aFila = (d: PuestoDimensionDto): Fila => ({ ...d, valorMin: String(d.valorMin), valorMax: String(d.valorMax) })

/** Instrumentos activos con sus dimensiones; de cada código queda la versión más nueva. */
async function cargarCatalogo(token: string): Promise<Catalogo> {
  const resumen = (await listarInstrumentos(token)).filter((i) => i.activo)
  // ponytail: un detalle por instrumento activo; alcanza para el catálogo del TFI, pedir un endpoint de C-8 si crece.
  const detalles = await Promise.all(resumen.map((i) => obtenerInstrumento(token, i.id)))
  const catalogo: Catalogo = {}
  for (const d of detalles.sort((a, b) => a.version - b.version)) {
    catalogo[d.codigo] = { nombre: d.nombre, dimensiones: d.dimensiones.map(({ codigo, nombre }) => ({ codigo, nombre })) }
  }
  return catalogo
}

/** GES-11: perfil requerido del puesto por dimensión, con rango mínimo y máximo (RF-02, RF-06). */
export function PerfilPuestoPage() {
  const { id = '' } = useParams()
  const { state } = useLocation() as { state: { titulo?: string } | null }
  const { sesion } = useSesion()
  const [filas, setFilas] = useState<Fila[] | null>(null)
  const [catalogo, setCatalogo] = useState<Catalogo>({})
  const [errores, setErrores] = useState<string[]>([])
  const [exito, setExito] = useState('')
  const [guardando, setGuardando] = useState(false)

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    Promise.all([obtenerPerfilPuesto(sesion.token, id), cargarCatalogo(sesion.token)])
      .then(([perfil, cat]) => {
        if (!vigente) return
        setFilas(perfil.map(aFila))
        setCatalogo(cat)
      })
      .catch((e: unknown) => vigente && setErrores(mensajes(e)))
    return () => {
      vigente = false
    }
  }, [sesion, id])

  if (!sesion) return null

  const cambiar = (i: number, cambios: Partial<Fila>) =>
    setFilas((actual) => actual!.map((f, j) => (j === i ? { ...f, ...cambios } : f)))

  const agregar = () => {
    const [codigo] = Object.keys(catalogo)
    const dimension = codigo ? catalogo[codigo].dimensiones[0]?.codigo ?? '' : ''
    setFilas((actual) => [...actual!, { instrumentoCodigo: codigo ?? '', dimensionCodigo: dimension, valorMin: '', valorMax: '' }])
  }

  async function guardar(e: FormEvent) {
    e.preventDefault()
    setGuardando(true)
    setErrores([])
    setExito('')
    try {
      const perfil = filas!.map((f) => ({ ...f, valorMin: Number(f.valorMin), valorMax: Number(f.valorMax) }))
      setFilas((await guardarPerfilPuesto(sesion!.token, id, perfil)).map(aFila))
      setExito('Perfil requerido guardado.')
    } catch (err) {
      setErrores(mensajes(err))
    } finally {
      setGuardando(false)
    }
  }

  /** Opciones del catálogo más el valor ya guardado, aunque ese instrumento ya no esté activo. */
  const opciones = (lista: { codigo: string; nombre: string }[], actual: string) =>
    actual && !lista.some((o) => o.codigo === actual) ? [{ codigo: actual, nombre: actual }, ...lista] : lista

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <p>
          <Link to="/gestion/puestos">← Volver a puestos</Link>
        </p>
        <div className="inicio-bienvenida">
          <h1>Perfil requerido{state?.titulo ? `: ${state.titulo}` : ' del puesto'}</h1>
          <p>
            Para cada dimensión, el rango esperado en percentiles de 0 a 100. El contraste con cada evaluación se calcula
            sobre estos rangos y muestra coincidencias, brechas y aspectos a profundizar.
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
        {exito && (
          <div role="status" className="aviso-exito">
            {exito}
          </div>
        )}

        {!filas && errores.length === 0 && <p>Cargando perfil...</p>}

        {filas && (
          <form className="panel-bloque formulario" onSubmit={guardar} aria-label="Perfil requerido">
            {filas.length === 0 && <p className="texto-secundario">El puesto todavía no tiene dimensiones requeridas.</p>}
            {filas.map((f, i) => {
              const n = i + 1
              const instrumentos = Object.entries(catalogo).map(([codigo, c]) => ({ codigo, nombre: `${c.nombre} (${codigo})` }))
              const dimensiones = catalogo[f.instrumentoCodigo]?.dimensiones ?? []
              return (
                <fieldset key={i} className="perfil-puesto-fila">
                  <legend>Dimensión {n}</legend>
                  <div className="campo">
                    <label htmlFor={`instrumento-${i}`}>Cuestionario de la fila {n}</label>
                    <select
                      id={`instrumento-${i}`}
                      className="campo-select"
                      value={f.instrumentoCodigo}
                      onChange={(e) =>
                        cambiar(i, {
                          instrumentoCodigo: e.target.value,
                          dimensionCodigo: catalogo[e.target.value]?.dimensiones[0]?.codigo ?? '',
                        })
                      }
                    >
                      {opciones(instrumentos, f.instrumentoCodigo).map((o) => (
                        <option key={o.codigo} value={o.codigo}>
                          {o.nombre}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="campo">
                    <label htmlFor={`dimension-${i}`}>Dimensión de la fila {n}</label>
                    <select
                      id={`dimension-${i}`}
                      className="campo-select"
                      value={f.dimensionCodigo}
                      onChange={(e) => cambiar(i, { dimensionCodigo: e.target.value })}
                    >
                      {opciones(dimensiones, f.dimensionCodigo).map((o) => (
                        <option key={o.codigo} value={o.codigo}>
                          {o.nombre}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="campo">
                    <label htmlFor={`minimo-${i}`}>Mínimo de la fila {n}</label>
                    <input
                      id={`minimo-${i}`}
                      type="number"
                      min={0}
                      max={100}
                      value={f.valorMin}
                      onChange={(e) => cambiar(i, { valorMin: e.target.value })}
                    />
                  </div>
                  <div className="campo">
                    <label htmlFor={`maximo-${i}`}>Máximo de la fila {n}</label>
                    <input
                      id={`maximo-${i}`}
                      type="number"
                      min={0}
                      max={100}
                      value={f.valorMax}
                      onChange={(e) => cambiar(i, { valorMax: e.target.value })}
                    />
                  </div>
                  <button
                    type="button"
                    className="boton-secundario boton-chico"
                    onClick={() => setFilas(filas.filter((_, j) => j !== i))}
                  >
                    Quitar dimensión {n}
                  </button>
                </fieldset>
              )
            })}
            <div className="abm-botones">
              <button type="button" className="boton-secundario" onClick={agregar}>
                Agregar dimensión
              </button>
              <button type="submit" className="boton-primario" disabled={guardando}>
                Guardar perfil
              </button>
            </div>
          </form>
        )}
      </main>
    </div>
  )
}
