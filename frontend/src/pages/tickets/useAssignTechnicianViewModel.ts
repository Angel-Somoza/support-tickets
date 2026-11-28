import { useCallback, useEffect, useState } from 'react';
import { describeError } from '../../api/errorMessages';
import { assignTechnician, fetchTechnicians } from '../../api/ticketsApi';
import type { Technician, TicketListItem } from '../../types/tickets';
import { CLOSED_STATUS_ID } from './ticketStatus';

export function useAssignTechnicianViewModel(ticket: TicketListItem, onDone: (message: string) => void) {
  const [technicians, setTechnicians] = useState<Technician[]>([]);
  const [loading, setLoading] = useState(true);
  const [selectedId, setSelectedId] = useState(ticket.technicianId ? String(ticket.technicianId) : '');
  const [submitting, setSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();

    fetchTechnicians(controller.signal)
      .then(setTechnicians)
      .catch(() => {
        if (!controller.signal.aborted) {
          setErrorMessage('No se pudo cargar la lista de técnicos.');
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      });

    return () => controller.abort();
  }, []);

  const closed = ticket.statusId === CLOSED_STATUS_ID;
  const canSubmit = !closed && !loading && !submitting && selectedId !== '';

  const submit = useCallback(async () => {
    if (!canSubmit) {
      return;
    }

    setSubmitting(true);
    setErrorMessage(null);
    try {
      await assignTechnician(ticket.id, Number(selectedId));
      onDone('Técnico asignado.');
    } catch (error) {
      setErrorMessage(
        describeError(error, {
          404: 'El técnico o el ticket ya no existe.',
          409: 'El ticket está cerrado y no se puede cambiar.'
        })
      );
    } finally {
      setSubmitting(false);
    }
  }, [canSubmit, onDone, selectedId, ticket.id]);

  return { technicians, loading, selectedId, submitting, errorMessage, closed, canSubmit, setSelectedId, submit };
}
