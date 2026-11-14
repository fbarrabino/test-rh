import { useState } from 'react'
import { Link, useLocation } from 'react-router'
import { logout, type Usuario } from '../api/auth'
import { useSesion } from '../sesion/Sesion'
import { Marca } from './AuthLayout'

export function BarraNavegacion({ usuario }: { usuario: Usuario }) {
  const { sesion, cerrar } = useSesion()
  const { pathname } = useLocation()
  const [menuAbierto, setMenuAbierto] = useState(false)
  const esGestion =
    usuario.rol === 'Reclutador' || usuario.rol === 'Empresa' || usuario.rol === 'Administrador'
  const esPsicometria = usuario.rol === 'Reclutador' || usuario.rol === 'Administrador'
  const esAdmin = usuario.rol === 'Administrador'

  function cerrarSesion() {
    if (sesion?.token) void logout(sesion.token).catch(() => {})
    cerrar()
  }

  return (
    <header className="inicio-barra">
      <div className="barra-fila-superior">
        <div className="barra-izquierda">
          <Link to="/inicio" className="marca-enlace">
            <Marca />
          </Link>
          <button
            type="button"
            className="boton-secundario boton-chico barra-menu-toggle"
            aria-expanded={menuAbierto}
            aria-controls="navegacion-principal"
            onClick={() => setMenuAbierto((v) => !v)}
          >
            {menuAbierto ? 'Cerrar menú' : 'Menú'}
          </button>
          <nav
            id="navegacion-principal"
            className={menuAbierto ? 'barra-nav abierta' : 'barra-nav'}
            aria-label="Navegación principal"
            onClick={() => setMenuAbierto(false)}
          >
          <Link
            to="/inicio"
            className={pathname === '/inicio' ? 'barra-enlace activo' : 'barra-enlace'}
          >
            Inicio
          </Link>
          {esGestion ? (
            <>
              <Link
                to="/tablero"
                className={pathname.startsWith('/tablero') ? 'barra-enlace activo' : 'barra-enlace'}
              >
                Tablero
              </Link>
              <Link
                to="/postulaciones"
                className={pathname.startsWith('/postulaciones') ? 'barra-enlace activo' : 'barra-enlace'}
              >
                Postulaciones
              </Link>
              {esPsicometria && (
                <>
                  <Link
                    to="/instrumentos"
                    className={
                      pathname.startsWith('/instrumentos') ? 'barra-enlace activo' : 'barra-enlace'
                    }
                  >
                    Cuestionarios
                  </Link>
                  <Link
                    to="/baterias"
                    className={
                      pathname.startsWith('/baterias') ? 'barra-enlace activo' : 'barra-enlace'
                    }
                  >
                    Baterías
                  </Link>
                  <Link
                    to="/evaluaciones"
                    className={
                      pathname.startsWith('/evaluaciones') ? 'barra-enlace activo' : 'barra-enlace'
                    }
                  >
                    Evaluaciones
                  </Link>
                </>
              )}
              <Link
                to="/reuniones"
                className={pathname.startsWith('/reuniones') ? 'barra-enlace activo' : 'barra-enlace'}
              >
                Reuniones
              </Link>
              <Link
                to="/gestion"
                className={pathname.startsWith('/gestion') ? 'barra-enlace activo' : 'barra-enlace'}
              >
                Gestión
              </Link>
              {esAdmin && (
                <>
                  <Link
                    to="/solicitudes-derechos"
                    className={
                      pathname.startsWith('/solicitudes-derechos') ? 'barra-enlace activo' : 'barra-enlace'
                    }
                  >
                    Solicitudes
                  </Link>
                  <Link
                    to="/auditoria"
                    className={pathname.startsWith('/auditoria') ? 'barra-enlace activo' : 'barra-enlace'}
                  >
                    Auditoría
                  </Link>
                  <Link
                    to="/ia/solicitudes"
                    className={
                      pathname.startsWith('/ia/solicitudes') ? 'barra-enlace activo' : 'barra-enlace'
                    }
                  >
                    Solicitudes IA
                  </Link>
                </>
              )}
            </>
          ) : (
            <>
              <Link
                to="/mis-evaluaciones"
                className={
                  pathname.startsWith('/mis-evaluaciones') ? 'barra-enlace activo' : 'barra-enlace'
                }
              >
                Mis evaluaciones
              </Link>
              <Link
                to="/reuniones"
                className={pathname.startsWith('/reuniones') ? 'barra-enlace activo' : 'barra-enlace'}
              >
                Mis reuniones
              </Link>
              <Link
                to="/mis-datos"
                className={pathname.startsWith('/mis-datos') ? 'barra-enlace activo' : 'barra-enlace'}
              >
                Privacidad y datos
              </Link>
            </>
          )}
        </nav>
        </div>
        <div className="inicio-usuario">
          <span className="inicio-insignia">{usuario.rol}</span>
          <span className="inicio-correo" title={usuario.email}>
            {usuario.email}
          </span>
          <button type="button" className="boton-secundario boton-chico" onClick={cerrarSesion}>
            Cerrar sesión
          </button>
        </div>
      </div>
    </header>
  )
}
