using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Tickets.Business.Models;
using Tickets.Business.Security;
using Tickets.DataAccess.Repositories;

namespace Tickets.Business.Services;

public sealed class AuthService
{
    private const int MaxCodeLength = 20;
    private const int MaxPasswordLength = 128;

    private static readonly Regex CodePattern = new(
        "^[ATU][1-9][0-9]*$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    private readonly IUserAuthRepository _users;
    private readonly IPasswordVerifier _passwordVerifier;
    private readonly ITokenService _tokenService;
    private readonly AuthOptions _options;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserAuthRepository users,
        IPasswordVerifier passwordVerifier,
        ITokenService tokenService,
        AuthOptions options,
        ILogger<AuthService> logger)
    {
        _users = users;
        _passwordVerifier = passwordVerifier;
        _tokenService = tokenService;
        _options = options;
        _logger = logger;
    }

    public async Task<LoginResult> LoginAsync(string? code, string? password, CancellationToken cancellationToken)
    {
        var normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();

        if (!IsValidInput(normalizedCode, password))
        {
            _logger.LogWarning("Login rejected: invalid input format");
            return LoginResult.Invalid;
        }

        var user = await _users.FindByCodeAsync(normalizedCode, cancellationToken);

        if (user is null)
        {
            _passwordVerifier.Verify(password!, null);
            _logger.LogWarning("Login failed: unknown user code {UserCode}", normalizedCode);
            return LoginResult.BadCredentials;
        }

        if (user.IsLocked)
        {
            _logger.LogWarning("Login blocked: account {UserCode} is locked until {LockedUntil}", user.Code, user.LockedUntil);
            return LoginResult.AccountLocked;
        }

        var passwordMatches = _passwordVerifier.Verify(password!, user.PasswordHash);

        if (!user.IsActive || user.PasswordHash is null)
        {
            _logger.LogWarning("Login failed: account {UserCode} is inactive or has no password", user.Code);
            return LoginResult.BadCredentials;
        }

        if (!passwordMatches)
        {
            var failure = await _users.RegisterFailedAttemptAsync(
                user.Id, _options.MaxFailedAttempts, _options.LockoutMinutes, cancellationToken);

            if (failure.IsLocked)
            {
                _logger.LogWarning(
                    "Account {UserCode} locked until {LockedUntil} after too many failed attempts",
                    user.Code, failure.LockedUntil);
                return LoginResult.AccountLocked;
            }

            _logger.LogWarning("Login failed: wrong password for {UserCode}", user.Code);
            return LoginResult.BadCredentials;
        }

        await _users.ResetFailedAttemptsAsync(user.Id, cancellationToken);

        var token = _tokenService.Create(user);
        _logger.LogInformation("Login succeeded for {UserCode} with role {Role}", user.Code, user.Role);

        return LoginResult.Succeeded(new LoginSuccess(token.Value, token.ExpiresAtUtc, user.Id, user.FullName, user.Role));
    }

    private static bool IsValidInput(string normalizedCode, string? password)
    {
        if (normalizedCode.Length is 0 or > MaxCodeLength || !CodePattern.IsMatch(normalizedCode))
        {
            return false;
        }

        return !string.IsNullOrEmpty(password) && password.Length <= MaxPasswordLength;
    }
}