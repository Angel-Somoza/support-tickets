import { useCallback, useEffect, useMemo, useState } from 'react';
import { describeError } from '../../api/errorMessages';
import { changeStatus, fetchStatuses } from '../../api/ticketsApi';
import type { TicketListItem, TicketStatus } from '../../types/tickets';

export function useChangeStatusViewModel(ticket: TicketListItem, onDone: (message: string) => void) {
  const [statuses, setStatuses] = useState<TicketStatus[] | null>(null);
  const [selectedId, setSelectedId] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();

    fetchStatuses(controller.signal)
      .then(setStatuses)
      .catch(() => {
        if (!controller.signal.aborted) {
          setStatuses([]);
          setErrorMessage('No se pudo cargar la lista de estados.');
        }
      });

    return () => controller.abort();
  }, []);

  const options = useMemo(() => {
    if (!statuses) {
      return [];
    }
    const current = statuses.find((status) => status.id === ticket.statusId);
    const allowed = current?.nextStatusIds ?? [];
    return statuses.filter((status) => allowed.includes(status.id));
  }, [statuses, ticket.statusId]);

  const loading = statuses === null;

  let blockedMessage: string | null = null;
  if (!ticket.technicianId) {
    blockedMessage = 'Primero asigne un técnico a este ticket.';
  } else if (!loading && options.length === 0 && !errorMessage) {
    blockedMessage = 'Este ticket no admite cambios de estado.';
  }

  const canSubmit = blockedMessage === null && !loading && !submitting && selectedId !== '';

  const submit = useCallback(async () => {
    if (!canSubmit) {
      return;
    }

    setSubmitting(true);
    setErrorMessage(null);
    try {
      await changeStatus(ticket.id, Number(selectedId));
      onDone('Estado actualizado.');
    } catch (error) {
      setErrorMessage(
        describeError(error, {
          404: 'El ticket ya no existe.',
          409: 'No se pudo cambiar el estado. Actualice la lista e intente de nuevo.'
        })
      );
    } finally {
      setSubmitting(false);
    }
  }, [canSubmit, onDone, selectedId, ticket.id]);

  return { options, loading, selectedId, submitting, errorMessage, blockedMessage, canSubmit, setSelectedId, submit };
}
