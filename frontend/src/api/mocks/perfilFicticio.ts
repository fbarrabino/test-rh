import type { PerfilEvaluacionDto } from '../psicometria'

/**
 * Perfil FICTICIO para trabajar contra el contrato C-6 REST hasta EVA-05 y EVA-06.
 * Cubre los tres estados, una dimensión sin baremo ni perfil requerido y un detector de validez marcado.
 */
export const perfilFicticio = (evaluacionId: string): PerfilEvaluacionDto => ({
  evaluacionId,
  fechaCorreccion: '2026-11-02T14:00:00Z',
  dimensiones: [
    {
      instrumentoCodigo: 'CPS-FICT',
      dimensionCodigo: 'ORG',
      dimensionNombre: 'Organización y planificación',
      valorBruto: 7,
      percentil: 72,
      descriptor: 'Consolidado',
      requeridoMinimo: 60,
      requeridoMaximo: 90,
      estado: 'Coincide',
    },
    {
      instrumentoCodigo: 'CPS-FICT',
      dimensionCodigo: 'PRES',
      dimensionNombre: 'Tolerancia a la presión',
      valorBruto: 3,
      percentil: 35,
      descriptor: 'En desarrollo',
      requeridoMinimo: 50,
      requeridoMaximo: 80,
      estado: 'Brecha',
    },
    {
      instrumentoCodigo: 'CPS-FICT',
      dimensionCodigo: 'EQUIPO',
      dimensionNombre: 'Trabajo en equipo',
      valorBruto: 5,
      percentil: 52,
      descriptor: 'Esperado para el rol',
      requeridoMinimo: 50,
      requeridoMaximo: 85,
      estado: 'AProfundizar',
    },
    {
      instrumentoCodigo: 'CPS-FICT',
      dimensionCodigo: 'COM',
      dimensionNombre: 'Comunicación',
      valorBruto: 6,
      percentil: null,
      descriptor: null,
      requeridoMinimo: null,
      requeridoMaximo: null,
      estado: null,
    },
  ],
  validez: [
    {
      detector: 'Deseabilidad social',
      valor: 0.4,
      umbral: 0.7,
      marcado: false,
      detalle: 'Proporción de respuestas socialmente deseables por debajo del umbral.',
    },
    {
      detector: 'Latencia por ítem',
      valor: 0.25,
      umbral: 0.15,
      marcado: true,
      detalle: 'Proporción de respuestas más rápidas que el mínimo de lectura esperado.',
    },
  ],
})
