using Microsoft.Extensions.Logging.Abstractions;
using Tickets.Business.Models;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Tests;

public class TicketAssignmentServiceTests
{
    private const int AdminId = 1;
    private const int TechnicianUserId = 2;
    private const long TicketId = 5;
    private const int TechnicianId = 3;

    private readonly FakeAssignmentRepository _assignments = new();
    private readonly FakeTicketQueryRepository _tickets = new();
    private readonly FakeTechnicianRepository _technicians = new();
    private readonly TicketAssignmentService _service;

    public TicketAssignmentServiceTests()
    {
        _service = new TicketAssignmentService(
            _assignments, _tickets, _technicians, NullLogger<TicketAssignmentService>.Instance);
        _assignments.OnAssigned = technicianId =>
            _tickets.Existing = _tickets.Existing! with { TechnicianId = technicianId, TechnicianName = "Axel Avila" };
    }

    private static AssignTechnicianCommand Command(int? technicianId = TechnicianId) => new(technicianId);

    private static TicketListItem Ticket(int statusId = 1, int? technicianId = null) =>
        new(
            TicketId,
            "TCK-2026-000005",
            "Cambio de monitor",
            "Jose Perez",
            "Recursos Humanos",
            statusId,
            "Abierto",
            technicianId,
            technicianId is null ? null : "Axel Avila",
            1,
            DateTime.UtcNow);

    [Fact]
    public async Task Administrator_AssignsTechnician_AndReturnsUpdatedTicket()
    {
        var result = await _service.AssignAsync(
            TicketId, Command(), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(AssignTechnicianOutcome.Assigned, result.Outcome);
        Assert.Equal(1, _assignments.AssignCalls);
        Assert.Equal(TicketId, _assignments.LastTicketId);
        Assert.Equal(TechnicianId, _assignments.LastTechnicianId);
        Assert.Equal(AdminId, _assignments.LastActorId);
        Assert.Equal(TechnicianId, result.Ticket!.TechnicianId);
    }

    [Theory]
    [InlineData(UserRole.Technician)]
    [InlineData(UserRole.Requester)]
    public async Task NonAdministrators_CannotAssign(UserRole role)
    {
        var result = await _service.AssignAsync(
            TicketId, Command(), TechnicianUserId, role, CancellationToken.None);

        Assert.Equal(AssignTechnicianOutcome.Forbidden, result.Outcome);
        Assert.Equal(0, _assignments.AssignCalls);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Assign_RequiresTechnician(int? technicianId)
    {
        var result = await _service.AssignAsync(
            TicketId, Command(technicianId), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(AssignTechnicianOutcome.InvalidInput, result.Outcome);
        Assert.NotEmpty(result.Errors!);
        Assert.Equal(0, _assignments.AssignCalls);
    }

    [Fact]
    public async Task Assign_ReturnsTicketNotFound_WhenTicketDoesNotExist()
    {
        _tickets.Existing = null;

        var result = await _service.AssignAsync(
            TicketId, Command(), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(AssignTechnicianOutcome.TicketNotFound, result.Outcome);
        Assert.Equal(0, _assignments.AssignCalls);
    }

    [Fact]
    public async Task Assign_ReturnsTicketClosed_WithoutCallingTheDatabase_WhenTicketIsClosed()
    {
        _tickets.Existing = Ticket(statusId: 4, technicianId: 1);

        var result = await _service.AssignAsync(
            TicketId, Command(), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(AssignTechnicianOutcome.TicketClosed, result.Outcome);
        Assert.Equal(0, _assignments.AssignCalls);
    }

    [Fact]
    public async Task Assign_ReturnsTicketClosed_WhenDatabaseReportsClosedTicket()
    {
        _assignments.ExceptionToThrow = new TicketClosedException();

        var result = await _service.AssignAsync(
            TicketId, Command(), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(AssignTechnicianOutcome.TicketClosed, result.Outcome);
    }

    [Fact]
    public async Task Assign_ReturnsTechnicianNotFound_WhenTechnicianDoesNotExist()
    {
        _assignments.ExceptionToThrow = new TechnicianNotFoundException();

        var result = await _service.AssignAsync(
            TicketId, Command(9999), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(AssignTechnicianOutcome.TechnicianNotFound, result.Outcome);
        Assert.Null(result.Ticket);
    }

    [Fact]
    public async Task Assign_ReturnsForbidden_WhenDatabaseDeniesTheAction()
    {
        _assignments.ExceptionToThrow = new AssignmentForbiddenException();

        var result = await _service.AssignAsync(
            TicketId, Command(), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(AssignTechnicianOutcome.Forbidden, result.Outcome);
    }

    [Fact]
    public async Task Assign_AllowsReassigningAnAlreadyAssignedTicket()
    {
        _tickets.Existing = Ticket(statusId: 2, technicianId: 1);

        var result = await _service.AssignAsync(
            TicketId, Command(), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(AssignTechnicianOutcome.Assigned, result.Outcome);
        Assert.Equal(1, _assignments.AssignCalls);
    }

    [Fact]
    public async Task ListTechnicians_ReturnsActiveTechnicians()
    {
        var technicians = await _service.ListTechniciansAsync(CancellationToken.None);

        Assert.Equal(2, technicians.Count);
        Assert.Equal("T3", technicians[0].Code);
    }

    private sealed class FakeAssignmentRepository : ITicketAssignmentRepository
    {
        public int AssignCalls { get; private set; }

        public long? LastTicketId { get; private set; }

        public int? LastTechnicianId { get; private set; }

        public int? LastActorId { get; private set; }

        public Exception? ExceptionToThrow { get; set; }

        public Action<int>? OnAssigned { get; set; }

        public Task AssignAsync(long ticketId, int technicianId, int actorUserId, CancellationToken cancellationToken)
        {
            AssignCalls++;
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            LastTicketId = ticketId;
            LastTechnicianId = technicianId;
            LastActorId = actorUserId;
            OnAssigned?.Invoke(technicianId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeTicketQueryRepository : ITicketQueryRepository
    {
        public TicketListItem? Existing { get; set; } = Ticket();

        public TicketFilter? LastFilter { get; private set; }

        public Task<IReadOnlyList<TicketListItem>> SearchAsync(TicketFilter filter, CancellationToken cancellationToken)
        {
            LastFilter = filter;
            IReadOnlyList<TicketListItem> items = Existing is null ? Array.Empty<TicketListItem>() : new[] { Existing };
            return Task.FromResult(items);
        }

        public Task<TicketListItem?> FindByIdAsync(long ticketId, CancellationToken cancellationToken) =>
            Task.FromResult(Existing is not null && Existing.Id == ticketId ? Existing : null);
    }

    private sealed class FakeTechnicianRepository : ITechnicianRepository
    {
        public Task<IReadOnlyList<TechnicianItem>> ListActiveAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<TechnicianItem> items = new[]
            {
                new TechnicianItem(3, "T3", "Axel Avila", "Redes", 0),
                new TechnicianItem(4, "T4", "Edward Ruano", "Soporte de escritorio", 1)
            };
            return Task.FromResult(items);
        }
    }
}