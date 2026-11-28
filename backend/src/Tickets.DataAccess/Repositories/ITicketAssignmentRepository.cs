namespace Tickets.DataAccess.Repositories;

public interface ITicketAssignmentRepository
{
    Task AssignAsync(long ticketId, int technicianId, int actorUserId, CancellationToken cancellationToken);
}

public sealed class AssignmentForbiddenException : Exception
{
    public AssignmentForbiddenException()
        : base("The actor is not allowed to assign technicians.")
    {
    }
}

public sealed class TechnicianNotFoundException : Exception
{
    public TechnicianNotFoundException()
        : base("The technician does not exist or is inactive.")
    {
    }
}

public sealed class TicketClosedException : Exception
{
    public TicketClosedException()
        : base("The ticket is closed and cannot be modified.")
    {
    }
}