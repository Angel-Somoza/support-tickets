using Microsoft.Extensions.Logging;
using Tickets.Business.Models;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Business.Services;

public sealed class TicketEditService
{
    private const int ClosedStatusId = 4;

    private readonly ITicketEditRepository _tickets;
    private readonly ILogger<TicketEditService> _logger;

    public TicketEditService(ITicketEditRepository tickets, ILogger<TicketEditService> logger)
    {
        _tickets = tickets;
        _logger = logger;
    }

    public async Task<GetTicketResult> GetAsync(
        long ticketId, int actorUserId, UserRole actorRole, CancellationToken cancellationToken)
    {
        if (actorRole != UserRole.Administrator)
        {
            _logger.LogWarning("Ticket detail denied for user {ActorUserId} with role {Role}", actorUserId, actorRole);
            return GetTicketResult.NotAllowed;
        }

        var ticket = await _tickets.FindAsync(ticketId, cancellationToken);

        return ticket is null ? GetTicketResult.UnknownTicket : GetTicketResult.Success(ticket);
    }

    public async Task<EditTicketResult> EditAsync(
        long ticketId,
        EditTicketCommand command,
        int actorUserId,
        UserRole actorRole,
        CancellationToken cancellationToken)
    {
        if (actorRole != UserRole.Administrator)
        {
            _logger.LogWarning("Ticket edit denied for user {ActorUserId} with role {Role}", actorUserId, actorRole);
            return EditTicketResult.NotAllowed;
        }

        var errors = new List<string>();

        var title = (command.Title ?? string.Empty).Trim();
        if (title.Length is < 5 or > 150)
        {
            errors.Add("El título debe tener entre 5 y 150 caracteres.");
        }

        var description = (command.Description ?? string.Empty).Trim();
        if (description.Length is < 10 or > 4000)
        {
            errors.Add("La descripción debe tener entre 10 y 4000 caracteres.");
        }

        if (errors.Count > 0)
        {
            _logger.LogWarning("Ticket edit rejected for user {ActorUserId}: {ErrorCount} validation errors", actorUserId, errors.Count);
            return EditTicketResult.Invalid(errors);
        }

        var ticket = await _tickets.FindAsync(ticketId, cancellationToken);
        if (ticket is null)
        {
            _logger.LogWarning("Ticket edit rejected for user {ActorUserId}: ticket {TicketId} not found", actorUserId, ticketId);
            return EditTicketResult.UnknownTicket;
        }

        if (ticket.StatusId == ClosedStatusId)
        {
            _logger.LogWarning("Ticket edit rejected for user {ActorUserId}: ticket {TicketNumber} is closed", actorUserId, ticket.Number);
            return EditTicketResult.Closed;
        }

        try
        {
            await _tickets.UpdateAsync(ticketId, title, description, actorUserId, cancellationToken);
        }
        catch (TicketEditForbiddenException)
        {
            _logger.LogWarning("Database denied ticket edit for user {ActorUserId}", actorUserId);
            return EditTicketResult.NotAllowed;
        }
        catch (TicketNotFoundException)
        {
            return EditTicketResult.UnknownTicket;
        }
        catch (TicketClosedException)
        {
            return EditTicketResult.Closed;
        }

        _logger.LogInformation("Ticket {TicketNumber} edited by user {ActorUserId}", ticket.Number, actorUserId);

        var updated = await _tickets.FindAsync(ticketId, cancellationToken);

        return updated is null ? EditTicketResult.UnknownTicket : EditTicketResult.Success(updated);
    }
}
