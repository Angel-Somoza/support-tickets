namespace Tickets.DataAccess.Entities;

public sealed record AuthUser(
    int Id,
    string Code,
    string FullName,
    UserRole Role,
    string? PasswordHash,
    bool IsActive,
    bool IsLocked,
    DateTime? LockedUntil);