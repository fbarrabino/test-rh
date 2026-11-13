import { useCallback, useEffect, useState } from 'react'
import { Link, Navigate, useParams } from 'react-router'
import {
  cambiarEstadoEmpresa,
  cambiarEstadoPuesto,
  cambiarEstadoReclutador,
  crearEmpresa,
  crearPuesto,
  crearReclutador,
  editarCandidato,
  editarEmpresa,
  editarPuesto,
  editarReclutador,
  listarCandidatos,
  listarEmpresas,
  listarPuestos,
  listarReclutadores,
  type CandidatoDto,
  type EmpresaDto,
  type PuestoDto,
  type ReclutadorDto,
} from '../api/gestion'
import { Abm, type CampoAbm } from '../componentes/Abm'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

type Seccion = 'empresas' | 'reclutadores' | 'puestos' | 'candidatos'

/** Qué ve cada rol. Solo ordena la interfaz: la autorización por rol y empresa la hace el servidor (C-1). */
const SECCIONES: { id: Seccion; titulo: string; roles: string[] }[] = [
  { id: 'empresas', titulo: 'Empresas', roles: ['Administrador'] },
  { id: 'reclutadores', titulo: 'Reclutadores', roles: ['Administrador', 'Empresa'] },
  { id: 'puestos', titulo: 'Puestos', roles: ['Administrador', 'Empresa'] },
  { id: 'candidatos', titulo: 'Candidatos', roles: ['Administrador', 'Reclutador'] },
]

const formatoFecha = new Intl.DateTimeFormat('es-AR', { dateStyle: 'medium' })

/** Empresas activas para el selector del Administrador. El rol Empresa no elige: la toma el servidor de C-1. */
function useOpcionesEmpresa(token: string, habilitado: boolean) {
  const [opciones, setOpciones] = useState<{ valor: string; texto: string }[]>([])
  useEffect(() => {
    if (!habilitado) return
    // ponytail: una sola página de 100; paginar el selector si alguna vez hay más empresas.
    listarEmpresas(token, 1, 100)
      .then((d) => setOpciones(d.items.filter((e) => e.activa).map((e) => ({ valor: e.id, texto: e.razonSocial }))))
      .catch(() => setOpciones([]))
  }, [token, habilitado])
  return opciones
}

function SeccionEmpresas({ token }: { token: string }) {
  const listar = useCallback((p: number) => listarEmpresas(token, p), [token])
  const datos = (v: Record<string, string>) => ({ razonSocial: v.razonSocial, cuit: v.cuit })
  return (
    <Abm<EmpresaDto>
      titulo="Empresas"
      textoNuevo="Nueva empresa"
      listar={listar}
      columnas={[
        { titulo: 'Razón social', valor: (e) => e.razonSocial },
        { titulo: 'CUIT', valor: (e) => e.cuit },
        { titulo: 'Alta', valor: (e) => formatoFecha.format(new Date(e.fechaAlta)) },
      ]}
      campos={[
        { nombre: 'razonSocial', etiqueta: 'Razón social' },
        { nombre: 'cuit', etiqueta: 'CUIT (00-00000000-0)' },
      ]}
      crear={(v) => crearEmpresa(token, datos(v))}
      editar={(e, v) => editarEmpresa(token, e.id, datos(v))}
      aFormulario={(e) => ({ razonSocial: e.razonSocial, cuit: e.cuit })}
      activo={(e) => e.activa}
      cambiarEstado={(e, activa) => cambiarEstadoEmpresa(token, e.id, activa)}
    />
  )
}

function SeccionReclutadores({ token, esAdmin }: { token: string; esAdmin: boolean }) {
  const listar = useCallback((p: number) => listarReclutadores(token, p), [token])
  const empresas = useOpcionesEmpresa(token, esAdmin)
  const campos: CampoAbm[] = [
    ...(esAdmin ? [{ nombre: 'empresaId', etiqueta: 'Empresa', tipo: 'select' as const, opciones: empresas, soloAlta: true }] : []),
    { nombre: 'nombre', etiqueta: 'Nombre' },
    { nombre: 'apellido', etiqueta: 'Apellido' },
    { nombre: 'email', etiqueta: 'Correo', tipo: 'email', soloAlta: true },
    { nombre: 'password', etiqueta: 'Contraseña inicial', tipo: 'password', soloAlta: true },
  ]
  return (
    <Abm<ReclutadorDto>
      titulo="Reclutadores"
      textoNuevo="Nuevo reclutador"
      listar={listar}
      columnas={[
        { titulo: 'Nombre', valor: (r) => `${r.apellido}, ${r.nombre}` },
        { titulo: 'Correo', valor: (r) => r.email },
        ...(esAdmin ? [{ titulo: 'Empresa', valor: (r: ReclutadorDto) => r.empresaRazonSocial }] : []),
      ]}
      campos={campos}
      crear={(v) =>
        crearReclutador(token, {
          empresaId: esAdmin ? v.empresaId : undefined,
          nombre: v.nombre,
          apellido: v.apellido,
          email: v.email,
          password: v.password,
        })
      }
      editar={(r, v) => editarReclutador(token, r.id, { nombre: v.nombre, apellido: v.apellido })}
      aFormulario={(r) => ({ nombre: r.nombre, apellido: r.apellido })}
      activo={(r) => r.activo}
      cambiarEstado={(r, activo) => cambiarEstadoReclutador(token, r.id, activo)}
    />
  )
}

