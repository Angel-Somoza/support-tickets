namespace Tickets.Api.Contracts;

public sealed record UserDetailResponse(
    int Id,
    string Code,
    string FullName,
    string Email,
    string Area,
    string Role,
    string? Specialty,
    bool IsActive);