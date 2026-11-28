import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { callsTo, installApi, jsonResponse } from '../../test/apiMock';
import { renderApp } from '../../test/renderApp';
import { makeTicket } from '../../test/ticketsFixtures';

const REQUESTER = { id: 3, name: 'Solicitante Uno', role: 'Requester' };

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

const TICKETS = [
  makeTicket({ statusId: 2, status: 'En Proceso', technicianId: 2, technicianName: 'Tecnico Uno' }),
  makeTicket({ id: 2, ticketNumber: 'TK-2026-0002', title: 'Sin internet', technicianId: null, technicianName: null })
];

describe('Requester tickets', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  function setup() {
    return installApi(REQUESTER, {
      'GET /tickets': () => jsonResponse(200, TICKETS),
      'GET /tickets/1/history': () => jsonResponse(200, HISTORY)
    });
  }

  async function openList() {
    renderApp('/solicitante');
    const user = userEvent.setup();
    await user.click(await screen.findByRole('link', { name: 'Mis tickets' }));
    await screen.findByText('Sin internet');
    return user;
  }

  it('lists their tickets with the status and the technician who works on each one', async () => {
    setup();
    await openList();

    expect(screen.getByRole('heading', { name: 'Mis tickets' })).toBeInTheDocument();
    expect(screen.getByRole('columnheader', { name: 'Estado' })).toBeInTheDocument();
    expect(screen.getByRole('columnheader', { name: 'Técnico' })).toBeInTheDocument();
    expect(screen.getByText('Tecnico Uno')).toBeInTheDocument();
    expect(screen.getByText('Sin asignar')).toBeInTheDocument();
    expect(screen.getByText('En Proceso')).toBeInTheDocument();
  });

  it('does not show the requester column or the management filters', async () => {
    setup();
    await openList();

    expect(screen.queryByRole('columnheader', { name: 'Solicitante' })).not.toBeInTheDocument();
    expect(screen.queryByRole('checkbox', { name: 'Sin técnico' })).not.toBeInTheDocument();
  });

  it('only offers the history, never editing, assigning or changing the status', async () => {
    setup();
    await openList();

    expect(screen.getByRole('button', { name: 'Ver historial TK-2026-0001' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Editar ticket/ })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Asignar técnico/ })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Cambiar estado/ })).not.toBeInTheDocument();
  });

  it('shows the history with every change of status and technician', async () => {
    setup();
    const user = await openList();

    await user.click(screen.getByRole('button', { name: 'Ver historial TK-2026-0001' }));
    const dialog = await screen.findByRole('dialog', { name: 'Historial de TK-2026-0001' });

    expect(await within(dialog).findByText('Ticket creado')).toBeInTheDocument();
    expect(within(dialog).getByText('Estado: Abierto → En Proceso')).toBeInTheDocument();
    expect(within(dialog).getByText('Técnico asignado: Tecnico Uno')).toBeInTheDocument();
    expect(within(dialog).queryByText('texto del servidor')).not.toBeInTheDocument();
  });

  it('asks for the tickets without management filters', async () => {
    const fetchMock = setup();
    await openList();

    const [input] = callsTo(fetchMock, 'GET', '/tickets')[0] as [string];
    expect(new URL(input, 'http://localhost').searchParams.has('unassigned')).toBe(false);
  });

  it('shows a simple message when there are no tickets', async () => {
    installApi(REQUESTER, { 'GET /tickets': () => jsonResponse(200, []) });
    renderApp('/solicitante');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('link', { name: 'Mis tickets' }));

    expect(await screen.findByText('No se encontraron tickets.')).toBeInTheDocument();
  });

  it('keeps the option to create a ticket in the menu', async () => {
    setup();
    renderApp('/solicitante');

    expect(await screen.findByRole('link', { name: 'Crear ticket' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Mis tickets' })).toBeInTheDocument();
  });
});
