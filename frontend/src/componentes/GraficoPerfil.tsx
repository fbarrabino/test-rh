import type { DimensionPerfilDto } from '../api/psicometria'
import {
  brechaDe,
  claveDimension,
  motivoNoEvaluada,
  ORDEN_POSICIONES,
  POSICIONES,
  posicionDe,
  textoRango,
  type Posicion,
} from './contrastePerfil'

const enEscala = (v: number) => Math.min(100, Math.max(0, v))
const MARCAS = [0, 25, 50, 75, 100]
/** Con menos de tres ejes el radar no forma un área: se usan barras también en escritorio. */
const MINIMO_RADAR = 3

const FORMA: Record<Posicion, string> = {
  Coincide: 'forma-coincide',
  PorDebajo: 'forma-por-debajo',
  PorEncima: 'forma-por-encima',
  NoEvaluada: 'forma-no-evaluada',
}

/** Atributos que comparten radar, barras y tabla: permiten verificar que muestran los mismos valores. */
const datos = (d: DimensionPerfilDto) => ({
  'data-dimension': claveDimension(d),
  'data-percentil': d.percentil ?? '',
  'data-minimo': d.requeridoMinimo ?? '',
  'data-maximo': d.requeridoMaximo ?? '',
  'data-posicion': posicionDe(d),
})

const resumenTexto = (d: DimensionPerfilDto) => {
  const posicion = posicionDe(d)
  return posicion === 'NoEvaluada'
    ? `${d.dimensionNombre}: no evaluada. ${motivoNoEvaluada(d)}.`
    : `${d.dimensionNombre}: percentil ${d.percentil}, rango requerido ${textoRango(d)}, ${POSICIONES[posicion].texto.toLowerCase()}.`
}

// ---------- Radar (escritorio) ----------

const ANCHO = 600
const ALTO = 420
const CX = 300
const CY = 210
const RADIO = 140

function enRadio(indice: number, total: number, r: number) {
  const angulo = (-90 + (360 / total) * indice) * (Math.PI / 180)
  return [CX + r * Math.cos(angulo), CY + r * Math.sin(angulo)] as const
}

const punto = (indice: number, total: number, valor: number) => enRadio(indice, total, (RADIO * enEscala(valor)) / 100)

/** Parte en dos renglones las etiquetas largas para que entren en el lienzo. */
function renglones(texto: string): string[] {
  if (texto.length <= 16) return [texto]
  const medio = texto.length / 2
  let corte = -1
  for (let i = 0; i < texto.length; i++) {
    if (texto[i] === ' ' && (corte === -1 || Math.abs(i - medio) < Math.abs(corte - medio))) corte = i
  }
  return corte === -1 ? [texto] : [texto.slice(0, corte), texto.slice(corte + 1)]
}

function Marcador({ posicion, x, y }: { posicion: Posicion; x: number; y: number }) {
  const clase = `perfil-marcador ${FORMA[posicion]}`
  if (posicion === 'PorDebajo') return <path className={clase} d={`M${x - 7} ${y - 5}L${x + 7} ${y - 5}L${x} ${y + 7}Z`} />
  if (posicion === 'PorEncima') return <path className={clase} d={`M${x - 7} ${y + 5}L${x + 7} ${y + 5}L${x} ${y - 7}Z`} />
  return <circle className={clase} cx={x} cy={y} r={5.5} />
}

