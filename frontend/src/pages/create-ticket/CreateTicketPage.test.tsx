import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { bodyOf, callsTo, installApi, jsonResponse, type Handler } from '../../test/apiMock';
import { renderApp } from '../../test/renderApp';

const ADMIN = { id: 1, name: 'Administrador Demo', role: 'Administrator' };
const REQUESTER = { id: 3, name: 'Solicitante Uno', role: 'Requester' };

const REQUESTERS = [
  { id: 3, code: 'U1', fullName: 'Solicitante Uno', email: 'u1@empresa.com', area: 'Ventas', role: 'Requester', specialty: null, isActive: true },
  { id: 4, code: 'U2', fullName: 'Solicitante Dos', email: 'u2@empresa.com', area: 'Contabilidad', role: 'Requester', specialty: null, isActive: true }
];

const CREATED = {
  id: 10,
  ticketNumber: 'TK-2026-0010',
  title: 'No imprime',
  description: 'La impresora no responde.',
  status: 'Abierto',
  requesterUserId: 3
};

describe('CreateTicketPage', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  function setup(session: typeof ADMIN | typeof REQUESTER, handlers: Record<string, Handler> = {}) {
    return installApi(session, {
      'GET /users': () => jsonResponse(200, REQUESTERS),
      'POST /tickets': () => jsonResponse(201, CREATED),
      ...handlers
    });
  }

  async function fillTicket(user: ReturnType<typeof userEvent.setup>) {
    await user.type(await screen.findByLabelText(/título/i), 'No imprime');
    await user.type(screen.getByLabelText(/descripción/i), 'La impresora no responde.');
  }

  it('lets the requester create a ticket without choosing a requester', async () => {
    const fetchMock = setup(REQUESTER);
    renderApp('/solicitante/tickets/nuevo');
    const user = userEvent.setup();

    await fillTicket(user);
    expect(screen.queryByLabelText(/solicitante/i)).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Crear ticket' }));

    expect(await screen.findByRole('dialog')).toHaveTextContent('TK-2026-0010');
    expect(bodyOf(callsTo(fetchMock, 'POST', '/tickets')[0] as [string, RequestInit])).toEqual({
      title: 'No imprime',
      description: 'La impresora no responde.'
    });
    expect(callsTo(fetchMock, 'GET', '/users')).toHaveLength(0);
  });

  it('is reachable from the menu of the requester', async () => {
    setup(REQUESTER);
    renderApp('/solicitante');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('link', { name: 'Crear ticket' }));

    expect(await screen.findByRole('heading', { name: 'Crear ticket' })).toBeInTheDocument();
  });

  it('shows the errors next to the fields and does not call the API', async () => {
    const fetchMock = setup(REQUESTER);
    renderApp('/solicitante/tickets/nuevo');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Crear ticket' }));

    expect(screen.getByText('Ingrese el título.')).toBeInTheDocument();
    expect(screen.getByText('Ingrese la descripción.')).toBeInTheDocument();
    expect(callsTo(fetchMock, 'POST', '/tickets')).toHaveLength(0);
  });

  it('asks the administrator to choose the requester and sends it', async () => {
    const fetchMock = setup(ADMIN);
    renderApp('/admin/tickets/nuevo');
    const user = userEvent.setup();

    await fillTicket(user);
    await user.click(screen.getByRole('button', { name: 'Crear ticket' }));
    expect(screen.getByText('Seleccione el solicitante.')).toBeInTheDocument();

    await user.click(screen.getByRole('combobox', { name: /solicitante/i }));
    await user.click(await screen.findByRole('option', { name: /Solicitante Uno/ }));
    await user.click(screen.getByRole('button', { name: 'Crear ticket' }));

    await screen.findByRole('dialog');
    expect(bodyOf(callsTo(fetchMock, 'POST', '/tickets')[0] as [string, RequestInit])).toEqual({
      title: 'No imprime',
      description: 'La impresora no responde.',
      requesterUserId: 3
    });
    const usersCall = callsTo(fetchMock, 'GET', '/users')[0];
    const params = new URL(usersCall[0], 'http://localhost').searchParams;
    expect(params.get('role')).toBe('Requester');
    expect(params.get('active')).toBe('true');
  });

  it('clears the form after accepting the confirmation', async () => {
    setup(REQUESTER);
    renderApp('/solicitante/tickets/nuevo');
    const user = userEvent.setup();

    await fillTicket(user);
    await user.click(screen.getByRole('button', { name: 'Crear ticket' }));
    await screen.findByRole('dialog');
    await user.click(screen.getByRole('button', { name: 'Aceptar' }));

    expect(screen.getByLabelText(/título/i)).toHaveValue('');
    expect(screen.getByLabelText(/descripción/i)).toHaveValue('');
  });

  it('shows a simple message when the server fails', async () => {
    setup(REQUESTER, { 'POST /tickets': () => jsonResponse(500, { message: 'detalle interno' }) });
    renderApp('/solicitante/tickets/nuevo');
    const user = userEvent.setup();

    await fillTicket(user);
    await user.click(screen.getByRole('button', { name: 'Crear ticket' }));

    const dialog = await screen.findByRole('dialog');
    expect(dialog).toHaveTextContent('Ocurrió un error. Intente de nuevo.');
    expect(dialog).not.toHaveTextContent('detalle interno');
  });
});
