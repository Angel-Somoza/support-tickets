using Tickets.DataAccess.Entities;

namespace Tickets.DataAccess.Repositories;

public interface ITechnicianRepository
{
    Task<IReadOnlyList<TechnicianItem>> ListActiveAsync(CancellationToken cancellationToken);
}