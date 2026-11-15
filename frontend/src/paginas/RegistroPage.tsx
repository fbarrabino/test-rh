import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router'
import { ApiError, ERROR_INESPERADO, registrar, type RolRegistro } from '../api/auth'
import { AuthLayout } from '../componentes/AuthLayout'
import { AvisoError, Campo } from '../componentes/Campo'
import { useSesion } from '../sesion/Sesion'
import { REGLAS_PASSWORD, errorCuit, errorEmail, errorPasswordNueva, soloErrores } from './validacion'

type Errores = Partial<
  Record<
    'nombre' | 'apellido' | 'email' | 'password' | 'repetir' | 'terminos' | 'razonSocial' | 'cuit',
    string
  >
>

export function RegistroPage() {
  const { sesion, iniciar } = useSesion()
  const navegar = useNavigate()
  const [parametros] = useSearchParams()
  const codigoInvitacionInicial = (parametros.get('invitacion') ?? '').trim().toUpperCase()
  const rolParam = parametros.get('rol')
  const rolInicial: RolRegistro = codigoInvitacionInicial || rolParam === 'Reclutador'
    ? 'Reclutador'
    : rolParam === 'Empresa'
      ? 'Empresa'
      : 'Candidato'
  const [rol, setRol] = useState<RolRegistro>(rolInicial)
  const [datos, setDatos] = useState({
    nombre: '',
    apellido: '',
    email: '',
    password: '',
    repetir: '',
    razonSocial: '',
    cuit: '',
    codigoInvitacion: codigoInvitacionInicial,
  })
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
      ...(rol === 'Empresa'
        ? {
            razonSocial: datos.razonSocial.trim() ? undefined : 'Ingresá la razón social.',
            cuit: errorCuit(datos.cuit),
          }
        : {}),
    })
    setErrores(nuevos)
    if (Object.keys(nuevos).length > 0) return

    const codigoNormalizado = datos.codigoInvitacion.trim().toUpperCase()
    setEnviando(true)
    try {
      const sesionNueva = await registrar({
        nombre: datos.nombre.trim(),
        apellido: datos.apellido.trim(),
        email: datos.email.trim(),
        password: datos.password,
        aceptaTerminos,
        ...(rol !== 'Candidato' ? { rol } : {}),
        ...(rol === 'Empresa'
          ? { razonSocial: datos.razonSocial.trim(), cuit: datos.cuit.trim() }
          : {}),
        ...(rol === 'Reclutador' && codigoNormalizado
          ? { codigoInvitacion: codigoNormalizado }
          : {}),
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
          {rol === 'Empresa'
            ? 'Creá la cuenta de dirección de tu empresa para invitar reclutadores, definir puestos y supervisar evaluaciones.'
            : rol === 'Reclutador'
              ? 'Creá tu cuenta de reclutador independiente o unite directamente con un código de invitación.'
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
        <button
          type="button"
          className="selector-rol-opcion"
          aria-pressed={rol === 'Empresa'}
          onClick={() => setRol('Empresa')}
        >
          Soy empresa
        </button>
      </div>

      <form className="formulario" onSubmit={enviar} noValidate>
        <AvisoError mensajes={errorServidor} />
        {rol === 'Empresa' && (
          <div className="formulario-fila">
            <Campo
              etiqueta="Razón social"
              value={datos.razonSocial}
              onChange={cambiar('razonSocial')}
              error={errores.razonSocial}
            />
            <Campo
              etiqueta="CUIT (00-00000000-0)"
              value={datos.cuit}
              onChange={cambiar('cuit')}
              error={errores.cuit}
              placeholder="30-71234567-1"
            />
          </div>
        )}
        {rol === 'Reclutador' && (
          <Campo
            etiqueta="Código de invitación (opcional)"
            value={datos.codigoInvitacion}
            onChange={cambiar('codigoInvitacion')}
            placeholder="Ej.: INV-DEMO2026"
            ayuda="Si una empresa te envió un código o enlace, ingresalo acá para sumarte a su equipo."
          />
        )}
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
