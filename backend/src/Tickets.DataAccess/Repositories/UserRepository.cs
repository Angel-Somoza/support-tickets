using System.Globalization;
using Dapper;
using Npgsql;
using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

/// <summary>Creates users in BD_CORE_TICKETS. Audit and updated_at are filled by database triggers.</summary>
public sealed class UserRepository : IUserRepository
{
    // Serializes code generation per role so two administrators cannot get the same code
    private const long CodeLockKeyBase = 7_100_000;

    private const string AdvisoryLockSql = "SELECT pg_advisory_xact_lock(@lockKey)";

    private const string NextNumberSql = """
        SELECT COALESCE(MAX(substring(code FROM 2)::bigint), 0) + 1
        FROM users
        WHERE role_id = @roleId
        """;

    private const string InsertUserSql = """
        INSERT INTO users (code, full_name, email, area, role_id, password_hash, modified_by)
        VALUES (@code, @fullName, @email, @area, @roleId, @passwordHash, @actorUserId)
        RETURNING user_id
        """;

    private const string InsertTechnicianSql = """
        INSERT INTO repairman (code, full_name, specialty, email, user_id, modified_by)
        VALUES (@code, @fullName, @specialty, @email, @userId, @actorUserId)
        """;

    private readonly NpgsqlDataSource _dataSource;

    public UserRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<CreatedUser> CreateAsync(NewUser user, int actorUserId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var roleId = (short)user.Role;

            await connection.ExecuteAsync(new CommandDefinition(
                AdvisoryLockSql,
                new { lockKey = CodeLockKeyBase + roleId },
                transaction,
                cancellationToken: cancellationToken));

            var nextNumber = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
                NextNumberSql, new { roleId }, transaction, cancellationToken: cancellationToken));

            var code = CodePrefix(user.Role) + nextNumber.ToString(CultureInfo.InvariantCulture);

            var userId = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
                InsertUserSql,
                new
                {
                    code,
                    fullName = user.FullName,
                    email = user.Email,
                    area = user.Area,
                    roleId,
                    passwordHash = user.PasswordHash,
                    actorUserId
                },
                transaction,
                cancellationToken: cancellationToken));

            if (user.Role == UserRole.Technician)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    InsertTechnicianSql,
                    new
                    {
                        code,
                        fullName = user.FullName,
                        specialty = user.Specialty,
                        email = user.Email,
                        userId,
                        actorUserId
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            await transaction.CommitAsync(cancellationToken);

            return new CreatedUser(userId, code, user.FullName, user.Email, user.Area, user.Role, user.Specialty);
        }
        catch (PostgresException ex) when (
            ex.SqlState == PostgresErrorCodes.UniqueViolation
            && ex.ConstraintName is "ux_users_email" or "ux_repairman_email")
        {
            throw new EmailAlreadyExistsException();
        }
    }

    private static string CodePrefix(UserRole role) => role switch
    {
        UserRole.Administrator => "A",
        UserRole.Technician => "T",
        UserRole.Requester => "U",
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown role")
    };
}