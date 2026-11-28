namespace Tickets.DataAccess.Entities;

public sealed record UserDetail(
    int Id,
    string Code,
    string FullName,
    string Email,
    string Area,
    UserRole Role,
    string? Specialty,
    bool IsActive);

public sealed record UserChanges(
    string FullName,
    string Email,
    string Area,
    string? Specialty,
    bool IsActive,
    string? PasswordHash);

public sealed record UserFilter(string? Search, UserRole? Role, bool? IsActive);