import type { LoginResponse, SessionUser } from '../types/auth';
import { request } from './httpClient';

export function login(code: string, password: string): Promise<LoginResponse> {
  return request<LoginResponse>('/auth/login', {
    method: 'POST',
    body: { code, password },
    skipUnauthorizedHandler: true
  });
}

export function fetchCurrentUser(signal?: AbortSignal): Promise<SessionUser> {
  return request<SessionUser>('/auth/me', { signal, skipUnauthorizedHandler: true });
}

export function logout(): Promise<void> {
  return request<void>('/auth/logout', { method: 'POST', skipUnauthorizedHandler: true });
}
