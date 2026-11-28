import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { bodyOf, callsTo, installApi, jsonResponse, type Handler } from '../../test/apiMock';
import { renderApp } from '../../test/renderApp';

const ADMIN = { id: 1, name: 'Administrador Demo', role: 'Administrator' };

const TECHNICIAN = {
  id: 2,
  code: 'T1',
  fullName: 'Tecnico Uno',
  email: 't1@empresa.com',
  area: 'Soporte',
  role: 'Technician',
  specialty: 'Redes',
  isActive: true
};

const ADMIN_DETAIL = {
  id: 1,
  code: 'A1',
  fullName: 'Administrador Demo',
  email: 'a1@empresa.com',
  area: 'TI',
  role: 'Administrator',
  specialty: null,
  isActive: true
};

describe('EditUserPage', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  function setup(handlers: Record<string, Handler> = {}) {
    const fetchMock = installApi(ADMIN, {
      'GET /users': () => jsonResponse(200, [ADMIN_DETAIL, TECHNICIAN]),
      'GET /users/2': () => jsonResponse(200, TECHNICIAN),
      'GET /users/1': () => jsonResponse(200, ADMIN_DETAIL),
      'PUT /users/2': () => jsonResponse(200, TECHNICIAN),
      ...handlers
    });
    return fetchMock;
  }

  it('loads the current data of the user', async () => {
    setup();
    renderApp('/admin/usuarios/2/editar');

    expect(await screen.findByLabelText(/nombre completo/i)).toHaveValue('Tecnico Uno');
    expect(screen.getByLabelText(/correo electrónico/i)).toHaveValue('t1@empresa.com');
    expect(screen.getByLabelText(/^área/i)).toHaveValue('Soporte');
    expect(screen.getByLabelText(/especialidad/i)).toHaveValue('Redes');
    expect(screen.getByLabelText('Código')).toBeDisabled();
    expect(screen.getByLabelText('Rol')).toBeDisabled();
  });

  it('does not show the specialty for other roles', async () => {
    setup();
    renderApp('/admin/usuarios/1/editar');

    await screen.findByLabelText(/nombre completo/i);
    expect(screen.queryByLabelText(/especialidad/i)).not.toBeInTheDocument();
  });

  it('keeps the active switch locked on the own account', async () => {
    setup();
    renderApp('/admin/usuarios/1/editar');

    await screen.findByLabelText(/nombre completo/i);
    expect(screen.getByRole('checkbox', { name: 'Usuario activo' })).toBeDisabled();
  });

  it('shows the errors next to the fields and does not save', async () => {
    const fetchMock = setup();
    renderApp('/admin/usuarios/2/editar');
    const user = userEvent.setup();

    await user.clear(await screen.findByLabelText(/nombre completo/i));
    await user.clear(screen.getByLabelText(/^área/i));
    await user.click(screen.getByRole('button', { name: 'Guardar cambios' }));

    expect(screen.getByText('Ingrese el nombre completo.')).toBeInTheDocument();
    expect(screen.getByText('Ingrese el área.')).toBeInTheDocument();
    expect(callsTo(fetchMock, 'PUT', '/users/2')).toHaveLength(0);
  });

  it('saves the changes without sending the password when it is empty', async () => {
    const fetchMock = setup();
    renderApp('/admin/usuarios/2/editar');
    const user = userEvent.setup();

    const area = await screen.findByLabelText(/^área/i);
    await user.clear(area);
    await user.type(area, 'Infraestructura');
    await user.click(screen.getByRole('checkbox', { name: 'Usuario activo' }));
    await user.click(screen.getByRole('button', { name: 'Guardar cambios' }));

    expect(await screen.findByRole('dialog')).toHaveTextContent('Cambios guardados');
    expect(bodyOf(callsTo(fetchMock, 'PUT', '/users/2')[0] as [string, RequestInit])).toEqual({
      fullName: 'Tecnico Uno',
      email: 't1@empresa.com',
      area: 'Infraestructura',
      specialty: 'Redes',
      isActive: false
    });

    await user.click(screen.getByRole('button', { name: 'Aceptar' }));
    await waitFor(() => expect(screen.getByTestId('location')).toHaveTextContent('/admin/usuarios'));
    expect(screen.getByTestId('location')).not.toHaveTextContent('editar');
  });

  it('sends the new password when one is typed', async () => {
    const fetchMock = setup();
    renderApp('/admin/usuarios/2/editar');
    const user = userEvent.setup();

    await user.type(await screen.findByLabelText(/nueva contraseña/i), 'Clave#Segura1');
    await user.click(screen.getByRole('button', { name: 'Guardar cambios' }));

    await screen.findByRole('dialog');
    expect(bodyOf(callsTo(fetchMock, 'PUT', '/users/2')[0] as [string, RequestInit])).toMatchObject({
      password: 'Clave#Segura1'
    });
  });

  it('shows the duplicated email next to the field', async () => {
    setup({ 'PUT /users/2': () => jsonResponse(409, { message: 'detalle interno' }) });
    renderApp('/admin/usuarios/2/editar');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Guardar cambios' }));

    expect(await screen.findByText('Este correo ya está registrado.')).toBeInTheDocument();
    expect(screen.queryByText('detalle interno')).not.toBeInTheDocument();
  });

  it('shows a simple message when the user does not exist', async () => {
    setup({ 'GET /users/9': () => jsonResponse(404, { message: 'Usuario no encontrado.' }) });
    renderApp('/admin/usuarios/9/editar');

    expect(await screen.findByText('No se encontró el usuario.')).toBeInTheDocument();
  });

  it('goes back to the list with Cancelar', async () => {
    setup();
    renderApp('/admin/usuarios/2/editar');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Cancelar' }));

    expect(screen.getByTestId('location')).not.toHaveTextContent('editar');
  });
});
