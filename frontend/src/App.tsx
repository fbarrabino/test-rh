import { Navigate, Route, Routes } from 'react-router'
import { EvaluacionesReclutadorPage } from './paginas/EvaluacionesReclutadorPage'
import { GestionPage } from './paginas/GestionPage'
import { InicioPage } from './paginas/InicioPage'
import { InstrumentosPage } from './paginas/InstrumentosPage'
import { LoginPage } from './paginas/LoginPage'
import { MisEvaluacionesPage } from './paginas/MisEvaluacionesPage'
import { PerfilPuestoPage } from './paginas/PerfilPuestoPage'
import { PerfilEvaluacionPage } from './paginas/PerfilEvaluacionPage'
import { RegistroPage } from './paginas/RegistroPage'
import { RendirEvaluacionPage } from './paginas/RendirEvaluacionPage'
import { ROLES_CANDIDATO, ROLES_GESTION, ROLES_ORGANIZACION } from './sesion/roles'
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
      <Route
        path="/instrumentos"
        element={
          <RutaProtegida roles={ROLES_GESTION}>
            <InstrumentosPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/baterias"
        element={
          <RutaProtegida roles={ROLES_GESTION}>
            <InstrumentosPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/evaluaciones"
        element={
          <RutaProtegida roles={ROLES_GESTION}>
            <EvaluacionesReclutadorPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/gestion/:seccion?"
        element={
          <RutaProtegida roles={ROLES_GESTION}>
            <GestionPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/gestion/puestos/:id/perfil"
        element={
          <RutaProtegida roles={ROLES_ORGANIZACION}>
            <PerfilPuestoPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/evaluaciones/:id/perfil"
        element={
          <RutaProtegida roles={ROLES_GESTION}>
            <PerfilEvaluacionPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/mis-evaluaciones"
        element={
          <RutaProtegida roles={ROLES_CANDIDATO}>
            <MisEvaluacionesPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/mis-evaluaciones/:id"
        element={
          <RutaProtegida roles={ROLES_CANDIDATO}>
            <RendirEvaluacionPage />
          </RutaProtegida>
        }
      />
      <Route path="*" element={<Navigate to="/inicio" replace />} />
    </Routes>
  )
}
