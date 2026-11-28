namespace Tickets.Business.Models;

public sealed class AuthOptions
{
    public int MaxFailedAttempts { get; init; } = 5;

    public int LockoutMinutes { get; init; } = 15;
}