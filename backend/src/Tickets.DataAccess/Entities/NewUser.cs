namespace Tickets.DataAccess.Entities;

public sealed record NewUser(
    string FullName,
    string Email,
    string Area,
    UserRole Role,
    string PasswordHash,
    string? Specialty);

public sealed record CreatedUser(
    int Id,
    string Code,
    string FullName,
    string Email,
    string Area,
    UserRole Role,
    string? Specialty);