import { createContext } from 'react';
import type { SessionUser } from '../types/auth';

export interface AuthContextValue {
  user: SessionUser | null;
  initializing: boolean;
  login: (code: string, password: string) => Promise<SessionUser>;
  logout: () => Promise<void>;
}

export const AuthContext = createContext<AuthContextValue | undefined>(undefined);
