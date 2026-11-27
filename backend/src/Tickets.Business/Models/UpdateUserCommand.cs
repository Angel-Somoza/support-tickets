namespace Tickets.Business.Models;

public sealed record UpdateUserCommand(
    string? FullName,
    string? Email,
    string? Area,
    string? Specialty,
    bool? IsActive,
    string? Password);