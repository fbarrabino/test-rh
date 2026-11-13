import { Link, useLocation } from 'react-router'
import type { Usuario } from '../api/auth'
import { useSesion } from '../sesion/Sesion'
import { Marca } from './AuthLayout'

export function BarraNavegacion({ usuario }: { usuario: Usuario }) {
  const { cerrar } = useSesion()
  const { pathname } = useLocation()
  const esGestion =
    usuario.rol === 'Reclutador' || usuario.rol === 'Empresa' || usuario.rol === 'Administrador'

  return (
    <header className="inicio-barra">
      <div className="barra-izquierda">
        <Link to="/inicio" className="marca-enlace">
          <Marca />
        </Link>
        <nav className="barra-nav" aria-label="Navegación principal">
          <Link
            to="/inicio"
            className={pathname === '/inicio' ? 'barra-enlace activo' : 'barra-enlace'}
          >
            Inicio
          </Link>
          {esGestion ? (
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
                Evaluaciones y asignaciones
              </Link>
              <Link
                to="/gestion"
                className={pathname.startsWith('/gestion') ? 'barra-enlace activo' : 'barra-enlace'}
              >
                Gestión
              </Link>
            </>
          ) : (
            <Link
              to="/mis-evaluaciones"
              className={
                pathname.startsWith('/mis-evaluaciones') ? 'barra-enlace activo' : 'barra-enlace'
              }
            >
              Mis evaluaciones
            </Link>
          )}
        </nav>
      </div>
      <div className="inicio-usuario">
        <span className="inicio-insignia">{usuario.rol}</span>
        <span className="inicio-correo">{usuario.email}</span>
        <button type="button" className="boton-secundario" onClick={cerrar}>
          Cerrar sesión
        </button>
      </div>
    </header>
  )
}
