import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { useLocation, useNavigate } from 'react-router'
import { ApiError } from '../api/auth'
import {
  cambiarEstadoInstrumento,
  crearBateria,
  crearInstrumento,
  editarInstrumento,
  importarInstrumentoJson,
  instalarPlantillaPredeterminada,
  listarBaterias,
  listarInstrumentos,
  obtenerInstrumento,
  type BateriaDto,
  type DimensionEntradaDto,
  type GuardarInstrumentoRequest,
  type ImportarInstrumentoRequest,
  type InstrumentoResumenDto,
  type ItemEntradaDto,
} from '../api/psicometria'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'
import {
  INSTRUCCIONES_CUADERNILLO_IPV,
  OPCIONES_LIKERT_BASE,
  OPCIONES_SITUACIONALES_ABC,
  PLANTILLAS_PREDETERMINADAS_PUESTOS,
  type PlantillaPuestoLocal,
} from './plantillasPredeterminadas'

const PLANTILLA_JSON_FICTICIA: ImportarInstrumentoRequest = {
  origen: 'FICTICIO',
  instrumento: {
    codigo: 'ADAP-FICT',
    nombre: 'Cuestionario Ficticio de Adaptabilidad y Trabajo Colaborativo',
    tipoCorreccion: 'SUMA_SIMPLE',
  },
  dimensiones: [
    { codigo: 'ADAP', nombre: 'Adaptabilidad al cambio' },
    { codigo: 'COLAB', nombre: 'Colaboración en equipo' },
  ],
  items: [
    {
      orden: 1,
      enunciado: 'Reorganizo mis prioridades con rapidez cuando cambian los objetivos del proyecto.',
      esDeseabilidadSocial: false,
      opciones: OPCIONES_LIKERT_BASE,
    },
    {
      orden: 2,
      enunciado: 'Comparto avances e impedimentos con el equipo de manera oportuna.',
      esDeseabilidadSocial: false,
      opciones: OPCIONES_LIKERT_BASE,
    },
    {
      orden: 3,
      enunciado: 'Jamás he cometido un error ni he tenido una duda en toda mi vida.',
      esDeseabilidadSocial: true,
      opciones: OPCIONES_LIKERT_BASE,
    },
  ],
  claves: [
    { itemOrden: 1, dimensionCodigo: 'ADAP', peso: 1, invertido: false },
    { itemOrden: 2, dimensionCodigo: 'COLAB', peso: 1, invertido: false },
    { itemOrden: 3, dimensionCodigo: 'COLAB', peso: 1, invertido: false },
  ],
  baremos: [
    { dimensionCodigo: 'ADAP', puntajeDesde: 1, puntajeHasta: 2, percentil: 25, descriptor: 'Bajo' },
    { dimensionCodigo: 'ADAP', puntajeDesde: 3, puntajeHasta: 4, percentil: 80, descriptor: 'Alto' },
    { dimensionCodigo: 'COLAB', puntajeDesde: 2, puntajeHasta: 4, percentil: 30, descriptor: 'Bajo' },
    { dimensionCodigo: 'COLAB', puntajeDesde: 5, puntajeHasta: 8, percentil: 85, descriptor: 'Alto' },
  ],
  umbrales: [{ tipo: 'DESEABILIDAD_SOCIAL', valor: 0.75 }],
}

function nuevoFormularioInstrumento(): GuardarInstrumentoRequest {
  return {
    codigo: '',
    nombre: '',
    tipoCorreccion: 'SUMA_SIMPLE',
    activo: true,
    dimensiones: [
      {
        codigo: 'DIM1',
        nombre: 'Organización y autonomía',
        baremos: [
          { puntajeDesde: 1, puntajeHasta: 2, percentil: 25, descriptor: 'Bajo' },
          { puntajeDesde: 3, puntajeHasta: 4, percentil: 80, descriptor: 'Alto' },
        ],
      },
    ],
    items: [
      {
        orden: 1,
        enunciado: '',
        esDeseabilidadSocial: false,
        opciones: OPCIONES_LIKERT_BASE.map((o) => ({ ...o })),
        claves: [{ dimensionCodigo: 'DIM1', peso: 1, invertido: false }],
      },
    ],
    umbrales: [{ tipo: 'DESEABILIDAD_SOCIAL', valor: 0.75 }],
  }
}

function codigoBateriaFallback(id: string): string {
  return `BAT-${id.replace(/-/g, '').slice(0, 6).toUpperCase()}`
}