function SeccionPuestos({ token, esAdmin }: { token: string; esAdmin: boolean }) {
  const listar = useCallback((p: number) => listarPuestos(token, p), [token])
  const empresas = useOpcionesEmpresa(token, esAdmin)
  return (
    <Abm<PuestoDto>
      titulo="Puestos"
      textoNuevo="Nuevo puesto"
      listar={listar}
      columnas={[
        { titulo: 'Título', valor: (p) => p.titulo },
        ...(esAdmin ? [{ titulo: 'Empresa', valor: (p: PuestoDto) => p.empresaRazonSocial }] : []),
        {
          titulo: 'Perfil requerido',
          valor: (p) => (p.dimensionesPerfil === 1 ? '1 dimensión' : `${p.dimensionesPerfil} dimensiones`),
        },
      ]}
      campos={[
        ...(esAdmin ? [{ nombre: 'empresaId', etiqueta: 'Empresa', tipo: 'select' as const, opciones: empresas, soloAlta: true }] : []),
        { nombre: 'titulo', etiqueta: 'Título' },
        { nombre: 'descripcion', etiqueta: 'Descripción', tipo: 'textarea' },
      ]}
      crear={(v) =>
        crearPuesto(token, { empresaId: esAdmin ? v.empresaId : undefined, titulo: v.titulo, descripcion: v.descripcion })
      }
      editar={(p, v) => editarPuesto(token, p.id, { titulo: v.titulo, descripcion: v.descripcion })}
      aFormulario={(p) => ({ titulo: p.titulo, descripcion: p.descripcion })}
      activo={(p) => p.activo}
      cambiarEstado={(p, activo) => cambiarEstadoPuesto(token, p.id, activo)}
      accionesExtra={(p) => (
        <Link className="boton-secundario boton-chico" to={`/gestion/puestos/${p.id}/perfil`} state={{ titulo: p.titulo }}>
          Perfil requerido
        </Link>
      )}
    />
  )
}

function SeccionCandidatos({ token, puedeEditar }: { token: string; puedeEditar: boolean }) {
  const listar = useCallback((p: number) => listarCandidatos(token, p), [token])
  const texto = (v: string | null) => v ?? ''
  return (
    <Abm<CandidatoDto>
      titulo="Candidatos"
      listar={listar}
      columnas={[
        {
          titulo: 'Nombre',
          valor: (c) => (c.anonimizado ? 'Datos suprimidos' : [c.apellido, c.nombre].filter(Boolean).join(', ') || '—'),
        },
        { titulo: 'Correo', valor: (c) => c.email },
        { titulo: 'Documento', valor: (c) => [c.tipoDocumento, c.numeroDocumento].filter(Boolean).join(' ') || '—' },
        { titulo: 'Teléfono', valor: (c) => c.telefono ?? '—' },
      ]}
      campos={[
        { nombre: 'nombre', etiqueta: 'Nombre' },
        { nombre: 'apellido', etiqueta: 'Apellido' },
        {
          nombre: 'tipoDocumento',
          etiqueta: 'Tipo de documento',
          tipo: 'select',
          opciones: [
            { valor: '', texto: 'Sin especificar' },
            { valor: 'DNI', texto: 'DNI' },
            { valor: 'CUIL', texto: 'CUIL' },
          ],
        },
        { nombre: 'numeroDocumento', etiqueta: 'Número de documento' },
        { nombre: 'telefono', etiqueta: 'Teléfono' },
      ]}
      editar={
        puedeEditar
          ? (c, v) =>
              editarCandidato(token, c.id, {
                nombre: v.nombre,
                apellido: v.apellido,
                tipoDocumento: v.tipoDocumento,
                numeroDocumento: v.numeroDocumento,
                telefono: v.telefono,
              })
          : undefined
      }
      aFormulario={(c) => ({
        nombre: texto(c.nombre),
        apellido: texto(c.apellido),
        tipoDocumento: texto(c.tipoDocumento),
        numeroDocumento: texto(c.numeroDocumento),
        telefono: texto(c.telefono),
      })}
    />
  )
}

/** GES-11: ABMC de empresas, reclutadores, candidatos y puestos (RF-02), según el rol. */
export function GestionPage() {
  const { seccion } = useParams()
  const { sesion } = useSesion()
  if (!sesion) return null

  const { rol } = sesion.usuario
  const permitidas = SECCIONES.filter((s) => s.roles.includes(rol))
  const actual = permitidas.find((s) => s.id === seccion)
  if (!actual) return <Navigate to={permitidas.length ? `/gestion/${permitidas[0].id}` : '/inicio'} replace />

  const esAdmin = rol === 'Administrador'
  const { token } = sesion

  return (
    <div className="inicio">
      <BarraNavegacion usuario={sesion.usuario} />

      <main className="inicio-contenido">
        <div className="inicio-bienvenida">
          <h1>Gestión</h1>
          <p>Altas, consultas, modificaciones y bajas de la organización y de los puestos con su perfil requerido.</p>
        </div>

        <nav className="gestion-secciones" aria-label="Secciones de gestión">
          {permitidas.map((s) => (
            <Link
              key={s.id}
              to={`/gestion/${s.id}`}
              className={s.id === actual.id ? 'gestion-pestana activa' : 'gestion-pestana'}
              aria-current={s.id === actual.id ? 'page' : undefined}
            >
              {s.titulo}
            </Link>
          ))}
        </nav>

        {actual.id === 'empresas' && <SeccionEmpresas token={token} />}
        {actual.id === 'reclutadores' && <SeccionReclutadores token={token} esAdmin={esAdmin} />}
        {actual.id === 'puestos' && <SeccionPuestos token={token} esAdmin={esAdmin} />}
        {actual.id === 'candidatos' && <SeccionCandidatos token={token} puedeEditar={esAdmin} />}
      </main>
    </div>
  )
}
