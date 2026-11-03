import type { DimensionPerfilDto, EstadoDimension } from '../api/psicometria'

/** Texto de cada estado: describe la posición respecto del rango, nunca un veredicto sobre la persona. */
const ESTADOS: Record<EstadoDimension, { texto: string; acento: string }> = {
  Coincide: { texto: 'Dentro del rango requerido', acento: 'esmeralda' },
  Brecha: { texto: 'Fuera del rango requerido', acento: 'coral' },
  AProfundizar: { texto: 'A profundizar en la entrevista', acento: 'ambar' },
}

const MARCAS = [0, 25, 50, 75, 100]

function sentidoBrecha(d: DimensionPerfilDto) {
  if (d.percentil === null || d.requeridoMinimo === null || d.requeridoMaximo === null) return ''
  if (d.percentil < d.requeridoMinimo) return ' (por debajo del mínimo)'
  if (d.percentil > d.requeridoMaximo) return ' (por encima del máximo)'
  return ''
}

const enEscala = (v: number) => Math.min(100, Math.max(0, v))

/**
 * Contraste perfil vs. requerido (RF-06) sobre la escala de percentiles 0 a 100 (contratos-evaluacion.md, decisión 1).
 * Cada fila dice en texto lo mismo que muestra la barra; la barra es solo visual.
 */
export function GraficoPerfil({ dimensiones }: { dimensiones: DimensionPerfilDto[] }) {
  return (
    <div className="perfil-grafico">
      <div className="perfil-escala-marcas" aria-hidden="true">
        {MARCAS.map((m) => (
          <span key={m} style={{ left: `${m}%` }}>
            P{m}
          </span>
        ))}
      </div>
      <ul className="perfil-dimensiones" aria-label="Dimensiones">
        {dimensiones.map((d) => {
          const estado = d.estado ? ESTADOS[d.estado] : null
          const hayRango = d.requeridoMinimo !== null && d.requeridoMaximo !== null
          return (
            <li key={`${d.instrumentoCodigo}-${d.dimensionCodigo}`} className={`perfil-fila acento-${estado?.acento ?? 'neutro'}`}>
              <div className="perfil-fila-cabecera">
                <strong>{d.dimensionNombre}</strong>{' '}
                <span className="texto-secundario">({d.dimensionCodigo})</span>
                <span className="perfil-estado">
                  {estado ? estado.texto + (d.estado === 'Brecha' ? sentidoBrecha(d) : '') : 'Sin contraste'}
                </span>
              </div>

              <div className="perfil-pista" aria-hidden="true">
                {hayRango && (
                  <span
                    className="perfil-rango"
                    style={{
                      left: `${enEscala(d.requeridoMinimo!)}%`,
                      width: `${enEscala(d.requeridoMaximo!) - enEscala(d.requeridoMinimo!)}%`,
                    }}
                  />
                )}
                {d.percentil !== null && <span className="perfil-marca" style={{ left: `${enEscala(d.percentil)}%` }} />}
              </div>

              <p className="perfil-detalle">
                {d.percentil !== null
                  ? `Percentil ${d.percentil}${d.descriptor ? ` · ${d.descriptor}` : ''}`
                  : 'Sin baremo: no se ubica en la escala de percentiles'}
                {' · '}Puntaje bruto {d.valorBruto}
                {' · '}
                {hayRango
                  ? `Rango requerido: ${d.requeridoMinimo} a ${d.requeridoMaximo}`
                  : 'El puesto no define un rango para esta dimensión'}
              </p>
            </li>
          )
        })}
      </ul>
      <p className="radar-leyenda">
        <span className="radar-leyenda-item">
          <i className="muestra muestra-candidato" aria-hidden="true" />
          Percentil del candidato
        </span>
        <span className="radar-leyenda-item">
          <i className="muestra muestra-banda" aria-hidden="true" />
          Rango requerido del puesto
        </span>
      </p>
    </div>
  )
}
