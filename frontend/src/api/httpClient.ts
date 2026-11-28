const API_BASE = '/api';

export class ApiError extends Error {
  readonly status: number;
  readonly details: string[];

  constructor(status: number, message: string, details: string[] = []) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.details = details;
  }
}

type UnauthorizedHandler = () => void;

let unauthorizedHandler: UnauthorizedHandler | null = null;

export function setUnauthorizedHandler(handler: UnauthorizedHandler | null): void {
  unauthorizedHandler = handler;
}

export interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
  body?: unknown;
  signal?: AbortSignal;
  skipUnauthorizedHandler?: boolean;
}

interface ErrorPayload {
  message?: string;
  errors: string[];
}

function defaultMessage(status: number): string {
  if (status === 0) {
    return 'No se pudo conectar con el servidor. Revise su conexión e intente de nuevo.';
  }
  if (status === 401) {
    return 'Su sesión ha vencido. Inicie sesión de nuevo.';
  }
  if (status === 403) {
    return 'No tiene permiso para realizar esta acción.';
  }
  if (status === 404) {
    return 'No se encontró lo que busca.';
  }
  if (status === 429) {
    return 'Demasiados intentos en poco tiempo. Espere un minuto e intente de nuevo.';
  }
  if (status >= 500) {
    return 'Ocurrió un error inesperado. Intente de nuevo más tarde.';
  }
  return 'No se pudo completar la solicitud.';
}

async function readErrorPayload(response: Response): Promise<ErrorPayload> {
  try {
    const data: unknown = await response.json();
    if (typeof data !== 'object' || data === null) {
      return { errors: [] };
    }
    const record = data as Record<string, unknown>;
    const message = typeof record.message === 'string' && record.message.trim() ? record.message : undefined;
    const errors = Array.isArray(record.errors)
      ? record.errors.filter((item): item is string => typeof item === 'string')
      : [];
    return { message, errors };
  } catch {
    return { errors: [] };
  }
}

export async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const hasBody = options.body !== undefined;
  let response: Response;

  try {
    response = await fetch(`${API_BASE}${path}`, {
      method: options.method ?? 'GET',
      credentials: 'include',
      headers: hasBody
        ? { Accept: 'application/json', 'Content-Type': 'application/json' }
        : { Accept: 'application/json' },
      body: hasBody ? JSON.stringify(options.body) : undefined,
      signal: options.signal
    });
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') {
      throw error;
    }
    throw new ApiError(0, defaultMessage(0));
  }

  if (response.ok) {
    if (response.status === 204) {
      return undefined as T;
    }
    return (await response.json()) as T;
  }

  const payload = await readErrorPayload(response);

  if (response.status === 401 && !options.skipUnauthorizedHandler) {
    unauthorizedHandler?.();
  }

  throw new ApiError(response.status, payload.message ?? defaultMessage(response.status), payload.errors);
}
