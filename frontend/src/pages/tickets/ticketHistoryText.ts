import type { TicketHistoryEntry } from '../../types/tickets';

export function describeEntry(entry: TicketHistoryEntry): string {
  switch (entry.action) {
    case 'CREATED':
      return 'Ticket creado';
    case 'STATUS_CHANGED':
      return `Estado: ${entry.previousStatus ?? '—'} → ${entry.newStatus ?? '—'}`;
    case 'ASSIGNED':
      return entry.previousTechnician
        ? `Técnico: ${entry.previousTechnician} → ${entry.newTechnician ?? '—'}`
        : `Técnico asignado: ${entry.newTechnician ?? '—'}`;
    case 'EDITED':
      return 'Ticket editado';
    default:
      return 'Cambio registrado';
  }
}
