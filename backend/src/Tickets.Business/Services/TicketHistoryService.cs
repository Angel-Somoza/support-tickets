using Microsoft.Extensions.Logging;
using Tickets.Business.Models;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Business.Services;

public sealed class TicketHistoryService
{
    private const string CreatedAction = "CREATED";
    private const string StatusChangedAction = "STATUS_CHANGED";
    private const string AssignedAction = "ASSIGNED";
    private const string EditedAction = "EDITED";

    private readonly ITicketQueryRepository _tickets;
    private readonly ITicketHistoryRepository _history;
    private readonly ILogger<TicketHistoryService> _logger;

    public TicketHistoryService(
        ITicketQueryRepository tickets,
        ITicketHistoryRepository history,
        ILogger<TicketHistoryService> logger)
    {
        _tickets = tickets;
        _history = history;
        _logger = logger;
    }

    public async Task<TicketHistoryResult> GetAsync(
        long ticketId, int actorUserId, UserRole actorRole, CancellationToken cancellationToken)
    {
        if (actorRole is not (UserRole.Administrator or UserRole.Technician or UserRole.Requester))
        {
            _logger.LogWarning("History query denied for user {ActorUserId} with role {Role}", actorUserId, actorRole);
            return TicketHistoryResult.NotAllowed;
        }

        var ticket = await _tickets.FindByIdAsync(ticketId, cancellationToken);
        if (ticket is null)
        {
            return TicketHistoryResult.UnknownTicket;
        }

        if (actorRole == UserRole.Technician && ticket.TechnicianUserId != actorUserId)
        {
            _logger.LogWarning(
                "Technician {ActorUserId} tried to read the history of ticket {TicketNumber} that is not assigned to them",
                actorUserId, ticket.Number);
            return TicketHistoryResult.NotAllowed;
        }

        if (actorRole == UserRole.Requester && ticket.RequesterUserId != actorUserId)
        {
            _logger.LogWarning(
                "Requester {ActorUserId} tried to read the history of ticket {TicketNumber} that belongs to another user",
                actorUserId, ticket.Number);
            return TicketHistoryResult.NotAllowed;
        }

        var movements = await _history.ListByTicketAsync(ticketId, cancellationToken);

        return TicketHistoryResult.Success(ticket, movements.Select(ToEntry).ToList());
    }

    private static TicketHistoryEntry ToEntry(TicketMovement movement) =>
        new(
            movement.Id,
            movement.Action,
            Describe(movement),
            movement.PreviousStatus,
            movement.NewStatus,
            movement.PreviousTechnician,
            movement.NewTechnician,
            movement.ChangedBy,
            movement.ChangedAt);

    private static string Describe(TicketMovement movement) =>
        movement.Action switch
        {
            CreatedAction => $"Ticket creado en estado {movement.NewStatus}.",
            StatusChangedAction => $"Estado cambiado de {movement.PreviousStatus} a {movement.NewStatus}.",
            AssignedAction when movement.PreviousTechnician is null => $"Técnico asignado: {movement.NewTechnician}.",
            AssignedAction => $"Técnico reasignado de {movement.PreviousTechnician} a {movement.NewTechnician}.",
            EditedAction => "Se editó el título o la descripción.",
            _ => "Movimiento registrado."
        };
}