import { useCallback, useEffect, useState } from 'react';
import { searchUsers } from '../../api/usersApi';
import type { UserDetail, UserFilters } from '../../types/users';

export function useUsersViewModel() {
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [role, setRole] = useState<UserFilters['role']>('');
  const [status, setStatus] = useState<UserFilters['status']>('');
  const [users, setUsers] = useState<UserDetail[]>([]);
  const [loading, setLoading] = useState(true);
  const [failed, setFailed] = useState(false);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    const timer = setTimeout(() => setSearch(searchInput), 350);
    return () => clearTimeout(timer);
  }, [searchInput]);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setFailed(false);

    searchUsers({ search, role, status }, controller.signal)
      .then(setUsers)
      .catch(() => {
        if (!controller.signal.aborted) {
          setUsers([]);
          setFailed(true);
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      });

    return () => controller.abort();
  }, [search, role, status, reloadKey]);

  const reload = useCallback(() => setReloadKey((current) => current + 1), []);

  return { searchInput, role, status, users, loading, failed, setSearchInput, setRole, setStatus, reload };
}
