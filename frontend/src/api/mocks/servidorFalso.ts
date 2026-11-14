export type PedidoFalso = { params: Record<string, string>; cuerpo: unknown; url: URL }
export type RespuestaFalsa = { status?: number; cuerpo?: unknown }
type Manejador = (pedido: PedidoFalso) => RespuestaFalsa | Promise<RespuestaFalsa>

/** Clave "MÉTODO /ruta/:param", por ejemplo "GET /api/empresas/:id". */
export type RutasFalsas = Record<string, Manejador>

function coincidir(patron: string, ruta: string): Record<string, string> | null {
  const esperados = patron.split('/')
  const recibidos = ruta.split('/')
  if (esperados.length !== recibidos.length) return null
  const params: Record<string, string> = {}
  for (const [i, segmento] of esperados.entries()) {
    if (segmento.startsWith(':')) params[segmento.slice(1)] = decodeURIComponent(recibidos[i])
    else if (segmento !== recibidos[i]) return null
  }
  return params
}

/**
 * fetch que responde en memoria las rutas registradas y delega el resto en `fetchReal`.
 * Permite desarrollar un frontend contra los contratos antes de que exista su API:
 * al integrar, se quita la ruta falsa y el mismo código pega contra el backend.
 */
export function crearFetchFalso(rutas: RutasFalsas, fetchReal: typeof fetch): typeof fetch {
  const tabla = Object.entries(rutas).map(([clave, manejador]) => {
    const [metodo, patron] = clave.split(' ')
    return { metodo, patron, manejador }
  })

  return async (entrada, init) => {
    const url = new URL(String(entrada), 'http://localhost')
    const metodo = (init?.method ?? 'GET').toUpperCase()
    for (const { metodo: esperado, patron, manejador } of tabla) {
      const params = esperado === metodo ? coincidir(patron, url.pathname) : null
      if (!params) continue
      const cuerpo = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined
      const respuesta = await manejador({ params, cuerpo, url })
      const status = respuesta.status ?? 200
      if (status === 204 || status === 304) {
        return new Response(null, { status })
      }
      return new Response(JSON.stringify(respuesta.cuerpo ?? null), {
        status,
        headers: { 'Content-Type': 'application/json' },
      })
    }
    return fetchReal(entrada, init)
  }
}
