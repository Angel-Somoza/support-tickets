import { useCallback, useEffect, useMemo, useState } from 'react';
import { describeError } from '../../api/errorMessages';
import { fetchTicket, updateTicket } from '../../api/ticketsApi';
import type { TicketDetail, TicketListItem } from '../../types/tickets';
import { validateCreateTicket } from '../create-ticket/createTicketValidation';
import { CLOSED_STATUS_ID } from './ticketStatus';

type EditField = 'title' | 'description';

export function useEditTicketViewModel(ticket: TicketListItem, onDone: (message: string) => void) {
  const [original, setOriginal] = useState<TicketDetail | null>(null);
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [loading, setLoading] = useState(true);
  const [loadFailed, setLoadFailed] = useState(false);
  const [touched, setTouched] = useState<Partial<Record<EditField, boolean>>>({});
  const [attempted, setAttempted] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();

    fetchTicket(ticket.id, controller.signal)
      .then((detail) => {
        setOriginal(detail);
        setTitle(detail.title);
        setDescription(detail.description);
      })
      .catch(() => {
        if (!controller.signal.aborted) {
          setLoadFailed(true);
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      });

    return () => controller.abort();
  }, [ticket.id]);

  const allErrors = useMemo(
    () => validateCreateTicket({ requesterUserId: '', title, description }, false),
    [title, description]
  );

  const errors = useMemo(() => {
    const visible: Partial<Record<EditField, string>> = {};
    (['title', 'description'] as EditField[]).forEach((field) => {
      if (attempted || touched[field]) {
        visible[field] = allErrors[field];
      }
    });
    return visible;
  }, [allErrors, attempted, touched]);

  const closed = ticket.statusId === CLOSED_STATUS_ID || original?.statusId === CLOSED_STATUS_ID;
  const changed =
    original !== null && (title.trim() !== original.title.trim() || description.trim() !== original.description.trim());
  const canSubmit = !closed && !loading && !loadFailed && !submitting && changed;

  const markTouched = useCallback((field: EditField) => {
    setTouched((current) => ({ ...current, [field]: true }));
  }, []);

  const submit = useCallback(async () => {
    if (!canSubmit) {
      return;
    }

    if (Object.keys(allErrors).length > 0) {
      setAttempted(true);
      return;
    }

    setSubmitting(true);
    setErrorMessage(null);
    try {
      await updateTicket(ticket.id, { title: title.trim(), description: description.trim() });
      onDone('Ticket actualizado.');
    } catch (error) {
      setErrorMessage(
        describeError(error, {
          404: 'El ticket ya no existe.',
          409: 'El ticket está cerrado y no se puede cambiar.'
        })
      );
    } finally {
      setSubmitting(false);
    }
  }, [allErrors, canSubmit, description, onDone, ticket.id, title]);

  return {
    title,
    description,
    loading,
    loadFailed,
    errors,
    submitting,
    errorMessage,
    closed,
    canSubmit,
    setTitle,
    setDescription,
    markTouched,
    submit
  };
}
