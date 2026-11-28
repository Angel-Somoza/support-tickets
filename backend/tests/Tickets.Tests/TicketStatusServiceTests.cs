using Microsoft.Extensions.Logging.Abstractions;
using Tickets.Business.Models;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Tests;

public class TicketStatusServiceTests
{
    private const int AdminId = 1;
    private const int TechnicianUserId = 2;
    private const int OtherTechnicianUserId = 3;
    private const int RequesterUserId = 4;
    private const long TicketId = 5;

    private readonly FakeChangeRepository _changes = new();
    private readonly FakeTicketQueryRepository _tickets = new();
    private readonly TicketStatusService _service;

    public TicketStatusServiceTests()
    {
        _service = new TicketStatusService(
            _changes, _tickets, new FakeStatusRepository(), NullLogger<TicketStatusService>.Instance);
        _changes.OnChanged = statusId =>
            _tickets.Existing = _tickets.Existing! with { StatusId = statusId, StatusName = StatusName(statusId) };
    }

    private static string StatusName(int statusId) => statusId switch
    {
        1 => "Abierto",
        2 => "En Proceso",
        3 => "Resuelto",
        _ => "Cerrado"
    };

    private static TicketListItem Ticket(int statusId = 1, int? technicianId = 1, int? technicianUserId = TechnicianUserId) =>
        new(
            TicketId,
            "TCK-2026-000005",
            "Cambio de monitor",
            "Jose Perez",
            "Recursos Humanos",
            statusId,
            StatusName(statusId),
            technicianId,
            technicianId is null ? null : "Tecnico Uno",
            1,
            DateTime.UtcNow,
            technicianId is null ? null : technicianUserId);

    private Task<ChangeStatusResult> ChangeAs(int actorId, UserRole role, int? statusId) =>
        _service.ChangeAsync(TicketId, new ChangeStatusCommand(statusId), actorId, role, CancellationToken.None);

    [Fact]
    public async Task Technician_MovesOwnTicketToInProgress()
    {
        var result = await ChangeAs(TechnicianUserId, UserRole.Technician, 2);

        Assert.Equal(ChangeStatusOutcome.Changed, result.Outcome);
        Assert.Equal(1, _changes.ChangeCalls);
        Assert.Equal(TicketId, _changes.LastTicketId);
        Assert.Equal(2, _changes.LastStatusId);
        Assert.Equal(TechnicianUserId, _changes.LastActorId);
        Assert.Equal(2, result.Ticket!.StatusId);
        Assert.Equal("En Proceso", result.Ticket.StatusName);
    }

    [Fact]
    public async Task Administrator_CanChangeStatusOfAnyTicket()
    {
        var result = await ChangeAs(AdminId, UserRole.Administrator, 2);

        Assert.Equal(ChangeStatusOutcome.Changed, result.Outcome);
        Assert.Equal(AdminId, _changes.LastActorId);
    }

    [Fact]
    public async Task Technician_CannotChangeTicketAssignedToAnotherTechnician()
    {
        var result = await ChangeAs(OtherTechnicianUserId, UserRole.Technician, 2);

        Assert.Equal(ChangeStatusOutcome.Forbidden, result.Outcome);
        Assert.Equal(0, _changes.ChangeCalls);
    }

    [Fact]
    public async Task Requester_CannotChangeStatus()
    {
        var result = await ChangeAs(RequesterUserId, UserRole.Requester, 2);

        Assert.Equal(ChangeStatusOutcome.Forbidden, result.Outcome);
        Assert.Equal(0, _changes.ChangeCalls);
    }

