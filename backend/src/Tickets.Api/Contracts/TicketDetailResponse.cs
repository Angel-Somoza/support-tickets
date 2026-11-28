namespace Tickets.Api.Contracts;

public sealed record TicketDetailResponse(
    long Id,
    string TicketNumber,
    string Title,
    string Description,
    int StatusId,
    string Status);
