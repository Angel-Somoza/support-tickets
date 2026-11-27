namespace Tickets.Business.Models;

/// <summary>Raw input to register a user. Role uses the names Administrator, Technician or Requester.</summary>
public sealed record CreateUserCommand(
    string? FullName,
    string? Email,
    string? Area,
    string? Role,
    string? Password,
    string? Specialty);