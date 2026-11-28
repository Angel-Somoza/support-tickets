using Tickets.DataAccess.Entities;

namespace Tickets.Business.Models;

public sealed record AssignTechnicianCommand(int? TechnicianId);

public enum AssignTechnicianOutcome
{
    Assigned,
    InvalidInput,
    Forbidden,
    TicketNotFound,
    TechnicianNotFound,
    TicketClosed
}

public sealed record AssignTechnicianResult(
    AssignTechnicianOutcome Outcome,
    TicketListItem? Ticket = null,
    IReadOnlyList<string>? Errors = null)
{
    public static AssignTechnicianResult Success(TicketListItem ticket) => new(AssignTechnicianOutcome.Assigned, ticket);

    public static AssignTechnicianResult Invalid(IReadOnlyList<string> errors) => new(AssignTechnicianOutcome.InvalidInput, null, errors);

    public static AssignTechnicianResult NotAllowed { get; } = new(AssignTechnicianOutcome.Forbidden);

    public static AssignTechnicianResult UnknownTicket { get; } = new(AssignTechnicianOutcome.TicketNotFound);

    public static AssignTechnicianResult UnknownTechnician { get; } = new(AssignTechnicianOutcome.TechnicianNotFound);

    public static AssignTechnicianResult Closed { get; } = new(AssignTechnicianOutcome.TicketClosed);
}