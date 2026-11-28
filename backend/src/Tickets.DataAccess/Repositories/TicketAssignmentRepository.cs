using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Tickets.DataAccess.Repositories;

public sealed class TicketAssignmentRepository : ITicketAssignmentRepository
{
    private const string ForbiddenSqlState = "TK403";
    private const string NotFoundSqlState = "TK404";
    private const string BusinessRuleSqlState = "TK422";

    private const string AssignSql = "CALL SP_ASSIGN_TECHNICIAN(@ticketId, @technicianId, @actorUserId)";

    private readonly NpgsqlDataSource _dataSource;

    public TicketAssignmentRepository([FromKeyedServices(DataSourceKeys.Reports)] NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task AssignAsync(long ticketId, int technicianId, int actorUserId, CancellationToken cancellationToken)
    {
        await using var command = _dataSource.CreateCommand(AssignSql);
        command.Parameters.AddWithValue("ticketId", ticketId);
        command.Parameters.AddWithValue("technicianId", technicianId);
        command.Parameters.AddWithValue("actorUserId", actorUserId);

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState == ForbiddenSqlState)
        {
            throw new AssignmentForbiddenException();
        }
        catch (PostgresException ex) when (ex.SqlState == NotFoundSqlState)
        {
            throw new TechnicianNotFoundException();
        }
        catch (PostgresException ex) when (ex.SqlState == BusinessRuleSqlState)
        {
            throw new TicketClosedException();
        }
    }
}