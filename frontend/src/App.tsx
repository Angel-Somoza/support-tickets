import { Route, Routes } from 'react-router-dom';
import { ProtectedRoute } from './auth/ProtectedRoute';
import { PublicOnlyRoute } from './auth/PublicOnlyRoute';
import { RootRedirect } from './auth/RootRedirect';
import { AppLayout } from './components/AppLayout';
import { CreateTicketPage } from './pages/create-ticket/CreateTicketPage';
import { HomePage } from './pages/home/HomePage';
import { LoginPage } from './pages/login/LoginPage';
import { RegisterUserPage } from './pages/register-user/RegisterUserPage';
import { TicketsPage } from './pages/tickets/TicketsPage';
import { EditUserPage } from './pages/users/EditUserPage';
import { UsersPage } from './pages/users/UsersPage';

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
          <Route path="/admin/tickets" element={<TicketsPage />} />
          <Route path="/admin/tickets/nuevo" element={<CreateTicketPage />} />
          <Route path="/admin/usuarios" element={<UsersPage />} />
          <Route path="/admin/usuarios/nuevo" element={<RegisterUserPage />} />
          <Route path="/admin/usuarios/:id/editar" element={<EditUserPage />} />
        </Route>
      </Route>

      <Route element={<ProtectedRoute allowedRoles={['Technician']} />}>
        <Route element={<AppLayout />}>
          <Route path="/tecnico" element={<HomePage />} />
          <Route path="/tecnico/tickets" element={<TicketsPage />} />
        </Route>
      </Route>

      <Route element={<ProtectedRoute allowedRoles={['Requester']} />}>
        <Route element={<AppLayout />}>
          <Route path="/solicitante" element={<HomePage />} />
          <Route path="/solicitante/tickets" element={<TicketsPage />} />
          <Route path="/solicitante/tickets/nuevo" element={<CreateTicketPage />} />
        </Route>
      </Route>

      <Route path="*" element={<RootRedirect />} />
    </Routes>
  );
}
