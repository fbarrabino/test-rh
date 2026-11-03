import { rutasGestion } from './gestionFicticia'
import type { RutasFalsas } from './servidorFalso'

/**
 * Rutas falsas activas con VITE_API_MOCKS=true. Cada frontend que trabaja contra un contrato
 * (C-7, C-9) agrega acá sus rutas con datos FICTICIOS y las quita al integrar (INT-02, INT-03).
 */
export const rutasFalsas: RutasFalsas = {
  // GES-11 contra docs/arquitectura/contratos-gestion.md hasta GES-01 a GES-04.
  ...rutasGestion,
}
