import type { DimensionPerfilDto } from '../api/psicometria'

/**
 * Presentación del contraste perfil vs. requerido (EVA-08). Lógica pura y sin estado.
 * La posición sale de comparar el percentil con el rango requerido, igual que lo dibuja el gráfico;
 * el estado que manda el servidor (EVA-06) no se recalcula y solo se usa para «AProfundizar».
 * Ningún texto es un veredicto sobre la persona: describe la posición respecto del rango.
 */
export type Posicion = 'Coincide' | 'PorDebajo' | 'PorEncima' | 'NoEvaluada'

export const POSICIONES: Record<Posicion, { texto: string; icono: string; acento: string }> = {
  Coincide: { texto: 'Coincide', icono: '✓', acento: 'esmeralda' },
  PorDebajo: { texto: 'Por debajo', icono: '▼', acento: 'coral' },
  PorEncima: { texto: 'Por encima', icono: '▲', acento: 'cielo' },
  NoEvaluada: { texto: 'No evaluada', icono: '–', acento: 'neutro' },
}

export const ORDEN_POSICIONES: Posicion[] = ['Coincide', 'PorDebajo', 'PorEncima', 'NoEvaluada']

type ConRango = DimensionPerfilDto & { percentil: number; requeridoMinimo: number; requeridoMaximo: number }

const contrastable = (d: DimensionPerfilDto): d is ConRango =>
  d.percentil !== null && d.requeridoMinimo !== null && d.requeridoMaximo !== null

/** Los límites del rango cuentan como dentro (coincide). */
export function posicionDe(d: DimensionPerfilDto): Posicion {
  if (!contrastable(d)) return 'NoEvaluada'
  if (d.percentil < d.requeridoMinimo) return 'PorDebajo'
  if (d.percentil > d.requeridoMaximo) return 'PorEncima'
  return 'Coincide'
}

/** Distancia en puntos de percentil al límite más cercano del rango; 0 dentro del rango; null si no se contrasta. */
export function brechaDe(d: DimensionPerfilDto): number | null {
  if (!contrastable(d)) return null
  if (d.percentil < d.requeridoMinimo) return d.requeridoMinimo - d.percentil
  if (d.percentil > d.requeridoMaximo) return d.percentil - d.requeridoMaximo
  return 0
}

/** Por qué una dimensión no se contrasta, en palabras para el reclutador. */
export function motivoNoEvaluada(d: DimensionPerfilDto): string {
  if (d.valorBruto === null) return 'La batería no evaluó esta dimensión'
  if (d.percentil === null) return 'Sin baremo: no se ubica en la escala de percentiles'
  return 'El puesto no define un rango para esta dimensión'
}

export const textoRango = (d: DimensionPerfilDto) =>
  d.requeridoMinimo !== null && d.requeridoMaximo !== null
    ? `${d.requeridoMinimo} a ${d.requeridoMaximo}`
    : 'Sin rango definido'

export type AspectoAProfundizar = { dimension: DimensionPerfilDto; brecha: number | null; texto: string }

export const claveDimension = (d: DimensionPerfilDto) => `${d.instrumentoCodigo}-${d.dimensionCodigo}`

/**
 * Aspectos para preparar la entrevista, de mayor a menor brecha:
 * primero las dimensiones fuera del rango, luego las que EVA-06 señala «AProfundizar» dentro del rango (brecha 0)
 * y al final las que el puesto requiere pero no se pudieron contrastar (brecha desconocida).
 */
export function aspectosAProfundizar(dimensiones: DimensionPerfilDto[]): AspectoAProfundizar[] {
  const aspectos: AspectoAProfundizar[] = []
  for (const d of dimensiones) {
    const posicion = posicionDe(d)
    const brecha = brechaDe(d)
    if (posicion === 'PorDebajo' || posicion === 'PorEncima') {
      const sentido = posicion === 'PorDebajo' ? 'por debajo del mínimo' : 'por encima del máximo'
      aspectos.push({
        dimension: d,
        brecha,
        texto: `${brecha} puntos de percentil ${sentido} (percentil ${d.percentil}; rango requerido ${textoRango(d)}).`,
      })
    } else if (posicion === 'Coincide' && d.estado === 'AProfundizar') {
      aspectos.push({
        dimension: d,
        brecha,
        texto: `dentro del rango requerido (percentil ${d.percentil}; rango ${textoRango(d)}); el contraste la señala para profundizar.`,
      })
    } else if (posicion === 'NoEvaluada' && d.requeridoMinimo !== null && d.requeridoMaximo !== null) {
      aspectos.push({
        dimension: d,
        brecha: null,
        texto: `el puesto la requiere (rango ${textoRango(d)}) pero no se pudo contrastar: ${motivoNoEvaluada(d).toLowerCase()}.`,
      })
    }
  }
  return aspectos.sort((a, b) => {
    if (a.brecha === null || b.brecha === null) return a.brecha === b.brecha ? 0 : a.brecha === null ? 1 : -1
    return b.brecha - a.brecha
  })
}
