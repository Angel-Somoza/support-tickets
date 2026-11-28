using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public sealed class TicketEditRepository : ITicketEditRepository
{
    private const string ForbiddenSqlState = "TK403";
    private const string NotFoundSqlState = "TK404";
    private const string BusinessRuleSqlState = "TK422";

    private const string FindSql = """
        SELECT ticket_id     AS Id,
               ticket_number AS Number,
               title         AS Title,
               description   AS Description,
               status_id     AS StatusId,
               status_name   AS StatusName
        FROM VW_TICKET_DETAILS
        WHERE ticket_id = @ticketId
        """;

    private const string UpdateSql = "CALL SP_UPDATE_TICKET(@ticketId, @title, @description, @actorUserId)";

    private readonly NpgsqlDataSource _dataSource;

    public TicketEditRepository([FromKeyedServices(DataSourceKeys.Reports)] NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<TicketDetail?> FindAsync(long ticketId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        var row = await connection.QuerySingleOrDefaultAsync<TicketDetailRow>(
            new CommandDefinition(FindSql, new { ticketId }, cancellationToken: cancellationToken));

        return row is null
            ? null
            : new TicketDetail(row.Id, row.Number, row.Title, row.Description, row.StatusId, row.StatusName);
    }

    public async Task UpdateAsync(
        long ticketId, string title, string description, int actorUserId, CancellationToken cancellationToken)
    {
        await using var command = _dataSource.CreateCommand(UpdateSql);
        command.Parameters.AddWithValue("ticketId", ticketId);
        command.Parameters.AddWithValue("title", title);
        command.Parameters.AddWithValue("description", description);
        command.Parameters.AddWithValue("actorUserId", actorUserId);

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState == ForbiddenSqlState)
        {
            throw new TicketEditForbiddenException();
        }
        catch (PostgresException ex) when (ex.SqlState == NotFoundSqlState)
        {
            throw new TicketNotFoundException();
        }
        catch (PostgresException ex) when (ex.SqlState == BusinessRuleSqlState)
        {
            throw new TicketClosedException();
        }
    }

    private sealed class TicketDetailRow
    {
        public long Id { get; set; }

        public string Number { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public short StatusId { get; set; }

        public string StatusName { get; set; } = string.Empty;
    }
}
