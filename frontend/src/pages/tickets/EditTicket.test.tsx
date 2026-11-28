import { fireEvent, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { bodyOf, callsTo, installApi, jsonResponse, type Handler } from '../../test/apiMock';
import { renderApp } from '../../test/renderApp';
import { makeTicket, makeTicketDetail } from '../../test/ticketsFixtures';

const ADMIN = { id: 1, name: 'Administrador Demo', role: 'Administrator' };
const TECHNICIAN = { id: 2, name: 'Tecnico Uno', role: 'Technician' };

describe('Edit ticket', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  function setup(ticket = makeTicket(), detail = makeTicketDetail(), handlers: Record<string, Handler> = {}) {
    return installApi(ADMIN, {
      'GET /tickets': () => jsonResponse(200, [ticket]),
      'GET /tickets/1': () => jsonResponse(200, detail),
      'PUT /tickets/1': () => jsonResponse(200, { ...detail, title: 'Impresora sin respuesta' }),
      ...handlers
    });
  }

  async function openDialog() {
    renderApp('/admin/tickets');
    const user = userEvent.setup();
    await user.click(await screen.findByRole('button', { name: 'Editar ticket TK-2026-0001' }));
    const dialog = await screen.findByRole('dialog', { name: 'Editar ticket' });
    return { user, dialog };
  }

  it('shows the current title and description', async () => {
    setup();
    const { dialog } = await openDialog();

    expect(await within(dialog).findByLabelText(/Título/)).toHaveValue('No imprime');
    expect(within(dialog).getByLabelText(/Descripción/)).toHaveValue('La impresora de ventas no responde.');
  });

  it('keeps Guardar disabled until something changes', async () => {
    setup();
    const { user, dialog } = await openDialog();

    const title = await within(dialog).findByLabelText(/Título/);
    expect(within(dialog).getByRole('button', { name: 'Guardar' })).toBeDisabled();

    await user.type(title, ' nueva');

    expect(within(dialog).getByRole('button', { name: 'Guardar' })).toBeEnabled();
  });

  it('saves the changes, closes the dialog and refreshes the list', async () => {
    const fetchMock = setup();
    const { user, dialog } = await openDialog();

    const title = await within(dialog).findByLabelText(/Título/);
    await user.clear(title);
    await user.type(title, '  Impresora sin respuesta  ');
    await user.click(within(dialog).getByRole('button', { name: 'Guardar' }));

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(bodyOf(callsTo(fetchMock, 'PUT', '/tickets/1')[0] as [string, RequestInit])).toEqual({
      title: 'Impresora sin respuesta',
      description: 'La impresora de ventas no responde.'
    });
    expect(await screen.findByText('Ticket actualizado.')).toBeInTheDocument();
    await waitFor(() => expect(callsTo(fetchMock, 'GET', '/tickets').length).toBeGreaterThanOrEqual(2));
  });

  it('does not save when the title is too short', async () => {
    const fetchMock = setup();
    const { user, dialog } = await openDialog();

    const title = await within(dialog).findByLabelText(/Título/);
    await user.clear(title);
    await user.type(title, 'abc');
    await user.click(within(dialog).getByRole('button', { name: 'Guardar' }));

    expect(await within(dialog).findByText('El título es muy corto.')).toBeInTheDocument();
    expect(callsTo(fetchMock, 'PUT', '/tickets/1')).toHaveLength(0);
  });

  it('asks for the description when it is empty', async () => {
    const fetchMock = setup();
    const { user, dialog } = await openDialog();

    const description = await within(dialog).findByLabelText(/Descripción/);
    await user.clear(description);
    fireEvent.blur(description);

    expect(await within(dialog).findByText('Ingrese la descripción.')).toBeInTheDocument();
    expect(callsTo(fetchMock, 'PUT', '/tickets/1')).toHaveLength(0);
  });

  it('does not allow editing a closed ticket', async () => {
    setup(
      makeTicket({ statusId: 4, status: 'Cerrado' }),
      makeTicketDetail({ statusId: 4, status: 'Cerrado' })
    );
    const { dialog } = await openDialog();

    expect(await within(dialog).findByText('Este ticket está cerrado.')).toBeInTheDocument();
    expect(within(dialog).queryByLabelText(/Título/)).not.toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'Guardar' })).toBeDisabled();
  });

  it('shows a simple message when the server rejects the change', async () => {
    setup(makeTicket(), makeTicketDetail(), { 'PUT /tickets/1': () => jsonResponse(409, { message: 'detalle interno' }) });
    const { user, dialog } = await openDialog();

    const title = await within(dialog).findByLabelText(/Título/);
    await user.type(title, ' nueva');
    await user.click(within(dialog).getByRole('button', { name: 'Guardar' }));

    expect(await within(dialog).findByText('El ticket está cerrado y no se puede cambiar.')).toBeInTheDocument();
    expect(screen.queryByText('detalle interno')).not.toBeInTheDocument();
    expect(screen.getByRole('dialog')).toBeInTheDocument();
  });

  it('shows a simple message when the ticket cannot be loaded', async () => {
    setup(makeTicket(), makeTicketDetail(), { 'GET /tickets/1': () => jsonResponse(500) });
    const { dialog } = await openDialog();

    expect(await within(dialog).findByText('No se pudo cargar el ticket.')).toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'Guardar' })).toBeDisabled();
  });

  it('closes with Cancelar without saving', async () => {
    const fetchMock = setup();
    const { user, dialog } = await openDialog();

    await user.click(within(dialog).getByRole('button', { name: 'Cancelar' }));

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(callsTo(fetchMock, 'PUT', '/tickets/1')).toHaveLength(0);
  });

  it('does not offer editing to technicians', async () => {
    installApi(TECHNICIAN, { 'GET /tickets': () => jsonResponse(200, [makeTicket({ technicianId: 2 })]) });
    renderApp('/tecnico/tickets');

    await screen.findByText('No imprime');

    expect(screen.queryByRole('button', { name: /Editar ticket/ })).not.toBeInTheDocument();
  });
});
