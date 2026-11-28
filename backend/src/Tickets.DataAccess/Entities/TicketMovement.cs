namespace Tickets.DataAccess.Entities;

public sealed record TicketMovement(
    long Id,
    string Action,
    string? PreviousStatus,
    string? NewStatus,
    string? PreviousTechnician,
    string? NewTechnician,
    string? ChangedBy,
    DateTime ChangedAt);