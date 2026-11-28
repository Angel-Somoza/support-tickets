import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { renderApp } from '../test/renderApp';

function jsonResponse(status: number, body?: unknown): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' }
  });
}

describe('route protection', () => {
  const fetchMock = vi.fn();

  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock);
  });

  afterEach(() => {
    fetchMock.mockReset();
    vi.unstubAllGlobals();
  });

  function mockSession(role: string | null) {
    fetchMock.mockImplementation((url: string, init?: RequestInit) => {
      if (url.endsWith('/auth/me')) {
        return Promise.resolve(role ? jsonResponse(200, { id: 2, name: 'Tecnico Uno', role }) : jsonResponse(401));
      }
      if (url.endsWith('/auth/logout') && init?.method === 'POST') {
        return Promise.resolve(new Response(null, { status: 204 }));
      }
      return Promise.resolve(jsonResponse(404));
    });
  }

  it('sends an anonymous visitor to the login', async () => {
    mockSession(null);
    renderApp('/admin');

    expect(await screen.findByRole('heading', { name: 'Bienvenido' })).toBeInTheDocument();
    expect(screen.getByTestId('location')).toHaveTextContent('/login');
  });

  it('restores the session on reload and shows the role screen', async () => {
    mockSession('Technician');
    renderApp('/tecnico');

    expect(await screen.findByRole('heading', { name: 'Bienvenido, Tecnico Uno' })).toBeInTheDocument();
  });

  it('sends a technician who opens the admin route to their own screen', async () => {
    mockSession('Technician');
    renderApp('/admin');

    expect(await screen.findByRole('heading', { name: 'Bienvenido, Tecnico Uno' })).toBeInTheDocument();
    expect(screen.getByTestId('location')).toHaveTextContent('/tecnico');
  });

  it('sends a logged in user who opens the login to their screen', async () => {
    mockSession('Requester');
    renderApp('/login');

    expect(await screen.findByRole('heading', { name: /Bienvenido, / })).toBeInTheDocument();
    expect(screen.getByTestId('location')).toHaveTextContent('/solicitante');
  });

  it('logs out and returns to the login', async () => {
    mockSession('Technician');
    renderApp('/tecnico');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Cerrar sesión' }));

    expect(await screen.findByRole('heading', { name: 'Bienvenido' })).toBeInTheDocument();
    expect(fetchMock.mock.calls.some(([url, init]) => String(url).endsWith('/auth/logout') && (init as RequestInit).method === 'POST')).toBe(true);
  });
});
