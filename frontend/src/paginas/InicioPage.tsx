import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { ApiError, usuarioActual, type Usuario } from '../api/auth'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

type ColorAcento = 'turquesa' | 'indigo' | 'ambar' | 'esmeralda' | 'coral' | 'cielo'

type TarjetaModulo = {
  titulo: string
  descripcion: string
  estado: string
  acento: ColorAcento
  etiquetaCategoria: string
  ruta?: string
  accion?: string
  rutaSecundaria?: string
  accionSecundaria?: string
}

const MODULOS_RECLUTADOR: TarjetaModulo[] = [
  {
    titulo: 'Tablero de procesos',
    descripcion:
      'Estado consolidado de las postulaciones de tu organización con filtros por puesto, candidato y etapa.',
    estado: 'Activo',
    acento: 'ambar',
    etiquetaCategoria: 'Seguimiento',
    ruta: '/tablero',
    accion: 'Abrir tablero',
    rutaSecundaria: '/postulaciones',
    accionSecundaria: 'Postulaciones',
  },
  {
    titulo: 'Instrumentos y baterías',
    descripcion:
      'Configuración de cuestionarios psicométricos, plantillas por puesto, armado de baterías y códigos de acceso.',
    estado: 'Catálogo activo',
    acento: 'turquesa',
    etiquetaCategoria: 'Psicometría',
    ruta: '/instrumentos',
    accion: 'Cuestionarios',
    rutaSecundaria: '/baterias',
    accionSecundaria: 'Baterías',
  },
  {
    titulo: 'Empresas y puestos',
    descripcion:
      'Definición de puestos de trabajo, reclutadores y rangos requeridos por dimensión psicológica.',
    estado: 'Activo',
    acento: 'indigo',
    etiquetaCategoria: 'Organización',
    ruta: '/gestion',
    accion: 'Abrir gestión',
  },
  {
    titulo: 'Evaluaciones y asignaciones',
    descripcion:
      'Asignación de cuestionarios o baterías a postulantes, monitoreo de avance y acceso por código.',
    estado: 'Activo',
    acento: 'cielo',
    etiquetaCategoria: 'Evaluación',
    ruta: '/evaluaciones',
    accion: 'Asignar evaluaciones',
  },
  {
    titulo: 'Agenda de reuniones',
    descripcion:
      'Programación de entrevistas con candidatos y notificaciones automáticas ante cambios.',
    estado: 'Activo',
    acento: 'coral',
    etiquetaCategoria: 'Entrevistas',
    ruta: '/reuniones',
    accion: 'Ver agenda',
  },
  {
    titulo: 'Privacidad y auditoría',
    descripcion:
      'Gestión de solicitudes sobre datos personales y bitácora auditable de accesos y operaciones.',
    estado: 'Auditable',
    acento: 'esmeralda',
    etiquetaCategoria: 'Trazabilidad',
    ruta: '/auditoria',
    accion: 'Bitácora',
    rutaSecundaria: '/solicitudes-derechos',
    accionSecundaria: 'Solicitudes',
  },
  {
    titulo: 'Solicitudes al proveedor de IA',
    descripcion:
      'Metadatos técnicos de llamadas a la IA (latencia, tasa de error y resultado), sin contenido sensible.',
    estado: 'Solo Admin',
    acento: 'indigo',
    etiquetaCategoria: 'Observabilidad IA',
    ruta: '/ia/solicitudes',
    accion: 'Ver solicitudes IA',
  },
]

const MODULOS_CANDIDATO: TarjetaModulo[] = [
  {
    titulo: 'Mis evaluaciones asignadas',
    descripcion:
      'Desbloqueá tests con tu código o respondé los cuestionarios asignados y retomá la sesión cuando lo necesites.',
    estado: 'Disponible',
    acento: 'turquesa',
    etiquetaCategoria: 'Evaluación',
    ruta: '/mis-evaluaciones',
    accion: 'Ir a mis cuestionarios',
  },
  {
    titulo: 'Próximas reuniones',
    descripcion:
      'Consultá la fecha, hora y modalidad de las entrevistas agendadas con el equipo de selección.',
    estado: 'Activo',
    acento: 'coral',
    etiquetaCategoria: 'Agenda',
    ruta: '/reuniones',
    accion: 'Ver mis reuniones',
  },
  {
    titulo: 'Reporte devolutivo',
    descripcion:
      'Informe de autoconocimiento con tus fortalezas y estilo de trabajo, disponible desde tus evaluaciones completadas.',
    estado: 'Disponible al finalizar',
    acento: 'indigo',
    etiquetaCategoria: 'Devolución',
    ruta: '/mis-evaluaciones',
    accion: 'Ver mis evaluaciones',
  },
  {
    titulo: 'Privacidad y datos personales',
    descripcion:
      'Descargá tus datos o solicitá acceso, rectificación o supresión por anonimización en cualquier momento.',
    estado: 'Activo',
    acento: 'esmeralda',
    etiquetaCategoria: 'Confidencialidad',
    ruta: '/mis-datos',
    accion: 'Gestionar mis datos',
  },
]

