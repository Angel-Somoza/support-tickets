import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { installApi, jsonResponse, lastCall } from '../../test/apiMock';
import { renderApp } from '../../test/renderApp';
import { makeTicket } from '../../test/ticketsFixtures';

const ADMIN = { id: 1, name: 'Administrador Demo', role: 'Administrator' };
const TECHNICIAN = { id: 2, name: 'Tecnico Uno', role: 'Technician' };

const TICKETS = [
  makeTicket(),
  makeTicket({
    id: 2,
    ticketNumber: 'TK-2026-0002',
    title: 'Sin internet',
    statusId: 2,
    status: 'En Proceso',
    technicianId: 2,
    technicianName: 'Tecnico Uno'
  })
];

describe('TicketsPage', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('lists the tickets for the administrator', async () => {
    installApi(ADMIN, { 'GET /tickets': () => jsonResponse(200, TICKETS) });
    renderApp('/admin/tickets');

    expect(await screen.findByText('No imprime')).toBeInTheDocument();
    const first = screen.getByText('No imprime').closest('tr')!;
    expect(within(first).getByText('Abierto')).toBeInTheDocument();
    expect(within(first).getByText('Sin asignar')).toBeInTheDocument();
    const second = screen.getByText('Sin internet').closest('tr')!;
    expect(within(second).getByText('En Proceso')).toBeInTheDocument();
    expect(within(second).getByText('Tecnico Uno')).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Tickets' })).toBeInTheDocument();
  });

  it('is reachable from the menu', async () => {
    installApi(ADMIN, { 'GET /tickets': () => jsonResponse(200, TICKETS) });
    renderApp('/admin');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('link', { name: 'Tickets' }));

    expect(await screen.findByText('No imprime')).toBeInTheDocument();
    expect(within(screen.getByLabelText('Ubicación')).getByText('Tickets')).toBeInTheDocument();
  });

  it('filters by status and by tickets without technician', async () => {
    const fetchMock = installApi(ADMIN, { 'GET /tickets': () => jsonResponse(200, TICKETS) });
    renderApp('/admin/tickets');
    const user = userEvent.setup();
    await screen.findByText('No imprime');

    await user.click(screen.getByRole('combobox', { name: 'Estado' }));
    await user.click(await screen.findByRole('option', { name: 'En Proceso' }));
    await user.click(screen.getByRole('checkbox', { name: 'Sin técnico' }));

    await waitFor(() => {
      const params = new URL(lastCall(fetchMock, 'GET', '/tickets')[0], 'http://localhost').searchParams;
      expect(params.get('status')).toBe('2');
      expect(params.get('unassigned')).toBe('true');
    });
  });

  it('searches by text', async () => {
    const fetchMock = installApi(ADMIN, { 'GET /tickets': () => jsonResponse(200, TICKETS) });
    renderApp('/admin/tickets');
    const user = userEvent.setup();
    await screen.findByText('No imprime');

    await user.type(screen.getByLabelText('Buscar'), 'internet');

    await waitFor(() => {
      const params = new URL(lastCall(fetchMock, 'GET', '/tickets')[0], 'http://localhost').searchParams;
      expect(params.get('search')).toBe('internet');
    });
  });

  it('shows a message when there are no tickets', async () => {
    installApi(ADMIN, { 'GET /tickets': () => jsonResponse(200, []) });
    renderApp('/admin/tickets');

    expect(await screen.findByText('No se encontraron tickets.')).toBeInTheDocument();
  });

  it('shows a simple error with a retry button', async () => {
    installApi(ADMIN, { 'GET /tickets': () => jsonResponse(500, { message: 'detalle interno' }) });
    renderApp('/admin/tickets');

    expect(await screen.findByText('No se pudieron cargar los tickets.')).toBeInTheDocument();
    expect(screen.queryByText('detalle interno')).not.toBeInTheDocument();
  });

  it('shows only the own tickets to the technician, without assignment', async () => {
    installApi(TECHNICIAN, { 'GET /tickets': () => jsonResponse(200, [TICKETS[1]]) });
    renderApp('/tecnico');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('link', { name: 'Mis tickets' }));

    expect(await screen.findByText('Sin internet')).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Mis tickets' })).toBeInTheDocument();
    expect(screen.queryByRole('columnheader', { name: 'Técnico' })).not.toBeInTheDocument();
    expect(screen.queryByRole('checkbox', { name: 'Sin técnico' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Asignar técnico/ })).not.toBeInTheDocument();
  });
});
