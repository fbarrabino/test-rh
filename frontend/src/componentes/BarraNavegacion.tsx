import { useState } from 'react'
import { Link, useLocation } from 'react-router'
import { logout, type Usuario } from '../api/auth'
import { etiquetaRolEmpresa, puedeGestionarEquipoEmpresa } from '../sesion/roles'
import { useSesion } from '../sesion/Sesion'
import { Marca } from './AuthLayout'

type EnlaceNav = {
  to: string
  etiqueta: string
  activo: boolean
}

type GrupoNav = {
  titulo: string
  enlaces: EnlaceNav[]
}

export function BarraNavegacion({ usuario }: { usuario: Usuario }) {
  const { sesion, cerrar } = useSesion()
  const { pathname } = useLocation()
  const [menuAbierto, setMenuAbierto] = useState(false)

  const esGestion =
    usuario.rol === 'Reclutador' || usuario.rol === 'Empresa' || usuario.rol === 'Administrador'
  const esAdmin = usuario.rol === 'Administrador'
  const esEmpresa = usuario.rol === 'Empresa'
  const esReclutador = usuario.rol === 'Reclutador'
  const puedeEquipoEmpresa = puedeGestionarEquipoEmpresa(usuario)

  function cerrarSesion() {
    if (sesion?.token) void logout(sesion.token).catch(() => {})
    cerrar()
  }

  const grupos: GrupoNav[] = esGestion
    ? [
        {
          titulo: 'Principal',
          enlaces: [
            { to: '/inicio', etiqueta: 'Inicio', activo: pathname === '/inicio' },
            { to: '/tablero', etiqueta: 'Tablero', activo: pathname.startsWith('/tablero') },
            {
              to: '/postulaciones',
              etiqueta: 'Postulaciones',
              activo: pathname.startsWith('/postulaciones'),
            },
            { to: '/reuniones', etiqueta: 'Reuniones', activo: pathname.startsWith('/reuniones') },
          ],
        },
        {
          titulo: 'Psicometría',
          enlaces: [
            {
              to: '/evaluaciones',
              etiqueta: 'Evaluaciones',
              activo: pathname.startsWith('/evaluaciones'),
            },
            {
              to: '/instrumentos',
              etiqueta: 'Cuestionarios',
              activo: pathname.startsWith('/instrumentos'),
            },
            { to: '/baterias', etiqueta: 'Baterías', activo: pathname.startsWith('/baterias') },
          ],
        },
        {
          titulo: 'Gestión',
          enlaces: [
            ...(esAdmin
              ? [
                  {
                    to: '/gestion/empresas',
                    etiqueta: 'Empresas',
                    activo: pathname.startsWith('/gestion/empresas'),
                  },
                ]
              : []),
            ...(puedeEquipoEmpresa
              ? [
                  {
                    to: '/gestion/reclutadores',
                    etiqueta: esAdmin ? 'Reclutadores' : 'Equipo y reclutadores',
                    activo: pathname.startsWith('/gestion/reclutadores'),
                  },
                  {
                    to: '/invitaciones',
                    etiqueta: 'Invitaciones',
                    activo: pathname.startsWith('/invitaciones'),
                  },
                  {
                    to: '/gestion/puestos',
                    etiqueta: 'Puestos y perfiles',
                    activo: pathname.startsWith('/gestion/puestos'),
                  },
                ]
              : []),
            ...(esAdmin || esReclutador
              ? [
                  {
                    to: '/gestion/candidatos',
                    etiqueta: 'Candidatos',
                    activo: pathname.startsWith('/gestion/candidatos') || pathname.startsWith('/candidatos/'),
                  },
                ]
              : []),
          ],
        },
        ...(esAdmin
          ? [
              {
                titulo: 'Administración',
                enlaces: [
                  {
                    to: '/solicitudes-derechos',
                    etiqueta: 'Solicitudes ARCO',
                    activo: pathname.startsWith('/solicitudes-derechos'),
                  },
                  {
                    to: '/auditoria',
                    etiqueta: 'Auditoría',
                    activo: pathname.startsWith('/auditoria'),
                  },
                  {
                    to: '/ia/solicitudes',
                    etiqueta: 'Solicitudes IA',
                    activo: pathname.startsWith('/ia/solicitudes'),
                  },
                ],
              },
            ]
          : []),
      ]
    : [
        {
          titulo: 'Mi portal',
          enlaces: [
            { to: '/inicio', etiqueta: 'Inicio', activo: pathname === '/inicio' },
            {
              to: '/mis-evaluaciones',
              etiqueta: 'Mis evaluaciones',
              activo: pathname.startsWith('/mis-evaluaciones'),
            },
            {
              to: '/reuniones',
              etiqueta: 'Mis reuniones',
              activo: pathname.startsWith('/reuniones'),
            },
            {
              to: '/mis-datos',
              etiqueta: 'Privacidad y datos',
              activo: pathname.startsWith('/mis-datos'),
            },
          ],
        },
      ]

  const resumenContexto = esEmpresa && usuario.nombre
    ? `Dirección · ${usuario.nombre}`
    : esReclutador && !usuario.empresaId
      ? 'Reclutador independiente'
      : esReclutador && usuario.rolEnEmpresa
        ? `${etiquetaRolEmpresa(usuario.rolEnEmpresa)} · Selección`
        : 'Panel de selección'

  const insigniaUsuario =
    esReclutador && usuario.empresaId && usuario.rolEnEmpresa && usuario.rolEnEmpresa !== 'Reclutador'
      ? `Reclutador · ${etiquetaRolEmpresa(usuario.rolEnEmpresa)}`
      : usuario.rol

  return (
    <>
      <header className="inicio-barra">
        <div className="barra-fila-superior">
          <div className="barra-izquierda">
            <button
              type="button"
              className="boton-secundario boton-chico barra-menu-toggle"
              aria-expanded={menuAbierto}
              aria-controls="navegacion-principal"
              onClick={() => setMenuAbierto((v) => !v)}
            >
              {menuAbierto ? 'Cerrar menú' : 'Menú'}
            </button>
            <Link to="/inicio" className="marca-enlace barra-marca-movil">
              <Marca />
            </Link>
            <span className="barra-contexto">{resumenContexto}</span>
          </div>

          <div className="inicio-usuario">
            <span className="inicio-insignia">{insigniaUsuario}</span>
            <span className="inicio-correo" title={usuario.email}>
              {usuario.email}
            </span>
            <button type="button" className="boton-secundario boton-chico" onClick={cerrarSesion}>
              Cerrar sesión
            </button>
          </div>
        </div>
      </header>

      {menuAbierto && (
        <div
          className="barra-overlay"
          aria-hidden="true"
          onClick={() => setMenuAbierto(false)}
        />
      )}

      <aside
        id="navegacion-principal"
        className={menuAbierto ? 'barra-lateral abierta' : 'barra-lateral'}
        aria-label="Barra lateral de navegación"
      >
        <div className="barra-lateral-marca">
          <Link to="/inicio" className="marca-enlace" onClick={() => setMenuAbierto(false)}>
            <Marca />
          </Link>
          {puedeEquipoEmpresa && !esAdmin && usuario.nombre && (
            <p className="barra-lateral-subtexto" title={usuario.nombre}>
              {esEmpresa ? `Dirección · ${usuario.nombre}` : `${etiquetaRolEmpresa(usuario.rolEnEmpresa)} · ${usuario.nombre}`}
            </p>
          )}
        </div>

        <nav
          className="barra-nav"
          aria-label="Navegación principal"
          onClick={() => setMenuAbierto(false)}
        >
          {grupos.map((grupo) => (
            <div key={grupo.titulo} className="barra-grupo">
              <p className="barra-grupo-titulo">{grupo.titulo}</p>
              <div className="barra-grupo-enlaces">
                {grupo.enlaces.map((enlace) => (
                  <Link
                    key={enlace.to}
                    to={enlace.to}
                    className={enlace.activo ? 'barra-enlace activo' : 'barra-enlace'}
                    aria-current={enlace.activo ? 'page' : undefined}
                  >
                    {enlace.etiqueta}
                  </Link>
                ))}
              </div>
            </div>
          ))}
        </nav>
      </aside>
    </>
  )
}