function RadarPerfil({ dimensiones }: { dimensiones: DimensionPerfilDto[] }) {
  const total = dimensiones.length
  const poligono = (valor: (i: number) => number) =>
    dimensiones.map((_, i) => punto(i, total, valor(i)).map((n) => n.toFixed(1)).join(',')).join(' ')
  const todasConPercentil = dimensiones.every((d) => d.percentil !== null)

  return (
    <svg
      className="perfil-radar"
      viewBox={`0 0 ${ANCHO} ${ALTO}`}
      role="img"
      aria-label="Radar del percentil del candidato frente al rango requerido. Los mismos valores están en la tabla equivalente."
    >
      {[25, 50, 75, 100].map((nivel) => (
        <polygon key={nivel} className="perfil-radar-grilla" points={poligono(() => nivel)} />
      ))}
      {[25, 50, 75].map((nivel) => (
        <text key={nivel} className="perfil-radar-nivel" x={CX - 10} y={CY - (RADIO * nivel) / 100} textAnchor="end" dominantBaseline="middle">
          P{nivel}
        </text>
      ))}
      {todasConPercentil && <polygon className="perfil-radar-candidato" points={poligono((i) => dimensiones[i].percentil!)} />}
      {dimensiones.map((d, i) => {
        const posicion = posicionDe(d)
        const [x, y] = punto(i, total, 100)
        const [lx, ly] = enRadio(i, total, RADIO + 16)
        const ancla = Math.abs(lx - CX) < 4 ? 'middle' : lx > CX ? 'start' : 'end'
        const lineas = renglones(posicion === 'NoEvaluada' ? `${d.dimensionNombre} (no evaluada)` : d.dimensionNombre)
        const hayRango = d.requeridoMinimo !== null && d.requeridoMaximo !== null
        const [bx1, by1] = hayRango ? punto(i, total, d.requeridoMinimo!) : [0, 0]
        const [bx2, by2] = hayRango ? punto(i, total, d.requeridoMaximo!) : [0, 0]
        const marca = d.percentil !== null ? punto(i, total, d.percentil) : null
        return (
          <g key={claveDimension(d)} className="perfil-radar-dimension" {...datos(d)}>
            <title>{resumenTexto(d)}</title>
            <line className="perfil-radar-eje" x1={CX} y1={CY} x2={x} y2={y} />
            {hayRango && <line className="perfil-radar-banda" x1={bx1} y1={by1} x2={bx2} y2={by2} />}
            {marca && <Marcador posicion={posicion} x={marca[0]} y={marca[1]} />}
            <text
              className={`perfil-radar-etiqueta${posicion === 'NoEvaluada' ? ' no-evaluada' : ''}`}
              x={lx}
              y={ly - ((lineas.length - 1) * 14) / 2}
              textAnchor={ancla}
              dominantBaseline="middle"
            >
              {lineas.map((linea, n) => (
                <tspan key={linea} x={lx} dy={n === 0 ? 0 : 14}>
                  {linea}
                </tspan>
              ))}
            </text>
          </g>
        )
      })}
    </svg>
  )
}

// ---------- Barras horizontales (móvil, o pocos ejes) ----------

function BarrasPerfil({ dimensiones, siempre }: { dimensiones: DimensionPerfilDto[]; siempre: boolean }) {
  return (
    <div className={`perfil-barras${siempre ? ' perfil-barras-siempre' : ''}`} aria-hidden="true">
      <div className="perfil-escala-marcas">
        {MARCAS.map((m) => (
          <span key={m} style={{ left: `${m}%` }}>
            P{m}
          </span>
        ))}
      </div>
      <ul className="perfil-dimensiones">
        {dimensiones.map((d) => {
          const posicion = posicionDe(d)
          const estado = POSICIONES[posicion]
          const hayRango = d.requeridoMinimo !== null && d.requeridoMaximo !== null
          return (
            <li key={claveDimension(d)} className={`perfil-fila acento-${estado.acento}`} title={resumenTexto(d)} {...datos(d)}>
              <div className="perfil-fila-cabecera">
                <strong>{d.dimensionNombre}</strong>
                <span className="perfil-estado">
                  <span className="perfil-icono">{estado.icono}</span> {estado.texto}
                </span>
              </div>
              <div className="perfil-pista">
                {hayRango && (
                  <span
                    className="perfil-rango"
                    style={{
                      left: `${enEscala(d.requeridoMinimo!)}%`,
                      width: `${enEscala(d.requeridoMaximo!) - enEscala(d.requeridoMinimo!)}%`,
                    }}
                  />
                )}
                {d.percentil !== null && (
                  <span className={`perfil-marca ${FORMA[posicion]}`} style={{ left: `${enEscala(d.percentil)}%` }} />
                )}
              </div>
              <p className="perfil-detalle">
                {d.percentil !== null ? `P${d.percentil}` : motivoNoEvaluada(d)}
                {hayRango && ` · rango ${textoRango(d)}`}
              </p>
            </li>
          )
        })}
      </ul>
    </div>
  )
}

