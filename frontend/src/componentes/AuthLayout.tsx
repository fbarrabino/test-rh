import type { ReactNode } from 'react'
import { PerfilRadar } from './PerfilRadar'

export function Marca() {
  return (
    <div className="marca">
      <svg className="marca-simbolo" viewBox="0 0 32 32" aria-hidden="true">
        <rect width="32" height="32" rx="7" />
        <polygon className="marca-rango" points="16,5 26,10.5 26,21.5 16,27 6,21.5 6,10.5" />
        <polygon className="marca-perfil" points="16,9 23,13 22,20 16,23 10,19.5 11.5,13" />
      </svg>
      <span className="marca-nombre">TEST RH</span>
    </div>
  )
}

/** Pantalla dividida de las páginas públicas: formulario a la izquierda, panel de marca a la derecha. */
export function AuthLayout({ children }: { children: ReactNode }) {
  return (
    <div className="auth">
      <main className="auth-formulario">
        <div className="auth-formulario-contenido">
          <Marca />
          {children}
        </div>
      </main>
      <aside className="auth-panel" aria-label="Qué es TEST RH">
        <PerfilRadar />
        <p className="auth-panel-frase">Evaluación psicológica para selección de personal, en un solo lugar.</p>
        <ul className="auth-panel-puntos">
          <li>Corrección automática y trazable</li>
          <li>Informes asistidos por IA sobre datos anonimizados</li>
          <li>La decisión siempre es del reclutador</li>
        </ul>
      </aside>
    </div>
  )
}
