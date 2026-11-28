import { useCallback, useMemo, useState, type FormEvent } from 'react';
import { createUser } from '../../api/usersApi';
import { describeError } from '../../api/errorMessages';
import { ApiError } from '../../api/httpClient';
import type { UserRole } from '../../types/auth';
import type { CreatedUser } from '../../types/users';
import {
  EMPTY_FORM,
  validateRegisterUser,
  type RegisterUserErrors,
  type RegisterUserField,
  type RegisterUserFields
} from './registerUserValidation';

export function useRegisterUserViewModel() {
  const [fields, setFields] = useState<RegisterUserFields>(EMPTY_FORM);
  const [touched, setTouched] = useState<Partial<Record<RegisterUserField, boolean>>>({});
  const [attempted, setAttempted] = useState(false);
  const [serverErrors, setServerErrors] = useState<RegisterUserErrors>({});
  const [showPassword, setShowPassword] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [createdUser, setCreatedUser] = useState<CreatedUser | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const allErrors = useMemo(() => validateRegisterUser(fields), [fields]);
  const showSpecialty = fields.role === 'Technician';

  const errors = useMemo<RegisterUserErrors>(() => {
    const visible: RegisterUserErrors = {};
    (Object.keys(allErrors) as RegisterUserField[]).forEach((field) => {
      if (attempted || touched[field]) {
        visible[field] = allErrors[field];
      }
    });
    return { ...serverErrors, ...visible };
  }, [allErrors, attempted, serverErrors, touched]);

  const setField = useCallback((field: RegisterUserField, value: string) => {
    setFields((current) => ({ ...current, [field]: field === 'role' ? (value as UserRole | '') : value }));
    setServerErrors((current) => {
      if (!current[field]) {
        return current;
      }
      const next = { ...current };
      delete next[field];
      return next;
    });
  }, []);

  const markTouched = useCallback((field: RegisterUserField) => {
    setTouched((current) => ({ ...current, [field]: true }));
  }, []);

  const toggleShowPassword = useCallback(() => setShowPassword((current) => !current), []);
  const dismissError = useCallback(() => setErrorMessage(null), []);

  const dismissSuccess = useCallback(() => {
    setCreatedUser(null);
    setFields(EMPTY_FORM);
    setTouched({});
    setAttempted(false);
    setServerErrors({});
    setShowPassword(false);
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
      setServerErrors({});
      try {
        const user = await createUser({
          fullName: fields.fullName.trim(),
          email: fields.email.trim(),
          area: fields.area.trim(),
          role: fields.role as UserRole,
          password: fields.password,
          specialty: showSpecialty ? fields.specialty.trim() : ''
        });
        setCreatedUser(user);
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
    [allErrors, fields, showSpecialty, submitting]
  );

  return {
    fields,
    errors,
    showSpecialty,
    showPassword,
    submitting,
    createdUser,
    errorMessage,
    setField,
    markTouched,
    toggleShowPassword,
    submit,
    dismissError,
    dismissSuccess
  };
}
