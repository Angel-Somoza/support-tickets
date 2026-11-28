using Tickets.DataAccess.Entities;

namespace Tickets.Business.Models;

public enum EditTicketOutcome
{
    Updated,
    InvalidInput,
    Forbidden,
    TicketNotFound,
    TicketClosed
}

public sealed record EditTicketResult(
    EditTicketOutcome Outcome,
    TicketDetail? Ticket = null,
    IReadOnlyList<string>? Errors = null)
{
    public static EditTicketResult Success(TicketDetail ticket) => new(EditTicketOutcome.Updated, ticket);

    public static EditTicketResult Invalid(IReadOnlyList<string> errors) => new(EditTicketOutcome.InvalidInput, null, errors);

    public static EditTicketResult NotAllowed { get; } = new(EditTicketOutcome.Forbidden);

    public static EditTicketResult UnknownTicket { get; } = new(EditTicketOutcome.TicketNotFound);

    public static EditTicketResult Closed { get; } = new(EditTicketOutcome.TicketClosed);
}

public enum GetTicketOutcome
{
    Found,
    Forbidden,
    TicketNotFound
}

public sealed record GetTicketResult(GetTicketOutcome Outcome, TicketDetail? Ticket = null)
{
    public static GetTicketResult Success(TicketDetail ticket) => new(GetTicketOutcome.Found, ticket);

    public static GetTicketResult NotAllowed { get; } = new(GetTicketOutcome.Forbidden);

    public static GetTicketResult UnknownTicket { get; } = new(GetTicketOutcome.TicketNotFound);
}
