namespace Tickets.DataAccess.Entities;

public sealed record TicketDetail(
    long Id,
    string Number,
    string Title,
    string Description,
    int StatusId,
    string StatusName);
