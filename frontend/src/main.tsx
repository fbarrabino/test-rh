import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import { App } from './App'
import { rutasFalsas } from './api/mocks/rutas'
import { crearFetchFalso } from './api/mocks/servidorFalso'
import { SesionProvider } from './sesion/Sesion'
import './index.css'

if (import.meta.env.VITE_API_MOCKS === 'true') {
  window.fetch = crearFetchFalso(rutasFalsas, window.fetch.bind(window))
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <SesionProvider>
        <App />
      </SesionProvider>
    </BrowserRouter>
  </StrictMode>,
)
