import type { ReactNode } from 'react';
import { Navigate } from 'react-router-dom';
import { FullScreenLoader } from '../components/FullScreenLoader';
import { useAuth } from './useAuth';
import { homePathFor } from './roles';

export function PublicOnlyRoute({ children }: { children: ReactNode }) {
  const { user, initializing } = useAuth();

  if (initializing) {
    return <FullScreenLoader />;
  }

  if (user) {
    return <Navigate to={homePathFor(user.role)} replace />;
  }

  return <>{children}</>;
}
