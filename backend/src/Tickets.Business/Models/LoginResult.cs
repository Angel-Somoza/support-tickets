using Tickets.DataAccess.Entities;

namespace Tickets.Business.Models;

public enum LoginOutcome
{
    Success,
    InvalidInput,
    InvalidCredentials,
    Locked
}

public sealed record LoginSuccess(string Token, DateTime ExpiresAtUtc, int UserId, string FullName, UserRole Role);

public sealed record LoginResult(LoginOutcome Outcome, LoginSuccess? Success = null)
{
    public static LoginResult Succeeded(LoginSuccess success) => new(LoginOutcome.Success, success);

    public static LoginResult Invalid { get; } = new(LoginOutcome.InvalidInput);

    public static LoginResult BadCredentials { get; } = new(LoginOutcome.InvalidCredentials);

    public static LoginResult AccountLocked { get; } = new(LoginOutcome.Locked);
}