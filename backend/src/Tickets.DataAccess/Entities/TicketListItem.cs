namespace Tickets.DataAccess.Entities;

public sealed record TicketListItem(
    long Id,
    string Number,
    string Title,
    string RequesterName,
    string RequesterArea,
    int StatusId,
    string StatusName,
    int? TechnicianId,
    string? TechnicianName,
    int DaysOpen,
    DateTime CreatedAt,
    int? TechnicianUserId = null,
    int? RequesterUserId = null);

public sealed record TicketFilter(
    string? Search, int? StatusId, bool? Unassigned, int? TechnicianUserId = null, int? RequesterUserId = null);

public sealed record StatusItem(int Id, string Name, IReadOnlyList<int> NextStatusIds);

public sealed record TechnicianItem(int Id, string Code, string FullName, string Specialty, int OpenTickets);