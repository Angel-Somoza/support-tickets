import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import * as authApi from '../api/authApi';
import { setUnauthorizedHandler } from '../api/httpClient';
import type { SessionUser } from '../types/auth';
import { AuthContext } from './authContext';
import { isUserRole } from './roles';

function toValidUser(candidate: SessionUser | null | undefined): SessionUser | null {
  return candidate && isUserRole(candidate.role) ? candidate : null;
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<SessionUser | null>(null);
  const [initializing, setInitializing] = useState(true);

  useEffect(() => {
    setUnauthorizedHandler(() => setUser(null));
    return () => setUnauthorizedHandler(null);
  }, []);

  useEffect(() => {
    const controller = new AbortController();

    authApi
      .fetchCurrentUser(controller.signal)
      .then((current) => setUser(toValidUser(current)))
      .catch(() => {
        if (!controller.signal.aborted) {
          setUser(null);
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setInitializing(false);
        }
      });

    return () => controller.abort();
  }, []);

  const login = useCallback(async (code: string, password: string) => {
    const response = await authApi.login(code, password);
    const validUser = toValidUser(response.user);
    if (!validUser) {
      throw new Error('Invalid session user');
    }
    setUser(validUser);
    return validUser;
  }, []);

  const logout = useCallback(async () => {
    try {
      await authApi.logout();
    } finally {
      setUser(null);
    }
  }, []);

  const value = useMemo(() => ({ user, initializing, login, logout }), [user, initializing, login, logout]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
