import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router'
import { ApiError, ERROR_INESPERADO, login, type RolRegistro } from '../api/auth'
import { AuthLayout } from '../componentes/AuthLayout'
import { AvisoError, Campo } from '../componentes/Campo'
import { useSesion } from '../sesion/Sesion'
import { errorEmail, soloErrores } from './validacion'

type Errores = { email?: string; password?: string }

export function LoginPage() {
  const { sesion, iniciar } = useSesion()
  const navegar = useNavigate()
  const [perfil, setPerfil] = useState<RolRegistro>('Candidato')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [recordar, setRecordar] = useState(false)
  const [errores, setErrores] = useState<Errores>({})
  const [errorServidor, setErrorServidor] = useState<string[]>([])
  const [enviando, setEnviando] = useState(false)

  if (sesion) return <Navigate to="/inicio" replace />

  async function enviar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    setErrorServidor([])
    const nuevos = soloErrores({
      email: errorEmail(email),
      password: password ? undefined : 'Ingresá tu contraseña.',
    })
    setErrores(nuevos)
    if (Object.keys(nuevos).length > 0) return

    setEnviando(true)
    try {
      iniciar(await login(email.trim(), password), recordar)
      navegar('/inicio', { replace: true })
    } catch (error) {
      setErrorServidor(error instanceof ApiError ? error.mensajes : [ERROR_INESPERADO])
      setEnviando(false)
    }
  }

  return (
    <AuthLayout>
      <header className="auth-encabezado">
        <h1>Iniciar sesión</h1>
        <p>
          {perfil === 'Reclutador'
            ? 'Ingresá con tu correo y contraseña al panel de selección, empresa o administración.'
            : 'Ingresá con tu correo y tu contraseña para acceder a tus evaluaciones.'}
        </p>
      </header>

      <div className="selector-rol" role="group" aria-label="Tipo de acceso">
        <button
          type="button"
          className="selector-rol-opcion"
          aria-pressed={perfil === 'Candidato'}
          onClick={() => setPerfil('Candidato')}
        >
          Soy candidato
        </button>
        <button
          type="button"
          className="selector-rol-opcion"
          aria-pressed={perfil === 'Reclutador'}
          onClick={() => setPerfil('Reclutador')}
        >
          Soy reclutador
        </button>
      </div>

      <p className="texto-secundario">
        Las cuentas de <strong>Empresa</strong> y <strong>Administrador</strong> (asignadas por la
        consultora) también inician sesión aquí con su correo y contraseña.
      </p>

      <form className="formulario" onSubmit={enviar} noValidate>
        <AvisoError mensajes={errorServidor} />
        <Campo
          etiqueta="Correo electrónico"
          type="email"
          autoComplete="email"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          error={errores.email}
        />
        <Campo
          etiqueta="Contraseña"
          type="password"
          autoComplete="current-password"
          revelable
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          error={errores.password}
        />
        <label className="casilla">
          <input type="checkbox" checked={recordar} onChange={(e) => setRecordar(e.target.checked)} />
          Mantener la sesión iniciada en este dispositivo
        </label>
        <button type="submit" className="boton-primario" disabled={enviando}>
          {enviando ? 'Ingresando…' : 'Ingresar'}
        </button>
      </form>

      <p className="auth-alternativa">
        ¿No tenés cuenta?{' '}
        <Link to={perfil === 'Reclutador' ? '/registro?rol=Reclutador' : '/registro'}>Registrate</Link>
      </p>
    </AuthLayout>
  )
}
