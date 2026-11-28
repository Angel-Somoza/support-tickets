using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tickets.Api.Contracts;
using Tickets.Business.Models;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;

namespace Tickets.Api.Controllers;

[ApiController]
[Route("api/tickets/{id:long:min(1)}/history")]
[Authorize(Roles = "Administrator,Technician,Requester")]
public sealed class TicketHistoryController : ControllerBase
{
    private readonly TicketHistoryService _historyService;

    public TicketHistoryController(TicketHistoryService historyService)
    {
        _historyService = historyService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(TicketHistoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(long id, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var actorUserId)
            || !Enum.TryParse(User.FindFirst("role")?.Value, out UserRole actorRole)
            || !Enum.IsDefined(actorRole))
        {
            return Unauthorized();
        }

        var result = await _historyService.GetAsync(id, actorUserId, actorRole, cancellationToken);

        switch (result.Outcome)
        {
            case TicketHistoryOutcome.Found:
                var ticket = result.Ticket!;
                var entries = result.Entries!
                    .Select(e => new TicketHistoryEntryResponse(
                        e.Id,
                        e.Action,
                        e.Description,
                        e.PreviousStatus,
                        e.NewStatus,
                        e.PreviousTechnician,
                        e.NewTechnician,
                        e.ChangedBy,
                        e.ChangedAt))
                    .ToList();
                return Ok(new TicketHistoryResponse(
                    ticket.Id, ticket.Number, ticket.Title, ticket.StatusName, ticket.TechnicianName, entries));
            case TicketHistoryOutcome.TicketNotFound:
                return NotFound(new ErrorResponse("El ticket no existe."));
            default:
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    new ErrorResponse("No tiene permiso para consultar el historial de este ticket."));
        }
    }
}