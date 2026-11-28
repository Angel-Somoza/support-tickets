import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { installApi, jsonResponse, lastCall } from '../../test/apiMock';
import { renderApp } from '../../test/renderApp';

const ADMIN = { id: 1, name: 'Administrador Demo', role: 'Administrator' };

const USERS = [
  { id: 1, code: 'A1', fullName: 'Administrador Demo', email: 'a1@empresa.com', area: 'TI', role: 'Administrator', specialty: null, isActive: true },
  { id: 2, code: 'T1', fullName: 'Tecnico Uno', email: 't1@empresa.com', area: 'Soporte', role: 'Technician', specialty: 'Redes', isActive: true },
  { id: 3, code: 'U1', fullName: 'Solicitante Uno', email: 'u1@empresa.com', area: 'Ventas', role: 'Requester', specialty: null, isActive: false }
];

describe('UsersPage', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('lists the users with their role and status', async () => {
    installApi(ADMIN, { 'GET /users': () => jsonResponse(200, USERS) });
    renderApp('/admin/usuarios');

    expect(await screen.findByText('Tecnico Uno')).toBeInTheDocument();
    const row = screen.getByText('Solicitante Uno').closest('tr')!;
    expect(within(row).getByText('Solicitante')).toBeInTheDocument();
    expect(within(row).getByText('Inactivo')).toBeInTheDocument();
    expect(within(screen.getByText('Tecnico Uno').closest('tr')!).getByText('Redes')).toBeInTheDocument();
  });

  it('is reachable from the menu and marks the breadcrumb', async () => {
    installApi(ADMIN, { 'GET /users': () => jsonResponse(200, USERS) });
    renderApp('/admin');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('link', { name: 'Usuarios' }));

    expect(await screen.findByText('Tecnico Uno')).toBeInTheDocument();
    expect(within(screen.getByLabelText('Ubicación')).getByText('Usuarios')).toBeInTheDocument();
  });

  it('filters by role and status', async () => {
    const fetchMock = installApi(ADMIN, { 'GET /users': () => jsonResponse(200, USERS) });
    renderApp('/admin/usuarios');
    const user = userEvent.setup();
    await screen.findByText('Tecnico Uno');

    await user.click(screen.getByRole('combobox', { name: 'Rol' }));
    await user.click(await screen.findByRole('option', { name: 'Técnico' }));
    await user.click(screen.getByRole('combobox', { name: 'Estado' }));
    await user.click(await screen.findByRole('option', { name: 'Activos' }));

    await waitFor(() => {
      const last = lastCall(fetchMock, 'GET', '/users');
      const url = new URL(last[0], 'http://localhost');
      expect(url.searchParams.get('role')).toBe('Technician');
      expect(url.searchParams.get('active')).toBe('true');
    });
  });

  it('searches by text', async () => {
    const fetchMock = installApi(ADMIN, { 'GET /users': () => jsonResponse(200, USERS) });
    renderApp('/admin/usuarios');
    const user = userEvent.setup();
    await screen.findByText('Tecnico Uno');

    await user.type(screen.getByLabelText('Buscar'), 'maria');

    await waitFor(() => {
      const last = lastCall(fetchMock, 'GET', '/users');
      expect(new URL(last[0], 'http://localhost').searchParams.get('search')).toBe('maria');
    });
  });

  it('shows a message when nothing matches', async () => {
    installApi(ADMIN, { 'GET /users': () => jsonResponse(200, []) });
    renderApp('/admin/usuarios');

    expect(await screen.findByText('No se encontraron usuarios.')).toBeInTheDocument();
  });

  it('shows a simple error with a retry button', async () => {
    installApi(ADMIN, { 'GET /users': () => jsonResponse(500, { message: 'detalle interno' }) });
    renderApp('/admin/usuarios');

    expect(await screen.findByText('No se pudieron cargar los usuarios.')).toBeInTheDocument();
    expect(screen.queryByText('detalle interno')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Reintentar' })).toBeInTheDocument();
  });

  it('opens the edit screen of a user', async () => {
    installApi(ADMIN, {
      'GET /users': () => jsonResponse(200, USERS),
      'GET /users/2': () => jsonResponse(200, USERS[1])
    });
    renderApp('/admin/usuarios');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Editar Tecnico Uno' }));

    expect(await screen.findByRole('heading', { name: 'Editar usuario' })).toBeInTheDocument();
    expect(screen.getByTestId('location')).toHaveTextContent('/admin/usuarios/2/editar');
  });
});
