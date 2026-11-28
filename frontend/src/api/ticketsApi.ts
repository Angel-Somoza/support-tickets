import type { CreatedTicket, CreateTicketPayload } from '../types/tickets';
import { request } from './httpClient';

export function createTicket(payload: CreateTicketPayload): Promise<CreatedTicket> {
  return request<CreatedTicket>('/tickets', { method: 'POST', body: payload });
}
