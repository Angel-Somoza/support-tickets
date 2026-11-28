using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public sealed class TicketRepository : ITicketRepository
{
    private const string ForbiddenSqlState = "TK403";
    private const string NotFoundSqlState = "TK404";

    private const string CreateTicketSql = """
        CALL SP_CREATE_TICKET(@title, @description, @requesterUserId, @actorUserId, NULL::bigint, NULL::varchar)
        """;

    private readonly NpgsqlDataSource _dataSource;

    public TicketRepository([FromKeyedServices(DataSourceKeys.Reports)] NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<CreatedTicket> CreateAsync(NewTicket ticket, int actorUserId, CancellationToken cancellationToken)
    {
        await using var command = _dataSource.CreateCommand(CreateTicketSql);
        command.Parameters.AddWithValue("title", ticket.Title);
        command.Parameters.AddWithValue("description", ticket.Description);
        command.Parameters.AddWithValue("requesterUserId", ticket.RequesterUserId);
        command.Parameters.AddWithValue("actorUserId", actorUserId);

        try
        {
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new InvalidOperationException("SP_CREATE_TICKET did not return the ticket data.");
            }

            return new CreatedTicket(reader.GetInt64(0), reader.GetString(1));
        }
        catch (PostgresException ex) when (ex.SqlState == ForbiddenSqlState)
        {
            throw new TicketForbiddenException();
        }
        catch (PostgresException ex) when (ex.SqlState == NotFoundSqlState)
        {
            throw new RequesterNotFoundException();
        }
    }
}