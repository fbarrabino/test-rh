import { rutasIA } from './iaFicticia'
import { rutasGestion } from './gestionFicticia'
import { perfilFicticio, validezFicticia } from './perfilFicticio'
import type { RutasFalsas } from './servidorFalso'

/**
 * Rutas falsas activas con VITE_API_MOCKS=true. Cada frontend que trabaja contra un contrato
 * (C-7, C-9) agrega acá sus rutas con datos FICTICIOS y las quita al integrar (INT-02, INT-03).
 */
export const rutasFalsas: RutasFalsas = {
  // GES-11 contra docs/arquitectura/contratos-gestion.md hasta GES-01 a GES-04.
  ...rutasGestion,
  // IA-07 contra C-7 (docs/arquitectura/contratos-ia.md) hasta IA-03/IA-04 e INT-01.
  ...rutasIA,
  // EVA-08 contra C-6 REST propuesto (docs/arquitectura/contratos-evaluacion.md) hasta EVA-06.
  'GET /api/evaluaciones/:id/perfil': ({ params }) => ({ cuerpo: perfilFicticio(params.id) }),
  // EVA-08: forma real de EVA-05 (ValidezEvaluacionDto); se quita al integrar (INT-02).
  'GET /api/evaluaciones/:id/validez': ({ params }) => ({ cuerpo: validezFicticia(params.id) }),
}