/**
 * Contraste perfil vs. requerido (RF-06) sobre la escala de percentiles 0 a 100 (contratos-evaluacion.md, decisión 1).
 * Escritorio: radar. Móvil (≤ 640 px, por CSS): barras horizontales. El estado nunca va solo por color:
 * cada marca tiene forma propia (círculo, triángulo hacia abajo o hacia arriba) y la tabla equivalente lo dice en texto.
 */
export function GraficoPerfil({ dimensiones }: { dimensiones: DimensionPerfilDto[] }) {
  const conRadar = dimensiones.length >= MINIMO_RADAR
  return (
    <figure className="perfil-grafico">
      {conRadar && <RadarPerfil dimensiones={dimensiones} />}
      <BarrasPerfil dimensiones={dimensiones} siempre={!conRadar} />
      <figcaption className="radar-leyenda">
        <span className="radar-leyenda-item">
          <i className="muestra muestra-banda" aria-hidden="true" />
          Rango requerido del puesto
        </span>
        {ORDEN_POSICIONES.map((p) => (
          <span key={p} className="radar-leyenda-item">
            <svg className="perfil-leyenda-forma" viewBox="0 0 16 16" aria-hidden="true">
              <Marcador posicion={p} x={8} y={8} />
            </svg>
            {p === 'NoEvaluada' ? 'Percentil sin rango para contrastar' : `Percentil del candidato: ${POSICIONES[p].texto.toLowerCase()}`}
          </span>
        ))}
      </figcaption>
    </figure>
  )
}

/** Tabla equivalente al gráfico (accesibilidad): mismas dimensiones, mismo orden, mismos valores. */
export function TablaPerfil({ dimensiones }: { dimensiones: DimensionPerfilDto[] }) {
  return (
    <div className="tabla-contenedor">
      <table className="tabla-puntajes" aria-label="Tabla equivalente del gráfico">
        <thead>
          <tr>
            <th scope="col">Dimensión</th>
            <th scope="col">Percentil</th>
            <th scope="col">Rango requerido</th>
            <th scope="col">Estado</th>
            <th scope="col">Brecha</th>
            <th scope="col">Puntaje bruto</th>
            <th scope="col">Descriptor</th>
          </tr>
        </thead>
        <tbody>
          {dimensiones.map((d) => {
            const posicion = posicionDe(d)
            const estado = POSICIONES[posicion]
            const brecha = brechaDe(d)
            return (
              <tr key={claveDimension(d)} {...datos(d)}>
                <th scope="row">
                  {d.dimensionNombre} <span className="texto-secundario">({d.instrumentoCodigo} · {d.dimensionCodigo})</span>
                </th>
                <td>{d.percentil ?? '—'}</td>
                <td>{textoRango(d)}</td>
                <td className={`perfil-celda-estado acento-${estado.acento}`}>
                  <span className="perfil-icono" aria-hidden="true">
                    {estado.icono}
                  </span>{' '}
                  {estado.texto}
                  {posicion === 'NoEvaluada' && <span className="texto-secundario"> · {motivoNoEvaluada(d)}</span>}
                </td>
                <td>{brecha ?? '—'}</td>
                <td>{d.valorBruto ?? '—'}</td>
                <td>{d.descriptor ?? '—'}</td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}
