using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public interface IUserManagementRepository
{
    Task<IReadOnlyList<UserDetail>> SearchAsync(UserFilter filter, CancellationToken cancellationToken);

    Task<UserDetail?> FindByIdAsync(int userId, CancellationToken cancellationToken);

    Task<UserDetail?> UpdateAsync(int userId, UserChanges changes, int actorUserId, CancellationToken cancellationToken);
}