import { describe, expect, it } from 'vitest';
import { EMPTY_TICKET_FORM, validateCreateTicket } from './createTicketValidation';

const VALID = { requesterUserId: '4', title: 'No imprime', description: 'La impresora no responde.' };

describe('validateCreateTicket', () => {
  it('accepts valid data', () => {
    expect(validateCreateTicket(VALID, true)).toEqual({});
    expect(validateCreateTicket({ ...VALID, requesterUserId: '' }, false)).toEqual({});
  });

  it('asks for the requester only when required', () => {
    expect(validateCreateTicket({ ...VALID, requesterUserId: '' }, true).requesterUserId).toBe('Seleccione el solicitante.');
  });

  it('asks for the title and the description', () => {
    const errors = validateCreateTicket(EMPTY_TICKET_FORM, false);
    expect(errors.title).toBe('Ingrese el título.');
    expect(errors.description).toBe('Ingrese la descripción.');
  });

  it('rejects text that is too short', () => {
    const errors = validateCreateTicket({ ...VALID, title: 'abc', description: 'corta' }, false);
    expect(errors.title).toBe('El título es muy corto.');
    expect(errors.description).toBe('La descripción es muy corta.');
  });

  it('ignores surrounding spaces', () => {
    expect(validateCreateTicket({ ...VALID, title: '   ab   ' }, false).title).toBe('El título es muy corto.');
  });
});
