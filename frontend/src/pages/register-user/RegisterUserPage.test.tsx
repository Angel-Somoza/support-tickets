import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { renderApp } from '../../test/renderApp';

function jsonResponse(status: number, body?: unknown): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' }
  });
}

const ADMIN = { id: 1, name: 'Administrador Demo', role: 'Administrator' };

describe('RegisterUserPage', () => {
  const fetchMock = vi.fn();
  let createResponse: Response;

  function createCalls() {
    return fetchMock.mock.calls.filter(([url, init]) => String(url).endsWith('/users') && (init as RequestInit)?.method === 'POST');
  }

  beforeEach(() => {
    createResponse = jsonResponse(201, {
      id: 9,
      code: 'T4',
      fullName: 'Maria Lopez',
      email: 'maria@empresa.com',
      area: 'Soporte',
      role: 'Technician',
      specialty: 'Redes'
    });
    vi.stubGlobal('fetch', fetchMock);
    fetchMock.mockImplementation((url: string, init?: RequestInit) => {
      if (url.endsWith('/auth/me')) {
        return Promise.resolve(jsonResponse(200, ADMIN));
      }
      if (url.endsWith('/users') && init?.method === 'POST') {
        return Promise.resolve(createResponse);
      }
      return Promise.resolve(jsonResponse(404));
    });
  });

  afterEach(() => {
    fetchMock.mockReset();
    vi.unstubAllGlobals();
  });

  async function openPage() {
    renderApp('/admin');
    const user = userEvent.setup();
    await user.click(await screen.findByRole('link', { name: 'Registrar usuario' }));
    await screen.findByRole('heading', { name: 'Registrar usuario' });
    return user;
  }

  async function chooseRole(user: ReturnType<typeof userEvent.setup>, label: string) {
    await user.click(screen.getByRole('combobox', { name: /rol/i }));
    await user.click(await screen.findByRole('option', { name: label }));
  }

  async function fillValid(user: ReturnType<typeof userEvent.setup>, role = 'Técnico') {
    await user.type(screen.getByLabelText(/nombre completo/i), 'Maria Lopez');
    await user.type(screen.getByLabelText(/correo electrónico/i), 'maria@empresa.com');
    await user.type(screen.getByLabelText(/^área/i), 'Soporte');
    await chooseRole(user, role);
    await user.type(screen.getByLabelText(/contraseña inicial/i), 'Clave#Segura1');
  }

  it('is reachable from the menu and shows the breadcrumb', async () => {
    await openPage();

    expect(screen.getByTestId('location')).toHaveTextContent('/admin/usuarios/nuevo');
    expect(within(screen.getByLabelText('Ubicación')).getByText('Registrar usuario')).toBeInTheDocument();
  });

  it('shows the errors next to each field and does not call the API', async () => {
    const user = await openPage();

    await user.click(screen.getByRole('button', { name: 'Registrar usuario' }));

    expect(screen.getByText('Ingrese el correo electrónico.')).toBeInTheDocument();
    expect(screen.getByText('El área debe tener entre 2 y 80 caracteres.')).toBeInTheDocument();
    expect(screen.getByText('Seleccione un rol.')).toBeInTheDocument();
    expect(screen.getByText('Ingrese la contraseña inicial.')).toBeInTheDocument();
    expect(createCalls()).toHaveLength(0);
  });

  it('shows the specialty only for technicians', async () => {
    const user = await openPage();

    expect(screen.queryByLabelText(/especialidad/i)).not.toBeInTheDocument();

    await chooseRole(user, 'Técnico');
    expect(screen.getByLabelText(/especialidad/i)).toBeInTheDocument();

    await chooseRole(user, 'Solicitante');
    expect(screen.queryByLabelText(/especialidad/i)).not.toBeInTheDocument();
  });

  it('requires the specialty for a technician', async () => {
    const user = await openPage();
    await fillValid(user);

    await user.click(screen.getByRole('button', { name: 'Registrar usuario' }));

    expect(screen.getByText('La especialidad debe tener entre 2 y 80 caracteres.')).toBeInTheDocument();
    expect(createCalls()).toHaveLength(0);
  });

  it('toggles the password visibility', async () => {
    const user = await openPage();
    const password = screen.getByLabelText(/contraseña inicial/i);

    expect(password).toHaveAttribute('type', 'password');
    await user.click(screen.getByRole('button', { name: 'Mostrar contraseña' }));
    expect(password).toHaveAttribute('type', 'text');
  });

  it('registers a technician, shows the assigned code and clears the form', async () => {
    const user = await openPage();
    await fillValid(user);
    await user.type(screen.getByLabelText(/especialidad/i), 'Redes');

    await user.click(screen.getByRole('button', { name: 'Registrar usuario' }));

    const dialog = await screen.findByRole('dialog');
    expect(dialog).toHaveTextContent('código T4');
    expect(JSON.parse((createCalls()[0][1] as RequestInit).body as string)).toEqual({
      fullName: 'Maria Lopez',
      email: 'maria@empresa.com',
      area: 'Soporte',
      role: 'Technician',
      password: 'Clave#Segura1',
      specialty: 'Redes'
    });

    await user.click(screen.getByRole('button', { name: 'Aceptar' }));

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(screen.getByLabelText(/nombre completo/i)).toHaveValue('');
    expect(screen.getByLabelText(/contraseña inicial/i)).toHaveValue('');
  });

  it('sends an empty specialty for a requester', async () => {
    const user = await openPage();
    await fillValid(user, 'Solicitante');

    await user.click(screen.getByRole('button', { name: 'Registrar usuario' }));

    await screen.findByRole('dialog');
    expect(JSON.parse((createCalls()[0][1] as RequestInit).body as string)).toMatchObject({
      role: 'Requester',
      specialty: ''
    });
  });

  it('shows the duplicated email message on the field and in a dialog', async () => {
    createResponse = jsonResponse(409, { message: 'Ya existe un usuario con ese correo electrónico.' });
    const user = await openPage();
    await fillValid(user, 'Solicitante');

    await user.click(screen.getByRole('button', { name: 'Registrar usuario' }));

    const dialog = await screen.findByRole('dialog');
    expect(dialog).toHaveTextContent('Ya existe un usuario con ese correo electrónico.');
    await user.click(screen.getByRole('button', { name: 'Aceptar' }));
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());

    expect(screen.getByText('Ya existe un usuario con ese correo electrónico.')).toBeInTheDocument();
    expect(screen.getByLabelText(/nombre completo/i)).toHaveValue('Maria Lopez');
  });

  it('maps the server validation errors to their fields', async () => {
    createResponse = jsonResponse(400, {
      message: 'Revise los datos ingresados.',
      errors: ['El área debe tener entre 2 y 80 caracteres.']
    });
    const user = await openPage();
    await fillValid(user, 'Solicitante');

    await user.click(screen.getByRole('button', { name: 'Registrar usuario' }));

    await waitFor(() =>
      expect(screen.getByLabelText(/^área/i)).toHaveAttribute('aria-invalid', 'true')
    );
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('shows the permission error in a dialog', async () => {
    createResponse = jsonResponse(403);
    const user = await openPage();
    await fillValid(user, 'Solicitante');

    await user.click(screen.getByRole('button', { name: 'Registrar usuario' }));

    expect(await screen.findByRole('dialog')).toHaveTextContent('No tiene permiso para realizar esta acción.');
  });
});
