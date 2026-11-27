using Dapper;
using Npgsql;
using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public sealed class UserAuthRepository : IUserAuthRepository
{
    private const string FindByCodeSql = """
        SELECT user_id       AS Id,
               code          AS Code,
               full_name     AS FullName,
               role_id       AS RoleId,
               password_hash AS PasswordHash,
               is_active     AS IsActive,
               (locked_until IS NOT NULL AND locked_until > now()) AS IsLocked,
               locked_until  AS LockedUntil
        FROM users
        WHERE code = @code
        """;


    private const string RegisterFailedAttemptSql = """
        WITH target AS (
            SELECT user_id,
                   CASE WHEN locked_until IS NOT NULL AND locked_until <= now()
                        THEN 1
                        ELSE failed_login_attempts + 1
                   END AS attempts
            FROM users
            WHERE user_id = @userId
            FOR UPDATE
        )
        UPDATE users u
        SET failed_login_attempts = t.attempts,
            locked_until = CASE WHEN t.attempts >= @maxAttempts
                                THEN now() + make_interval(mins => @lockoutMinutes)
                                ELSE NULL
                           END
        FROM target t
        WHERE u.user_id = t.user_id
        RETURNING u.locked_until
        """;

    private const string ResetFailedAttemptsSql = """
        UPDATE users
        SET failed_login_attempts = 0,
            locked_until = NULL
        WHERE user_id = @userId
          AND (failed_login_attempts <> 0 OR locked_until IS NOT NULL)
        """;

    private readonly NpgsqlDataSource _dataSource;

    public UserAuthRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<AuthUser?> FindByCodeAsync(string code, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        var row = await connection.QuerySingleOrDefaultAsync<AuthUserRow>(
            new CommandDefinition(FindByCodeSql, new { code }, cancellationToken: cancellationToken));

        return row is null
            ? null
            : new AuthUser(
                row.Id,
                row.Code,
                row.FullName,
                (UserRole)row.RoleId,
                row.PasswordHash,
                row.IsActive,
                row.IsLocked,
                row.LockedUntil);
    }

    public async Task<FailedAttemptResult> RegisterFailedAttemptAsync(
        int userId, int maxAttempts, int lockoutMinutes, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        var lockedUntil = await connection.ExecuteScalarAsync<DateTime?>(
            new CommandDefinition(
                RegisterFailedAttemptSql,
                new { userId, maxAttempts, lockoutMinutes },
                cancellationToken: cancellationToken));

        return new FailedAttemptResult(lockedUntil.HasValue, lockedUntil);
    }

    public async Task ResetFailedAttemptsAsync(int userId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(
            new CommandDefinition(ResetFailedAttemptsSql, new { userId }, cancellationToken: cancellationToken));
    }

    private sealed class AuthUserRow
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public short RoleId { get; set; }

        public string? PasswordHash { get; set; }

        public bool IsActive { get; set; }

        public bool IsLocked { get; set; }

        public DateTime? LockedUntil { get; set; }
    }
}