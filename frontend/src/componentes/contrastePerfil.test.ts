import { describe, expect, it } from 'vitest'
import type { DimensionPerfilDto } from '../api/psicometria'
import { aspectosAProfundizar, brechaDe, motivoNoEvaluada, posicionDe } from './contrastePerfil'

// Datos ficticios.
const dim = (codigo: string, valores: Partial<DimensionPerfilDto>): DimensionPerfilDto => ({
  instrumentoCodigo: 'FICT',
  dimensionCodigo: codigo,
  dimensionNombre: `Dimensión ${codigo}`,
  valorBruto: 5,
  percentil: 50,
  descriptor: null,
  requeridoMinimo: 40,
  requeridoMaximo: 60,
  estado: 'Coincide',
  ...valores,
})

describe('posición y brecha', () => {
  it.each([
    [40, 'Coincide', 0],
    [60, 'Coincide', 0],
    [39, 'PorDebajo', 1],
    [75, 'PorEncima', 15],
  ] as const)('percentil %i en el rango 40 a 60 → %s con brecha %i', (percentil, posicion, brecha) => {
    const d = dim('A', { percentil })
    expect(posicionDe(d)).toBe(posicion)
    expect(brechaDe(d)).toBe(brecha)
  })

  it.each([
    [{ valorBruto: null, percentil: null }, 'La batería no evaluó esta dimensión'],
    [{ percentil: null }, 'Sin baremo: no se ubica en la escala de percentiles'],
    [{ requeridoMinimo: null, requeridoMaximo: null }, 'El puesto no define un rango para esta dimensión'],
  ])('sin percentil o sin rango es «No evaluada» y explica el motivo', (valores, motivo) => {
    const d = dim('A', valores)
    expect(posicionDe(d)).toBe('NoEvaluada')
    expect(brechaDe(d)).toBeNull()
    expect(motivoNoEvaluada(d)).toBe(motivo)
  })
})

describe('aspectos a profundizar', () => {
  it('ordena de mayor a menor brecha, con las señaladas dentro del rango y las no contrastables al final', () => {
    const aspectos = aspectosAProfundizar([
      dim('COINCIDE', { percentil: 50 }),
      dim('SINEVAL', { valorBruto: null, percentil: null }),
      dim('CHICA', { percentil: 35, estado: 'Brecha' }),
      dim('SENALADA', { percentil: 41, estado: 'AProfundizar' }),
      dim('GRANDE', { percentil: 90, estado: 'Brecha' }),
      dim('SINRANGO', { requeridoMinimo: null, requeridoMaximo: null, estado: null }),
    ])

    expect(aspectos.map((a) => a.dimension.dimensionCodigo)).toEqual(['GRANDE', 'CHICA', 'SENALADA', 'SINEVAL'])
    expect(aspectos.map((a) => a.brecha)).toEqual([30, 5, 0, null])
    expect(aspectos[0].texto).toContain('30 puntos de percentil por encima del máximo')
    expect(aspectos[1].texto).toContain('5 puntos de percentil por debajo del mínimo')
  })

  it('sin brechas ni señales no hay aspectos', () => {
    expect(aspectosAProfundizar([dim('A', {}), dim('B', { percentil: 60 })])).toEqual([])
  })
})
