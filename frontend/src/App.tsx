import { Navigate, Route, Routes } from 'react-router'
import { AuditoriaPage } from './paginas/AuditoriaPage'
import { CandidatoPerfilPage } from './paginas/CandidatoPerfilPage'
import { EvaluacionesReclutadorPage } from './paginas/EvaluacionesReclutadorPage'
import { GestionPage } from './paginas/GestionPage'
import { InformeEvaluacionPage } from './paginas/InformeEvaluacionPage'
import { InicioPage } from './paginas/InicioPage'
import { InstrumentosPage } from './paginas/InstrumentosPage'
import { InvitacionesPage } from './paginas/InvitacionesPage'
import { LoginPage } from './paginas/LoginPage'
import { MisDatosPage } from './paginas/MisDatosPage'
import { MiReportePage } from './paginas/MiReportePage'
import { MisEvaluacionesPage } from './paginas/MisEvaluacionesPage'
import { PerfilPuestoPage } from './paginas/PerfilPuestoPage'
import { PerfilEvaluacionPage } from './paginas/PerfilEvaluacionPage'
import { PostulacionesPage } from './paginas/PostulacionesPage'
import { RegistroPage } from './paginas/RegistroPage'
import { RendirEvaluacionPage } from './paginas/RendirEvaluacionPage'
import { ReunionesPage } from './paginas/ReunionesPage'
import { SolicitudesAdminPage } from './paginas/SolicitudesAdminPage'
import { SolicitudesIAPage } from './paginas/SolicitudesIAPage'
import { TableroPage } from './paginas/TableroPage'
import {
  ROLES_ADMINISTRADOR,
  ROLES_CANDIDATO,
  ROLES_GESTION,
  ROLES_PSICOMETRIA,
  ROLES_TODOS,
  puedeGestionarEquipoEmpresa,
} from './sesion/roles'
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
          <RutaProtegida roles={ROLES_PSICOMETRIA}>
            <InstrumentosPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/baterias"
        element={
          <RutaProtegida roles={ROLES_PSICOMETRIA}>
            <InstrumentosPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/evaluaciones"
        element={
          <RutaProtegida roles={ROLES_PSICOMETRIA}>
            <EvaluacionesReclutadorPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/tablero"
        element={
          <RutaProtegida roles={ROLES_GESTION}>
            <TableroPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/postulaciones"
        element={
          <RutaProtegida roles={ROLES_GESTION}>
            <PostulacionesPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/reuniones"
        element={
          <RutaProtegida roles={ROLES_TODOS}>
            <ReunionesPage />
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
        path="/candidatos/:id"
        element={
          <RutaProtegida roles={['Administrador', 'Reclutador']}>
            <CandidatoPerfilPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/invitaciones"
        element={
          <RutaProtegida roles={ROLES_GESTION} permitido={puedeGestionarEquipoEmpresa}>
            <InvitacionesPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/gestion/puestos/:id/perfil"
        element={
          <RutaProtegida roles={ROLES_GESTION} permitido={puedeGestionarEquipoEmpresa}>
            <PerfilPuestoPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/evaluaciones/:id/perfil"
        element={
          <RutaProtegida roles={ROLES_PSICOMETRIA}>
            <PerfilEvaluacionPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/evaluaciones/:id/informe"
        element={
          <RutaProtegida roles={ROLES_GESTION}>
            <InformeEvaluacionPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/mis-evaluaciones/:id/reporte"
        element={
          <RutaProtegida roles={ROLES_CANDIDATO}>
            <MiReportePage />
          </RutaProtegida>
        }
      />
      <Route
        path="/solicitudes-derechos"
        element={
          <RutaProtegida roles={ROLES_ADMINISTRADOR}>
            <SolicitudesAdminPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/auditoria"
        element={
          <RutaProtegida roles={ROLES_ADMINISTRADOR}>
            <AuditoriaPage />
          </RutaProtegida>
        }
      />
      <Route
        path="/ia/solicitudes"
        element={
          <RutaProtegida roles={ROLES_ADMINISTRADOR}>
            <SolicitudesIAPage />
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
      <Route
        path="/mis-datos"
        element={
          <RutaProtegida roles={ROLES_CANDIDATO}>
            <MisDatosPage />
          </RutaProtegida>
        }
      />
      <Route path="*" element={<Navigate to="/inicio" replace />} />
    </Routes>
  )
}
