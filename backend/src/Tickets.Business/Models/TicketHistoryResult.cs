using Tickets.DataAccess.Entities;

namespace Tickets.Business.Models;

public sealed record TicketHistoryEntry(
    long Id,
    string Action,
    string Description,
    string? PreviousStatus,
    string? NewStatus,
    string? PreviousTechnician,
    string? NewTechnician,
    string? ChangedBy,
    DateTime ChangedAt);

public enum TicketHistoryOutcome
{
    Found,
    Forbidden,
    TicketNotFound
}

public sealed record TicketHistoryResult(
    TicketHistoryOutcome Outcome,
    TicketListItem? Ticket = null,
    IReadOnlyList<TicketHistoryEntry>? Entries = null)
{
    public static TicketHistoryResult Success(TicketListItem ticket, IReadOnlyList<TicketHistoryEntry> entries) =>
        new(TicketHistoryOutcome.Found, ticket, entries);

    public static TicketHistoryResult NotAllowed { get; } = new(TicketHistoryOutcome.Forbidden);

    public static TicketHistoryResult UnknownTicket { get; } = new(TicketHistoryOutcome.TicketNotFound);
}