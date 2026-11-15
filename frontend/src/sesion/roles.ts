export const ROLES_GESTION = ['Administrador', 'Empresa', 'Reclutador']
/** Instrumentos, baterías, asignación y seguimiento de evaluaciones (InstrumentosController / EvaluacionesController). */
export const ROLES_PSICOMETRIA = ['Administrador', 'Reclutador', 'Empresa']
export const ROLES_CANDIDATO = ['Candidato']
/** Administran empresas, reclutadores y puestos con su perfil requerido (GES-11). */
export const ROLES_ORGANIZACION = ['Administrador', 'Empresa']
export const ROLES_ADMINISTRADOR = ['Administrador']
export const ROLES_TODOS = ['Administrador', 'Empresa', 'Reclutador', 'Candidato']

export type RolEnEmpresa = 'Dueno' | 'Coordinador' | 'Reclutador'

export const OPCIONES_ROL_EMPRESA: { valor: RolEnEmpresa; etiqueta: string }[] = [
  { valor: 'Reclutador', etiqueta: 'Reclutador' },
  { valor: 'Coordinador', etiqueta: 'Coordinador' },
  { valor: 'Dueno', etiqueta: 'Dueño' },
]

export function etiquetaRolEmpresa(rolEnEmpresa?: string | null): string {
  if (rolEnEmpresa === 'Dueno') return 'Dueño'
  if (rolEnEmpresa === 'Coordinador') return 'Coordinador'
  return 'Reclutador'
}

export function puedeGestionarEquipoEmpresa(usuario: { rol: string; rolEnEmpresa?: string | null }): boolean {
  if (usuario.rol === 'Administrador' || usuario.rol === 'Empresa') return true
  return usuario.rol === 'Reclutador' && (usuario.rolEnEmpresa === 'Dueno' || usuario.rolEnEmpresa === 'Coordinador')
}

export function puedeAdministrarRolesEmpresa(usuario: { rol: string; rolEnEmpresa?: string | null }): boolean {
  if (usuario.rol === 'Administrador' || usuario.rol === 'Empresa') return true
  return usuario.rol === 'Reclutador' && usuario.rolEnEmpresa === 'Dueno'
}
