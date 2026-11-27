namespace Tickets.Api.Contracts;

public sealed record CreateTicketRequest(string? Title, string? Description, int? RequesterUserId);