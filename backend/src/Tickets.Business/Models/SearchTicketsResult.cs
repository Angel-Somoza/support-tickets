using Tickets.DataAccess.Entities;

namespace Tickets.Business.Models;

public sealed record TicketSearchQuery(string? Search, int? StatusId, bool? Unassigned);

public enum SearchTicketsOutcome
{
    Found,
    InvalidInput,
    Forbidden
}

public sealed record SearchTicketsResult(
    SearchTicketsOutcome Outcome,
    IReadOnlyList<TicketListItem>? Tickets = null,
    IReadOnlyList<string>? Errors = null)
{
    public static SearchTicketsResult Success(IReadOnlyList<TicketListItem> tickets) => new(SearchTicketsOutcome.Found, tickets);

    public static SearchTicketsResult Invalid(IReadOnlyList<string> errors) => new(SearchTicketsOutcome.InvalidInput, null, errors);

    public static SearchTicketsResult NotAllowed { get; } = new(SearchTicketsOutcome.Forbidden);
}