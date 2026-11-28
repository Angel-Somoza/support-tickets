using Tickets.DataAccess.Entities;

namespace Tickets.Business.Models;

public sealed record ChangeStatusCommand(int? StatusId);

public enum ChangeStatusOutcome
{
    Changed,
    InvalidInput,
    Forbidden,
    TicketNotFound,
    TicketClosed,
    TicketWithoutTechnician,
    TransitionNotAllowed
}

public sealed record ChangeStatusResult(
    ChangeStatusOutcome Outcome,
    TicketListItem? Ticket = null,
    IReadOnlyList<string>? Errors = null,
    string? Detail = null)
{
    public static ChangeStatusResult Success(TicketListItem ticket) => new(ChangeStatusOutcome.Changed, ticket);

    public static ChangeStatusResult Invalid(IReadOnlyList<string> errors) => new(ChangeStatusOutcome.InvalidInput, null, errors);

    public static ChangeStatusResult NotAllowed { get; } = new(ChangeStatusOutcome.Forbidden);

    public static ChangeStatusResult UnknownTicket { get; } = new(ChangeStatusOutcome.TicketNotFound);

    public static ChangeStatusResult Closed { get; } = new(ChangeStatusOutcome.TicketClosed);

    public static ChangeStatusResult NoTechnician { get; } = new(ChangeStatusOutcome.TicketWithoutTechnician);

    public static ChangeStatusResult BadTransition(string? detail = null) =>
        new(ChangeStatusOutcome.TransitionNotAllowed, null, null, detail);
}