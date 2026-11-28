using Dapper;
using Npgsql;
using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public sealed class StatusRepository : IStatusRepository
{
    private const string StatusesSql = "SELECT status_id AS Id, name AS Name FROM statuses ORDER BY status_id";

    private const string TransitionsSql = """
        SELECT from_status_id AS FromStatusId, to_status_id AS ToStatusId
        FROM status_transitions
        ORDER BY from_status_id, to_status_id
        """;

    private readonly NpgsqlDataSource _dataSource;

    public StatusRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<IReadOnlyList<StatusItem>> ListAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        var statuses = (await connection.QueryAsync<StatusRow>(
            new CommandDefinition(StatusesSql, cancellationToken: cancellationToken))).ToList();

        var transitions = (await connection.QueryAsync<TransitionRow>(
            new CommandDefinition(TransitionsSql, cancellationToken: cancellationToken))).ToList();

        return statuses
            .Select(s => new StatusItem(
                s.Id,
                s.Name,
                transitions.Where(t => t.FromStatusId == s.Id).Select(t => (int)t.ToStatusId).ToList()))
            .ToList();
    }

    private sealed class StatusRow
    {
        public short Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    private sealed class TransitionRow
    {
        public short FromStatusId { get; set; }

        public short ToStatusId { get; set; }
    }
}