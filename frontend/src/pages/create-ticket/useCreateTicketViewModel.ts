import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { describeError } from '../../api/errorMessages';
import { createTicket } from '../../api/ticketsApi';
import { searchUsers } from '../../api/usersApi';
import { useAuth } from '../../auth/useAuth';
import type { CreatedTicket } from '../../types/tickets';
import type { UserDetail } from '../../types/users';
import {
  EMPTY_TICKET_FORM,
  validateCreateTicket,
  type CreateTicketErrors,
  type CreateTicketField,
  type CreateTicketFields
} from './createTicketValidation';

export function useCreateTicketViewModel() {
  const { user } = useAuth();
  const isAdmin = user?.role === 'Administrator';

  const [fields, setFields] = useState<CreateTicketFields>(EMPTY_TICKET_FORM);
  const [touched, setTouched] = useState<Partial<Record<CreateTicketField, boolean>>>({});
  const [attempted, setAttempted] = useState(false);
  const [requesters, setRequesters] = useState<UserDetail[]>([]);
  const [submitting, setSubmitting] = useState(false);
  const [createdTicket, setCreatedTicket] = useState<CreatedTicket | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    if (!isAdmin) {
      return;
    }

    const controller = new AbortController();
    searchUsers({ search: '', role: 'Requester', status: 'active' }, controller.signal)
      .then(setRequesters)
      .catch(() => {
        if (!controller.signal.aborted) {
          setErrorMessage('No se pudo cargar la lista de solicitantes.');
        }
      });

    return () => controller.abort();
  }, [isAdmin]);

  const allErrors = useMemo(() => validateCreateTicket(fields, isAdmin), [fields, isAdmin]);

  const errors = useMemo<CreateTicketErrors>(() => {
    const visible: CreateTicketErrors = {};
    (Object.keys(allErrors) as CreateTicketField[]).forEach((field) => {
      if (attempted || touched[field]) {
        visible[field] = allErrors[field];
      }
    });
    return visible;
  }, [allErrors, attempted, touched]);

  const setField = useCallback((field: CreateTicketField, value: string) => {
    setFields((current) => ({ ...current, [field]: value }));
  }, []);

  const markTouched = useCallback((field: CreateTicketField) => {
    setTouched((current) => ({ ...current, [field]: true }));
  }, []);

  const dismissError = useCallback(() => setErrorMessage(null), []);

  const dismissSuccess = useCallback(() => {
    setCreatedTicket(null);
    setFields(EMPTY_TICKET_FORM);
    setTouched({});
    setAttempted(false);
  }, []);

  const submit = useCallback(
    async (event: FormEvent<HTMLFormElement>) => {
      event.preventDefault();
      if (submitting) {
        return;
      }

      setAttempted(true);
      if (Object.keys(allErrors).length > 0) {
        return;
      }

      setSubmitting(true);
      try {
        const ticket = await createTicket({
          title: fields.title.trim(),
          description: fields.description.trim(),
          requesterUserId: isAdmin ? Number(fields.requesterUserId) : undefined
        });
        setCreatedTicket(ticket);
      } catch (error) {
        setErrorMessage(describeError(error, { 404: 'El solicitante seleccionado ya no está disponible.' }));
      } finally {
        setSubmitting(false);
      }
    },
    [allErrors, fields, isAdmin, submitting]
  );

  return {
    fields,
    errors,
    isAdmin,
    requesters,
    submitting,
    createdTicket,
    errorMessage,
    setField,
    markTouched,
    submit,
    dismissError,
    dismissSuccess
  };
}
