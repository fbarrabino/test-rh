import type { RutasFalsas } from './servidorFalso'

/**
 * Rutas falsas activas con VITE_API_MOCKS=true. Cada frontend que trabaja contra un contrato
 * (C-7, C-9) agrega acá sus rutas con datos FICTICIOS y las quita al integrar (INT-02, INT-03).
 */
export const rutasFalsas: RutasFalsas = {}
