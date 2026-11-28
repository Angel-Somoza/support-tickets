using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tickets.Api.Contracts;
using Tickets.Business.Services;

namespace Tickets.Api.Controllers;

[ApiController]
[Route("api/technicians")]
[Authorize(Roles = "Administrator")]
public sealed class TechniciansController : ControllerBase
{
    private readonly TicketAssignmentService _assignmentService;

    public TechniciansController(TicketAssignmentService assignmentService)
    {
        _assignmentService = assignmentService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TechnicianResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var technicians = await _assignmentService.ListTechniciansAsync(cancellationToken);

        return Ok(technicians
            .Select(t => new TechnicianResponse(t.Id, t.Code, t.FullName, t.Specialty, t.OpenTickets))
            .ToList());
    }
}