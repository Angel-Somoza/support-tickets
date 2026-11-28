import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { bodyOf, callsTo, installApi, jsonResponse, type Handler, type MockSession } from '../../test/apiMock';
import { renderApp } from '../../test/renderApp';
import { ADMIN_STATUSES, makeTicket, TECHNICIAN_STATUSES } from '../../test/ticketsFixtures';
import type { TicketListItem } from '../../types/tickets';

const ADMIN = { id: 1, name: 'Administrador Demo', role: 'Administrator' };
const TECHNICIAN = { id: 2, name: 'Tecnico Uno', role: 'Technician' };

const ASSIGNED = { technicianId: 2, technicianName: 'Tecnico Uno' };

describe('Change status', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  function setup(session: MockSession, ticket: TicketListItem, handlers: Record<string, Handler> = {}) {
    const statuses = session.role === 'Administrator' ? ADMIN_STATUSES : TECHNICIAN_STATUSES;
    return installApi(session, {
      'GET /tickets': () => jsonResponse(200, [ticket]),
      'GET /statuses': () => jsonResponse(200, statuses),
      'PUT /tickets/1/status': () => jsonResponse(200, { ...ticket, statusId: 2, status: 'En Proceso' }),
      ...handlers
    });
  }

  async function openDialog(path: string) {
    renderApp(path);
    const user = userEvent.setup();
    await user.click(await screen.findByRole('button', { name: 'Cambiar estado TK-2026-0001' }));
    const dialog = await screen.findByRole('dialog', { name: 'Cambiar estado' });
    return { user, dialog };
  }

  async function optionNames(user: ReturnType<typeof userEvent.setup>, dialog: HTMLElement) {
    await waitFor(() => expect(within(dialog).getByRole('combobox', { name: 'Nuevo estado' })).toBeEnabled());
    await user.click(within(dialog).getByRole('combobox', { name: 'Nuevo estado' }));
    return screen.getAllByRole('option').map((option) => option.textContent);
  }

  it('lets the administrator pick any other status', async () => {
    setup(ADMIN, makeTicket(ASSIGNED));
    const { user, dialog } = await openDialog('/admin/tickets');

    expect(await optionNames(user, dialog)).toEqual(['En Proceso', 'Resuelto', 'Cerrado']);
  });

  it('lets the administrator reopen a closed ticket', async () => {
    setup(ADMIN, makeTicket({ statusId: 4, status: 'Cerrado', ...ASSIGNED }));
    const { user, dialog } = await openDialog('/admin/tickets');

    expect(await optionNames(user, dialog)).toEqual(['Abierto', 'En Proceso', 'Resuelto']);
  });

  it('lets the technician follow only the next step', async () => {
    setup(TECHNICIAN, makeTicket(ASSIGNED));
    const { user, dialog } = await openDialog('/tecnico/tickets');

    expect(await optionNames(user, dialog)).toEqual(['En Proceso']);
  });

  it('does not let the technician change a closed ticket', async () => {
    setup(TECHNICIAN, makeTicket({ statusId: 4, status: 'Cerrado', ...ASSIGNED }));
    const { dialog } = await openDialog('/tecnico/tickets');

    expect(await within(dialog).findByText('Este ticket no admite cambios de estado.')).toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'Guardar' })).toBeDisabled();
  });

  it('asks to assign a technician first', async () => {
    setup(ADMIN, makeTicket());
    const { dialog } = await openDialog('/admin/tickets');

    expect(within(dialog).getByText('Primero asigne un técnico a este ticket.')).toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'Guardar' })).toBeDisabled();
  });

  it('changes the status, closes the dialog and refreshes the list', async () => {
    const fetchMock = setup(TECHNICIAN, makeTicket(ASSIGNED));
    const { user, dialog } = await openDialog('/tecnico/tickets');

    await optionNames(user, dialog);
    await user.click(screen.getByRole('option', { name: 'En Proceso' }));
    await user.click(within(dialog).getByRole('button', { name: 'Guardar' }));

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(bodyOf(callsTo(fetchMock, 'PUT', '/tickets/1/status')[0] as [string, RequestInit])).toEqual({ statusId: 2 });
    expect(await screen.findByText('Estado actualizado.')).toBeInTheDocument();
    await waitFor(() => expect(callsTo(fetchMock, 'GET', '/tickets').length).toBeGreaterThanOrEqual(2));
  });

  it('shows a simple message when the server rejects the change', async () => {
    setup(ADMIN, makeTicket(ASSIGNED), {
      'PUT /tickets/1/status': () => jsonResponse(409, { message: 'No se puede pasar de X a Y.' })
    });
    const { user, dialog } = await openDialog('/admin/tickets');

    await optionNames(user, dialog);
    await user.click(screen.getByRole('option', { name: 'Resuelto' }));
    await user.click(within(dialog).getByRole('button', { name: 'Guardar' }));

    expect(
      await within(dialog).findByText('No se pudo cambiar el estado. Actualice la lista e intente de nuevo.')
    ).toBeInTheDocument();
    expect(screen.queryByText('No se puede pasar de X a Y.')).not.toBeInTheDocument();
  });
});
