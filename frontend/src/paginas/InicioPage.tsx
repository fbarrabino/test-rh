import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { ApiError, usuarioActual, type Usuario } from '../api/auth'
import { BarraNavegacion } from '../componentes/BarraNavegacion'
import { useSesion } from '../sesion/Sesion'

type TarjetaModulo = {
  titulo: string
  descripcion: string
  estado: string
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
    ruta: '/evaluaciones',
    accion: 'Asignar y ver evaluaciones',
  },
  {
    titulo: 'Instrumentos y baterías',
    descripcion:
      'Configuración de cuestionarios psicométricos, armado de baterías y códigos de acceso para candidatos.',
    estado: 'Catálogo activo',
    ruta: '/instrumentos',
    accion: 'Cuestionarios',
    rutaSecundaria: '/baterias',
    accionSecundaria: 'Baterías',
  },
  {
    titulo: 'Empresas y puestos',
    descripcion:
      'Definición de puestos de trabajo y rangos requeridos por dimensión psicológica.',
    estado: 'Próxima etapa',
  },
  {
    titulo: 'Perfil e informes asistidos por IA',
    descripcion:
      'Corrección determinística, contraste gráfico con el puesto y guía de entrevista sobre datos anonimizados.',
    estado: 'Próxima etapa',
  },
  {
    titulo: 'Agenda de reuniones',
    descripcion:
      'Programación de entrevistas con candidatos y notificaciones automáticas ante cambios.',
    estado: 'Próxima etapa',
  },
  {
    titulo: 'Validez y bitácora de auditoría',
    descripcion:
      'Indicadores de consistencia y deseabilidad social de los protocolos y trazabilidad de accesos.',
    estado: 'Auditable',
  },
]

const MODULOS_CANDIDATO: TarjetaModulo[] = [
  {
    titulo: 'Mis evaluaciones asignadas',
    descripcion:
      'Respondé los cuestionarios asignados desde cualquier dispositivo y retomá la sesión cuando lo necesites.',
    estado: 'Disponible',
    ruta: '/mis-evaluaciones',
    accion: 'Ir a mis cuestionarios',
  },
  {
    titulo: 'Próximas reuniones',
    descripcion:
      'Consultá la fecha, hora y modalidad de las entrevistas agendadas con el equipo de selección.',
    estado: 'Sin entrevistas programadas',
  },
  {
    titulo: 'Reporte devolutivo',
    descripcion:
      'Informe de autoconocimiento con tus fortalezas y estilo de trabajo, disponible al completar el proceso.',
    estado: 'Disponible al finalizar',
  },
  {
    titulo: 'Privacidad y datos personales',
    descripcion:
      'Tus datos identificatorios se separan de las respuestas psicométricas. Podés solicitar acceso, rectificación o supresión.',
    estado: 'Consentimiento activo',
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
  const modulos = esGestion ? MODULOS_RECLUTADOR : MODULOS_CANDIDATO

  return (
    <div className="inicio">
      <BarraNavegacion usuario={usuario} />

      <main className="inicio-contenido">
        <section className="inicio-bienvenida">
          <h1>Hola, {usuario.nombre ?? usuario.email}</h1>
          <p>
            Ingresaste como <strong>{usuario.rol}</strong> con {usuario.email}.{' '}
            {esGestion
              ? 'Desde este panel gestionás los procesos de selección, las baterías psicométricas y los informes de perfil.'
              : 'Desde este espacio podés completar tus evaluaciones asignadas, ver tus entrevistas y descargar tu reporte devolutivo.'}
          </p>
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
              <article key={m.titulo} className="inicio-tarjeta">
                <div className="inicio-tarjeta-cabecera">
                  <h3>{m.titulo}</h3>
                  <span className="inicio-tarjeta-estado">{m.estado}</span>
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
