using Microsoft.Extensions.Logging;
using Tickets.Business.Models;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Business.Services;

public sealed class TicketAssignmentService
{
    private const int ClosedStatusId = 4;

    private readonly ITicketAssignmentRepository _assignments;
    private readonly ITicketQueryRepository _tickets;
    private readonly ITechnicianRepository _technicians;
    private readonly ILogger<TicketAssignmentService> _logger;

    public TicketAssignmentService(
        ITicketAssignmentRepository assignments,
        ITicketQueryRepository tickets,
        ITechnicianRepository technicians,
        ILogger<TicketAssignmentService> logger)
    {
        _assignments = assignments;
        _tickets = tickets;
        _technicians = technicians;
        _logger = logger;
    }

    public Task<IReadOnlyList<TechnicianItem>> ListTechniciansAsync(CancellationToken cancellationToken) =>
        _technicians.ListActiveAsync(cancellationToken);

    public async Task<AssignTechnicianResult> AssignAsync(
        long ticketId,
        AssignTechnicianCommand command,
        int actorUserId,
        UserRole actorRole,
        CancellationToken cancellationToken)
    {
        if (actorRole != UserRole.Administrator)
        {
            _logger.LogWarning("Technician assignment denied for user {ActorUserId} with role {Role}", actorUserId, actorRole);
            return AssignTechnicianResult.NotAllowed;
        }

        if (command.TechnicianId is null or <= 0)
        {
            return AssignTechnicianResult.Invalid(new[] { "Indique el técnico." });
        }

        var technicianId = command.TechnicianId.Value;

        var ticket = await _tickets.FindByIdAsync(ticketId, cancellationToken);
        if (ticket is null)
        {
            _logger.LogWarning("Assignment rejected for user {ActorUserId}: ticket {TicketId} not found", actorUserId, ticketId);
            return AssignTechnicianResult.UnknownTicket;
        }

        if (ticket.StatusId == ClosedStatusId)
        {
            _logger.LogWarning("Assignment rejected for user {ActorUserId}: ticket {TicketNumber} is closed", actorUserId, ticket.Number);
            return AssignTechnicianResult.Closed;
        }

        try
        {
            await _assignments.AssignAsync(ticketId, technicianId, actorUserId, cancellationToken);
        }
        catch (AssignmentForbiddenException)
        {
            _logger.LogWarning("Database denied technician assignment for user {ActorUserId}", actorUserId);
            return AssignTechnicianResult.NotAllowed;
        }
        catch (TechnicianNotFoundException)
        {
            _logger.LogWarning("Assignment rejected for user {ActorUserId}: technician {TechnicianId} not found", actorUserId, technicianId);
            return AssignTechnicianResult.UnknownTechnician;
        }
        catch (TicketClosedException)
        {
            return AssignTechnicianResult.Closed;
        }

        _logger.LogInformation(
            "Ticket {TicketNumber} assigned to technician {TechnicianId} by user {ActorUserId}",
            ticket.Number, technicianId, actorUserId);

        var updated = await _tickets.FindByIdAsync(ticketId, cancellationToken);

        return updated is null ? AssignTechnicianResult.UnknownTicket : AssignTechnicianResult.Success(updated);
    }
}