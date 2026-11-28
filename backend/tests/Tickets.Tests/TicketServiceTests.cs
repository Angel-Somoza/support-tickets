using Microsoft.Extensions.Logging.Abstractions;
using Tickets.Business.Models;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Tests;

public class TicketServiceTests
{
    private const int AdminId = 1;
    private const int TechnicianId = 2;
    private const int RequesterId = 4;
    private const int OtherRequesterId = 5;

    private readonly FakeTicketRepository _repository = new();
    private readonly TicketService _service;

    public TicketServiceTests()
    {
        _service = new TicketService(_repository, NullLogger<TicketService>.Instance);
    }

    private static CreateTicketCommand Command(
        string? title = "Impresora sin tinta",
        string? description = "La impresora del segundo nivel no imprime en color.",
        int? requesterUserId = null) =>
        new(title, description, requesterUserId);

    [Fact]
    public async Task Requester_CreatesTicketForSelf_WithoutSendingRequesterId()
    {
        var result = await _service.CreateAsync(Command(), RequesterId, UserRole.Requester, CancellationToken.None);

        Assert.Equal(CreateTicketOutcome.Created, result.Outcome);
        Assert.Equal(RequesterId, _repository.LastTicket!.RequesterUserId);
        Assert.Equal(RequesterId, _repository.LastActorId);
        Assert.Equal("Abierto", result.Ticket!.Status);
        Assert.Equal("TCK-2026-000001", result.Ticket.Number);
    }

    [Fact]
    public async Task Requester_CanSendOwnId()
    {
        var result = await _service.CreateAsync(
            Command(requesterUserId: RequesterId), RequesterId, UserRole.Requester, CancellationToken.None);

        Assert.Equal(CreateTicketOutcome.Created, result.Outcome);
    }

    [Fact]
    public async Task Requester_CannotCreateTicketForAnotherUser()
    {
        var result = await _service.CreateAsync(
            Command(requesterUserId: OtherRequesterId), RequesterId, UserRole.Requester, CancellationToken.None);

        Assert.Equal(CreateTicketOutcome.Forbidden, result.Outcome);
        Assert.Equal(0, _repository.CreateCalls);
    }

    [Fact]
    public async Task Administrator_CreatesTicketForRequester()
    {
        var result = await _service.CreateAsync(
            Command(requesterUserId: RequesterId), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(CreateTicketOutcome.Created, result.Outcome);
        Assert.Equal(RequesterId, _repository.LastTicket!.RequesterUserId);
        Assert.Equal(AdminId, _repository.LastActorId);
        Assert.Equal(RequesterId, result.Ticket!.RequesterUserId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Administrator_MustIndicateRequester(int? requesterUserId)
    {
        var result = await _service.CreateAsync(
            Command(requesterUserId: requesterUserId), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(CreateTicketOutcome.InvalidInput, result.Outcome);
        Assert.True(result.Errors!.Any(e => e.Contains("solicitante")), "Debe indicar que falta el solicitante");
        Assert.Equal(0, _repository.CreateCalls);
    }

    [Fact]
    public async Task Technician_CannotCreateTickets()
    {
        var result = await _service.CreateAsync(
            Command(requesterUserId: RequesterId), TechnicianId, UserRole.Technician, CancellationToken.None);

        Assert.Equal(CreateTicketOutcome.Forbidden, result.Outcome);
        Assert.Equal(0, _repository.CreateCalls);
    }

    [Theory]
    [InlineData("abcd", "Descripcion suficientemente larga")]
    [InlineData("", "Descripcion suficientemente larga")]
    [InlineData(null, "Descripcion suficientemente larga")]
    [InlineData("Titulo valido", "corta")]
    [InlineData("Titulo valido", "")]
    [InlineData("Titulo valido", null)]
    public async Task Create_RejectsShortTitleOrDescription(string? title, string? description)
    {
        var result = await _service.CreateAsync(
            Command(title: title, description: description), RequesterId, UserRole.Requester, CancellationToken.None);

        Assert.Equal(CreateTicketOutcome.InvalidInput, result.Outcome);
        Assert.Equal(0, _repository.CreateCalls);
    }

    [Fact]
    public async Task Create_RejectsTooLongTitleAndDescription()
    {
        var result = await _service.CreateAsync(
            Command(title: new string('a', 151), description: new string('b', 4001)),
            RequesterId,
            UserRole.Requester,
            CancellationToken.None);

        Assert.Equal(CreateTicketOutcome.InvalidInput, result.Outcome);
        Assert.Equal(2, result.Errors!.Count);
    }

    [Fact]
    public async Task Create_RejectsTextMadeOnlyOfSpaces()
    {
        var result = await _service.CreateAsync(
            Command(title: "          ", description: "                    "),
            RequesterId,
            UserRole.Requester,
            CancellationToken.None);

        Assert.Equal(CreateTicketOutcome.InvalidInput, result.Outcome);
    }

    [Fact]
    public async Task Create_TrimsTitleAndDescription()
    {
        await _service.CreateAsync(
            Command(title: "  Impresora sin tinta  ", description: "  La impresora no imprime en color.  "),
            RequesterId,
            UserRole.Requester,
            CancellationToken.None);

        Assert.Equal("Impresora sin tinta", _repository.LastTicket!.Title);
        Assert.Equal("La impresora no imprime en color.", _repository.LastTicket.Description);
    }

    [Fact]
    public async Task Create_ReturnsForbidden_WhenDatabaseDeniesTheAction()
    {
        _repository.ExceptionToThrow = new TicketForbiddenException();

        var result = await _service.CreateAsync(
            Command(requesterUserId: RequesterId), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(CreateTicketOutcome.Forbidden, result.Outcome);
    }

    [Fact]
    public async Task Create_ReturnsRequesterNotFound_WhenRequesterDoesNotExist()
    {
        _repository.ExceptionToThrow = new RequesterNotFoundException();

        var result = await _service.CreateAsync(
            Command(requesterUserId: 9999), AdminId, UserRole.Administrator, CancellationToken.None);

        Assert.Equal(CreateTicketOutcome.RequesterNotFound, result.Outcome);
        Assert.Null(result.Ticket);
    }

    private sealed class FakeTicketRepository : ITicketRepository
    {
        public NewTicket? LastTicket { get; private set; }

        public int? LastActorId { get; private set; }

        public int CreateCalls { get; private set; }

        public Exception? ExceptionToThrow { get; set; }

        public Task<CreatedTicket> CreateAsync(NewTicket ticket, int actorUserId, CancellationToken cancellationToken)
        {
            CreateCalls++;
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            LastTicket = ticket;
            LastActorId = actorUserId;
            return Task.FromResult(new CreatedTicket(1, "TCK-2026-000001"));
        }
    }
}