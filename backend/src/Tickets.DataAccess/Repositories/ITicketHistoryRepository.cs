using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public interface ITicketHistoryRepository
{
    Task<IReadOnlyList<TicketMovement>> ListByTicketAsync(long ticketId, CancellationToken cancellationToken);
}