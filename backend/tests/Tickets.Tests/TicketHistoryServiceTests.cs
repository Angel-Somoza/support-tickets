using Microsoft.Extensions.Logging.Abstractions;
using Tickets.Business.Models;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Tests;

public class TicketHistoryServiceTests
{
    private const int AdminId = 1;
    private const int TechnicianUserId = 2;
    private const int OtherTechnicianUserId = 3;
    private const int RequesterUserId = 4;
    private const long TicketId = 5;

    private readonly FakeTicketQueryRepository _tickets = new();
    private readonly FakeHistoryRepository _history = new();
    private readonly TicketHistoryService _service;

    public TicketHistoryServiceTests()
    {
        _service = new TicketHistoryService(_tickets, _history, NullLogger<TicketHistoryService>.Instance);
    }

    private static TicketListItem Ticket(int? technicianUserId = TechnicianUserId) =>
        new(
            TicketId,
            "TCK-2026-000005",
            "Cambio de monitor",
            "Jose Perez",
            "Recursos Humanos",
            2,
            "En Proceso",
            technicianUserId is null ? null : 1,
            technicianUserId is null ? null : "Tecnico Uno",
            1,
            DateTime.UtcNow,
            technicianUserId);

    private static TicketMovement Movement(long id, string action, string? prevStatus = null, string? newStatus = null,
        string? prevTechnician = null, string? newTechnician = null) =>
        new(id, action, prevStatus, newStatus, prevTechnician, newTechnician, "Administrador Demo", DateTime.UtcNow);

    private Task<TicketHistoryResult> GetAs(int actorId, UserRole role) =>
        _service.GetAsync(TicketId, actorId, role, CancellationToken.None);

    [Fact]
    public async Task Administrator_SeesTheHistoryOfAnyTicket()
    {
        _history.Movements = new[] { Movement(1, "CREATED", newStatus: "Abierto") };

        var result = await GetAs(AdminId, UserRole.Administrator);

        Assert.Equal(TicketHistoryOutcome.Found, result.Outcome);
        Assert.Equal("TCK-2026-000005", result.Ticket!.Number);
        Assert.Single(result.Entries!);
        Assert.Equal(TicketId, _history.LastTicketId);
    }

    [Fact]
    public async Task Technician_SeesTheHistoryOfTheirOwnTicket()
    {
        var result = await GetAs(TechnicianUserId, UserRole.Technician);

        Assert.Equal(TicketHistoryOutcome.Found, result.Outcome);
    }

    [Fact]
    public async Task Technician_CannotSeeTheHistoryOfAnotherTechniciansTicket()
    {
        var result = await GetAs(OtherTechnicianUserId, UserRole.Technician);

        Assert.Equal(TicketHistoryOutcome.Forbidden, result.Outcome);
        Assert.Null(_history.LastTicketId);
    }

    [Fact]
    public async Task Technician_CannotSeeTheHistoryOfAnUnassignedTicket()
    {
        _tickets.Existing = Ticket(technicianUserId: null);

        var result = await GetAs(TechnicianUserId, UserRole.Technician);

        Assert.Equal(TicketHistoryOutcome.Forbidden, result.Outcome);
    }

    [Fact]
    public async Task Requester_SeesTheHistoryOfTheirOwnTicket()
    {
        _tickets.Existing = _tickets.Existing! with { RequesterUserId = RequesterUserId };

        var result = await GetAs(RequesterUserId, UserRole.Requester);

        Assert.Equal(TicketHistoryOutcome.Found, result.Outcome);
        Assert.Equal(TicketId, _history.LastTicketId);
    }

    [Fact]
    public async Task Requester_CannotSeeTheHistoryOfAnotherUsersTicket()
    {
        _tickets.Existing = _tickets.Existing! with { RequesterUserId = RequesterUserId + 1 };

        var result = await GetAs(RequesterUserId, UserRole.Requester);

        Assert.Equal(TicketHistoryOutcome.Forbidden, result.Outcome);
        Assert.Null(_history.LastTicketId);
    }

