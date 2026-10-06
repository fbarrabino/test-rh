import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router'
import { ApiError, ERROR_INESPERADO, login } from '../api/auth'
import { AuthLayout } from '../componentes/AuthLayout'
import { AvisoError, Campo } from '../componentes/Campo'
import { useSesion } from '../sesion/Sesion'
import { errorEmail, soloErrores } from './validacion'

type Errores = { email?: string; password?: string }

export function LoginPage() {
  const { sesion, iniciar } = useSesion()
  const navegar = useNavigate()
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
        <p>Ingresá con tu correo y tu contraseña.</p>
      </header>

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
        ¿No tenés cuenta? <Link to="/registro">Registrate</Link>
      </p>
    </AuthLayout>
  )
}
