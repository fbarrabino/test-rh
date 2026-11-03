import { perfilFicticio } from './perfilFicticio'
import type { RutasFalsas } from './servidorFalso'

/**
 * Rutas falsas activas con VITE_API_MOCKS=true. Cada frontend que trabaja contra un contrato
 * (C-7, C-9) agrega acá sus rutas con datos FICTICIOS y las quita al integrar (INT-02, INT-03).
 */
export const rutasFalsas: RutasFalsas = {
  // EVA-08 contra C-6 REST (docs/arquitectura/contratos-evaluacion.md) hasta EVA-05 y EVA-06.
  'GET /api/evaluaciones/:id/perfil': ({ params }) => ({ cuerpo: perfilFicticio(params.id) }),
}
