namespace Tickets.Api.Contracts;

public sealed record UserResponse(
    int Id,
    string Code,
    string FullName,
    string Email,
    string Area,
    string Role,
    string? Specialty);