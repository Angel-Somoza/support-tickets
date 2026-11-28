namespace Tickets.Api.Contracts;

public sealed record StatusResponse(int Id, string Name, IReadOnlyList<int> NextStatusIds);