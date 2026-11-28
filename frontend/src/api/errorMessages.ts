import { ApiError } from './httpClient';

const GENERIC_MESSAGE = 'Ocurrió un error. Intente de nuevo.';

const DEFAULT_MESSAGES: Record<number, string> = {
  0: 'No hay conexión con el servidor. Intente de nuevo.',
  400: 'Revise los datos ingresados.',
  401: 'Su sesión venció. Inicie sesión de nuevo.',
  403: 'No tiene permiso para hacer esto.',
  404: 'No se encontró la información.',
  409: 'No se pudo completar la acción.'
};

export function describeError(error: unknown, overrides: Partial<Record<number, string>> = {}): string {
  if (!(error instanceof ApiError)) {
    return GENERIC_MESSAGE;
  }
  return overrides[error.status] ?? DEFAULT_MESSAGES[error.status] ?? GENERIC_MESSAGE;
}
