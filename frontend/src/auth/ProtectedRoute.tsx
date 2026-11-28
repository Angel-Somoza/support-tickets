import { Navigate, Outlet } from 'react-router-dom';
import { FullScreenLoader } from '../components/FullScreenLoader';
import type { UserRole } from '../types/auth';
import { useAuth } from './useAuth';
import { homePathFor } from './roles';

interface ProtectedRouteProps {
  allowedRoles: UserRole[];
}

export function ProtectedRoute({ allowedRoles }: ProtectedRouteProps) {
  const { user, initializing } = useAuth();

  if (initializing) {
    return <FullScreenLoader />;
  }

  if (!user) {
    return <Navigate to="/login" replace />;
  }

  if (!allowedRoles.includes(user.role)) {
    return <Navigate to={homePathFor(user.role)} replace />;
  }

  return <Outlet />;
}
