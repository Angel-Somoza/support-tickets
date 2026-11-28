export type UserRole = 'Administrator' | 'Technician' | 'Requester';

export interface SessionUser {
  id: number;
  name: string;
  role: UserRole;
}

export interface LoginResponse {
  user: SessionUser;
}
