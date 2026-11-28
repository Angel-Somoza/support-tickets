using Tickets.Business.Models;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Tests;

public class TicketQueryServiceTests
{
    private const int AdminId = 1;
    private const int TechnicianUserId = 2;
    private const int RequesterUserId = 4;

    private readonly FakeTicketQueryRepository _repository = new();
    private readonly TicketQueryService _service;

    public TicketQueryServiceTests()
    {
        _service = new TicketQueryService(_repository);
    }

    private Task<SearchTicketsResult> SearchAsAdmin(TicketSearchQuery query) =>
        _service.SearchAsync(query, AdminId, UserRole.Administrator, CancellationToken.None);

    [Fact]
    public async Task Search_PassesTrimmedFilters()
    {
        var result = await SearchAsAdmin(new TicketSearchQuery("  monitor ", 2, true));

        Assert.Equal(SearchTicketsOutcome.Found, result.Outcome);
        Assert.Equal("monitor", _repository.LastFilter!.Search);
        Assert.Equal(2, _repository.LastFilter.StatusId);
        Assert.True(_repository.LastFilter.Unassigned);
    }

    [Fact]
    public async Task Search_UsesNoFilters_WhenQueryIsEmpty()
    {
        await SearchAsAdmin(new TicketSearchQuery("   ", null, null));

        Assert.Null(_repository.LastFilter!.Search);
        Assert.Null(_repository.LastFilter.StatusId);
        Assert.Null(_repository.LastFilter.Unassigned);
    }

    [Fact]
    public async Task Administrator_SeesAllTickets()
    {
        await SearchAsAdmin(new TicketSearchQuery(null, null, null));

        Assert.Null(_repository.LastFilter!.TechnicianUserId);
    }

    [Fact]
    public async Task Technician_SeesOnlyTheirOwnTickets()
    {
        var result = await _service.SearchAsync(
            new TicketSearchQuery(null, null, null), TechnicianUserId, UserRole.Technician, CancellationToken.None);

        Assert.Equal(SearchTicketsOutcome.Found, result.Outcome);
        Assert.Equal(TechnicianUserId, _repository.LastFilter!.TechnicianUserId);
    }

    [Fact]
    public async Task Requester_SeesOnlyTheirOwnTickets()
    {
        var result = await _service.SearchAsync(
            new TicketSearchQuery(null, null, null), RequesterUserId, UserRole.Requester, CancellationToken.None);

        Assert.Equal(SearchTicketsOutcome.Found, result.Outcome);
        Assert.Equal(RequesterUserId, _repository.LastFilter!.RequesterUserId);
        Assert.Null(_repository.LastFilter.TechnicianUserId);
    }

    [Fact]
    public async Task Requester_CannotUseTheUnassignedFilter()
    {
        await _service.SearchAsync(
            new TicketSearchQuery(null, null, true), RequesterUserId, UserRole.Requester, CancellationToken.None);

        Assert.Null(_repository.LastFilter!.Unassigned);
    }

    [Theory]
    [InlineData(UserRole.Administrator)]
    [InlineData(UserRole.Technician)]
    public async Task StaffSearches_AreNotRestrictedToARequester(UserRole role)
    {
        await _service.SearchAsync(
            new TicketSearchQuery(null, null, null), TechnicianUserId, role, CancellationToken.None);

        Assert.Null(_repository.LastFilter!.RequesterUserId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(-1)]
    public async Task Search_ReturnsInvalid_ForUnknownStatus(int statusId)
    {
        var result = await SearchAsAdmin(new TicketSearchQuery(null, statusId, null));

        Assert.Equal(SearchTicketsOutcome.InvalidInput, result.Outcome);
        Assert.Null(_repository.LastFilter);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public async Task Search_AcceptsEveryValidStatus(int statusId)
    {
        var result = await SearchAsAdmin(new TicketSearchQuery(null, statusId, null));

        Assert.Equal(SearchTicketsOutcome.Found, result.Outcome);
    }

    [Fact]
    public async Task Search_ReturnsInvalid_WhenSearchTextIsTooLong()
    {
        var result = await SearchAsAdmin(new TicketSearchQuery(new string('a', 101), null, null));

        Assert.Equal(SearchTicketsOutcome.InvalidInput, result.Outcome);
        Assert.Null(_repository.LastFilter);
    }

    [Fact]
    public async Task Search_ReturnsAllErrorsTogether()
    {
        var result = await SearchAsAdmin(new TicketSearchQuery(new string('a', 101), 9, null));

        Assert.Equal(2, result.Errors!.Count);
    }

    private sealed class FakeTicketQueryRepository : ITicketQueryRepository
    {
        public TicketFilter? LastFilter { get; private set; }

        public Task<IReadOnlyList<TicketListItem>> SearchAsync(TicketFilter filter, CancellationToken cancellationToken)
        {
            LastFilter = filter;
            return Task.FromResult<IReadOnlyList<TicketListItem>>(Array.Empty<TicketListItem>());
        }

        public Task<TicketListItem?> FindByIdAsync(long ticketId, CancellationToken cancellationToken) =>
            Task.FromResult<TicketListItem?>(null);
    }
}