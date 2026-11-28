export interface TicketListItem {
  id: number;
  ticketNumber: string;
  title: string;
  requesterName: string;
  requesterArea: string;
  statusId: number;
  status: string;
  technicianId: number | null;
  technicianName: string | null;
  daysOpen: number;
  createdAt: string;
}

export interface TicketDetail {
  id: number;
  ticketNumber: string;
  title: string;
  description: string;
  statusId: number;
  status: string;
}

export interface EditTicketPayload {
  title: string;
  description: string;
}

export interface CreateTicketPayload {
  title: string;
  description: string;
  requesterUserId?: number;
}

export interface CreatedTicket {
  id: number;
  ticketNumber: string;
  title: string;
  description: string;
  status: string;
  requesterUserId: number;
}

export interface TicketFilters {
  search: string;
  status: string;
  unassigned: boolean;
}

export interface Technician {
  id: number;
  code: string;
  fullName: string;
  specialty: string;
  openTickets: number;
}

export interface TicketStatus {
  id: number;
  name: string;
  nextStatusIds: number[];
}

export interface TicketHistoryEntry {
  id: number;
  action: string;
  description: string;
  previousStatus: string | null;
  newStatus: string | null;
  previousTechnician: string | null;
  newTechnician: string | null;
  changedBy: string | null;
  changedAt: string;
}

export interface TicketHistory {
  ticketId: number;
  ticketNumber: string;
  title: string;
  status: string;
  technicianName: string | null;
  entries: TicketHistoryEntry[];
}
