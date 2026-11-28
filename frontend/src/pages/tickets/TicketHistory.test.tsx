import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { installApi, jsonResponse, type Handler, type MockSession } from '../../test/apiMock';
import { renderApp } from '../../test/renderApp';
import { makeTicket } from '../../test/ticketsFixtures';

const ADMIN = { id: 1, name: 'Administrador Demo', role: 'Administrator' };
const TECHNICIAN = { id: 2, name: 'Tecnico Uno', role: 'Technician' };

const HISTORY = {
  ticketId: 1,
  ticketNumber: 'TK-2026-0001',
  title: 'No imprime',
  status: 'En Proceso',
  technicianName: 'Tecnico Uno',
  entries: [
    {
      id: 1,
      action: 'CREATED',
      description: 'texto del servidor',
      previousStatus: null,
      newStatus: 'Abierto',
      previousTechnician: null,
      newTechnician: null,
      changedBy: 'Solicitante Uno',
      changedAt: '2026-11-26T14:30:00Z'
    },
    {
      id: 2,
      action: 'ASSIGNED',
      description: 'texto del servidor',
      previousStatus: null,
      newStatus: null,
      previousTechnician: null,
      newTechnician: 'Tecnico Uno',
      changedBy: 'Administrador Demo',
      changedAt: '2026-11-26T15:00:00Z'
    },
    {
      id: 3,
      action: 'STATUS_CHANGED',
      description: 'texto del servidor',
      previousStatus: 'Abierto',
      newStatus: 'En Proceso',
      previousTechnician: null,
      newTechnician: null,
      changedBy: 'Tecnico Uno',
      changedAt: '2026-11-26T16:00:00Z'
    }
  ]
};

describe('Ticket history', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  function setup(session: MockSession, handlers: Record<string, Handler> = {}) {
    return installApi(session, {
      'GET /tickets': () => jsonResponse(200, [makeTicket({ statusId: 2, status: 'En Proceso' })]),
      'GET /tickets/1/history': () => jsonResponse(200, HISTORY),
      ...handlers
    });
  }

  async function openDialog(path: string) {
    renderApp(path);
    const user = userEvent.setup();
    await user.click(await screen.findByRole('button', { name: 'Ver historial TK-2026-0001' }));
    const dialog = await screen.findByRole('dialog', { name: 'Historial de TK-2026-0001' });
    return { user, dialog };
  }

  it('shows the movements from newest to oldest in simple words', async () => {
    setup(ADMIN);
    const { dialog } = await openDialog('/admin/tickets');

    expect(await within(dialog).findByText('Ticket creado')).toBeInTheDocument();
    const lines = within(dialog)
      .getAllByRole('listitem')
      .map((item) => item.querySelector('.MuiListItemText-primary')?.textContent);
    expect(lines).toEqual(['Estado: Abierto → En Proceso', 'Técnico asignado: Tecnico Uno', 'Ticket creado']);
    expect(within(dialog).getByText(/Administrador Demo ·/)).toBeInTheDocument();
    expect(within(dialog).queryByText('texto del servidor')).not.toBeInTheDocument();
  });

  it('is available for the technician too', async () => {
    setup(TECHNICIAN);
    const { dialog } = await openDialog('/tecnico/tickets');

    expect(await within(dialog).findByText('Ticket creado')).toBeInTheDocument();
  });

  it('closes with Cerrar', async () => {
    setup(ADMIN);
    const { user, dialog } = await openDialog('/admin/tickets');
    await within(dialog).findByText('Ticket creado');

    await user.click(within(dialog).getByRole('button', { name: 'Cerrar' }));

    await vi.waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
  });

  it('shows a message when there are no movements', async () => {
    setup(ADMIN, { 'GET /tickets/1/history': () => jsonResponse(200, { ...HISTORY, entries: [] }) });
    const { dialog } = await openDialog('/admin/tickets');

    expect(await within(dialog).findByText('Este ticket aún no tiene movimientos.')).toBeInTheDocument();
  });

  it('shows a simple message without technical details when it fails', async () => {
    setup(TECHNICIAN, { 'GET /tickets/1/history': () => jsonResponse(403, { message: 'detalle interno' }) });
    const { dialog } = await openDialog('/tecnico/tickets');

    expect(await within(dialog).findByText('No tiene permiso para ver este historial.')).toBeInTheDocument();
    expect(screen.queryByText('detalle interno')).not.toBeInTheDocument();
  });
});
