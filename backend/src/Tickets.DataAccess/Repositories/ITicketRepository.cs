using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public interface ITicketRepository
{
    Task<CreatedTicket> CreateAsync(NewTicket ticket, int actorUserId, CancellationToken cancellationToken);
}

public sealed class TicketForbiddenException : Exception
{
    public TicketForbiddenException()
        : base("The actor is not allowed to create tickets for this requester.")
    {
    }
}

public sealed class RequesterNotFoundException : Exception
{
    public RequesterNotFoundException()
        : base("The requester does not exist or is inactive.")
    {
    }
}