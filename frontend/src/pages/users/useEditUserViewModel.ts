import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { describeError } from '../../api/errorMessages';
import { ApiError } from '../../api/httpClient';
import { getUser, updateUser } from '../../api/usersApi';
import { useAuth } from '../../auth/useAuth';
import type { UserDetail } from '../../types/users';
import { validateEditUser, type EditUserErrors, type EditUserField, type EditUserFields } from './editUserValidation';

type LoadState = 'loading' | 'ready' | 'notFound' | 'error';

const EMPTY_FIELDS: EditUserFields = {
  fullName: '',
  email: '',
  area: '',
  specialty: '',
  password: '',
  isActive: true
};

export function useEditUserViewModel(userId: number) {
  const { user: sessionUser } = useAuth();
  const navigate = useNavigate();

  const [loadState, setLoadState] = useState<LoadState>('loading');
  const [user, setUser] = useState<UserDetail | null>(null);
  const [fields, setFields] = useState<EditUserFields>(EMPTY_FIELDS);
  const [touched, setTouched] = useState<Partial<Record<EditUserField, boolean>>>({});
  const [attempted, setAttempted] = useState(false);
  const [serverErrors, setServerErrors] = useState<EditUserErrors>({});
  const [showPassword, setShowPassword] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [saved, setSaved] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    if (!Number.isInteger(userId) || userId < 1) {
      setLoadState('notFound');
      return;
    }

    const controller = new AbortController();
    setLoadState('loading');

    getUser(userId, controller.signal)
      .then((loaded) => {
        setUser(loaded);
        setFields({
          fullName: loaded.fullName,
          email: loaded.email,
          area: loaded.area,
          specialty: loaded.specialty ?? '',
          password: '',
          isActive: loaded.isActive
        });
        setLoadState('ready');
      })
      .catch((error) => {
        if (!controller.signal.aborted) {
          setLoadState(error instanceof ApiError && error.status === 404 ? 'notFound' : 'error');
        }
      });

    return () => controller.abort();
  }, [userId]);

  const isTechnician = user?.role === 'Technician';
  const isOwnAccount = user !== null && sessionUser?.id === user.id;

  const allErrors = useMemo(() => validateEditUser(fields, isTechnician), [fields, isTechnician]);

  const errors = useMemo<EditUserErrors>(() => {
    const visible: EditUserErrors = {};
    (Object.keys(allErrors) as EditUserField[]).forEach((field) => {
      if (attempted || touched[field]) {
        visible[field] = allErrors[field];
      }
    });
    return { ...serverErrors, ...visible };
  }, [allErrors, attempted, serverErrors, touched]);

  const setField = useCallback((field: EditUserField, value: string) => {
    setFields((current) => ({ ...current, [field]: value }));
    setServerErrors((current) => {
      if (!current[field]) {
        return current;
      }
      const next = { ...current };
      delete next[field];
      return next;
    });
  }, []);

  const setActive = useCallback((value: boolean) => setFields((current) => ({ ...current, isActive: value })), []);
  const markTouched = useCallback((field: EditUserField) => setTouched((current) => ({ ...current, [field]: true })), []);
  const toggleShowPassword = useCallback(() => setShowPassword((current) => !current), []);
  const dismissError = useCallback(() => setErrorMessage(null), []);
  const goBack = useCallback(() => navigate('/admin/usuarios'), [navigate]);

  const submit = useCallback(
    async (event: FormEvent<HTMLFormElement>) => {
      event.preventDefault();
      if (submitting || !user) {
        return;
      }

      setAttempted(true);
      if (Object.keys(allErrors).length > 0) {
        return;
      }

      setSubmitting(true);
      try {
        await updateUser(user.id, {
          fullName: fields.fullName.trim(),
          email: fields.email.trim(),
          area: fields.area.trim(),
          specialty: isTechnician ? fields.specialty.trim() : null,
          isActive: fields.isActive,
          password: fields.password || undefined
        });
        setSaved(true);
      } catch (error) {
        if (error instanceof ApiError && error.status === 409) {
          setServerErrors({ email: 'Este correo ya está registrado.' });
        } else {
          setErrorMessage(describeError(error));
        }
      } finally {
        setSubmitting(false);
      }
    },
    [allErrors, fields, isTechnician, submitting, user]
  );

  return {
    loadState,
    user,
    fields,
    errors,
    isTechnician,
    isOwnAccount,
    showPassword,
    submitting,
    saved,
    errorMessage,
    setField,
    setActive,
    markTouched,
    toggleShowPassword,
    submit,
    dismissError,
    goBack
  };
}
