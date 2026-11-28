import type { CreatedUser, CreateUserPayload } from '../types/users';
import { request } from './httpClient';

export function createUser(payload: CreateUserPayload): Promise<CreatedUser> {
  return request<CreatedUser>('/users', { method: 'POST', body: payload });
}
