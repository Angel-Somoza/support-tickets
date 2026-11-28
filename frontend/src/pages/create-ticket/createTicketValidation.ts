export type CreateTicketField = 'requesterUserId' | 'title' | 'description';

export interface CreateTicketFields {
  requesterUserId: string;
  title: string;
  description: string;
}

export type CreateTicketErrors = Partial<Record<CreateTicketField, string>>;

export const EMPTY_TICKET_FORM: CreateTicketFields = {
  requesterUserId: '',
  title: '',
  description: ''
};

export function validateCreateTicket(fields: CreateTicketFields, requiresRequester: boolean): CreateTicketErrors {
  const errors: CreateTicketErrors = {};
  const title = fields.title.trim();
  const description = fields.description.trim();

  if (requiresRequester && !fields.requesterUserId) {
    errors.requesterUserId = 'Seleccione el solicitante.';
  }

  if (!title) {
    errors.title = 'Ingrese el título.';
  } else if (title.length < 5) {
    errors.title = 'El título es muy corto.';
  }

  if (!description) {
    errors.description = 'Ingrese la descripción.';
  } else if (description.length < 10) {
    errors.description = 'La descripción es muy corta.';
  }

  return errors;
}
