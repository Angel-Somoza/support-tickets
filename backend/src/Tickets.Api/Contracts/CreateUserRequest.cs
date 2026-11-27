namespace Tickets.Api.Contracts;

public sealed record CreateUserRequest(
    string? FullName,
    string? Email,
    string? Area,
    string? Role,
    string? Password,
    string? Specialty);