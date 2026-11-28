import { useCallback, useMemo, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { ApiError } from '../../api/httpClient';
import { useAuth } from '../../auth/useAuth';
import { homePathFor } from '../../auth/roles';
import { normalizeCode, validateLogin, type LoginFieldErrors } from './loginValidation';

const UNEXPECTED_ERROR = 'Ocurrió un error inesperado. Intente de nuevo más tarde.';

type Field = 'code' | 'password';

export function useLoginViewModel() {
  const { login } = useAuth();
  const navigate = useNavigate();

  const [code, setCodeValue] = useState('');
  const [password, setPasswordValue] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [touched, setTouched] = useState<Record<Field, boolean>>({ code: false, password: false });
  const [attempted, setAttempted] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const allErrors = useMemo(() => validateLogin({ code, password }), [code, password]);

  const errors = useMemo<LoginFieldErrors>(
    () => ({
      code: attempted || touched.code ? allErrors.code : undefined,
      password: attempted || touched.password ? allErrors.password : undefined
    }),
    [allErrors, attempted, touched]
  );

  const setCode = useCallback((value: string) => setCodeValue(value), []);
  const setPassword = useCallback((value: string) => setPasswordValue(value), []);
  const toggleShowPassword = useCallback(() => setShowPassword((current) => !current), []);
  const markTouched = useCallback((field: Field) => setTouched((current) => ({ ...current, [field]: true })), []);
  const dismissError = useCallback(() => setErrorMessage(null), []);

  const submit = useCallback(
    async (event: FormEvent<HTMLFormElement>) => {
      event.preventDefault();
      if (submitting) {
        return;
      }

      setAttempted(true);
      if (allErrors.code || allErrors.password) {
        return;
      }

      setSubmitting(true);
      try {
        const user = await login(normalizeCode(code), password);
        navigate(homePathFor(user.role), { replace: true });
      } catch (error) {
        setErrorMessage(error instanceof ApiError ? error.message : UNEXPECTED_ERROR);
        setPasswordValue('');
      } finally {
        setSubmitting(false);
      }
    },
    [allErrors, code, login, navigate, password, submitting]
  );

  return {
    code,
    password,
    showPassword,
    errors,
    submitting,
    errorMessage,
    setCode,
    setPassword,
    toggleShowPassword,
    markTouched,
    submit,
    dismissError
  };
}
