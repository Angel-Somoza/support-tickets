import { Navigate } from 'react-router-dom';
import { FullScreenLoader } from '../components/FullScreenLoader';
import { useAuth } from './useAuth';
import { homePathFor } from './roles';

export function RootRedirect() {
  const { user, initializing } = useAuth();

  if (initializing) {
    return <FullScreenLoader />;
  }

  return <Navigate to={user ? homePathFor(user.role) : '/login'} replace />;
}
