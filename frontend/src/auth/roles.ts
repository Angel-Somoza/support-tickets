import type { UserRole } from '../types/auth';

export const ROLE_LABELS: Record<UserRole, string> = {
  Administrator: 'Administrador',
  Technician: 'Técnico',
  Requester: 'Solicitante'
};

export const ROLE_HOME: Record<UserRole, string> = {
  Administrator: '/admin',
  Technician: '/tecnico',
  Requester: '/solicitante'
};

export function isUserRole(value: unknown): value is UserRole {
  return typeof value === 'string' && Object.prototype.hasOwnProperty.call(ROLE_HOME, value);
}

export function homePathFor(role: UserRole): string {
  return ROLE_HOME[role];
}
