using Dapper;
using Npgsql;
using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public sealed class UserManagementRepository : IUserManagementRepository
{
    private const int MaxResults = 200;

    private const string SelectSql = """
        SELECT u.user_id   AS Id,
               u.code      AS Code,
               u.full_name AS FullName,
               u.email     AS Email,
               u.area      AS Area,
               u.role_id   AS RoleId,
               r.specialty AS Specialty,
               u.is_active AS IsActive
        FROM users u
        LEFT JOIN repairman r ON r.user_id = u.user_id
        """;

    private const string SearchSql = SelectSql + """

        WHERE (@roleId::smallint IS NULL OR u.role_id = @roleId::smallint)
          AND (@isActive::boolean IS NULL OR u.is_active = @isActive::boolean)
          AND (@pattern::text IS NULL
               OR u.full_name ILIKE @pattern::text ESCAPE '\'
               OR u.code ILIKE @pattern::text ESCAPE '\'
               OR u.email ILIKE @pattern::text ESCAPE '\')
        ORDER BY u.role_id, substring(u.code FROM 2)::bigint
        LIMIT @maxResults
        """;

    private const string FindByIdSql = SelectSql + """

        WHERE u.user_id = @userId
        """;

    private const string LockUserSql = """
        SELECT role_id FROM users WHERE user_id = @userId FOR UPDATE
        """;

    private const string UpdateUserSql = """
        UPDATE users
        SET full_name = @fullName,
            email = @email,
            area = @area,
            is_active = @isActive,
            password_hash = COALESCE(@passwordHash::varchar, password_hash),
            failed_login_attempts = CASE WHEN @passwordHash::varchar IS NULL THEN failed_login_attempts ELSE 0 END,
            locked_until = CASE WHEN @passwordHash::varchar IS NULL THEN locked_until ELSE NULL END,
            modified_by = @actorUserId
        WHERE user_id = @userId
        """;

    private const string UpdateTechnicianSql = """
        UPDATE repairman
        SET full_name = @fullName,
            email = @email,
            specialty = @specialty,
            is_active = @isActive,
            modified_by = @actorUserId
        WHERE user_id = @userId
        """;

    private readonly NpgsqlDataSource _dataSource;

    public UserManagementRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<IReadOnlyList<UserDetail>> SearchAsync(UserFilter filter, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<UserRow>(new CommandDefinition(
            SearchSql,
            new
            {
                roleId = filter.Role is null ? (short?)null : (short)filter.Role.Value,
                isActive = filter.IsActive,
                pattern = BuildPattern(filter.Search),
                maxResults = MaxResults
            },
            cancellationToken: cancellationToken));

        return rows.Select(Map).ToList();
    }

    public async Task<UserDetail?> FindByIdAsync(int userId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        var row = await connection.QuerySingleOrDefaultAsync<UserRow>(
            new CommandDefinition(FindByIdSql, new { userId }, cancellationToken: cancellationToken));

        return row is null ? null : Map(row);
    }

    public async Task<UserDetail?> UpdateAsync(
        int userId, UserChanges changes, int actorUserId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var roleId = await connection.ExecuteScalarAsync<short?>(new CommandDefinition(
                LockUserSql, new { userId }, transaction, cancellationToken: cancellationToken));

            if (roleId is null)
            {
                return null;
            }

            await connection.ExecuteAsync(new CommandDefinition(
                UpdateUserSql,
                new
                {
                    userId,
                    fullName = changes.FullName,
                    email = changes.Email,
                    area = changes.Area,
                    isActive = changes.IsActive,
                    passwordHash = changes.PasswordHash,
                    actorUserId
                },
                transaction,
                cancellationToken: cancellationToken));

            if (roleId == (short)UserRole.Technician)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    UpdateTechnicianSql,
                    new
                    {
                        userId,
                        fullName = changes.FullName,
                        email = changes.Email,
                        specialty = changes.Specialty,
                        isActive = changes.IsActive,
                        actorUserId
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            var row = await connection.QuerySingleAsync<UserRow>(new CommandDefinition(
                FindByIdSql, new { userId }, transaction, cancellationToken: cancellationToken));

            await transaction.CommitAsync(cancellationToken);

            return Map(row);
        }
        catch (PostgresException ex) when (
            ex.SqlState == PostgresErrorCodes.UniqueViolation
            && ex.ConstraintName is "ux_users_email" or "ux_repairman_email")
        {
            throw new EmailAlreadyExistsException();
        }
    }

    private static string? BuildPattern(string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return null;
        }

        var escaped = search.Trim()
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

        return "%" + escaped + "%";
    }

    private static UserDetail Map(UserRow row) =>
        new(row.Id, row.Code, row.FullName, row.Email, row.Area, (UserRole)row.RoleId, row.Specialty, row.IsActive);

    private sealed class UserRow
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Area { get; set; } = string.Empty;

        public short RoleId { get; set; }

        public string? Specialty { get; set; }

        public bool IsActive { get; set; }
    }
}