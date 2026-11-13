import type { DimensionPerfilDto, PerfilEvaluacionDto, ResultadoValidezDto, ValidezEvaluacionDto } from '../psicometria'

/**
 * Datos FICTICIOS para EVA-08 hasta EVA-06 (contraste, C-6 REST propuesto) e INT-02 (conexión real).
 * La validez sigue la forma real de EVA-05: GET /api/evaluaciones/{id}/validez → ValidezEvaluacionDto.
 * Tres escenarios, elegidos por el id de la evaluación; cualquier otro id usa «con brechas».
 */
export const ESCENARIOS_PERFIL = {
  coincide: '00000000-0000-0000-0000-00000000c001',
  conBrechas: '00000000-0000-0000-0000-00000000c002',
  noEvaluadas: '00000000-0000-0000-0000-00000000c003',
} as const

export type EscenarioPerfil = keyof typeof ESCENARIOS_PERFIL

const dimension = (
  codigo: string,
  nombre: string,
  valores: Partial<DimensionPerfilDto>,
): DimensionPerfilDto => ({
  instrumentoCodigo: 'CPS-FICT',
  dimensionCodigo: codigo,
  dimensionNombre: nombre,
  valorBruto: null,
  percentil: null,
  descriptor: null,
  requeridoMinimo: null,
  requeridoMaximo: null,
  estado: null,
  ...valores,
})

const DIMENSIONES: Record<EscenarioPerfil, DimensionPerfilDto[]> = {
  coincide: [
    dimension('ORG', 'Organización y planificación', { valorBruto: 7, percentil: 72, descriptor: 'Consolidado', requeridoMinimo: 60, requeridoMaximo: 90, estado: 'Coincide' }),
    dimension('PRES', 'Tolerancia a la presión', { valorBruto: 6, percentil: 64, descriptor: 'Esperado para el rol', requeridoMinimo: 50, requeridoMaximo: 80, estado: 'Coincide' }),
    dimension('EQUIPO', 'Trabajo en equipo', { valorBruto: 6, percentil: 70, descriptor: 'Esperado para el rol', requeridoMinimo: 50, requeridoMaximo: 85, estado: 'Coincide' }),
    dimension('COM', 'Comunicación', { valorBruto: 5, percentil: 55, descriptor: 'Esperado para el rol', requeridoMinimo: 55, requeridoMaximo: 85, estado: 'Coincide' }),
  ],
  conBrechas: [
    dimension('ORG', 'Organización y planificación', { valorBruto: 7, percentil: 72, descriptor: 'Consolidado', requeridoMinimo: 60, requeridoMaximo: 90, estado: 'Coincide' }),
    dimension('PRES', 'Tolerancia a la presión', { valorBruto: 3, percentil: 35, descriptor: 'En desarrollo', requeridoMinimo: 50, requeridoMaximo: 80, estado: 'Brecha' }),
    dimension('EQUIPO', 'Trabajo en equipo', { valorBruto: 5, percentil: 52, descriptor: 'Esperado para el rol', requeridoMinimo: 50, requeridoMaximo: 85, estado: 'AProfundizar' }),
    dimension('DET', 'Atención al detalle', { valorBruto: 9, percentil: 93, descriptor: 'Muy marcado', requeridoMinimo: 40, requeridoMaximo: 70, estado: 'Brecha' }),
    dimension('ADAP', 'Adaptación al cambio', { valorBruto: 4, percentil: 42, descriptor: 'En desarrollo', requeridoMinimo: 45, requeridoMaximo: 75, estado: 'Brecha' }),
  ],
  noEvaluadas: [
    dimension('ORG', 'Organización y planificación', { valorBruto: 6, percentil: 66, descriptor: 'Esperado para el rol', requeridoMinimo: 60, requeridoMaximo: 90, estado: 'Coincide' }),
    dimension('PRES', 'Tolerancia a la presión', { valorBruto: 4, percentil: 45, descriptor: 'En desarrollo', requeridoMinimo: 50, requeridoMaximo: 80, estado: 'Brecha' }),
    // El puesto la requiere, pero la batería no la evaluó.
    dimension('COM', 'Comunicación', { requeridoMinimo: 55, requeridoMaximo: 85 }),
    // Evaluada sin baremo: no hay percentil para contrastar.
    dimension('LID', 'Liderazgo', { valorBruto: 4, requeridoMinimo: 40, requeridoMaximo: 70 }),
    // Evaluada, pero el puesto no define rango.
    dimension('CREA', 'Creatividad', { valorBruto: 6, percentil: 60, descriptor: 'Esperado para el rol' }),
  ],
}

