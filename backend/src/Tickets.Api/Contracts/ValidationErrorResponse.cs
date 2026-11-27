namespace Tickets.Api.Contracts;

public sealed record ValidationErrorResponse(string Message, IReadOnlyList<string> Errors);