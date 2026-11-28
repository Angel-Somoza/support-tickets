using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public interface IStatusRepository
{
    Task<IReadOnlyList<StatusItem>> ListAsync(CancellationToken cancellationToken);
}