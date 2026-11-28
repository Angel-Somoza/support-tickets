import type { CreatedUser, CreateUserPayload, UpdateUserPayload, UserDetail, UserFilters } from '../types/users';
import { request } from './httpClient';

export function createUser(payload: CreateUserPayload): Promise<CreatedUser> {
  return request<CreatedUser>('/users', { method: 'POST', body: payload });
}

export function searchUsers(filters: UserFilters, signal?: AbortSignal): Promise<UserDetail[]> {
  const params = new URLSearchParams();
  const search = filters.search.trim();
  if (search) {
    params.set('search', search);
  }
  if (filters.role) {
    params.set('role', filters.role);
  }
  if (filters.status) {
    params.set('active', filters.status === 'active' ? 'true' : 'false');
  }
  const query = params.toString();
  return request<UserDetail[]>(`/users${query ? `?${query}` : ''}`, { signal });
}

export function getUser(id: number, signal?: AbortSignal): Promise<UserDetail> {
  return request<UserDetail>(`/users/${id}`, { signal });
}

export function updateUser(id: number, payload: UpdateUserPayload): Promise<UserDetail> {
  return request<UserDetail>(`/users/${id}`, { method: 'PUT', body: payload });
}
