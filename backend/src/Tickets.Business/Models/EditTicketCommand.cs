namespace Tickets.Business.Models;

public sealed record EditTicketCommand(string? Title, string? Description);
