namespace Tickets.Api.Contracts;

public sealed record TicketHistoryEntryResponse(
    long Id,
    string Action,
    string Description,
    string? PreviousStatus,
    string? NewStatus,
    string? PreviousTechnician,
    string? NewTechnician,
    string? ChangedBy,
    DateTime ChangedAt);

public sealed record TicketHistoryResponse(
    long TicketId,
    string TicketNumber,
    string Title,
    string Status,
    string? TechnicianName,
    IReadOnlyList<TicketHistoryEntryResponse> Entries);