namespace Tickets.Api.Contracts;

public sealed record TechnicianResponse(int Id, string Code, string FullName, string Specialty, int OpenTickets);