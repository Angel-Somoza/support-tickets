using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tickets.Api.Contracts;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;

namespace Tickets.Api.Controllers;

[ApiController]
[Route("api/statuses")]
[Authorize(Roles = "Administrator,Technician")]
public sealed class StatusesController : ControllerBase
{
    private readonly TicketStatusService _statusService;

    public StatusesController(TicketStatusService statusService)
    {
        _statusService = statusService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<StatusResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        if (!Enum.TryParse(User.FindFirst("role")?.Value, out UserRole actorRole) || !Enum.IsDefined(actorRole))
        {
            return Unauthorized();
        }

        var statuses = await _statusService.ListStatusesAsync(actorRole, cancellationToken);

        return Ok(statuses.Select(s => new StatusResponse(s.Id, s.Name, s.NextStatusIds)).ToList());
    }
}