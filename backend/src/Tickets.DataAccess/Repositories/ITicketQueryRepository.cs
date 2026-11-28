using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public interface ITicketQueryRepository
{
    Task<IReadOnlyList<TicketListItem>> SearchAsync(TicketFilter filter, CancellationToken cancellationToken);

    Task<TicketListItem?> FindByIdAsync(long ticketId, CancellationToken cancellationToken);
}