    [Fact]
    public async Task Requester_CannotSeeTheHistory_WhenTheTicketHasNoKnownRequester()
    {
        var result = await GetAs(RequesterUserId, UserRole.Requester);

        Assert.Equal(TicketHistoryOutcome.Forbidden, result.Outcome);
        Assert.Null(_history.LastTicketId);
    }

    [Fact]
    public async Task History_ReturnsTicketNotFound_WhenTicketDoesNotExist()
    {
        _tickets.Existing = null;

        var result = await GetAs(AdminId, UserRole.Administrator);

        Assert.Equal(TicketHistoryOutcome.TicketNotFound, result.Outcome);
        Assert.Null(_history.LastTicketId);
    }

    [Fact]
    public async Task History_ReturnsAnEmptyList_WhenThereAreNoMovements()
    {
        var result = await GetAs(AdminId, UserRole.Administrator);

        Assert.Equal(TicketHistoryOutcome.Found, result.Outcome);
        Assert.Empty(result.Entries!);
    }

    [Fact]
    public async Task History_DescribesEveryKindOfMovement()
    {
        _history.Movements = new[]
        {
            Movement(1, "CREATED", newStatus: "Abierto"),
            Movement(2, "ASSIGNED", newTechnician: "Tecnico Uno"),
            Movement(3, "ASSIGNED", prevTechnician: "Tecnico Uno", newTechnician: "Tecnico Dos"),
            Movement(4, "STATUS_CHANGED", prevStatus: "Abierto", newStatus: "En Proceso"),
            Movement(5, "EDITED"),
            Movement(6, "OTHER")
        };

        var result = await GetAs(AdminId, UserRole.Administrator);
        var entries = result.Entries!;

        Assert.Equal("Ticket creado en estado Abierto.", entries[0].Description);
        Assert.Equal("Técnico asignado: Tecnico Uno.", entries[1].Description);
        Assert.Equal("Técnico reasignado de Tecnico Uno a Tecnico Dos.", entries[2].Description);
        Assert.Equal("Estado cambiado de Abierto a En Proceso.", entries[3].Description);
        Assert.Equal("Se editó el título o la descripción.", entries[4].Description);
        Assert.Equal("Movimiento registrado.", entries[5].Description);
    }

    [Fact]
    public async Task History_KeepsTheOrderGivenByTheRepository()
    {
        _history.Movements = new[]
        {
            Movement(10, "CREATED", newStatus: "Abierto"),
            Movement(11, "STATUS_CHANGED", prevStatus: "Abierto", newStatus: "En Proceso")
        };

        var result = await GetAs(AdminId, UserRole.Administrator);

        Assert.Equal(new long[] { 10, 11 }, result.Entries!.Select(e => e.Id).ToArray());
    }

    private sealed class FakeTicketQueryRepository : ITicketQueryRepository
    {
        public TicketListItem? Existing { get; set; } = Ticket();

        public Task<IReadOnlyList<TicketListItem>> SearchAsync(TicketFilter filter, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TicketListItem>>(Array.Empty<TicketListItem>());

        public Task<TicketListItem?> FindByIdAsync(long ticketId, CancellationToken cancellationToken) =>
            Task.FromResult(Existing is not null && Existing.Id == ticketId ? Existing : null);
    }

    private sealed class FakeHistoryRepository : ITicketHistoryRepository
    {
        public IReadOnlyList<TicketMovement> Movements { get; set; } = Array.Empty<TicketMovement>();

        public long? LastTicketId { get; private set; }

        public Task<IReadOnlyList<TicketMovement>> ListByTicketAsync(long ticketId, CancellationToken cancellationToken)
        {
            LastTicketId = ticketId;
            return Task.FromResult(Movements);
        }
    }
}