import { useEffect, useState } from 'react';
import { describeError } from '../../api/errorMessages';
import { fetchHistory } from '../../api/ticketsApi';
import type { TicketHistoryEntry, TicketListItem } from '../../types/tickets';

export function useTicketHistoryViewModel(ticket: TicketListItem) {
  const [entries, setEntries] = useState<TicketHistoryEntry[]>([]);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();

    fetchHistory(ticket.id, controller.signal)
      .then((history) =>
        setEntries([...history.entries].sort((a, b) => b.changedAt.localeCompare(a.changedAt)))
      )
      .catch((error) => {
        if (!controller.signal.aborted) {
          setErrorMessage(describeError(error, { 403: 'No tiene permiso para ver este historial.' }));
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      });

    return () => controller.abort();
  }, [ticket.id]);

  return { entries, loading, errorMessage };
}
