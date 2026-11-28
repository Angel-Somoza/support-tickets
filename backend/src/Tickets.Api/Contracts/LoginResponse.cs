namespace Tickets.Api.Contracts;

public sealed record LoginResponse(UserSummary User);

public sealed record UserSummary(int Id, string Name, string Role);