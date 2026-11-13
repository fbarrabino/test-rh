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

/** CUIT con guiones, igual que la regla del contrato de Gestión (contratos-gestion.md). */
export function errorCuit(cuit: string): string | undefined {
  if (!cuit.trim()) return 'Ingresá el CUIT.'
  if (!/^\d{2}-\d{8}-\d$/.test(cuit.trim())) return 'El CUIT debe tener el formato 00-00000000-0.'
}

/** Tipo y número de documento van juntos (UK compuesta del diccionario) o vacíos. */
export function errorDocumento(tipo: string, numero: string): string | undefined {
  const t = tipo.trim()
  const n = numero.trim()
  if (!t && !n) return undefined
  if (!t || !n) return 'Completá el tipo y el número de documento, o dejá los dos vacíos.'
  if (t.toUpperCase() === 'DNI' && !/^\d{7,8}$/.test(n)) return 'El DNI lleva 7 u 8 dígitos, sin puntos.'
  if (!/^[A-Za-z0-9]{6,20}$/.test(n)) return 'El número de documento admite solo letras y números (6 a 20).'
}

/** Devuelve solo los campos con error. */
export function soloErrores<T extends Record<string, string | undefined>>(errores: T): Partial<T> {
  return Object.fromEntries(Object.entries(errores).filter(([, e]) => e)) as Partial<T>
}
