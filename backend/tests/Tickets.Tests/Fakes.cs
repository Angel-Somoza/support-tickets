using Tickets.Business.Security;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Tests;

internal sealed class FakeUserAuthRepository : IUserAuthRepository
{
    private readonly Dictionary<string, AuthUser> _users = new();

    public int FailedAttempts { get; private set; }

    public int ResetCalls { get; private set; }

    public int RegisterFailedCalls { get; private set; }

    public void Add(AuthUser user) => _users[user.Code] = user;

    public Task<AuthUser?> FindByCodeAsync(string code, CancellationToken cancellationToken) =>
        Task.FromResult(_users.TryGetValue(code, out var user) ? user : null);

    public Task<FailedAttemptResult> RegisterFailedAttemptAsync(
        int userId, int maxAttempts, int lockoutMinutes, CancellationToken cancellationToken)
    {
        RegisterFailedCalls++;
        FailedAttempts++;
        var locked = FailedAttempts >= maxAttempts;
        return Task.FromResult(new FailedAttemptResult(locked, locked ? DateTime.UtcNow.AddMinutes(lockoutMinutes) : null));
    }

    public Task ResetFailedAttemptsAsync(int userId, CancellationToken cancellationToken)
    {
        ResetCalls++;
        FailedAttempts = 0;
        return Task.CompletedTask;
    }
}

internal sealed class FakePasswordVerifier : IPasswordVerifier
{
    public int VerifyCalls { get; private set; }

    public bool Verify(string password, string? hash)
    {
        VerifyCalls++;
        return hash is not null && hash == "hash:" + password;
    }
}

internal sealed class FakeTokenService : ITokenService
{
    public int CreateCalls { get; private set; }

    public AccessToken Create(AuthUser user)
    {
        CreateCalls++;
        return new AccessToken("fake-token-" + user.Code, DateTime.UtcNow.AddMinutes(30));
    }
}

internal static class TestUsers
{
    public const string Password = "Clave#Segura1";

    public static AuthUser Admin(bool isActive = true, bool isLocked = false) =>
        new(1, "A1", "Administrador Demo", UserRole.Administrator, "hash:" + Password, isActive, isLocked,
            isLocked ? DateTime.UtcNow.AddMinutes(10) : null);
}