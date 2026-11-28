import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { bodyOf, callsTo, installApi, jsonResponse, type Handler } from '../../test/apiMock';
import { renderApp } from '../../test/renderApp';
import { makeTicket, TECHNICIANS } from '../../test/ticketsFixtures';

const ADMIN = { id: 1, name: 'Administrador Demo', role: 'Administrator' };

describe('Assign technician', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  function setup(ticket = makeTicket(), handlers: Record<string, Handler> = {}) {
    return installApi(ADMIN, {
      'GET /tickets': () => jsonResponse(200, [ticket]),
      'GET /technicians': () => jsonResponse(200, TECHNICIANS),
      'PUT /tickets/1/technician': () => jsonResponse(200, { ...ticket, technicianId: 3, technicianName: 'Tecnico Dos' }),
      ...handlers
    });
  }

  async function openDialog() {
    renderApp('/admin/tickets');
    const user = userEvent.setup();
    await user.click(await screen.findByRole('button', { name: 'Asignar técnico TK-2026-0001' }));
    const dialog = await screen.findByRole('dialog', { name: 'Asignar técnico' });
    return { user, dialog };
  }

  it('lists the technicians with their specialty and open tickets', async () => {
    setup();
    const { user, dialog } = await openDialog();

    await user.click(within(dialog).getByRole('combobox', { name: 'Técnico' }));

    expect(await screen.findByRole('option', { name: 'Tecnico Uno · Redes (1 abiertos)' })).toBeInTheDocument();
    expect(screen.getByRole('option', { name: 'Tecnico Dos · Software (4 abiertos)' })).toBeInTheDocument();
  });

  it('keeps Guardar disabled until a technician is chosen', async () => {
    setup();
    const { user, dialog } = await openDialog();

    expect(within(dialog).getByRole('button', { name: 'Guardar' })).toBeDisabled();

    await user.click(within(dialog).getByRole('combobox', { name: 'Técnico' }));
    await user.click(await screen.findByRole('option', { name: /Tecnico Dos/ }));

    expect(within(dialog).getByRole('button', { name: 'Guardar' })).toBeEnabled();
  });

  it('assigns the technician, closes the dialog and refreshes the list', async () => {
    const fetchMock = setup();
    const { user, dialog } = await openDialog();

    await user.click(within(dialog).getByRole('combobox', { name: 'Técnico' }));
    await user.click(await screen.findByRole('option', { name: /Tecnico Dos/ }));
    await user.click(within(dialog).getByRole('button', { name: 'Guardar' }));

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(bodyOf(callsTo(fetchMock, 'PUT', '/tickets/1/technician')[0] as [string, RequestInit])).toEqual({
      technicianId: 3
    });
    expect(await screen.findByText('Técnico asignado.')).toBeInTheDocument();
    await waitFor(() => expect(callsTo(fetchMock, 'GET', '/tickets').length).toBeGreaterThanOrEqual(2));
  });

  it('does not allow assigning a closed ticket', async () => {
    setup(makeTicket({ statusId: 4, status: 'Cerrado', technicianId: 2, technicianName: 'Tecnico Uno' }));
    const { dialog } = await openDialog();

    expect(within(dialog).getByText('Este ticket está cerrado.')).toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'Guardar' })).toBeDisabled();
  });

  it('shows a simple message when the server rejects the change', async () => {
    setup(makeTicket(), { 'PUT /tickets/1/technician': () => jsonResponse(409, { message: 'detalle interno' }) });
    const { user, dialog } = await openDialog();

    await user.click(within(dialog).getByRole('combobox', { name: 'Técnico' }));
    await user.click(await screen.findByRole('option', { name: /Tecnico Dos/ }));
    await user.click(within(dialog).getByRole('button', { name: 'Guardar' }));

    expect(await within(dialog).findByText('El ticket está cerrado y no se puede cambiar.')).toBeInTheDocument();
    expect(screen.queryByText('detalle interno')).not.toBeInTheDocument();
    expect(screen.getByRole('dialog')).toBeInTheDocument();
  });

  it('closes with Cancelar without saving', async () => {
    const fetchMock = setup();
    const { user, dialog } = await openDialog();

    await user.click(within(dialog).getByRole('button', { name: 'Cancelar' }));

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(callsTo(fetchMock, 'PUT', '/tickets/1/technician')).toHaveLength(0);
  });
});
