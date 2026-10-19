import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router'
import { ApiError, ERROR_INESPERADO, registrar, type RolRegistro } from '../api/auth'
import { AuthLayout } from '../componentes/AuthLayout'
import { AvisoError, Campo } from '../componentes/Campo'
import { useSesion } from '../sesion/Sesion'
import { REGLAS_PASSWORD, errorEmail, errorPasswordNueva, soloErrores } from './validacion'

type Errores = Partial<Record<'nombre' | 'apellido' | 'email' | 'password' | 'repetir' | 'terminos', string>>

export function RegistroPage() {
  const { sesion, iniciar } = useSesion()
  const navegar = useNavigate()
  const [parametros] = useSearchParams()
  const rolInicial: RolRegistro = parametros.get('rol') === 'Reclutador' ? 'Reclutador' : 'Candidato'
  const [rol, setRol] = useState<RolRegistro>(rolInicial)
  const [datos, setDatos] = useState({ nombre: '', apellido: '', email: '', password: '', repetir: '' })
  const [aceptaTerminos, setAceptaTerminos] = useState(false)
  const [errores, setErrores] = useState<Errores>({})
  const [errorServidor, setErrorServidor] = useState<string[]>([])
  const [enviando, setEnviando] = useState(false)

  if (sesion) return <Navigate to="/inicio" replace />

  const cambiar = (campo: keyof typeof datos) => (e: { target: { value: string } }) =>
    setDatos((d) => ({ ...d, [campo]: e.target.value }))

  async function enviar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    setErrorServidor([])
    const nuevos: Errores = soloErrores({
      nombre: datos.nombre.trim() ? undefined : 'Ingresá tu nombre.',
      apellido: datos.apellido.trim() ? undefined : 'Ingresá tu apellido.',
      email: errorEmail(datos.email),
      password: errorPasswordNueva(datos.password),
      repetir: datos.repetir === datos.password ? undefined : 'Las contraseñas no coinciden.',
      terminos: aceptaTerminos ? undefined : 'Para crear la cuenta tenés que aceptar los términos.',
    })
    setErrores(nuevos)
    if (Object.keys(nuevos).length > 0) return

    setEnviando(true)
    try {
      const sesionNueva = await registrar({
        nombre: datos.nombre.trim(),
        apellido: datos.apellido.trim(),
        email: datos.email.trim(),
        password: datos.password,
        aceptaTerminos,
        ...(rol === 'Reclutador' ? { rol: 'Reclutador' } : {}),
      })
      iniciar(sesionNueva, false)
      navegar('/inicio', { replace: true })
    } catch (error) {
      setErrorServidor(error instanceof ApiError ? error.mensajes : [ERROR_INESPERADO])
      setEnviando(false)
    }
  }

  return (
    <AuthLayout>
      <header className="auth-encabezado">
        <h1>Crear cuenta</h1>
        <p>
          {rol === 'Reclutador'
            ? 'Creá tu cuenta de reclutador para gestionar puestos, evaluaciones e informes.'
            : 'Creá tu cuenta de candidato para responder las evaluaciones que te asignen.'}
        </p>
      </header>

      <div className="selector-rol" role="group" aria-label="Tipo de cuenta">
        <button
          type="button"
          className="selector-rol-opcion"
          aria-pressed={rol === 'Candidato'}
          onClick={() => setRol('Candidato')}
        >
          Soy candidato
        </button>
        <button
          type="button"
          className="selector-rol-opcion"
          aria-pressed={rol === 'Reclutador'}
          onClick={() => setRol('Reclutador')}
        >
          Soy reclutador
        </button>
      </div>

      <form className="formulario" onSubmit={enviar} noValidate>
        <AvisoError mensajes={errorServidor} />
        <div className="formulario-fila">
          <Campo etiqueta="Nombre" autoComplete="given-name" value={datos.nombre} onChange={cambiar('nombre')} error={errores.nombre} />
          <Campo etiqueta="Apellido" autoComplete="family-name" value={datos.apellido} onChange={cambiar('apellido')} error={errores.apellido} />
        </div>
        <Campo
          etiqueta="Correo electrónico"
          type="email"
          autoComplete="email"
          value={datos.email}
          onChange={cambiar('email')}
          error={errores.email}
        />
        <Campo
          etiqueta="Contraseña"
          type="password"
          autoComplete="new-password"
          revelable
          value={datos.password}
          onChange={cambiar('password')}
          error={errores.password}
          ayuda={REGLAS_PASSWORD}
        />
        <Campo
          etiqueta="Repetir contraseña"
          type="password"
          autoComplete="new-password"
          value={datos.repetir}
          onChange={cambiar('repetir')}
          error={errores.repetir}
        />
        <div className="campo">
          <label className="casilla">
            <input
              type="checkbox"
              checked={aceptaTerminos}
              onChange={(e) => setAceptaTerminos(e.target.checked)}
              aria-invalid={errores.terminos ? true : undefined}
              aria-describedby={errores.terminos ? 'error-terminos' : undefined}
            />
            Acepto los términos y la política de datos personales.
          </label>
          {errores.terminos && (
            <p id="error-terminos" className="campo-error">
              {errores.terminos}
            </p>
          )}
        </div>
        <button type="submit" className="boton-primario" disabled={enviando}>
          {enviando ? 'Creando cuenta…' : 'Crear cuenta'}
        </button>
      </form>

      <p className="auth-alternativa">
        ¿Ya tenés cuenta? <Link to="/login">Iniciá sesión</Link>
      </p>
    </AuthLayout>
  )
}
