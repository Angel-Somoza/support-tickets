import { vi } from 'vitest';

export function jsonResponse(status: number, body?: unknown): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' }
  });
}

export interface MockSession {
  id: number;
  name: string;
  role: string;
}

export type Handler = (url: URL, init?: RequestInit) => Response | Promise<Response>;

export function installApi(session: MockSession | null, handlers: Record<string, Handler>) {
  const fetchMock = vi.fn((input: string, init?: RequestInit) => {
    const url = new URL(input, 'http://localhost');
    const path = url.pathname.replace(/^\/api/, '');
    if (path === '/auth/me') {
      return Promise.resolve(session ? jsonResponse(200, session) : jsonResponse(401));
    }
    const handler = handlers[`${init?.method ?? 'GET'} ${path}`];
    return Promise.resolve(handler ? handler(url, init) : jsonResponse(404));
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

export function callsTo(fetchMock: ReturnType<typeof installApi>, method: string, path: string) {
  return fetchMock.mock.calls.filter(
    ([input, init]) =>
      new URL(input, 'http://localhost').pathname === `/api${path}` && (init?.method ?? 'GET') === method
  );
}

export function bodyOf(call: [string, RequestInit?]): unknown {
  return JSON.parse(call[1]?.body as string);
}

export function lastCall(fetchMock: ReturnType<typeof installApi>, method: string, path: string) {
  const calls = callsTo(fetchMock, method, path);
  return calls[calls.length - 1];
}
