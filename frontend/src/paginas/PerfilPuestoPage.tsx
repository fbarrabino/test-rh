import { useEffect, useState, type FormEvent } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { ApiError, ERROR_INESPERADO } from '../api/auth'
import { guardarPerfilPuesto, obtenerCatalogoInstrumentos, obtenerPerfilPuesto, type PuestoDimensionDto } from '../api/gestion'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

type Fila = { instrumentoCodigo: string; dimensionCodigo: string; valorMin: string; valorMax: string }
/** Errores de una fila junto a su control; `fila` es el error del servidor que no es de un campo. */
type ErroresFila = Partial<Record<'dimension' | 'minimo' | 'maximo' | 'fila', string>>
/** Dimensiones por código de instrumento (C-8): el perfil se vincula por código, no por versión (ADR 0002). */
type Catalogo = Record<string, { nombre: string; dimensiones: { codigo: string; nombre: string }[] }>

const mensajes = (e: unknown) => (e instanceof ApiError ? e.mensajes : [ERROR_INESPERADO])
const aFila = (d: PuestoDimensionDto): Fila => ({ ...d, valorMin: String(d.valorMin), valorMax: String(d.valorMax) })

/** Catálogo vigente de C-8: ya trae la última versión activa de cada código. */
async function cargarCatalogo(token: string): Promise<Catalogo> {
  const catalogo: Catalogo = {}
  for (const i of await obtenerCatalogoInstrumentos(token)) catalogo[i.codigo] = { nombre: i.nombre, dimensiones: i.dimensiones }
  return catalogo
}

const enRango = (v: string) => v.trim() !== '' && Number(v) >= 0 && Number(v) <= 100

/** Validación inmediata del perfil (contratos-gestion.md): la que vale es la del servidor. */
function validarFilas(filas: Fila[]): Record<number, ErroresFila> {
  const errores: Record<number, ErroresFila> = {}
  const vistas = new Set<string>()
  filas.forEach((f, i) => {
    const e: ErroresFila = {}
    const clave = `${f.instrumentoCodigo}|${f.dimensionCodigo}`
    if (!f.instrumentoCodigo || !f.dimensionCodigo) e.dimension = 'Elegí cuestionario y dimensión.'
    else if (vistas.has(clave)) e.dimension = 'Esta dimensión ya está en el perfil.'
    vistas.add(clave)
    if (!enRango(f.valorMin)) e.minimo = 'Ingresá un valor entre 0 y 100.'
    if (!enRango(f.valorMax)) e.maximo = 'Ingresá un valor entre 0 y 100.'
    if (!e.minimo && !e.maximo && Number(f.valorMin) > Number(f.valorMax)) e.minimo = 'El mínimo no puede superar al máximo.'
    if (Object.keys(e).length) errores[i] = e
  })
  return errores
}

/** `errors` del servidor con clave `perfil[i]` van a su fila; el resto, al aviso general. */
function repartirErrores(e: unknown) {
  const porFila: Record<number, ErroresFila> = {}
  const generales: string[] = []
  if (!(e instanceof ApiError) || Object.keys(e.errores).length === 0) return { porFila, generales: mensajes(e) }
  for (const [clave, lista] of Object.entries(e.errores)) {
    const indice = /^perfil\[(\d+)\]/i.exec(clave.replace(/^\$\./, ''))
    if (indice) porFila[Number(indice[1])] = { fila: lista.join(' ') }
    else generales.push(...lista)
  }
  return { porFila, generales }
}

