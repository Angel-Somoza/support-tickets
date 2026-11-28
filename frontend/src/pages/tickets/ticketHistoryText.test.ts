import { describe, expect, it } from 'vitest';
import type { TicketHistoryEntry } from '../../types/tickets';
import { describeEntry } from './ticketHistoryText';

function entry(overrides: Partial<TicketHistoryEntry>): TicketHistoryEntry {
  return {
    id: 1,
    action: 'CREATED',
    description: 'texto del servidor',
    previousStatus: null,
    newStatus: null,
    previousTechnician: null,
    newTechnician: null,
    changedBy: null,
    changedAt: '2026-11-26T14:30:00Z',
    ...overrides
  };
}

describe('describeEntry', () => {
  it('describes each kind of movement in simple words', () => {
    expect(describeEntry(entry({ action: 'CREATED' }))).toBe('Ticket creado');
    expect(describeEntry(entry({ action: 'STATUS_CHANGED', previousStatus: 'Abierto', newStatus: 'En Proceso' }))).toBe(
      'Estado: Abierto → En Proceso'
    );
    expect(describeEntry(entry({ action: 'ASSIGNED', newTechnician: 'Tecnico Uno' }))).toBe(
      'Técnico asignado: Tecnico Uno'
    );
    expect(
      describeEntry(entry({ action: 'ASSIGNED', previousTechnician: 'Tecnico Uno', newTechnician: 'Tecnico Dos' }))
    ).toBe('Técnico: Tecnico Uno → Tecnico Dos');
    expect(describeEntry(entry({ action: 'EDITED' }))).toBe('Ticket editado');
  });

  it('never shows the text written by the server', () => {
    expect(describeEntry(entry({ action: 'OTHER' }))).toBe('Cambio registrado');
  });
});
