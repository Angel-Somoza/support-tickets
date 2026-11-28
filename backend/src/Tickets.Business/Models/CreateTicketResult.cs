namespace Tickets.Business.Models;

public enum CreateTicketOutcome
{
    Created,
    InvalidInput,
    Forbidden,
    RequesterNotFound
}

public sealed record TicketSummary(
    long Id,
    string Number,
    string Title,
    string Description,
    string Status,
    int RequesterUserId);

public sealed record CreateTicketResult(
    CreateTicketOutcome Outcome,
    TicketSummary? Ticket = null,
    IReadOnlyList<string>? Errors = null)
{
    public static CreateTicketResult Success(TicketSummary ticket) => new(CreateTicketOutcome.Created, ticket);

    public static CreateTicketResult Invalid(IReadOnlyList<string> errors) => new(CreateTicketOutcome.InvalidInput, null, errors);

    public static CreateTicketResult NotAllowed { get; } = new(CreateTicketOutcome.Forbidden);

    public static CreateTicketResult UnknownRequester { get; } = new(CreateTicketOutcome.RequesterNotFound);
}