using Dapper;
using Npgsql;
using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public sealed class TechnicianRepository : ITechnicianRepository
{
    private const string ListActiveSql = """
        SELECT r.technician_id AS Id,
               r.code          AS Code,
               r.full_name     AS FullName,
               r.specialty     AS Specialty,
               COUNT(t.ticket_id) FILTER (WHERE t.status_id IN (1, 2))::int AS OpenTickets
        FROM repairman r
        LEFT JOIN Tickets t ON t.technician_id = r.technician_id
        WHERE r.is_active
        GROUP BY r.technician_id, r.code, r.full_name, r.specialty
        ORDER BY substring(r.code FROM 2)::bigint
        """;

    private readonly NpgsqlDataSource _dataSource;

    public TechnicianRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<IReadOnlyList<TechnicianItem>> ListActiveAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<TechnicianRow>(
            new CommandDefinition(ListActiveSql, cancellationToken: cancellationToken));

        return rows.Select(r => new TechnicianItem(r.Id, r.Code, r.FullName, r.Specialty, r.OpenTickets)).ToList();
    }

    private sealed class TechnicianRow
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Specialty { get; set; } = string.Empty;

        public int OpenTickets { get; set; }
    }
}