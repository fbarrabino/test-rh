import { useEffect, useState } from 'react'
import { ApiError, usuarioActual, type Usuario } from '../api/auth'
import { Marca } from '../componentes/AuthLayout'
import { useSesion } from '../sesion/Sesion'

/** Destino tras iniciar sesión. Las pantallas de cada rol se agregan en las próximas etapas. */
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

  return (
    <div className="inicio">
      <header className="inicio-barra">
        <Marca />
        <button type="button" className="boton-secundario" onClick={cerrar}>
          Cerrar sesión
        </button>
      </header>
      <main className="inicio-contenido">
        <h1>Hola, {usuario.nombre ?? usuario.email}</h1>
        <p>
          Ingresaste como <strong>{usuario.rol}</strong> con {usuario.email}.
        </p>
      </main>
    </div>
  )
}