const resultado = (detector: string, valor: number, umbral: number, marcado: boolean, detalle: string): ResultadoValidezDto => ({
  detector,
  valor,
  umbral,
  marcado,
  detalle: `Instrumento CPS-FICT v1. ${detalle}`,
})

const CONSISTENCIA_PENDIENTE = resultado(
  'CONSISTENCIA_INTERNA',
  0,
  0,
  false,
  'No evaluable: pendiente de definición profesional (el modelo no tiene pares de ítems ni un índice validado).',
)

const RESULTADOS: Record<EscenarioPerfil, ResultadoValidezDto[]> = {
  coincide: [
    resultado('DESEABILIDAD_SOCIAL', 0.4, 0.7, false, 'Promedio de (valor elegido / valor máximo) en 4 ítems de deseabilidad social: 0.4. No supera el umbral 0.7.'),
    resultado('LATENCIA', 0.05, 0.15, false, '1 de 20 ítems respondidos en menos de 800 ms (proporción 0.05). No supera el umbral 0.15.'),
    resultado('PATRON_MECANICO', 3, 6, false, 'Racha más larga de la misma opción: 3; alternancia estricta más larga entre dos opciones: 2. Patrón de mayor longitud: racha de la misma opción (3 ítems). No supera el umbral 6.'),
    CONSISTENCIA_PENDIENTE,
  ],
  conBrechas: [
    resultado('DESEABILIDAD_SOCIAL', 0.4, 0.7, false, 'Promedio de (valor elegido / valor máximo) en 4 ítems de deseabilidad social: 0.4. No supera el umbral 0.7.'),
    resultado('LATENCIA', 0.25, 0.15, true, '5 de 20 ítems respondidos en menos de 800 ms (proporción 0.25). Supera el umbral 0.15: se marca para revisión profesional.'),
    resultado('PATRON_MECANICO', 4, 6, false, 'Racha más larga de la misma opción: 4; alternancia estricta más larga entre dos opciones: 2. Patrón de mayor longitud: racha de la misma opción (4 ítems). No supera el umbral 6.'),
    CONSISTENCIA_PENDIENTE,
  ],
  noEvaluadas: [
    resultado('DESEABILIDAD_SOCIAL', 0, 0, false, 'No evaluable: el instrumento no tiene ítems de deseabilidad social.'),
    resultado('LATENCIA', 0.1, 0.15, false, '2 de 20 ítems respondidos en menos de 800 ms (proporción 0.1). No supera el umbral 0.15.'),
    resultado('PATRON_MECANICO', 3, 6, false, 'Racha más larga de la misma opción: 3; alternancia estricta más larga entre dos opciones: 3. Patrón de mayor longitud: racha y alternancia empatan (3 ítems). No supera el umbral 6.'),
    CONSISTENCIA_PENDIENTE,
  ],
}

/** Mismo texto que EvaluacionService.AvisoValidez en el backend. */
export const AVISO_VALIDEZ =
  'Las marcas señalan aspectos del protocolo para revisión profesional. No son un veredicto: la decisión es del reclutador.'

export function escenarioDe(evaluacionId: string): EscenarioPerfil {
  const encontrado = (Object.keys(ESCENARIOS_PERFIL) as EscenarioPerfil[]).find((e) => ESCENARIOS_PERFIL[e] === evaluacionId)
  return encontrado ?? 'conBrechas'
}

export const perfilFicticio = (evaluacionId: string, escenario = escenarioDe(evaluacionId)): PerfilEvaluacionDto => ({
  evaluacionId,
  fechaCorreccion: '2026-11-02T14:00:00Z',
  dimensiones: DIMENSIONES[escenario],
})

export const validezFicticia = (evaluacionId: string, escenario = escenarioDe(evaluacionId)): ValidezEvaluacionDto => ({
  evaluacionId,
  estado: 'Corregida',
  tieneMarcasValidez: RESULTADOS[escenario].some((r) => r.marcado),
  aviso: AVISO_VALIDEZ,
  resultados: RESULTADOS[escenario],
})
