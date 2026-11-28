using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public interface ITicketEditRepository
{
    Task<TicketDetail?> FindAsync(long ticketId, CancellationToken cancellationToken);

    Task UpdateAsync(long ticketId, string title, string description, int actorUserId, CancellationToken cancellationToken);
}

public sealed class TicketEditForbiddenException : Exception
{
    public TicketEditForbiddenException()
        : base("The actor is not allowed to edit tickets.")
    {
    }
}