    [Fact]
    public async Task ChangeStatus_RequiresNewStatus()
    {
        var result = await ChangeAs(AdminId, UserRole.Administrator, null);

        Assert.Equal(ChangeStatusOutcome.InvalidInput, result.Outcome);
        Assert.Equal(0, _changes.ChangeCalls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    [InlineData(-2)]
    public async Task ChangeStatus_RejectsUnknownStatus(int statusId)
    {
        var result = await ChangeAs(AdminId, UserRole.Administrator, statusId);

        Assert.Equal(ChangeStatusOutcome.InvalidInput, result.Outcome);
        Assert.Equal(0, _changes.ChangeCalls);
    }

    [Fact]
    public async Task ChangeStatus_ReturnsTicketNotFound_WhenTicketDoesNotExist()
    {
        _tickets.Existing = null;

        var result = await ChangeAs(AdminId, UserRole.Administrator, 2);

        Assert.Equal(ChangeStatusOutcome.TicketNotFound, result.Outcome);
        Assert.Equal(0, _changes.ChangeCalls);
    }

    [Fact]
    public async Task Technician_CannotChangeAClosedTicket()
    {
        _tickets.Existing = Ticket(statusId: 4);

        var result = await ChangeAs(TechnicianUserId, UserRole.Technician, 2);

        Assert.Equal(ChangeStatusOutcome.TicketClosed, result.Outcome);
        Assert.Equal(0, _changes.ChangeCalls);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Administrator_CanReopenAClosedTicket(int to)
    {
        _tickets.Existing = Ticket(statusId: 4);

        var result = await ChangeAs(AdminId, UserRole.Administrator, to);

        Assert.Equal(ChangeStatusOutcome.Changed, result.Outcome);
        Assert.Equal(to, _changes.LastStatusId);
    }

    [Fact]
    public async Task ChangeStatus_ReturnsNoTechnician_WhenTicketHasNoTechnician()
    {
        _tickets.Existing = Ticket(technicianId: null);

        var result = await ChangeAs(AdminId, UserRole.Administrator, 2);

        Assert.Equal(ChangeStatusOutcome.TicketWithoutTechnician, result.Outcome);
        Assert.Equal(0, _changes.ChangeCalls);
    }

    [Theory]
    [InlineData(1, 3)]
    [InlineData(1, 4)]
    [InlineData(2, 1)]
    [InlineData(2, 4)]
    [InlineData(3, 1)]
    public async Task Technician_CannotSkipTheFlow(int from, int to)
    {
        _tickets.Existing = Ticket(statusId: from);

        var result = await ChangeAs(TechnicianUserId, UserRole.Technician, to);

        Assert.Equal(ChangeStatusOutcome.TransitionNotAllowed, result.Outcome);
        Assert.NotNull(result.Detail);
        Assert.Equal(0, _changes.ChangeCalls);
    }

    [Theory]
    [InlineData(1, 3)]
    [InlineData(1, 4)]
    [InlineData(2, 1)]
    [InlineData(2, 4)]
    [InlineData(3, 1)]
    public async Task Administrator_CanSkipTheFlow(int from, int to)
    {
        _tickets.Existing = Ticket(statusId: from);

        var result = await ChangeAs(AdminId, UserRole.Administrator, to);

        Assert.Equal(ChangeStatusOutcome.Changed, result.Outcome);
        Assert.Equal(to, _changes.LastStatusId);
    }

    [Theory]
    [InlineData(AdminId, UserRole.Administrator)]
    [InlineData(TechnicianUserId, UserRole.Technician)]
    public async Task ChangeStatus_RejectsSettingTheCurrentStatus(int actorId, UserRole role)
    {
        _tickets.Existing = Ticket(statusId: 2);

        var result = await ChangeAs(actorId, role, 2);

        Assert.Equal(ChangeStatusOutcome.TransitionNotAllowed, result.Outcome);
        Assert.Equal(0, _changes.ChangeCalls);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    [InlineData(3, 2)]
    [InlineData(3, 4)]
    public async Task Technician_AcceptsTransitionsInsideTheFlow(int from, int to)
    {
        _tickets.Existing = Ticket(statusId: from);

        var result = await ChangeAs(TechnicianUserId, UserRole.Technician, to);

        Assert.Equal(ChangeStatusOutcome.Changed, result.Outcome);
        Assert.Equal(to, _changes.LastStatusId);
    }

    [Fact]
    public async Task ChangeStatus_MapsDatabaseErrors()
    {
        var cases = new (Exception Error, ChangeStatusOutcome Expected)[]
        {
            (new StatusChangeForbiddenException(), ChangeStatusOutcome.Forbidden),
            (new TicketNotFoundException(), ChangeStatusOutcome.TicketNotFound),
            (new StatusTransitionException(), ChangeStatusOutcome.TransitionNotAllowed),
            (new TicketWithoutTechnicianException(), ChangeStatusOutcome.TicketWithoutTechnician)
        };

        foreach (var (error, expected) in cases)
        {
            _changes.ExceptionToThrow = error;

            var result = await ChangeAs(AdminId, UserRole.Administrator, 2);

            Assert.Equal(expected, result.Outcome);
        }
    }

    [Fact]
    public async Task ListStatuses_ReturnsTheFlow_ForTechnician()
    {
        var statuses = await _service.ListStatusesAsync(UserRole.Technician, CancellationToken.None);

        Assert.Equal(4, statuses.Count);
        Assert.Equal(new[] { 2 }, statuses[0].NextStatusIds);
        Assert.Equal(new[] { 2, 4 }, statuses[2].NextStatusIds);
        Assert.Empty(statuses[3].NextStatusIds);
    }

    [Fact]
    public async Task ListStatuses_AllowsEveryOtherStatus_ForAdministrator()
    {
        var statuses = await _service.ListStatusesAsync(UserRole.Administrator, CancellationToken.None);

        Assert.Equal(new[] { 2, 3, 4 }, statuses[0].NextStatusIds);
        Assert.Equal(new[] { 1, 2, 3 }, statuses[3].NextStatusIds);
    }

    private sealed class FakeChangeRepository : ITicketStatusChangeRepository
    {
        public int ChangeCalls { get; private set; }

        public long? LastTicketId { get; private set; }

        public int? LastStatusId { get; private set; }

        public int? LastActorId { get; private set; }

        public Exception? ExceptionToThrow { get; set; }

        public Action<int>? OnChanged { get; set; }

        public Task ChangeAsync(long ticketId, int newStatusId, int actorUserId, CancellationToken cancellationToken)
        {
            ChangeCalls++;
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            LastTicketId = ticketId;
            LastStatusId = newStatusId;
            LastActorId = actorUserId;
            OnChanged?.Invoke(newStatusId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeTicketQueryRepository : ITicketQueryRepository
    {
        public TicketListItem? Existing { get; set; } = Ticket();

        public Task<IReadOnlyList<TicketListItem>> SearchAsync(TicketFilter filter, CancellationToken cancellationToken)
        {
            IReadOnlyList<TicketListItem> items = Existing is null ? Array.Empty<TicketListItem>() : new[] { Existing };
            return Task.FromResult(items);
        }

        public Task<TicketListItem?> FindByIdAsync(long ticketId, CancellationToken cancellationToken) =>
            Task.FromResult(Existing is not null && Existing.Id == ticketId ? Existing : null);
    }

    private sealed class FakeStatusRepository : IStatusRepository
    {
        public Task<IReadOnlyList<StatusItem>> ListAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<StatusItem> items = new[]
            {
                new StatusItem(1, "Abierto", new[] { 2 }),
                new StatusItem(2, "En Proceso", new[] { 3 }),
                new StatusItem(3, "Resuelto", new[] { 2, 4 }),
                new StatusItem(4, "Cerrado", Array.Empty<int>())
            };
            return Task.FromResult(items);
        }
    }
}