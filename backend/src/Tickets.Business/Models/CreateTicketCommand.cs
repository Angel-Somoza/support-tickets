namespace Tickets.Business.Models;

public sealed record CreateTicketCommand(string? Title, string? Description, int? RequesterUserId);