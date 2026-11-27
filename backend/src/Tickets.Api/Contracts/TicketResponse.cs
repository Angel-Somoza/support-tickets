namespace Tickets.Api.Contracts;

public sealed record TicketResponse(
    long Id,
    string TicketNumber,
    string Title,
    string Description,
    string Status,
    int RequesterUserId);