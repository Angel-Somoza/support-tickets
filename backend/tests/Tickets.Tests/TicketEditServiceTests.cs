using Microsoft.Extensions.Logging.Abstractions;
using Tickets.Business.Models;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Tests;

public class TicketEditServiceTests
{
    private const int AdminId = 1;
    private const int TechnicianUserId = 2;
    private const long TicketId = 5;

    private readonly FakeTicketEditRepository _tickets = new();
    private readonly TicketEditService _service;

    public TicketEditServiceTests()
    {
        _service = new TicketEditService(_tickets, NullLogger<TicketEditService>.Instance);
    }

    private static EditTicketCommand Command(
        string? title = "Cambio de monitor",
        string? description = "El monitor de la oficina no enciende.") =>
        new(title, description);

    [Fact]
    public async Task Administrator_EditsTicket_AndReturnsUpdatedTicket()
    {
        var result = await _service.EditAsync(
            TicketId, Command("  Monitor nuevo  ", "  Se necesita un monitor nuevo.  "), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(EditTicketOutcome.Updated, result.Outcome);
        Assert.Equal(1, _tickets.UpdateCalls);
        Assert.Equal(TicketId, _tickets.LastTicketId);
        Assert.Equal("Monitor nuevo", _tickets.LastTitle);
        Assert.Equal("Se necesita un monitor nuevo.", _tickets.LastDescription);
        Assert.Equal(AdminId, _tickets.LastActorId);
        Assert.Equal("Monitor nuevo", result.Ticket!.Title);
    }

    [Theory]
    [InlineData(UserRole.Technician)]
    [InlineData(UserRole.Requester)]
    public async Task NonAdministrators_CannotEdit(UserRole role)
    {
        var result = await _service.EditAsync(TicketId, Command(), TechnicianUserId, role, CancellationToken.None);

        Assert.Equal(EditTicketOutcome.Forbidden, result.Outcome);
        Assert.Equal(0, _tickets.UpdateCalls);
    }

    [Theory]
    [InlineData(null, "El monitor de la oficina no enciende.")]
    [InlineData("   ", "El monitor de la oficina no enciende.")]
    [InlineData("Hola", "El monitor de la oficina no enciende.")]
    [InlineData("Cambio de monitor", null)]
    [InlineData("Cambio de monitor", "Corto")]
    public async Task Edit_RejectsInvalidTitleOrDescription(string? title, string? description)
    {
        var result = await _service.EditAsync(
            TicketId, Command(title, description), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(EditTicketOutcome.InvalidInput, result.Outcome);
        Assert.NotEmpty(result.Errors!);
        Assert.Equal(0, _tickets.UpdateCalls);
    }

    [Fact]
    public async Task Edit_RejectsTooLongTitleAndDescription()
    {
        var result = await _service.EditAsync(
            TicketId,
            Command(new string('a', 151), new string('b', 4001)),
            AdminId,
            UserRole.Administrator,
            CancellationToken.None);

        Assert.Equal(EditTicketOutcome.InvalidInput, result.Outcome);
        Assert.Equal(2, result.Errors!.Count);
    }

    [Fact]
    public async Task Edit_ReturnsTicketNotFound_WhenTicketDoesNotExist()
    {
        _tickets.Existing = null;

        var result = await _service.EditAsync(
            TicketId, Command(), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(EditTicketOutcome.TicketNotFound, result.Outcome);
        Assert.Equal(0, _tickets.UpdateCalls);
    }

    [Fact]
    public async Task Edit_ReturnsTicketClosed_WithoutCallingTheDatabase_WhenTicketIsClosed()
    {
        _tickets.Existing = Ticket(statusId: 4);

        var result = await _service.EditAsync(
            TicketId, Command(), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(EditTicketOutcome.TicketClosed, result.Outcome);
        Assert.Equal(0, _tickets.UpdateCalls);
    }

    [Fact]
    public async Task Edit_ReturnsTicketClosed_WhenDatabaseReportsClosedTicket()
    {
        _tickets.ExceptionToThrow = new TicketClosedException();

        var result = await _service.EditAsync(
            TicketId, Command(), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(EditTicketOutcome.TicketClosed, result.Outcome);
    }

    [Fact]
    public async Task Edit_ReturnsTicketNotFound_WhenDatabaseReportsMissingTicket()
    {
        _tickets.ExceptionToThrow = new TicketNotFoundException();

        var result = await _service.EditAsync(
            TicketId, Command(), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(EditTicketOutcome.TicketNotFound, result.Outcome);
    }

    [Fact]
    public async Task Edit_ReturnsForbidden_WhenDatabaseDeniesTheAction()
    {
        _tickets.ExceptionToThrow = new TicketEditForbiddenException();

        var result = await _service.EditAsync(
            TicketId, Command(), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(EditTicketOutcome.Forbidden, result.Outcome);
    }

    [Fact]
    public async Task Get_ReturnsTicket_ForAdministrator()
    {
        var result = await _service.GetAsync(TicketId, AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(GetTicketOutcome.Found, result.Outcome);
        Assert.Equal("TCK-2026-000005", result.Ticket!.Number);
    }

    [Fact]
    public async Task Get_ReturnsTicketNotFound_WhenTicketDoesNotExist()
    {
        _tickets.Existing = null;

        var result = await _service.GetAsync(TicketId, AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(GetTicketOutcome.TicketNotFound, result.Outcome);
    }

    [Theory]
    [InlineData(UserRole.Technician)]
    [InlineData(UserRole.Requester)]
    public async Task Get_IsForbidden_ForNonAdministrators(UserRole role)
    {
        var result = await _service.GetAsync(TicketId, TechnicianUserId, role, CancellationToken.None);

        Assert.Equal(GetTicketOutcome.Forbidden, result.Outcome);
        Assert.Null(result.Ticket);
    }

    private static TicketDetail Ticket(int statusId = 1, string title = "Cambio de monitor", string description = "El monitor de la oficina no enciende.") =>
        new(TicketId, "TCK-2026-000005", title, description, statusId, statusId == 4 ? "Cerrado" : "Abierto");

    private sealed class FakeTicketEditRepository : ITicketEditRepository
    {
        public TicketDetail? Existing { get; set; } = Ticket();

        public int UpdateCalls { get; private set; }

        public long? LastTicketId { get; private set; }

        public string? LastTitle { get; private set; }

        public string? LastDescription { get; private set; }

        public int? LastActorId { get; private set; }

        public Exception? ExceptionToThrow { get; set; }

        public Task<TicketDetail?> FindAsync(long ticketId, CancellationToken cancellationToken) =>
            Task.FromResult(Existing is not null && Existing.Id == ticketId ? Existing : null);

        public Task UpdateAsync(long ticketId, string title, string description, int actorUserId, CancellationToken cancellationToken)
        {
            UpdateCalls++;
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            LastTicketId = ticketId;
            LastTitle = title;
            LastDescription = description;
            LastActorId = actorUserId;
            Existing = Existing! with { Title = title, Description = description };
            return Task.CompletedTask;
        }
    }
}
