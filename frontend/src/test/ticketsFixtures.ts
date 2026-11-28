import type { TicketDetail, TicketListItem, TicketStatus } from '../types/tickets';

export function makeTicket(overrides: Partial<TicketListItem> = {}): TicketListItem {
  return {
    id: 1,
    ticketNumber: 'TK-2026-0001',
    title: 'No imprime',
    requesterName: 'Solicitante Uno',
    requesterArea: 'Ventas',
    statusId: 1,
    status: 'Abierto',
    technicianId: null,
    technicianName: null,
    daysOpen: 2,
    createdAt: '2026-11-26T14:30:00Z',
    ...overrides
  };
}

export function makeTicketDetail(overrides: Partial<TicketDetail> = {}): TicketDetail {
  return {
    id: 1,
    ticketNumber: 'TK-2026-0001',
    title: 'No imprime',
    description: 'La impresora de ventas no responde.',
    statusId: 1,
    status: 'Abierto',
    ...overrides
  };
}

export const TECHNICIANS = [
  { id: 2, code: 'T1', fullName: 'Tecnico Uno', specialty: 'Redes', openTickets: 1 },
  { id: 3, code: 'T2', fullName: 'Tecnico Dos', specialty: 'Software', openTickets: 4 }
];

export const ADMIN_STATUSES: TicketStatus[] = [
  { id: 1, name: 'Abierto', nextStatusIds: [2, 3, 4] },
  { id: 2, name: 'En Proceso', nextStatusIds: [1, 3, 4] },
  { id: 3, name: 'Resuelto', nextStatusIds: [1, 2, 4] },
  { id: 4, name: 'Cerrado', nextStatusIds: [1, 2, 3] }
];

export const TECHNICIAN_STATUSES: TicketStatus[] = [
  { id: 1, name: 'Abierto', nextStatusIds: [2] },
  { id: 2, name: 'En Proceso', nextStatusIds: [3] },
  { id: 3, name: 'Resuelto', nextStatusIds: [2, 4] },
  { id: 4, name: 'Cerrado', nextStatusIds: [] }
];
