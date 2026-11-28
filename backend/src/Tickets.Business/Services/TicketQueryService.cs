using Tickets.Business.Models;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Business.Services;

public sealed class TicketQueryService
{
    private const int MaxSearchLength = 100;
    private const int FirstStatusId = 1;
    private const int LastStatusId = 4;

    private readonly ITicketQueryRepository _tickets;

    public TicketQueryService(ITicketQueryRepository tickets)
    {
        _tickets = tickets;
    }

    public async Task<SearchTicketsResult> SearchAsync(
        TicketSearchQuery query, int actorUserId, UserRole actorRole, CancellationToken cancellationToken)
    {
        if (actorRole is not (UserRole.Administrator or UserRole.Technician or UserRole.Requester))
        {
            return SearchTicketsResult.NotAllowed;
        }

        var errors = new List<string>();

        if (query.StatusId is < FirstStatusId or > LastStatusId)
        {
            errors.Add("El estado debe ser 1 (Abierto), 2 (En Proceso), 3 (Resuelto) o 4 (Cerrado).");
        }

        var search = query.Search?.Trim();
        if (search is { Length: > MaxSearchLength })
        {
            errors.Add($"La búsqueda no puede superar {MaxSearchLength} caracteres.");
        }

        if (errors.Count > 0)
        {
            return SearchTicketsResult.Invalid(errors);
        }

        var filter = new TicketFilter(
            string.IsNullOrEmpty(search) ? null : search,
            query.StatusId,
            actorRole == UserRole.Requester ? null : query.Unassigned,
            actorRole == UserRole.Technician ? actorUserId : null,
            actorRole == UserRole.Requester ? actorUserId : null);

        var tickets = await _tickets.SearchAsync(filter, cancellationToken);

        return SearchTicketsResult.Success(tickets);
    }
}