/**
 * Ilustración del panel de marca: el contraste perfil del candidato vs. perfil requerido del puesto (RF-06).
 * Los valores son ficticios y solo decorativos.
 */
const DIMENSIONES = [
  { nombre: 'Razonamiento', min: 60, max: 90, candidato: 82 },
  { nombre: 'Estabilidad', min: 50, max: 80, candidato: 66 },
  { nombre: 'Trabajo en equipo', min: 55, max: 85, candidato: 88 },
  { nombre: 'Resultados', min: 65, max: 95, candidato: 74 },
  { nombre: 'Liderazgo', min: 40, max: 70, candidato: 34 },
  { nombre: 'Adaptación', min: 50, max: 80, candidato: 71 },
]

const C = 170 // centro
const R = 112 // radio del 100 %

function punto(indice: number, valor: number) {
  const angulo = (-90 + (360 / DIMENSIONES.length) * indice) * (Math.PI / 180)
  const r = (R * valor) / 100
  return [C + r * Math.cos(angulo), C + r * Math.sin(angulo)] as const
}

const poligono = (valores: number[]) =>
  valores.map((v, i) => punto(i, v).map((n) => n.toFixed(1)).join(',')).join(' ')

const trazo = (valores: number[]) => `M${poligono(valores).replaceAll(' ', 'L')}Z`

export function PerfilRadar() {
  const candidato = DIMENSIONES.map((d) => d.candidato)
  // Banda del rango esperado: polígono del máximo menos el del mínimo (evenodd).
  const banda = `${trazo(DIMENSIONES.map((d) => d.max))} ${trazo(DIMENSIONES.map((d) => d.min))}`

  return (
    <figure className="radar">
      <svg
        viewBox="0 0 340 340"
        role="img"
        aria-label="Ilustración: perfil de un candidato comparado con el rango requerido por un puesto."
      >
        {[25, 50, 75, 100].map((nivel) => (
          <polygon key={nivel} className="radar-grilla" points={poligono(DIMENSIONES.map(() => nivel))} />
        ))}
        {DIMENSIONES.map((d, i) => {
          const [x, y] = punto(i, 100)
          const [lx, ly] = punto(i, 124)
          const ancla = Math.abs(lx - C) < 4 ? 'middle' : lx > C ? 'start' : 'end'
          return (
            <g key={d.nombre}>
              <line className="radar-eje" x1={C} y1={C} x2={x} y2={y} />
              <text className="radar-etiqueta" x={lx} y={ly} textAnchor={ancla} dominantBaseline="middle">
                {d.nombre}
              </text>
            </g>
          )
        })}
        <path className="radar-banda" d={banda} fillRule="evenodd" />
        <g className="radar-candidato">
          <polygon points={poligono(candidato)} />
          {candidato.map((v, i) => {
            const [x, y] = punto(i, v)
            return <circle key={DIMENSIONES[i].nombre} cx={x} cy={y} r={3.5} />
          })}
        </g>
      </svg>
      <figcaption className="radar-leyenda">
        <span className="radar-leyenda-item">
          <i className="muestra muestra-candidato" aria-hidden="true" />
          Perfil del candidato
        </span>
        <span className="radar-leyenda-item">
          <i className="muestra muestra-banda" aria-hidden="true" />
          Rango requerido del puesto
        </span>
      </figcaption>
    </figure>
  )
}