/** GES-11: perfil requerido del puesto por dimensión, con rango mínimo y máximo (RF-02, RF-06). */
export function PerfilPuestoPage() {
  const { id = '' } = useParams()
  const { state } = useLocation() as { state: { titulo?: string } | null }
  const { sesion } = useSesion()
  const [filas, setFilas] = useState<Fila[] | null>(null)
  const [catalogo, setCatalogo] = useState<Catalogo>({})
  const [errores, setErrores] = useState<string[]>([])
  const [erroresFila, setErroresFila] = useState<Record<number, ErroresFila>>({})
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

  const cambiar = (i: number, cambios: Partial<Fila>) => {
    setFilas((actual) => actual!.map((f, j) => (j === i ? { ...f, ...cambios } : f)))
    setErroresFila((actual) => Object.fromEntries(Object.entries(actual).filter(([k]) => Number(k) !== i)))
  }

  const quitar = (i: number) => {
    setFilas(filas!.filter((_, j) => j !== i))
    setErroresFila({}) // los índices cambian: se vuelve a validar al guardar
  }

  const agregar = () => {
    const [codigo] = Object.keys(catalogo)
    const dimension = codigo ? catalogo[codigo].dimensiones[0]?.codigo ?? '' : ''
    setFilas((actual) => [...actual!, { instrumentoCodigo: codigo ?? '', dimensionCodigo: dimension, valorMin: '', valorMax: '' }])
  }

  async function guardar(e: FormEvent) {
    e.preventDefault()
    setErrores([])
    setExito('')
    const invalidas = validarFilas(filas!)
    setErroresFila(invalidas)
    if (Object.keys(invalidas).length > 0) {
      setErrores(['Revisá las filas marcadas antes de guardar.'])
      return
    }
    setGuardando(true)
    try {
      const perfil = filas!.map((f) => ({ ...f, valorMin: Number(f.valorMin), valorMax: Number(f.valorMax) }))
      setFilas((await guardarPerfilPuesto(sesion!.token, id, perfil)).map(aFila))
      setExito('Perfil requerido guardado.')
    } catch (err) {
      const { porFila, generales } = repartirErrores(err)
      setErroresFila(porFila)
      setErrores(generales.length ? generales : ['Revisá las filas marcadas antes de guardar.'])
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
          <form className="panel-bloque formulario" onSubmit={guardar} noValidate aria-label="Perfil requerido">
            {filas.length === 0 && <p className="texto-secundario">El puesto todavía no tiene dimensiones requeridas.</p>}
            {filas.map((f, i) => {
              const n = i + 1
              const instrumentos = Object.entries(catalogo).map(([codigo, c]) => ({ codigo, nombre: `${c.nombre} (${codigo})` }))
              const dimensiones = catalogo[f.instrumentoCodigo]?.dimensiones ?? []
              const e = erroresFila[i] ?? {}
              /** aria-invalid y aria-describedby del control con su mensaje debajo. */
              const nota = (campo: keyof ErroresFila) => ({
                'aria-invalid': e[campo] ? true : undefined,
                'aria-describedby': e[campo] ? `${campo}-${i}-error` : undefined,
              })
              const mensaje = (campo: keyof ErroresFila) =>
                e[campo] && (
                  <p id={`${campo}-${i}-error`} className="campo-error">
                    {e[campo]}
                  </p>
                )
              return (
                <fieldset key={i} className="perfil-puesto-fila">
                  <legend>Dimensión {n}</legend>
                  <div className="campo">
                    <label htmlFor={`instrumento-${i}`}>Cuestionario de la fila {n}</label>
                    <select
                      id={`instrumento-${i}`}
                      className="campo-select"
                      value={f.instrumentoCodigo}
                      onChange={(ev) =>
                        cambiar(i, {
                          instrumentoCodigo: ev.target.value,
                          dimensionCodigo: catalogo[ev.target.value]?.dimensiones[0]?.codigo ?? '',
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
                      onChange={(ev) => cambiar(i, { dimensionCodigo: ev.target.value })}
                      {...nota('dimension')}
                    >
                      {opciones(dimensiones, f.dimensionCodigo).map((o) => (
                        <option key={o.codigo} value={o.codigo}>
                          {o.nombre}
                        </option>
                      ))}
                    </select>
                    {mensaje('dimension')}
                  </div>
                  <div className="campo">
                    <label htmlFor={`minimo-${i}`}>Mínimo de la fila {n}</label>
                    <div className="campo-control">
                      <input
                        id={`minimo-${i}`}
                        type="number"
                        min={0}
                        max={100}
                        value={f.valorMin}
                        onChange={(ev) => cambiar(i, { valorMin: ev.target.value })}
                        {...nota('minimo')}
                      />
                    </div>
                    {mensaje('minimo')}
                  </div>
                  <div className="campo">
                    <label htmlFor={`maximo-${i}`}>Máximo de la fila {n}</label>
                    <div className="campo-control">
                      <input
                        id={`maximo-${i}`}
                        type="number"
                        min={0}
                        max={100}
                        value={f.valorMax}
                        onChange={(ev) => cambiar(i, { valorMax: ev.target.value })}
                        {...nota('maximo')}
                      />
                    </div>
                    {mensaje('maximo')}
                  </div>
                  <button type="button" className="boton-secundario boton-chico" onClick={() => quitar(i)}>
                    Quitar dimensión {n}
                  </button>
                  {e.fila && (
                    <p className="campo-error" role="note">
                      {e.fila}
                    </p>
                  )}
                </fieldset>
              )
            })}
            {Object.keys(catalogo).length === 0 && (
              <p className="texto-secundario">No hay cuestionarios activos en el catálogo para elegir dimensiones.</p>
            )}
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
