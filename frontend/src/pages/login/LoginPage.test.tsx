import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { renderApp } from '../../test/renderApp';

function jsonResponse(status: number, body?: unknown): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' }
  });
}

describe('LoginPage', () => {
  const fetchMock = vi.fn();

  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock);
    fetchMock.mockImplementation((url: string) =>
      Promise.resolve(url.endsWith('/auth/me') ? jsonResponse(401, { message: 'Sin sesion.' }) : jsonResponse(404))
    );
  });

  afterEach(() => {
    fetchMock.mockReset();
    vi.unstubAllGlobals();
  });

  async function fillAndSubmit(code: string, password: string) {
    const user = userEvent.setup();
    await user.type(await screen.findByLabelText(/código de usuario/i), code);
    await user.type(screen.getByLabelText(/^contraseña/i), password);
    await user.click(screen.getByRole('button', { name: 'Ingresar' }));
    return user;
  }

  function mockLogin(response: Response) {
    fetchMock.mockImplementation((url: string) => {
      if (url.endsWith('/auth/me')) {
        return Promise.resolve(jsonResponse(401));
      }
      if (url.endsWith('/auth/login')) {
        return Promise.resolve(response);
      }
      return Promise.resolve(jsonResponse(404));
    });
  }

  it('shows the login form when there is no session', async () => {
    renderApp('/');

    expect(await screen.findByRole('heading', { name: 'Bienvenido' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Ingresar' })).toBeInTheDocument();
  });

  it('shows field errors and does not call the API when the form is empty', async () => {
    renderApp('/login');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Ingresar' }));

    expect(screen.getByText('Ingrese su código de usuario.')).toBeInTheDocument();
    expect(screen.getByText('Ingrese su contraseña.')).toBeInTheDocument();
    expect(fetchMock.mock.calls.some(([url]) => String(url).endsWith('/auth/login'))).toBe(false);
  });

  it('rejects a malformed code before calling the API', async () => {
    renderApp('/login');

    await fillAndSubmit('A01', 'secret');

    expect(screen.getByText(/sin ceros a la izquierda/i)).toBeInTheDocument();
    expect(fetchMock.mock.calls.some(([url]) => String(url).endsWith('/auth/login'))).toBe(false);
  });

  it('toggles the password visibility', async () => {
    renderApp('/login');
    const user = userEvent.setup();
    const password = await screen.findByLabelText(/^contraseña/i);

    expect(password).toHaveAttribute('type', 'password');

    await user.click(screen.getByRole('button', { name: 'Mostrar contraseña' }));
    expect(password).toHaveAttribute('type', 'text');

    await user.click(screen.getByRole('button', { name: 'Ocultar contraseña' }));
    expect(password).toHaveAttribute('type', 'password');
  });

  it.each([
    ['Administrator', 'Administrador Demo', '/admin'],
    ['Technician', 'Tecnico Uno', '/tecnico'],
    ['Requester', 'Solicitante Uno', '/solicitante']
  ])('redirects the %s to their own screen', async (role, name, path) => {
    mockLogin(jsonResponse(200, { user: { id: 1, name, role } }));
    renderApp('/login');

    await fillAndSubmit('a1', 'secret');

    expect(await screen.findByRole('heading', { name: `Bienvenido, ${name}` })).toBeInTheDocument();
    expect(screen.getByTestId('location')).toHaveTextContent(path);
    const loginCall = fetchMock.mock.calls.find(([url]) => String(url).endsWith('/auth/login'));
    expect(JSON.parse((loginCall![1] as RequestInit).body as string)).toEqual({ code: 'A1', password: 'secret' });
  });

  it('shows the server error in a dialog and closes it with Aceptar', async () => {
    mockLogin(jsonResponse(401, { message: 'Código de usuario o contraseña incorrectos.' }));
    renderApp('/login');

    const user = await fillAndSubmit('A1', 'wrong');

    const dialog = await screen.findByRole('dialog');
    expect(dialog).toHaveTextContent('Código de usuario o contraseña incorrectos.');

    await user.click(screen.getByRole('button', { name: 'Aceptar' }));

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(screen.getByLabelText(/^contraseña/i)).toHaveValue('');
    expect(screen.getByLabelText(/código de usuario/i)).toHaveValue('A1');
  });

  it('shows the lockout message', async () => {
    mockLogin(jsonResponse(403, { message: 'La cuenta está bloqueada temporalmente por intentos fallidos. Intente de nuevo en unos minutos.' }));
    renderApp('/login');

    await fillAndSubmit('A1', 'secret');

    expect(await screen.findByRole('dialog')).toHaveTextContent('bloqueada temporalmente');
  });

  it('shows a connection error when the server is unreachable', async () => {
    fetchMock.mockImplementation((url: string) =>
      url.endsWith('/auth/me') ? Promise.resolve(jsonResponse(401)) : Promise.reject(new TypeError('Failed to fetch'))
    );
    renderApp('/login');

    await fillAndSubmit('A1', 'secret');

    expect(await screen.findByRole('dialog')).toHaveTextContent('No se pudo conectar con el servidor');
  });
});
