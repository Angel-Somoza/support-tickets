using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tickets.Api.Contracts;
using Tickets.Business.Models;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;

namespace Tickets.Api.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize(Roles = "Administrator,Requester")]
public sealed class TicketsController : ControllerBase
{
    private readonly TicketService _ticketService;
    private readonly TicketQueryService _ticketQueryService;
    private readonly TicketAssignmentService _assignmentService;

    public TicketsController(
        TicketService ticketService,
        TicketQueryService ticketQueryService,
        TicketAssignmentService assignmentService)
    {
        _ticketService = ticketService;
        _ticketQueryService = ticketQueryService;
        _assignmentService = assignmentService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create([FromBody] CreateTicketRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetActor(out var actorUserId, out var actorRole))
        {
            return Unauthorized();
        }

        var command = new CreateTicketCommand(request.Title, request.Description, request.RequesterUserId);

        var result = await _ticketService.CreateAsync(command, actorUserId, actorRole, cancellationToken);

        switch (result.Outcome)
        {
            case CreateTicketOutcome.Created:
                var ticket = result.Ticket!;
                return StatusCode(
                    StatusCodes.Status201Created,
                    new TicketResponse(ticket.Id, ticket.Number, ticket.Title, ticket.Description, ticket.Status, ticket.RequesterUserId));
            case CreateTicketOutcome.InvalidInput:
                return BadRequest(new ValidationErrorResponse("Revise los datos ingresados.", result.Errors!));
            case CreateTicketOutcome.RequesterNotFound:
                return NotFound(new ErrorResponse("El usuario solicitante no existe o está inactivo."));
            default:
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    new ErrorResponse("No tiene permiso para crear tickets a nombre de este usuario."));
        }
    }

    [HttpGet]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(typeof(IReadOnlyList<TicketListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Search(
        [FromQuery] string? search,
        [FromQuery] int? status,
        [FromQuery] bool? unassigned,
        CancellationToken cancellationToken)
    {
        var result = await _ticketQueryService.SearchAsync(new TicketSearchQuery(search, status, unassigned), cancellationToken);

        if (result.Outcome == SearchTicketsOutcome.InvalidInput)
        {
            return BadRequest(new ValidationErrorResponse("Revise los filtros de búsqueda.", result.Errors!));
        }

        return Ok(result.Tickets!.Select(ToResponse).ToList());
    }

    [HttpPut("{id:long:min(1)}/technician")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(typeof(TicketListItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AssignTechnician(
        long id, [FromBody] AssignTechnicianRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetActor(out var actorUserId, out var actorRole))
        {
            return Unauthorized();
        }

        var result = await _assignmentService.AssignAsync(
            id, new AssignTechnicianCommand(request.TechnicianId), actorUserId, actorRole, cancellationToken);

        return result.Outcome switch
        {
            AssignTechnicianOutcome.Assigned => Ok(ToResponse(result.Ticket!)),
            AssignTechnicianOutcome.InvalidInput => BadRequest(new ValidationErrorResponse("Revise los datos ingresados.", result.Errors!)),
            AssignTechnicianOutcome.TicketNotFound => NotFound(new ErrorResponse("El ticket no existe.")),
            AssignTechnicianOutcome.TechnicianNotFound => NotFound(new ErrorResponse("El técnico no existe o está inactivo.")),
            AssignTechnicianOutcome.TicketClosed => Conflict(new ErrorResponse("El ticket está cerrado y ya no se puede modificar.")),
            _ => StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse("No tiene permiso para asignar técnicos."))
        };
    }

    private bool TryGetActor(out int actorUserId, out UserRole actorRole)
    {
        actorRole = default;

        return int.TryParse(User.FindFirst("sub")?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out actorUserId)
               && Enum.TryParse(User.FindFirst("role")?.Value, out actorRole)
               && Enum.IsDefined(actorRole);
    }

    private static TicketListItemResponse ToResponse(TicketListItem ticket) =>
        new(
            ticket.Id,
            ticket.Number,
            ticket.Title,
            ticket.RequesterName,
            ticket.RequesterArea,
            ticket.StatusId,
            ticket.StatusName,
            ticket.TechnicianId,
            ticket.TechnicianName,
            ticket.DaysOpen,
            ticket.CreatedAt);
}