namespace Tickets.Api.Contracts;

public sealed record TicketListItemResponse(
    long Id,
    string TicketNumber,
    string Title,
    string RequesterName,
    string RequesterArea,
    int StatusId,
    string Status,
    int? TechnicianId,
    string? TechnicianName,
    int DaysOpen,
    DateTime CreatedAt);