using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Tickets.DataAccess.Repositories;

public sealed class TicketStatusChangeRepository : ITicketStatusChangeRepository
{
    private const int ClosedStatusId = 4;
    private const string ForbiddenSqlState = "TK403";
    private const string NotFoundSqlState = "TK404";
    private const string BusinessRuleSqlState = "TK422";
    private const string TechnicianConstraintName = "ck_tickets_technician";

    private const string ChangeStatusSql = "CALL SP_CHANGE_STATUS(@ticketId, @newStatusId::smallint, @actorUserId)";
    private const string CloseTicketSql = "CALL SP_CLOSE_TICKET(@ticketId, @actorUserId)";

    private readonly NpgsqlDataSource _dataSource;

    public TicketStatusChangeRepository([FromKeyedServices(DataSourceKeys.Reports)] NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task ChangeAsync(long ticketId, int newStatusId, int actorUserId, CancellationToken cancellationToken)
    {
        var closing = newStatusId == ClosedStatusId;

        await using var command = _dataSource.CreateCommand(closing ? CloseTicketSql : ChangeStatusSql);
        command.Parameters.AddWithValue("ticketId", ticketId);
        command.Parameters.AddWithValue("actorUserId", actorUserId);
        if (!closing)
        {
            command.Parameters.AddWithValue("newStatusId", newStatusId);
        }

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState == ForbiddenSqlState)
        {
            throw new StatusChangeForbiddenException();
        }
        catch (PostgresException ex) when (ex.SqlState == NotFoundSqlState)
        {
            throw new TicketNotFoundException();
        }
        catch (PostgresException ex) when (ex.SqlState == BusinessRuleSqlState)
        {
            throw new StatusTransitionException();
        }
        catch (PostgresException ex) when (
            ex.SqlState == PostgresErrorCodes.CheckViolation
            && ex.MessageText.Contains(TechnicianConstraintName, StringComparison.Ordinal))
        {
            throw new TicketWithoutTechnicianException();
        }
    }
}