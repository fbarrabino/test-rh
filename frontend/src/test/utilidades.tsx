import { render } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { vi } from 'vitest'
import type { Sesion } from '../api/auth'
import { App } from '../App'
import { SesionProvider } from '../sesion/Sesion'

// Datos ficticios.
export const SESION: Sesion = {
  token: 'token-de-prueba',
  expiraEn: new Date(Date.now() + 60 * 60 * 1000).toISOString(),
  usuario: { id: '00000000-0000-0000-0000-000000000001', email: 'ficticia@example.com', rol: 'Candidato', nombre: 'Ficticia' },
}

export function renderApp(ruta: string) {
  const usuario = userEvent.setup()
  render(
    <MemoryRouter initialEntries={[ruta]}>
      <SesionProvider>
        <App />
      </SesionProvider>
    </MemoryRouter>,
  )
  return usuario
}

export const json = (cuerpo: unknown, status = 200) =>
  new Response(JSON.stringify(cuerpo), { status, headers: { 'Content-Type': 'application/json' } })

/** Reemplaza fetch con las respuestas dadas, en orden. */
export function mockFetch(...respuestas: (Response | Error)[]) {
  const fetchFalso = vi.fn()
  for (const r of respuestas) {
    if (r instanceof Error) fetchFalso.mockRejectedValueOnce(r)
    else fetchFalso.mockResolvedValueOnce(r)
  }
  vi.stubGlobal('fetch', fetchFalso)
  return fetchFalso
}

export const cuerpoEnviado = (fetchFalso: ReturnType<typeof vi.fn>, llamada = 0) =>
  JSON.parse((fetchFalso.mock.calls[llamada][1] as RequestInit).body as string)
