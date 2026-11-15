import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react'
import { Navigate } from 'react-router'
import type { Sesion, Usuario } from '../api/auth'

export const CLAVE_SESION = 'testrh.sesion'

type ContextoSesion = {
  sesion: Sesion | null
  /** recordar: localStorage (sobrevive al cierre del navegador); si no, sessionStorage. */
  iniciar: (sesion: Sesion, recordar: boolean) => void
  /** Reemplaza la sesión manteniendo el mismo almacenamiento elegido al iniciar. */
  actualizar: (sesion: Sesion) => void
  cerrar: () => void
}

const Contexto = createContext<ContextoSesion | null>(null)

// ponytail: el token vive en web storage; si se agrega contenido de terceros, pasar a cookie httpOnly.
function leerSesionGuardada(): Sesion | null {
  for (const almacen of [localStorage, sessionStorage]) {
    const crudo = almacen.getItem(CLAVE_SESION)
    if (!crudo) continue
    try {
      const sesion = JSON.parse(crudo) as Sesion
      if (new Date(sesion.expiraEn).getTime() > Date.now()) return sesion
    } catch {
      // dato corrupto: se descarta
    }
    almacen.removeItem(CLAVE_SESION)
  }
  return null
}

export function SesionProvider({ children }: { children: ReactNode }) {
  const [sesion, setSesion] = useState<Sesion | null>(leerSesionGuardada)

  const iniciar = useCallback((nueva: Sesion, recordar: boolean) => {
    localStorage.removeItem(CLAVE_SESION)
    sessionStorage.removeItem(CLAVE_SESION)
    ;(recordar ? localStorage : sessionStorage).setItem(CLAVE_SESION, JSON.stringify(nueva))
    setSesion(nueva)
  }, [])

  const actualizar = useCallback((nueva: Sesion) => {
    const enLocal = localStorage.getItem(CLAVE_SESION) !== null
    localStorage.removeItem(CLAVE_SESION)
    sessionStorage.removeItem(CLAVE_SESION)
    ;(enLocal ? localStorage : sessionStorage).setItem(CLAVE_SESION, JSON.stringify(nueva))
    setSesion(nueva)
  }, [])

  const cerrar = useCallback(() => {
    localStorage.removeItem(CLAVE_SESION)
    sessionStorage.removeItem(CLAVE_SESION)
    setSesion(null)
  }, [])

  const valor = useMemo(() => ({ sesion, iniciar, actualizar, cerrar }), [sesion, iniciar, actualizar, cerrar])
  return <Contexto.Provider value={valor}>{children}</Contexto.Provider>
}

// eslint-disable-next-line react/only-export-components
export function useSesion() {
  const contexto = useContext(Contexto)
  if (!contexto) throw new Error('useSesion debe usarse dentro de SesionProvider')
  return contexto
}

/**
 * Solo mejora la navegación: la autorización real la valida el servidor en cada pedido.
 * Con `roles`, un usuario de otro rol vuelve al inicio.
 */
export function RutaProtegida({
  children,
  roles,
  permitido,
}: {
  children: ReactNode
  roles?: string[]
  permitido?: (usuario: Usuario) => boolean
}) {
  const { sesion } = useSesion()
  if (!sesion) return <Navigate to="/login" replace />
  if (roles && !roles.includes(sesion.usuario.rol)) return <Navigate to="/inicio" replace />
  if (permitido && !permitido(sesion.usuario)) return <Navigate to="/inicio" replace />
  return children
}
