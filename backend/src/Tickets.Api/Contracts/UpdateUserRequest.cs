namespace Tickets.Api.Contracts;

public sealed record UpdateUserRequest(
    string? FullName,
    string? Email,
    string? Area,
    string? Specialty,
    bool? IsActive,
    string? Password);