import { Route, Routes } from 'react-router-dom';
import { ProtectedRoute } from './auth/ProtectedRoute';
import { PublicOnlyRoute } from './auth/PublicOnlyRoute';
import { RootRedirect } from './auth/RootRedirect';
import { AppLayout } from './components/AppLayout';
import { HomePage } from './pages/home/HomePage';
import { LoginPage } from './pages/login/LoginPage';
import { RegisterUserPage } from './pages/register-user/RegisterUserPage';

export function App() {
  return (
    <Routes>
      <Route
        path="/login"
        element={
          <PublicOnlyRoute>
            <LoginPage />
          </PublicOnlyRoute>
        }
      />

      <Route element={<ProtectedRoute allowedRoles={['Administrator']} />}>
        <Route element={<AppLayout />}>
          <Route path="/admin" element={<HomePage />} />
          <Route path="/admin/usuarios/nuevo" element={<RegisterUserPage />} />
        </Route>
      </Route>

      <Route element={<ProtectedRoute allowedRoles={['Technician']} />}>
        <Route element={<AppLayout />}>
          <Route path="/tecnico" element={<HomePage />} />
        </Route>
      </Route>

      <Route element={<ProtectedRoute allowedRoles={['Requester']} />}>
        <Route element={<AppLayout />}>
          <Route path="/solicitante" element={<HomePage />} />
        </Route>
      </Route>

      <Route path="*" element={<RootRedirect />} />
    </Routes>
  );
}
