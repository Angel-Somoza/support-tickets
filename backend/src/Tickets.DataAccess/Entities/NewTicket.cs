namespace Tickets.DataAccess.Entities;

public sealed record NewTicket(string Title, string Description, int RequesterUserId);

public sealed record CreatedTicket(long Id, string Number);