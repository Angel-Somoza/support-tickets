import type { CreatedTicket, CreateTicketPayload } from '../types/tickets';
import type { TicketFilters, TicketListItem } from '../types/tickets';
import type { Technician } from '../types/tickets';
import type { TicketStatus } from '../types/tickets';
import type { TicketHistory } from '../types/tickets';
import type { EditTicketPayload, TicketDetail } from '../types/tickets';
import { request } from './httpClient';

export function createTicket(payload: CreateTicketPayload): Promise<CreatedTicket> {
  return request<CreatedTicket>('/tickets', { method: 'POST', body: payload });
}

export function searchTickets(filters: TicketFilters, signal?: AbortSignal): Promise<TicketListItem[]> {
  const params = new URLSearchParams();
  const search = filters.search.trim();
  if (search) {
    params.set('search', search);
  }
  if (filters.status) {
    params.set('status', filters.status);
  }
  if (filters.unassigned) {
    params.set('unassigned', 'true');
  }
  const query = params.toString();
  return request<TicketListItem[]>(`/tickets${query ? `?${query}` : ''}`, { signal });
}

export function fetchTechnicians(signal?: AbortSignal): Promise<Technician[]> {
  return request<Technician[]>('/technicians', { signal });
}

export function assignTechnician(ticketId: number, technicianId: number): Promise<TicketListItem> {
  return request<TicketListItem>(`/tickets/${ticketId}/technician`, { method: 'PUT', body: { technicianId } });
}

export function fetchStatuses(signal?: AbortSignal): Promise<TicketStatus[]> {
  return request<TicketStatus[]>('/statuses', { signal });
}

export function changeStatus(ticketId: number, statusId: number): Promise<TicketListItem> {
  return request<TicketListItem>(`/tickets/${ticketId}/status`, { method: 'PUT', body: { statusId } });
}

export function fetchHistory(ticketId: number, signal?: AbortSignal): Promise<TicketHistory> {
  return request<TicketHistory>(`/tickets/${ticketId}/history`, { signal });
}

export function fetchTicket(ticketId: number, signal?: AbortSignal): Promise<TicketDetail> {
  return request<TicketDetail>(`/tickets/${ticketId}`, { signal });
}

export function updateTicket(ticketId: number, payload: EditTicketPayload): Promise<TicketDetail> {
  return request<TicketDetail>(`/tickets/${ticketId}`, { method: 'PUT', body: payload });
}
