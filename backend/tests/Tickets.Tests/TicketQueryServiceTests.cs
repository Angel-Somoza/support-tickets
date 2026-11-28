using Tickets.Business.Models;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Tests;

public class TicketQueryServiceTests
{
    private readonly FakeTicketQueryRepository _repository = new();
    private readonly TicketQueryService _service;

    public TicketQueryServiceTests()
    {
        _service = new TicketQueryService(_repository);
    }

    [Fact]
    public async Task Search_PassesTrimmedFilters()
    {
        var result = await _service.SearchAsync(new TicketSearchQuery("  monitor ", 2, true), CancellationToken.None);

        Assert.Equal(SearchTicketsOutcome.Found, result.Outcome);
        Assert.Equal("monitor", _repository.LastFilter!.Search);
        Assert.Equal(2, _repository.LastFilter.StatusId);
        Assert.True(_repository.LastFilter.Unassigned);
    }

    [Fact]
    public async Task Search_UsesNoFilters_WhenQueryIsEmpty()
    {
        await _service.SearchAsync(new TicketSearchQuery("   ", null, null), CancellationToken.None);

        Assert.Null(_repository.LastFilter!.Search);
        Assert.Null(_repository.LastFilter.StatusId);
        Assert.Null(_repository.LastFilter.Unassigned);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(-1)]
    public async Task Search_ReturnsInvalid_ForUnknownStatus(int statusId)
    {
        var result = await _service.SearchAsync(new TicketSearchQuery(null, statusId, null), CancellationToken.None);

        Assert.Equal(SearchTicketsOutcome.InvalidInput, result.Outcome);
        Assert.Null(_repository.LastFilter);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public async Task Search_AcceptsEveryValidStatus(int statusId)
    {
        var result = await _service.SearchAsync(new TicketSearchQuery(null, statusId, null), CancellationToken.None);

        Assert.Equal(SearchTicketsOutcome.Found, result.Outcome);
    }

    [Fact]
    public async Task Search_ReturnsInvalid_WhenSearchTextIsTooLong()
    {
        var result = await _service.SearchAsync(
            new TicketSearchQuery(new string('a', 101), null, null), CancellationToken.None);

        Assert.Equal(SearchTicketsOutcome.InvalidInput, result.Outcome);
        Assert.Null(_repository.LastFilter);
    }

    [Fact]
    public async Task Search_ReturnsAllErrorsTogether()
    {
        var result = await _service.SearchAsync(
            new TicketSearchQuery(new string('a', 101), 9, null), CancellationToken.None);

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