export function InstrumentosPage() {
  const { sesion } = useSesion()
  const { pathname } = useLocation()
  const navigate = useNavigate()
  const esAdmin = sesion?.usuario.rol === 'Administrador'

  const seccionActiva: 'cuestionarios' | 'baterias' = pathname.startsWith('/baterias')
    ? 'baterias'
    : 'cuestionarios'

  const [instrumentos, setInstrumentos] = useState<InstrumentoResumenDto[]>([])
  const [baterias, setBaterias] = useState<BateriaDto[]>([])
  const [cargando, setCargando] = useState(true)
  const [errores, setErrores] = useState<string[]>([])
  const [mensajeExito, setMensajeExito] = useState<string | null>(null)

  const [modoEditor, setModoEditor] = useState<string | null>(null)
  const [origenNuevo, setOrigenNuevo] = useState<'desde-cero' | 'plantilla'>('desde-cero')
  const [usadoEnEvaluaciones, setUsadoEnEvaluaciones] = useState(false)
  const [versionActual, setVersionActual] = useState(1)
  const [formInstrumento, setFormInstrumento] = useState<GuardarInstrumentoRequest>(
    nuevoFormularioInstrumento,
  )
  const [guardando, setGuardando] = useState(false)

  const [mostrarImportador, setMostrarImportador] = useState(false)
  const [jsonImportar, setJsonImportar] = useState(
    JSON.stringify(PLANTILLA_JSON_FICTICIA, null, 2),
  )

  const [nombreBateria, setNombreBateria] = useState('')
  const [seleccionBateria, setSeleccionBateria] = useState<string[]>([])

  // Filtros y vista previa dentro de "Usar plantilla"
  const [filtroCategoriaPuesto, setFiltroCategoriaPuesto] = useState<string>('Todos')
  const [codigoVistaPrevia, setCodigoVistaPrevia] = useState<string | null>(null)

  const cargarDatos = useCallback(async (token: string) => {
    const [insts, bats] = await Promise.all([listarInstrumentos(token), listarBaterias(token)])
    setInstrumentos(insts)
    setBaterias(bats)
  }, [])

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    Promise.all([listarInstrumentos(sesion.token), listarBaterias(sesion.token)])
      .then(([insts, bats]) => {
        if (vigente) {
          setInstrumentos(insts)
          setBaterias(bats)
        }
      })
      .catch((e) => {
        if (vigente) {
          setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo cargar el catálogo.'])
        }
      })
      .finally(() => {
        if (vigente) setCargando(false)
      })
    return () => {
      vigente = false
    }
  }, [sesion])

  if (!sesion) return null

  function cambiarSeccion(nueva: 'cuestionarios' | 'baterias') {
    setErrores([])
    setMensajeExito(null)
    navigate(nueva === 'baterias' ? '/baterias' : '/instrumentos')
  }

  async function copiarCodigo(codigo: string) {
    try {
      if (navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(codigo)
      }
    } catch {
      // Si el navegador bloquea el portapapeles en entorno de prueba, igual mostramos el código.
    }
    setMensajeExito(
      `Código "${codigo}" copiado. Compartíselo al candidato para que desbloquee el test desde su cuenta.`,
    )
  }

  function abrirNuevoInstrumento() {
    setErrores([])
    setMensajeExito(null)
    setMostrarImportador(false)
    setUsadoEnEvaluaciones(false)
    setVersionActual(1)
    setOrigenNuevo('desde-cero')
    setFormInstrumento(nuevoFormularioInstrumento())
    setModoEditor('nuevo')
  }

  function cargarPlantillaEnFormulario(plantilla: PlantillaPuestoLocal) {
    setErrores([])
    setMensajeExito(
      `Se cargó la plantilla "${plantilla.nombre}" (${plantilla.puestoSugerido}). Podés revisar o adaptar sus preguntas antes de guardar.`,
    )
    setUsadoEnEvaluaciones(false)
    setVersionActual(1)
    setFormInstrumento({
      codigo: plantilla.codigo,
      nombre: plantilla.nombre,
      tipoCorreccion: plantilla.definicion.tipoCorreccion,
      activo: true,
      dimensiones: plantilla.definicion.dimensiones.map((d) => ({
        codigo: d.codigo,
        nombre: d.nombre,
        baremos: d.baremos?.map((b) => ({ ...b })) ?? [],
      })),
      items: plantilla.definicion.items.map((i) => ({
        orden: i.orden,
        enunciado: i.enunciado,
        esDeseabilidadSocial: i.esDeseabilidadSocial,
        opciones: i.opciones.map((o) => ({ ...o })),
        claves: i.claves?.map((c) => ({ ...c })) ?? [],
      })),
      umbrales: plantilla.definicion.umbrales?.map((u) => ({ ...u })) ?? [],
    })
    setOrigenNuevo('desde-cero')
  }

  async function habilitarTestPredeterminado(plantilla: PlantillaPuestoLocal) {
    if (!sesion) return
    setErrores([])
    setMensajeExito(null)
    setGuardando(true)
    try {
      const instalado = await instalarPlantillaPredeterminada(sesion.token, plantilla.codigo)
      setMensajeExito(
        `Plantilla "${instalado.nombre}" creada y habilitada en tu catálogo (código para candidatos: ${instalado.codigo}).`,
      )
      setModoEditor(null)
      await cargarDatos(sesion.token)
    } catch (e) {
      setErrores(
        e instanceof ApiError
          ? e.mensajes
          : ['No se pudo habilitar la plantilla predeterminada en el catálogo.'],
      )
    } finally {
      setGuardando(false)
    }
  }

  async function abrirEdicionInstrumento(id: string) {
    if (!sesion) return
    setErrores([])
    setMensajeExito(null)
    try {
      const detalle = await obtenerInstrumento(sesion.token, id)
      setUsadoEnEvaluaciones(detalle.usadoEnEvaluaciones)
      setVersionActual(detalle.version)
      setFormInstrumento({
        codigo: detalle.codigo,
        nombre: detalle.nombre,
        tipoCorreccion: detalle.tipoCorreccion,
        activo: detalle.activo,
        dimensiones: detalle.dimensiones.map((d) => ({
          codigo: d.codigo,
          nombre: d.nombre,
          baremos: d.baremos.map((b) => ({ ...b })),
        })),
        items: detalle.items.map((i) => ({
          orden: i.orden,
          enunciado: i.enunciado,
          esDeseabilidadSocial: i.esDeseabilidadSocial,
          opciones: i.opciones.map((o) => ({ orden: o.orden, texto: o.texto, valor: o.valor })),
          claves: i.claves.map((c) => ({ ...c })),
        })),
        umbrales: detalle.umbrales.map((u) => ({ ...u })),
      })
      setModoEditor(id)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo cargar el cuestionario.'])
    }
  }

  async function guardarFormularioInstrumento(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion || !modoEditor) return
    setErrores([])
    setMensajeExito(null)
    setGuardando(true)
    try {
      if (modoEditor === 'nuevo') {
        const creado = await crearInstrumento(sesion.token, formInstrumento)
        setMensajeExito(
          `Cuestionario "${creado.nombre}" (${creado.codigo} v${creado.version}) creado.`,
        )
      } else {
        const actualizado = await editarInstrumento(sesion.token, modoEditor, formInstrumento)
        setMensajeExito(
          `Cuestionario "${actualizado.nombre}" guardado en versión v${actualizado.version}.`,
        )
      }
      setModoEditor(null)
      await cargarDatos(sesion.token)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo guardar el cuestionario.'])
    } finally {
      setGuardando(false)
    }
  }

  async function alternarActivo(inst: InstrumentoResumenDto) {
    if (!sesion) return
    setErrores([])
    setMensajeExito(null)
    try {
      await cambiarEstadoInstrumento(sesion.token, inst.id, !inst.activo)
      await cargarDatos(sesion.token)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo cambiar el estado.'])
    }
  }

  async function ejecutarImportacionJson(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion) return
    setErrores([])
    setMensajeExito(null)
    let datos: ImportarInstrumentoRequest
    try {
      datos = JSON.parse(jsonImportar) as ImportarInstrumentoRequest
    } catch {
      setErrores(['El contenido ingresado no es un JSON válido.'])
      return
    }

    setGuardando(true)
    try {
      const importado = await importarInstrumentoJson(sesion.token, datos)
      setMensajeExito(
        `Cuestionario "${importado.nombre}" (${importado.codigo} v${importado.version}) importado.`,
      )
      setMostrarImportador(false)
      await cargarDatos(sesion.token)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo importar el JSON.'])
    } finally {
      setGuardando(false)
    }
  }

  async function guardarNuevaBateria(evento: FormEvent) {
    evento.preventDefault()
    if (!sesion) return
    setErrores([])
    setMensajeExito(null)
    if (!nombreBateria.trim() || seleccionBateria.length === 0) {
      setErrores(['Ingresá un nombre para la batería y seleccioná al menos un cuestionario.'])
      return
    }
    setGuardando(true)
    try {
      const creada = await crearBateria(sesion.token, {
        nombre: nombreBateria.trim(),
        instrumentos: seleccionBateria.map((instrumentoId, idx) => ({
          instrumentoId,
          orden: idx + 1,
        })),
      })
      setMensajeExito(
        `Batería "${creada.nombre}" creada con ${creada.instrumentos.length} cuestionario(s).`,
      )
      setNombreBateria('')
      setSeleccionBateria([])
      await cargarDatos(sesion.token)
    } catch (e) {
      setErrores(e instanceof ApiError ? e.mensajes : ['No se pudo crear la batería.'])
    } finally {
      setGuardando(false)
    }
  }

  function actualizarDimension(indice: number, cambios: Partial<DimensionEntradaDto>) {
    setFormInstrumento((prev) => ({
      ...prev,
      dimensiones: prev.dimensiones.map((d, idx) => (idx === indice ? { ...d, ...cambios } : d)),
    }))
  }

  function agregarDimension() {
    setFormInstrumento((prev) => {
      const num = prev.dimensiones.length + 1
      return {
        ...prev,
        dimensiones: [
          ...prev.dimensiones,
          {
            codigo: `DIM${num}`,
            nombre: `Dimensión ${num}`,
            baremos: [
              { puntajeDesde: 1, puntajeHasta: 2, percentil: 25, descriptor: 'Bajo' },
              { puntajeDesde: 3, puntajeHasta: 4, percentil: 80, descriptor: 'Alto' },
            ],
          },
        ],
      }
    })
  }

  function quitarDimension(indice: number) {
    setFormInstrumento((prev) => ({
      ...prev,
      dimensiones: prev.dimensiones.filter((_, idx) => idx !== indice),
    }))
  }

  function actualizarItem(indice: number, cambios: Partial<ItemEntradaDto>) {
    setFormInstrumento((prev) => ({
      ...prev,
      items: prev.items.map((item, idx) => (idx === indice ? { ...item, ...cambios } : item)),
    }))
  }

  function agregarItem(formato: 'likert' | 'situacional' = 'likert') {
    setFormInstrumento((prev) => {
      const orden = prev.items.length + 1
      const primeraDim = prev.dimensiones[0]?.codigo ?? 'DIM1'
      const opcionesBase =
        formato === 'situacional' ? OPCIONES_SITUACIONALES_ABC : OPCIONES_LIKERT_BASE
      return {
        ...prev,
        items: [
          ...prev.items,
          {
            orden,
            enunciado: '',
            esDeseabilidadSocial: false,
            opciones: opcionesBase.map((o) => ({ ...o })),
            claves: [{ dimensionCodigo: primeraDim, peso: 1, invertido: false }],
          },
        ],
      }
    })
  }

  function quitarItem(indice: number) {
    setFormInstrumento((prev) => ({
      ...prev,
      items: prev.items
        .filter((_, idx) => idx !== indice)
        .map((it, idx) => ({ ...it, orden: idx + 1 })),
    }))
  }

  function alternarInstrumentoEnBateria(id: string) {
    setSeleccionBateria((prev) =>
      prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id],
    )
  }

  const categoriasDisponibles = [
    'Todos',
    ...Array.from(new Set(PLANTILLAS_PREDETERMINADAS_PUESTOS.map((p) => p.categoriaPuesto))),
  ]

  const plantillasFiltradas =
    filtroCategoriaPuesto === 'Todos'
      ? PLANTILLAS_PREDETERMINADAS_PUESTOS
      : PLANTILLAS_PREDETERMINADAS_PUESTOS.filter(
          (p) => p.categoriaPuesto === filtroCategoriaPuesto,
        )

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div
          className="selector-rol selector-apartado"
          role="tablist"
          aria-label="Apartados del catálogo"
        >
          <button
            type="button"
            role="tab"
            aria-selected={seccionActiva === 'cuestionarios'}
            aria-pressed={seccionActiva === 'cuestionarios'}
            className="selector-rol-opcion"
            onClick={() => cambiarSeccion('cuestionarios')}
          >
            Apartado de Cuestionarios ({instrumentos.length})
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={seccionActiva === 'baterias'}
            aria-pressed={seccionActiva === 'baterias'}
            className="selector-rol-opcion"
            onClick={() => cambiarSeccion('baterias')}
          >
            Apartado de Baterías ({baterias.length})
          </button>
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

        {seccionActiva === 'cuestionarios' ? (
          <>
            <div className="cabecera-seccion">
              <div className="inicio-bienvenida">
                <h1>Cuestionarios psicométricos</h1>
                <p>
                  {esAdmin
                    ? 'Creá y editá instrumentos psicométricos desde cero o a partir de plantillas por puesto, y copiá el código de acceso para que los candidatos desbloqueen el test.'
                    : 'Consultá el catálogo de instrumentos disponibles y copiá el código de acceso para que los candidatos desbloqueen el test (solo lectura; la creación y edición corresponde al Administrador).'}
                </p>
              </div>
              {esAdmin && (
                <div className="acciones-cabecera">
                  <button
                    type="button"
                    className="boton-secundario"
                    onClick={() => {
                      setMostrarImportador((v) => !v)
                      setModoEditor(null)
                    }}
                  >
                    {mostrarImportador ? 'Cerrar importador JSON' : 'Importar desde JSON'}
                  </button>
                  <button type="button" className="boton-primario" onClick={abrirNuevoInstrumento}>
                    Nuevo cuestionario
                  </button>
                </div>
              )}
            </div>

            {!esAdmin && (
              <aside className="aviso-versionado" role="note">
                Solo lectura (rol {sesion.usuario.rol}): por política del sistema (D-07), crear o
                modificar cuestionarios y baterías corresponde al rol <strong>Administrador</strong>.
              </aside>
            )}

            {esAdmin && mostrarImportador && (
              <section className="panel-bloque" aria-label="Importar cuestionario desde JSON">
                <div className="cabecera-seccion">
                  <h2 className="inicio-subtitulo">Importar cuestionario desde JSON</h2>
                  <button
                    type="button"
                    className="boton-secundario"
                    onClick={() => setJsonImportar(JSON.stringify(PLANTILLA_JSON_FICTICIA, null, 2))}
                  >
                    Cargar plantilla ficticia
                  </button>
                </div>
                <form className="formulario" onSubmit={ejecutarImportacionJson}>
                  <div className="campo">
                    <label htmlFor="json-importar">Definición JSON del instrumento</label>
                    <textarea
                      id="json-importar"
                      className="campo-textarea codigo-json"
                      rows={12}
                      value={jsonImportar}
                      onChange={(e) => setJsonImportar(e.target.value)}
                    />
                  </div>
                  <div className="acciones-fila">
                    <button type="submit" className="boton-primario" disabled={guardando}>
                      Confirmar importación
                    </button>
                    <button
                      type="button"
                      className="boton-secundario"
                      onClick={() => setMostrarImportador(false)}
                    >
                      Cancelar
                    </button>
                  </div>
                </form>
              </section>
            )}

            {esAdmin && modoEditor && (
              <section
                className="panel-bloque"
                aria-label={modoEditor === 'nuevo' ? 'Crear cuestionario' : 'Editar cuestionario'}
              >
                <div className="cabecera-seccion">
                  <h2 className="inicio-subtitulo">
                    {modoEditor === 'nuevo'
                      ? 'Nuevo cuestionario'
                      : `Editar cuestionario (v${versionActual})`}
                  </h2>
                  <button
                    type="button"
                    className="boton-secundario boton-chico"
                    onClick={() => setModoEditor(null)}
                  >
                    Cerrar
                  </button>
                </div>

                {modoEditor === 'nuevo' && (
                  <div
                    className="selector-rol selector-apartado"
                    role="group"
                    aria-label="Modo de creación del cuestionario"
                  >
                    <button
                      type="button"
                      aria-pressed={origenNuevo === 'desde-cero'}
                      className="selector-rol-opcion"
                      onClick={() => {
                        setOrigenNuevo('desde-cero')
                        setFormInstrumento(nuevoFormularioInstrumento())
                      }}
                    >
                      Crear uno desde cero
                    </button>
                    <button
                      type="button"
                      aria-pressed={origenNuevo === 'plantilla'}
                      className="selector-rol-opcion"
                      onClick={() => setOrigenNuevo('plantilla')}
                    >
                      Usar plantilla
                    </button>
                  </div>
                )}

                {modoEditor === 'nuevo' && origenNuevo === 'plantilla' ? (
                  <div className="subbloque-editor">
                    <div className="inicio-bienvenida">
                      <h3>Plantillas predeterminadas según el puesto a evaluar</h3>
                      <p className="texto-secundario">
                        Elegí una plantilla con preguntas situacionales <strong>A, B y C</strong>{' '}
                        (estilo cuadernillo I.P.V). Podés habilitarla directo en tu catálogo o
                        cargarla en el formulario para editarla antes de guardar.
                      </p>
                    </div>

                    <aside
                      className="inicio-principio"
                      aria-label="Instrucciones de cuadernillo situacional"
                    >
                      <strong>Instrucciones sugeridas del cuadernillo (A / B / C):</strong>{' '}
                      {INSTRUCCIONES_CUADERNILLO_IPV}
                    </aside>

                    <div
                      className="barra-filtros-puesto"
                      role="group"
                      aria-label="Filtrar por tipo de puesto"
                    >
                      {categoriasDisponibles.map((cat) => (
                        <button
                          key={cat}
                          type="button"
                          aria-pressed={filtroCategoriaPuesto === cat}
                          className={
                            filtroCategoriaPuesto === cat
                              ? 'pastilla-filtro activa'
                              : 'pastilla-filtro'
                          }
                          onClick={() => setFiltroCategoriaPuesto(cat)}
                        >
                          {cat}
                        </button>
                      ))}
                    </div>

                    <div className="lista-evaluaciones">
                      {plantillasFiltradas.map((plantilla, idx) => {
                        const acentos = ['ambar', 'indigo', 'turquesa', 'cielo'] as const
                        const acento = acentos[idx % acentos.length]
                        const yaEnCatalogo = instrumentos.find(
                          (i) =>
                            i.codigo.toUpperCase() === plantilla.codigo.toUpperCase() && i.activo,
                        )
                        const abierto = codigoVistaPrevia === plantilla.codigo

                        return (
                          <article
                            key={plantilla.codigo}
                            className={`inicio-tarjeta tarjeta-plantilla-puesto acento-${acento}`}
                          >
                            <div className="inicio-tarjeta-cabecera">
                              <div>
                                <span className="codigo-pastilla">{plantilla.categoriaPuesto}</span>
                                <h3>{plantilla.nombre}</h3>
                                <p className="puesto-sugerido-etiqueta">
                                  <strong>Puestos recomendados:</strong> {plantilla.puestoSugerido}
                                </p>
                              </div>
                              <span
                                className={
                                  yaEnCatalogo
                                    ? 'inicio-tarjeta-estado estado-activo'
                                    : 'inicio-tarjeta-estado'
                                }
                              >
                                {yaEnCatalogo ? 'Ya habilitado' : plantilla.modalidad}
                              </span>
                            </div>

                            <p>{plantilla.descripcion}</p>

                            <div className="dimensiones-pastillas">
                              {plantilla.definicion.dimensiones.map((d) => (
                                <span key={d.codigo} className="pastilla-dimension">
                                  <strong>{d.codigo}:</strong> {d.nombre}
                                </span>
                              ))}
                            </div>

                            {abierto && (
                              <div className="cuadernillo-vista-previa">
                                <h4>
                                  Cuadernillo de situaciones ({plantilla.definicion.items.length}{' '}
                                  preguntas con opciones A, B y C)
                                </h4>
                                <ol className="lista-situaciones-previa">
                                  {plantilla.definicion.items.map((it) => (
                                    <li key={it.orden} className="situacion-previa-item">
                                      <p className="situacion-previa-enunciado">{it.enunciado}</p>
                                      <ul className="situacion-previa-opciones">
                                        {it.opciones.map((op) => (
                                          <li key={op.orden}>{op.texto}</li>
                                        ))}
                                      </ul>
                                    </li>
                                  ))}
                                </ol>
                              </div>
                            )}

                            <div className="inicio-tarjeta-pie">
                              <button
                                type="button"
                                className="boton-primario boton-chico"
                                onClick={() => cargarPlantillaEnFormulario(plantilla)}
                              >
                                Cargar plantilla para editar
                              </button>
                              {!yaEnCatalogo && (
                                <button
                                  type="button"
                                  className="boton-secundario boton-chico"
                                  disabled={guardando}
                                  onClick={() => void habilitarTestPredeterminado(plantilla)}
                                >
                                  Habilitar plantilla directo
                                </button>
                              )}
                              <button
                                type="button"
                                className="boton-secundario boton-chico"
                                onClick={() =>
                                  setCodigoVistaPrevia(abierto ? null : plantilla.codigo)
                                }
                              >
                                {abierto
                                  ? 'Ocultar preguntas'
                                  : `Ver preguntas (${plantilla.definicion.items.length})`}
                              </button>
                            </div>
                          </article>
                        )
                      })}
                    </div>
                  </div>
                ) : (
                  <>
                    {modoEditor !== 'nuevo' && usadoEnEvaluaciones && (
                      <p className="aviso-versionado">
                        Este cuestionario ya fue asignado en evaluaciones previas. Al guardar cambios
                        se generará automáticamente la versión <strong>v{versionActual + 1}</strong>{' '}
                        sin alterar las evaluaciones anteriores.
                      </p>
                    )}

                    <form className="formulario" onSubmit={guardarFormularioInstrumento} noValidate>
                      <div className="formulario-tres-columnas">
                        <div className="campo">
                          <label htmlFor="inst-codigo">
                            Código del cuestionario (también sirve para desbloqueo)
                          </label>
                          <div className="campo-control">
                            <input
                              id="inst-codigo"
                              type="text"
                              placeholder="Ej. COMP-FICT"
                              value={formInstrumento.codigo}
                              onChange={(e) =>
                                setFormInstrumento((p) => ({ ...p, codigo: e.target.value }))
                              }
                            />
                          </div>
                        </div>

                        <div className="campo">
                          <label htmlFor="inst-nombre">Nombre del cuestionario</label>
                          <div className="campo-control">
                            <input
                              id="inst-nombre"
                              type="text"
                              placeholder="Ej. Cuestionario de Competencias Laborales"
                              value={formInstrumento.nombre}
                              onChange={(e) =>
                                setFormInstrumento((p) => ({ ...p, nombre: e.target.value }))
                              }
                            />
                          </div>
                        </div>

                        <div className="campo">
                          <label htmlFor="inst-estrategia">Estrategia de corrección</label>
                          <div className="campo-control">
                            <select
                              id="inst-estrategia"
                              className="campo-select"
                              value={formInstrumento.tipoCorreccion}
                              onChange={(e) =>
                                setFormInstrumento((p) => ({
                                  ...p,
                                  tipoCorreccion: e.target.value,
                                }))
                              }
                            >
                              <option value="SUMA_SIMPLE">Suma simple</option>
                              <option value="SUMA_PONDERADA">Suma ponderada</option>
                              <option value="PROMEDIO_DIMENSION">Promedio por dimensión</option>
                            </select>
                          </div>
                        </div>
                      </div>

                      <div className="subbloque-editor">
                        <div className="cabecera-seccion">
                          <h3>Dimensiones evaluadas ({formInstrumento.dimensiones.length})</h3>
                          <button
                            type="button"
                            className="boton-secundario"
                            onClick={agregarDimension}
                          >
                            Agregar dimensión
                          </button>
                        </div>

                        {formInstrumento.dimensiones.map((dim, idx) => (
                          <div key={idx} className="tarjeta-subitem">
                            <div className="formulario-fila">
                              <div className="campo">
                                <label htmlFor={`dim-codigo-${idx}`}>
                                  Código dimensión #{idx + 1}
                                </label>
                                <div className="campo-control">
                                  <input
                                    id={`dim-codigo-${idx}`}
                                    type="text"
                                    value={dim.codigo}
                                    onChange={(e) =>
                                      actualizarDimension(idx, {
                                        codigo: e.target.value.toUpperCase(),
                                      })
                                    }
                                  />
                                </div>
                              </div>
                              <div className="campo">
                                <label htmlFor={`dim-nombre-${idx}`}>
                                  Nombre dimensión #{idx + 1}
                                </label>
                                <div className="campo-control">
                                  <input
                                    id={`dim-nombre-${idx}`}
                                    type="text"
                                    value={dim.nombre}
                                    onChange={(e) =>
                                      actualizarDimension(idx, { nombre: e.target.value })
                                    }
                                  />
                                </div>
                              </div>
                            </div>
                            {formInstrumento.dimensiones.length > 1 && (
                              <button
                                type="button"
                                className="boton-enlace-peligro"
                                onClick={() => quitarDimension(idx)}
                              >
                                Quitar dimensión
                              </button>
                            )}
                          </div>
                        ))}
                      </div>

                      <div className="subbloque-editor">
                        <div className="cabecera-seccion">
                          <h3>Ítems y preguntas ({formInstrumento.items.length})</h3>
                          <div className="acciones-cabecera">
                            <button
                              type="button"
                              className="boton-secundario boton-chico"
                              onClick={() => agregarItem('situacional')}
                            >
                              + Agregar situación A / B / C
                            </button>
                            <button
                              type="button"
                              className="boton-secundario boton-chico"
                              onClick={() => agregarItem('likert')}
                            >
                              + Agregar ítem Likert
                            </button>
                          </div>
                        </div>

                        {formInstrumento.items.map((item, idx) => {
                          const claveActual = item.claves?.[0] ?? {
                            dimensionCodigo: formInstrumento.dimensiones[0]?.codigo ?? '',
                            peso: 1,
                            invertido: false,
                          }

                          return (
                            <div key={idx} className="tarjeta-subitem">
                              <div className="cabecera-seccion">
                                <strong>Ítem #{item.orden}</strong>
                                <div className="acciones-cabecera">
                                  <button
                                    type="button"
                                    className="boton-secundario boton-chico"
                                    onClick={() =>
                                      actualizarItem(idx, {
                                        opciones: OPCIONES_SITUACIONALES_ABC.map((o) => ({
                                          ...o,
                                        })),
                                      })
                                    }
                                  >
                                    Formato A / B / C (3 opciones)
                                  </button>
                                  <button
                                    type="button"
                                    className="boton-secundario boton-chico"
                                    onClick={() =>
                                      actualizarItem(idx, {
                                        opciones: OPCIONES_LIKERT_BASE.map((o) => ({ ...o })),
                                      })
                                    }
                                  >
                                    Escala Likert (4 opciones)
                                  </button>
                                  {formInstrumento.items.length > 1 && (
                                    <button
                                      type="button"
                                      className="boton-enlace-peligro"
                                      onClick={() => quitarItem(idx)}
                                    >
                                      Eliminar ítem
                                    </button>
                                  )}
                                </div>
                              </div>

                              <div className="campo">
                                <label htmlFor={`item-enunciado-${idx}`}>
                                  Enunciado del ítem #{item.orden}
                                </label>
                                <div className="campo-control">
                                  <input
                                    id={`item-enunciado-${idx}`}
                                    type="text"
                                    placeholder="Escribí la situación o pregunta para el candidato..."
                                    value={item.enunciado}
                                    onChange={(e) =>
                                      actualizarItem(idx, { enunciado: e.target.value })
                                    }
                                  />
                                </div>
                              </div>

                              <div className="formulario-tres-columnas">
                                <div className="campo">
                                  <label htmlFor={`item-dim-${idx}`}>Dimensión que puntúa</label>
                                  <div className="campo-control">
                                    <select
                                      id={`item-dim-${idx}`}
                                      className="campo-select"
                                      value={claveActual.dimensionCodigo}
                                      onChange={(e) =>
                                        actualizarItem(idx, {
                                          claves: [
                                            {
                                              ...claveActual,
                                              dimensionCodigo: e.target.value,
                                            },
                                          ],
                                        })
                                      }
                                    >
                                      {formInstrumento.dimensiones.map((d) => (
                                        <option key={d.codigo} value={d.codigo}>
                                          {d.codigo} — {d.nombre}
                                        </option>
                                      ))}
                                    </select>
                                  </div>
                                </div>

                                <div className="campo">
                                  <label htmlFor={`item-peso-${idx}`}>Peso de corrección</label>
                                  <div className="campo-control">
                                    <input
                                      id={`item-peso-${idx}`}
                                      type="number"
                                      min="0.1"
                                      step="0.1"
                                      value={claveActual.peso}
                                      onChange={(e) =>
                                        actualizarItem(idx, {
                                          claves: [
                                            {
                                              ...claveActual,
                                              peso: Number(e.target.value) || 1,
                                            },
                                          ],
                                        })
                                      }
                                    />
                                  </div>
                                </div>

                                <div className="campo casillas-item">
                                  <label className="casilla">
                                    <input
                                      type="checkbox"
                                      checked={claveActual.invertido}
                                      onChange={(e) =>
                                        actualizarItem(idx, {
                                          claves: [
                                            { ...claveActual, invertido: e.target.checked },
                                          ],
                                        })
                                      }
                                    />
                                    <span>Puntaje invertido</span>
                                  </label>
                                  <label className="casilla">
                                    <input
                                      type="checkbox"
                                      checked={item.esDeseabilidadSocial}
                                      onChange={(e) =>
                                        actualizarItem(idx, {
                                          esDeseabilidadSocial: e.target.checked,
                                        })
                                      }
                                    />
                                    <span>Control de deseabilidad social</span>
                                  </label>
                                </div>
                              </div>

                              <div className="opciones-editor">
                                <span className="etiqueta-opciones">
                                  Opciones de respuesta y puntaje asignado a cada alternativa:
                                </span>
                                <div className="lista-opciones-editor">
                                  {item.opciones.map((op, opIdx) => (
                                    <div key={opIdx} className="fila-opcion-editor">
                                      <span className="insignia-orden-opcion">
                                        Opción {op.orden}
                                      </span>
                                      <input
                                        type="text"
                                        className="input-opcion-texto"
                                        aria-label={`Texto opción ${op.orden} del ítem ${item.orden}`}
                                        placeholder={`Texto de la opción ${op.orden}...`}
                                        value={op.texto}
                                        onChange={(e) => {
                                          const nuevas = item.opciones.map((o, i) =>
                                            i === opIdx ? { ...o, texto: e.target.value } : o,
                                          )
                                          actualizarItem(idx, { opciones: nuevas })
                                        }}
                                      />
                                      <div className="caja-puntaje-opcion">
                                        <span className="etiqueta-puntaje-opcion">Puntos</span>
                                        <input
                                          type="number"
                                          className="input-opcion-valor"
                                          aria-label={`Valor opción ${op.orden} del ítem ${item.orden}`}
                                          value={op.valor}
                                          onChange={(e) => {
                                            const nuevas = item.opciones.map((o, i) =>
                                              i === opIdx
                                                ? { ...o, valor: Number(e.target.value) }
                                                : o,
                                            )
                                            actualizarItem(idx, { opciones: nuevas })
                                          }}
                                        />
                                      </div>
                                    </div>
                                  ))}
                                </div>
                              </div>
                            </div>
                          )
                        })}
                      </div>

                      <div className="acciones-fila">
                        <button type="submit" className="boton-primario" disabled={guardando}>
                          Guardar cuestionario
                        </button>
                        <button
                          type="button"
                          className="boton-secundario"
                          onClick={() => setModoEditor(null)}
                        >
                          Cancelar
                        </button>
                      </div>
                    </form>
                  </>
                )}
              </section>
            )}

            <section aria-label="Catálogo de cuestionarios">
              <h2 className="inicio-subtitulo">
                Catálogo de cuestionarios ({instrumentos.length})
              </h2>
              {cargando ? (
                <p>Cargando cuestionarios...</p>
              ) : instrumentos.length === 0 ? (
                <p>No hay cuestionarios registrados todavía.</p>
              ) : (
                <div className="inicio-grilla">
                  {instrumentos.map((inst, idx) => {
                    const acentos = ['turquesa', 'indigo', 'ambar', 'esmeralda', 'cielo'] as const
                    const acento = acentos[idx % acentos.length]
                    return (
                      <article
                        key={inst.id}
                        className={`inicio-tarjeta acento-${inst.activo ? acento : 'suave'}`}
                      >
                      <div className="inicio-tarjeta-cabecera">
                        <div>
                          <span className="codigo-pastilla">
                            {inst.codigo} · v{inst.version}
                          </span>
                          <h3>{inst.nombre}</h3>
                        </div>
                        <span
                          className={
                            inst.activo
                              ? 'inicio-tarjeta-estado estado-activo'
                              : 'inicio-tarjeta-estado'
                          }
                        >
                          {inst.activo ? 'Activo' : 'Inactivo'}
                        </span>
                      </div>

                      <p>
                        Estrategia: <strong>{inst.tipoCorreccion}</strong> ·{' '}
                        {inst.cantidadDimensiones} dimensiones · {inst.cantidadItems} ítems
                      </p>

                      {inst.activo && (
                        <div className="caja-codigo-compartir">
                          <div>
                            <span className="etiqueta-codigo">Código para candidatos:</span>
                            <strong className="valor-codigo">{inst.codigo}</strong>
                          </div>
                          <button
                            type="button"
                            className="boton-secundario boton-chico"
                            onClick={() => void copiarCodigo(inst.codigo)}
                          >
                            Copiar código
                          </button>
                        </div>
                      )}

                      {esAdmin && (
                        <div className="inicio-tarjeta-pie">
                          <button
                            type="button"
                            className="boton-secundario boton-chico"
                            onClick={() => void abrirEdicionInstrumento(inst.id)}
                          >
                            Ver / Editar
                          </button>
                          <button
                            type="button"
                            className="boton-secundario boton-chico"
                            onClick={() => void alternarActivo(inst)}
                          >
                            {inst.activo ? 'Desactivar' : 'Activar'}
                          </button>
                        </div>
                      )}
                    </article>
                  )
                  })}
                </div>
              )}
            </section>
          </>
        ) : (
          <>
            <div className="inicio-bienvenida">
              <h1>Baterías de evaluación</h1>
              <p>
                Agrupá varios cuestionarios activos en una batería ordenada. Cada batería tiene su
                propio código de acceso para que los candidatos puedan desbloquearla.
              </p>
            </div>

            {!esAdmin && (
              <aside className="aviso-versionado" role="note">
                Solo lectura (rol {sesion.usuario.rol}): por política del sistema (D-07), crear o
                modificar baterías y cuestionarios corresponde al rol <strong>Administrador</strong>.
              </aside>
            )}

            {esAdmin && (
              <section className="panel-bloque" aria-label="Crear nueva batería">
                <h2 className="inicio-subtitulo">Armar nueva batería</h2>
                <form className="formulario" onSubmit={guardarNuevaBateria}>
                  <div className="campo">
                    <label htmlFor="bateria-nombre">Nombre de la nueva batería</label>
                    <div className="campo-control">
                      <input
                        id="bateria-nombre"
                        type="text"
                        placeholder="Ej. Batería Integral Analista Funcional"
                        value={nombreBateria}
                        onChange={(e) => setNombreBateria(e.target.value)}
                      />
                    </div>
                  </div>

                  <div className="campo">
                    <span>Seleccioná los cuestionarios a incluir:</span>
                    <div className="lista-casillas">
                      {instrumentos
                        .filter((i) => i.activo)
                        .map((inst) => (
                          <label key={inst.id} className="casilla">
                            <input
                              type="checkbox"
                              checked={seleccionBateria.includes(inst.id)}
                              onChange={() => alternarInstrumentoEnBateria(inst.id)}
                            />
                            <span>
                              {inst.nombre} ({inst.codigo} v{inst.version})
                            </span>
                          </label>
                        ))}
                    </div>
                  </div>

                  <div>
                    <button type="submit" className="boton-primario" disabled={guardando}>
                      Crear batería
                    </button>
                  </div>
                </form>
              </section>
            )}

            <section aria-label="Baterías registradas">
              <h2 className="inicio-subtitulo">Baterías registradas ({baterias.length})</h2>
              {cargando ? (
                <p>Cargando baterías...</p>
              ) : baterias.length === 0 ? (
                <p>No hay baterías creadas todavía.</p>
              ) : (
                <div className="inicio-grilla">
                  {baterias.map((b, idx) => {
                    const acentos = ['indigo', 'turquesa', 'ambar', 'esmeralda'] as const
                    const acento = acentos[idx % acentos.length]
                    const codigoAcceso = b.codigoAcceso || codigoBateriaFallback(b.id)
                    return (
                      <article key={b.id} className={`inicio-tarjeta acento-${acento}`}>
                        <div className="inicio-tarjeta-cabecera">
                          <h3>{b.nombre}</h3>
                          <span className="inicio-tarjeta-estado">
                            {b.instrumentos.length} cuestionario(s)
                          </span>
                        </div>
                        <p>
                          Incluye:{' '}
                          {b.instrumentos
                            .map((i) => `${i.nombre} (${i.codigo} v${i.version})`)
                            .join(', ')}
                        </p>
                        {b.activa && (
                          <div className="caja-codigo-compartir">
                            <div>
                              <span className="etiqueta-codigo">Código para candidatos:</span>
                              <strong className="valor-codigo">{codigoAcceso}</strong>
                            </div>
                            <button
                              type="button"
                              className="boton-secundario boton-chico"
                              onClick={() => void copiarCodigo(codigoAcceso)}
                            >
                              Copiar código
                            </button>
                          </div>
                        )}
                      </article>
                    )
                  })}
                </div>
              )}
            </section>
          </>
        )}
      </main>
    </div>
  )
}
