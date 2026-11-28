using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public sealed class TicketQueryRepository : ITicketQueryRepository
{
    private const int MaxResults = 200;

    private const string SelectSql = """
        SELECT ticket_id       AS Id,
               ticket_number   AS Number,
               title           AS Title,
               requester_name  AS RequesterName,
               requester_area  AS RequesterArea,
               status_id       AS StatusId,
               status_name     AS StatusName,
               technician_id   AS TechnicianId,
               technician_name AS TechnicianName,
               days_open       AS DaysOpen,
               created_at      AS CreatedAt,
               technician_user_id AS TechnicianUserId,
               requester_user_id  AS RequesterUserId
        FROM VW_TICKET_DETAILS
        """;

    private const string SearchSql = SelectSql + """

        WHERE (@statusId::smallint IS NULL OR status_id = @statusId::smallint)
          AND (@unassigned::boolean IS NULL OR (technician_id IS NULL) = @unassigned::boolean)
          AND (@technicianUserId::integer IS NULL OR technician_user_id = @technicianUserId::integer)
          AND (@requesterUserId::integer IS NULL OR requester_user_id = @requesterUserId::integer)
          AND (@pattern::text IS NULL
               OR ticket_number ILIKE @pattern::text ESCAPE '\'
               OR title ILIKE @pattern::text ESCAPE '\'
               OR requester_name ILIKE @pattern::text ESCAPE '\')
        ORDER BY created_at DESC, ticket_id DESC
        LIMIT @maxResults
        """;

    private const string FindByIdSql = SelectSql + """

        WHERE ticket_id = @ticketId
        """;

    private readonly NpgsqlDataSource _dataSource;

    public TicketQueryRepository([FromKeyedServices(DataSourceKeys.Reports)] NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<IReadOnlyList<TicketListItem>> SearchAsync(TicketFilter filter, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<TicketRow>(new CommandDefinition(
            SearchSql,
            new
            {
                statusId = filter.StatusId is null ? (short?)null : (short)filter.StatusId.Value,
                unassigned = filter.Unassigned,
                technicianUserId = filter.TechnicianUserId,
                requesterUserId = filter.RequesterUserId,
                pattern = BuildPattern(filter.Search),
                maxResults = MaxResults
            },
            cancellationToken: cancellationToken));

        return rows.Select(Map).ToList();
    }

    public async Task<TicketListItem?> FindByIdAsync(long ticketId, CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        var row = await connection.QuerySingleOrDefaultAsync<TicketRow>(
            new CommandDefinition(FindByIdSql, new { ticketId }, cancellationToken: cancellationToken));

        return row is null ? null : Map(row);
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

    private static TicketListItem Map(TicketRow row) =>
        new(
            row.Id,
            row.Number,
            row.Title,
            row.RequesterName,
            row.RequesterArea,
            row.StatusId,
            row.StatusName,
            row.TechnicianId,
            row.TechnicianName,
            row.DaysOpen,
            row.CreatedAt,
            row.TechnicianUserId,
            row.RequesterUserId);

    private sealed class TicketRow
    {
        public long Id { get; set; }

        public string Number { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string RequesterName { get; set; } = string.Empty;

        public string RequesterArea { get; set; } = string.Empty;

        public short StatusId { get; set; }

        public string StatusName { get; set; } = string.Empty;

        public int? TechnicianId { get; set; }

        public string? TechnicianName { get; set; }

        public int DaysOpen { get; set; }

        public DateTime CreatedAt { get; set; }

        public int? TechnicianUserId { get; set; }

        public int? RequesterUserId { get; set; }
    }
}