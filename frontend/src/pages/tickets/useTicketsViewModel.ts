import { useCallback, useEffect, useState } from 'react';
import { searchTickets } from '../../api/ticketsApi';
import type { TicketListItem } from '../../types/tickets';

export function useTicketsViewModel() {
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [unassigned, setUnassigned] = useState(false);
  const [tickets, setTickets] = useState<TicketListItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [failed, setFailed] = useState(false);
  const [reloadKey, setReloadKey] = useState(0);
  const [notice, setNotice] = useState<string | null>(null);
  const [editTarget, setEditTarget] = useState<TicketListItem | null>(null);
  const [assignTarget, setAssignTarget] = useState<TicketListItem | null>(null);
  const [statusTarget, setStatusTarget] = useState<TicketListItem | null>(null);
  const [historyTarget, setHistoryTarget] = useState<TicketListItem | null>(null);

  useEffect(() => {
    const timer = setTimeout(() => setSearch(searchInput), 350);
    return () => clearTimeout(timer);
  }, [searchInput]);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setFailed(false);

    searchTickets({ search, status, unassigned }, controller.signal)
      .then(setTickets)
      .catch(() => {
        if (!controller.signal.aborted) {
          setTickets([]);
          setFailed(true);
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      });

    return () => controller.abort();
  }, [search, status, unassigned, reloadKey]);

  const reload = useCallback(() => setReloadKey((current) => current + 1), []);
  const dismissNotice = useCallback(() => setNotice(null), []);
  const openEdit = useCallback((ticket: TicketListItem) => setEditTarget(ticket), []);
  const closeEdit = useCallback(() => setEditTarget(null), []);
  const openAssign = useCallback((ticket: TicketListItem) => setAssignTarget(ticket), []);
  const closeAssign = useCallback(() => setAssignTarget(null), []);
  const openStatus = useCallback((ticket: TicketListItem) => setStatusTarget(ticket), []);
  const closeStatus = useCallback(() => setStatusTarget(null), []);
  const openHistory = useCallback((ticket: TicketListItem) => setHistoryTarget(ticket), []);
  const closeHistory = useCallback(() => setHistoryTarget(null), []);

  const finishAction = useCallback((message: string) => {
    setEditTarget(null);
    setAssignTarget(null);
    setStatusTarget(null);
    setNotice(message);
    setReloadKey((current) => current + 1);
  }, []);

  return {
    searchInput,
    status,
    unassigned,
    tickets,
    loading,
    failed,
    notice,
    editTarget,
    assignTarget,
    statusTarget,
    historyTarget,
    setSearchInput,
    setStatus,
    setUnassigned,
    reload,
    dismissNotice,
    openEdit,
    closeEdit,
    openAssign,
    closeAssign,
    openStatus,
    closeStatus,
    openHistory,
    closeHistory,
    finishAction
  };
}
