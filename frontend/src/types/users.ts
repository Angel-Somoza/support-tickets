import type { UserRole } from './auth';

export interface CreateUserPayload {
  fullName: string;
  email: string;
  area: string;
  role: UserRole;
  password: string;
  specialty: string;
}

export interface CreatedUser {
  id: number;
  code: string;
  fullName: string;
  email: string;
  area: string;
  role: UserRole;
  specialty: string | null;
}
