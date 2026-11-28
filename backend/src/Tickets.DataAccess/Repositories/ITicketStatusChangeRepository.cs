namespace Tickets.DataAccess.Repositories;

public interface ITicketStatusChangeRepository
{
    Task ChangeAsync(long ticketId, int newStatusId, int actorUserId, CancellationToken cancellationToken);
}

public sealed class StatusChangeForbiddenException : Exception
{
    public StatusChangeForbiddenException()
        : base("The actor is not allowed to change the status of this ticket.")
    {
    }
}

public sealed class TicketNotFoundException : Exception
{
    public TicketNotFoundException()
        : base("The ticket does not exist.")
    {
    }
}

public sealed class StatusTransitionException : Exception
{
    public StatusTransitionException()
        : base("The status change is not allowed for this ticket.")
    {
    }
}

public sealed class TicketWithoutTechnicianException : Exception
{
    public TicketWithoutTechnicianException()
        : base("A ticket without a technician cannot leave the open status.")
    {
    }
}