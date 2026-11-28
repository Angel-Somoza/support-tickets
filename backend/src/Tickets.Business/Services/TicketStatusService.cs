using Microsoft.Extensions.Logging;
using Tickets.Business.Models;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Business.Services;

public sealed class TicketStatusService
{
    private const int ClosedStatusId = 4;

    private readonly ITicketStatusChangeRepository _changes;
    private readonly ITicketQueryRepository _tickets;
    private readonly IStatusRepository _statuses;
    private readonly ILogger<TicketStatusService> _logger;

    public TicketStatusService(
        ITicketStatusChangeRepository changes,
        ITicketQueryRepository tickets,
        IStatusRepository statuses,
        ILogger<TicketStatusService> logger)
    {
        _changes = changes;
        _tickets = tickets;
        _statuses = statuses;
        _logger = logger;
    }

    public async Task<IReadOnlyList<StatusItem>> ListStatusesAsync(UserRole actorRole, CancellationToken cancellationToken)
    {
        var statuses = await _statuses.ListAsync(cancellationToken);

        if (actorRole != UserRole.Administrator)
        {
            return statuses;
        }

        return statuses
            .Select(s => s with { NextStatusIds = statuses.Where(o => o.Id != s.Id).Select(o => o.Id).ToList() })
            .ToList();
    }

    public async Task<ChangeStatusResult> ChangeAsync(
        long ticketId,
        ChangeStatusCommand command,
        int actorUserId,
        UserRole actorRole,
        CancellationToken cancellationToken)
    {
        if (actorRole is not (UserRole.Administrator or UserRole.Technician))
        {
            _logger.LogWarning("Status change denied for user {ActorUserId} with role {Role}", actorUserId, actorRole);
            return ChangeStatusResult.NotAllowed;
        }

        if (command.StatusId is null)
        {
            return ChangeStatusResult.Invalid(new[] { "Indique el nuevo estado." });
        }

        var statuses = await _statuses.ListAsync(cancellationToken);
        var target = statuses.FirstOrDefault(s => s.Id == command.StatusId.Value);
        if (target is null)
        {
            return ChangeStatusResult.Invalid(new[] { "El estado indicado no es válido." });
        }

        var ticket = await _tickets.FindByIdAsync(ticketId, cancellationToken);
        if (ticket is null)
        {
            _logger.LogWarning("Status change rejected for user {ActorUserId}: ticket {TicketId} not found", actorUserId, ticketId);
            return ChangeStatusResult.UnknownTicket;
        }

        if (actorRole == UserRole.Technician && ticket.TechnicianUserId != actorUserId)
        {
            _logger.LogWarning(
                "Technician {ActorUserId} tried to change the status of ticket {TicketNumber} that is not assigned to them",
                actorUserId, ticket.Number);
            return ChangeStatusResult.NotAllowed;
        }

        if (ticket.StatusId == ClosedStatusId && actorRole != UserRole.Administrator)
        {
            return ChangeStatusResult.Closed;
        }

        if (ticket.TechnicianId is null)
        {
            return ChangeStatusResult.NoTechnician;
        }

        if (ticket.StatusId == target.Id)
        {
            return ChangeStatusResult.BadTransition($"El ticket ya está en estado {target.Name}.");
        }

        var current = statuses.FirstOrDefault(s => s.Id == ticket.StatusId);
        if (actorRole == UserRole.Technician && (current is null || !current.NextStatusIds.Contains(target.Id)))
        {
            _logger.LogWarning(
                "Status change rejected for ticket {TicketNumber}: {From} to {To} is not allowed",
                ticket.Number, ticket.StatusName, target.Name);
            return ChangeStatusResult.BadTransition($"No se puede pasar de {ticket.StatusName} a {target.Name}.");
        }

        try
        {
            await _changes.ChangeAsync(ticketId, target.Id, actorUserId, cancellationToken);
        }
        catch (StatusChangeForbiddenException)
        {
            _logger.LogWarning("Database denied the status change for user {ActorUserId}", actorUserId);
            return ChangeStatusResult.NotAllowed;
        }
        catch (TicketNotFoundException)
        {
            return ChangeStatusResult.UnknownTicket;
        }
        catch (TicketWithoutTechnicianException)
        {
            return ChangeStatusResult.NoTechnician;
        }
        catch (StatusTransitionException)
        {
            return ChangeStatusResult.BadTransition();
        }

        _logger.LogInformation(
            "Ticket {TicketNumber} moved from {From} to {To} by user {ActorUserId}",
            ticket.Number, ticket.StatusName, target.Name, actorUserId);

        var updated = await _tickets.FindByIdAsync(ticketId, cancellationToken);

        return updated is null ? ChangeStatusResult.UnknownTicket : ChangeStatusResult.Success(updated);
    }
}