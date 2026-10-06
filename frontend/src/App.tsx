import { Navigate, Route, Routes } from 'react-router'
import { InicioPage } from './paginas/InicioPage'
import { LoginPage } from './paginas/LoginPage'
import { RegistroPage } from './paginas/RegistroPage'
import { RutaProtegida } from './sesion/Sesion'

export function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/registro" element={<RegistroPage />} />
      <Route
        path="/inicio"
        element={
          <RutaProtegida>
            <InicioPage />
          </RutaProtegida>
        }
      />
      <Route path="*" element={<Navigate to="/inicio" replace />} />
    </Routes>
  )
}
