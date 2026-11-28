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

export interface UserDetail extends CreatedUser {
  isActive: boolean;
}

export interface UserFilters {
  search: string;
  role: '' | UserRole;
  status: '' | 'active' | 'inactive';
}

export interface UpdateUserPayload {
  fullName: string;
  email: string;
  area: string;
  specialty: string | null;
  isActive: boolean;
  password?: string;
}
