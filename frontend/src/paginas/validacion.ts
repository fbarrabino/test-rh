// Mismas reglas y textos que el backend (IdentityErrorDescriberEs y DependencyInjection).
// Es solo una ayuda inmediata: la validación que vale es la del servidor.

export const REGLAS_PASSWORD = 'Mínimo 8 caracteres, con una mayúscula, una minúscula y un número.'

export function errorEmail(email: string): string | undefined {
  if (!email.trim()) return 'Ingresá tu correo.'
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())) return 'El correo no es válido.'
}

export function errorPasswordNueva(password: string): string | undefined {
  if (!password) return 'Ingresá una contraseña.'
  if (password.length < 8) return 'La contraseña debe tener al menos 8 caracteres.'
  if (!/[A-Z]/.test(password)) return 'La contraseña debe incluir al menos una mayúscula.'
  if (!/[a-z]/.test(password)) return 'La contraseña debe incluir al menos una minúscula.'
  if (!/\d/.test(password)) return 'La contraseña debe incluir al menos un número.'
}

/** Devuelve solo los campos con error. */
export function soloErrores<T extends Record<string, string | undefined>>(errores: T): Partial<T> {
  return Object.fromEntries(Object.entries(errores).filter(([, e]) => e)) as Partial<T>
}