export function InicioPage() {
  const { sesion, cerrar } = useSesion()
  const [usuario, setUsuario] = useState<Usuario | null>(sesion?.usuario ?? null)

  useEffect(() => {
    if (!sesion) return
    let vigente = true
    // El usuario se resuelve en el servidor a partir del token.
    usuarioActual(sesion.token)
      .then((u) => vigente && setUsuario(u))
      .catch((e) => {
        if (vigente && e instanceof ApiError && e.status === 401) cerrar()
      })
    return () => {
      vigente = false
    }
  }, [sesion, cerrar])

  if (!usuario) return null

  const esGestion =
    usuario.rol === 'Reclutador' || usuario.rol === 'Empresa' || usuario.rol === 'Administrador'
  const esPsicometria = usuario.rol === 'Reclutador' || usuario.rol === 'Administrador'
  const esAdmin = usuario.rol === 'Administrador'
  const modulos = esGestion
    ? MODULOS_RECLUTADOR.filter((m) => {
        if ((m.ruta === '/auditoria' || m.ruta === '/ia/solicitudes') && !esAdmin) return false
        if ((m.ruta === '/instrumentos' || m.ruta === '/evaluaciones') && !esPsicometria) return false
        return true
      }).map((m) => {
        if (m.ruta !== '/gestion') return m
        if (esAdmin) {
          return {
            ...m,
            titulo: 'Empresas, reclutadores y puestos',
            descripcion:
              'Alta y activación de empresas clientes, reclutadores asignados, puestos de trabajo y perfiles psicológicos.',
          }
        }
        if (usuario.rol === 'Empresa') {
          return {
            ...m,
            titulo: 'Mi organización y puestos',
            descripcion:
              'Administración de reclutadores de tu empresa, puestos activos y rangos requeridos por dimensión.',
          }
        }
        return {
          ...m,
          titulo: 'Candidatos vinculados',
          descripcion:
            'Consulta de candidatos en tus procesos y acceso directo a postulaciones para nuevas incorporaciones.',
          rutaSecundaria: '/postulaciones',
          accionSecundaria: 'Postulaciones',
        }
      })
    : MODULOS_CANDIDATO

  return (
    <div className="inicio">
      <BarraNavegacion usuario={usuario} />

      <main className="inicio-contenido">
        <section className="inicio-hero">
          <div className="inicio-bienvenida">
            <span className="hero-etiqueta">
              {esGestion ? 'Espacio profesional de selección' : 'Portal del postulante'}
            </span>
            <h1>Hola, {usuario.nombre ?? usuario.email}</h1>
            <p>
              Ingresaste como <strong>{usuario.rol}</strong> con {usuario.email}.{' '}
              {esGestion
                ? 'Desde este panel gestionás los procesos de selección, los cuestionarios situacionales y las baterías psicométricas.'
                : 'Desde este espacio podés desbloquear y completar tus evaluaciones asignadas, ver tus entrevistas y gestionar tus datos personales.'}
            </p>
          </div>
          <div className="hero-acciones">
            {esGestion ? (
              <>
                <Link to="/tablero" className="boton-hero-primario">
                  Abrir tablero
                </Link>
                {esPsicometria ? (
                  <Link to="/evaluaciones" className="boton-hero-secundario">
                    Asignar evaluaciones
                  </Link>
                ) : (
                  <Link to="/postulaciones" className="boton-hero-secundario">
                    Ver postulaciones
                  </Link>
                )}
              </>
            ) : (
              <Link to="/mis-evaluaciones" className="boton-hero-primario">
                Ingresar código o rendir test
              </Link>
            )}
          </div>
        </section>

        <aside className="inicio-principio" aria-label="Principio rector">
          <strong>Principio rector:</strong> el sistema evidencia y explica; la decisión siempre la
          toma el profesional reclutador. Ninguna salida emite un veredicto «apto / no apto».
        </aside>

        <section aria-label={esGestion ? 'Módulos de gestión' : 'Secciones del candidato'}>
          <h2 className="inicio-subtitulo">
            {esGestion ? 'Panel de selección y evaluación' : 'Tu proceso de evaluación'}
          </h2>
          <div className="inicio-grilla">
            {modulos.map((m) => (
              <article key={m.titulo} className={`inicio-tarjeta acento-${m.acento}`}>
                <div className="inicio-tarjeta-cabecera">
                  <div>
                    <span className={`pastilla-acento pastilla-${m.acento}`}>
                      {m.etiquetaCategoria}
                    </span>
                    <h3>{m.titulo}</h3>
                  </div>
                  <span
                    className={
                      m.ruta
                        ? `inicio-tarjeta-estado estado-${m.acento}`
                        : 'inicio-tarjeta-estado'
                    }
                  >
                    {m.estado}
                  </span>
                </div>
                <p>{m.descripcion}</p>
                {m.ruta && m.accion && (
                  <div className="inicio-tarjeta-pie">
                    <Link to={m.ruta} className="boton-enlace">
                      {m.accion}
                    </Link>
                    {m.rutaSecundaria && m.accionSecundaria && (
                      <Link to={m.rutaSecundaria} className="boton-enlace-secundario boton-chico">
                        {m.accionSecundaria}
                      </Link>
                    )}
                  </div>
                )}
              </article>
            ))}
          </div>
        </section>
      </main>
    </div>
  )
}
