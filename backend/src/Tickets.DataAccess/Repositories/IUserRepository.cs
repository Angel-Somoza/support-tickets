using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public interface IUserRepository
{
    Task<CreatedUser> CreateAsync(NewUser user, int actorUserId, CancellationToken cancellationToken);
}

public sealed class EmailAlreadyExistsException : Exception
{
    public EmailAlreadyExistsException()
        : base("The email is already registered.")
    {
    }
}