using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public interface IUserAuthRepository
{
    Task<AuthUser?> FindByCodeAsync(string code, CancellationToken cancellationToken);

   
    Task<FailedAttemptResult> RegisterFailedAttemptAsync(
        int userId, int maxAttempts, int lockoutMinutes, CancellationToken cancellationToken);

    Task ResetFailedAttemptsAsync(int userId, CancellationToken cancellationToken);
}

public sealed record FailedAttemptResult(bool IsLocked, DateTime? LockedUntil);