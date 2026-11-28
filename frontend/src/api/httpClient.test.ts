import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError, request, setUnauthorizedHandler } from './httpClient';

function jsonResponse(status: number, body?: unknown): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' }
  });
}

describe('request', () => {
  const fetchMock = vi.fn();

  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock);
  });

  afterEach(() => {
    fetchMock.mockReset();
    setUnauthorizedHandler(null);
    vi.unstubAllGlobals();
  });

  it('sends cookies and a JSON body', async () => {
    fetchMock.mockResolvedValue(jsonResponse(200, { ok: true }));

    const result = await request<{ ok: boolean }>('/auth/login', { method: 'POST', body: { code: 'A1' } });

    expect(result).toEqual({ ok: true });
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toBe('/api/auth/login');
    expect(init.credentials).toBe('include');
    expect(init.method).toBe('POST');
    expect(init.body).toBe(JSON.stringify({ code: 'A1' }));
  });

  it('returns undefined for 204', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 204 }));

    await expect(request<void>('/auth/logout', { method: 'POST' })).resolves.toBeUndefined();
  });

  it('uses the server message and validation errors', async () => {
    fetchMock.mockResolvedValue(jsonResponse(400, { message: 'Revise los datos.', errors: ['Falta el nombre.', 3] }));

    const error = await request('/users').catch((e: unknown) => e);

    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).status).toBe(400);
    expect((error as ApiError).message).toBe('Revise los datos.');
    expect((error as ApiError).details).toEqual(['Falta el nombre.']);
  });

  it.each([
    [429, 'Demasiados intentos'],
    [500, 'error inesperado'],
    [403, 'No tiene permiso'],
    [404, 'No se encontró']
  ])('falls back to a Spanish message for %i without a body', async (status, fragment) => {
    fetchMock.mockResolvedValue(new Response(null, { status }));

    const error = await request('/x').catch((e: unknown) => e);

    expect((error as ApiError).message).toContain(fragment);
  });

  it('maps a network failure to status 0', async () => {
    fetchMock.mockRejectedValue(new TypeError('Failed to fetch'));

    const error = await request('/x').catch((e: unknown) => e);

    expect((error as ApiError).status).toBe(0);
    expect((error as ApiError).message).toContain('No se pudo conectar');
  });

  it('notifies the handler on 401', async () => {
    const handler = vi.fn();
    setUnauthorizedHandler(handler);
    fetchMock.mockResolvedValue(jsonResponse(401, { message: 'No autorizado.' }));

    await request('/tickets').catch(() => undefined);

    expect(handler).toHaveBeenCalledTimes(1);
  });

  it('does not notify the handler when skipped', async () => {
    const handler = vi.fn();
    setUnauthorizedHandler(handler);
    fetchMock.mockResolvedValue(jsonResponse(401, { message: 'Credenciales incorrectas.' }));

    await request('/auth/login', { method: 'POST', skipUnauthorizedHandler: true }).catch(() => undefined);

    expect(handler).not.toHaveBeenCalled();
  });
});
