using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public sealed class TicketHistoryRepository : ITicketHistoryRepository
{
    private const int MaxResults = 500;

    private const string HistorySql = """
        SELECT movement_id          AS Id,
               action               AS Action,
               previous_status      AS PreviousStatus,
               new_status           AS NewStatus,
               previous_technician  AS PreviousTechnician,
               new_technician       AS NewTechnician,
               changed_by_name      AS ChangedBy,
               changed_at           AS ChangedAt
        FROM VW_TICKET_HISTORY
        WHERE ticket_id = @ticketId
        ORDER BY changed_at, movement_id
        LIMIT @maxResults
        """;

    private readonly NpgsqlDataSource _dataSource;

    public TicketHistoryRepository([FromKeyedServices(DataSourceKeys.Reports)] NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<IReadOnlyList<TicketMovement>> ListByTicketAsync(long ticketId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<MovementRow>(new CommandDefinition(
            HistorySql,
            new { ticketId, maxResults = MaxResults },
            cancellationToken: cancellationToken));

        return rows
            .Select(r => new TicketMovement(
                r.Id,
                r.Action,
                r.PreviousStatus,
                r.NewStatus,
                r.PreviousTechnician,
                r.NewTechnician,
                r.ChangedBy,
                r.ChangedAt))
            .ToList();
    }

    private sealed class MovementRow
    {
        public long Id { get; set; }

        public string Action { get; set; } = string.Empty;

        public string? PreviousStatus { get; set; }

        public string? NewStatus { get; set; }

        public string? PreviousTechnician { get; set; }

        public string? NewTechnician { get; set; }

        public string? ChangedBy { get; set; }

        public DateTime ChangedAt { get; set; }
    }
}