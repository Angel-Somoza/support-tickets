namespace Tickets.Api.Contracts;

public sealed record LoginRequest(string? Code, string? Password);