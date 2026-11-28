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
[Authorize]
public sealed class TicketsController : ControllerBase
{
    private readonly TicketService _ticketService;
    private readonly TicketQueryService _ticketQueryService;
    private readonly TicketEditService _editService;
    private readonly TicketAssignmentService _assignmentService;
    private readonly TicketStatusService _statusService;

    public TicketsController(
        TicketService ticketService,
        TicketQueryService ticketQueryService,
        TicketEditService editService,
        TicketAssignmentService assignmentService,
        TicketStatusService statusService)
    {
        _ticketService = ticketService;
        _ticketQueryService = ticketQueryService;
        _editService = editService;
        _assignmentService = assignmentService;
        _statusService = statusService;
    }

    [HttpPost]
    [Authorize(Roles = "Administrator,Requester")]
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
    [Authorize(Roles = "Administrator,Technician,Requester")]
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
        if (!TryGetActor(out var actorUserId, out var actorRole))
        {
            return Unauthorized();
        }

        var result = await _ticketQueryService.SearchAsync(
            new TicketSearchQuery(search, status, unassigned), actorUserId, actorRole, cancellationToken);

        return result.Outcome switch
        {
            SearchTicketsOutcome.Found => Ok(result.Tickets!.Select(ToResponse).ToList()),
            SearchTicketsOutcome.InvalidInput => BadRequest(new ValidationErrorResponse("Revise los filtros de búsqueda.", result.Errors!)),
            _ => StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse("No tiene permiso para consultar tickets."))
        };
    }

    [HttpGet("{id:long:min(1)}")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(typeof(TicketDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTicket(long id, CancellationToken cancellationToken)
    {
        if (!TryGetActor(out var actorUserId, out var actorRole))
        {
            return Unauthorized();
        }

        var result = await _editService.GetAsync(id, actorUserId, actorRole, cancellationToken);

        return result.Outcome switch
        {
            GetTicketOutcome.Found => Ok(ToDetailResponse(result.Ticket!)),
            GetTicketOutcome.TicketNotFound => NotFound(new ErrorResponse("El ticket no existe.")),
            _ => StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse("No tiene permiso para consultar este ticket."))
        };
    }

    [HttpPut("{id:long:min(1)}")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(typeof(TicketDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EditTicket(
        long id, [FromBody] EditTicketRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetActor(out var actorUserId, out var actorRole))
        {
            return Unauthorized();
        }

        var result = await _editService.EditAsync(
            id, new EditTicketCommand(request.Title, request.Description), actorUserId, actorRole, cancellationToken);

        return result.Outcome switch
        {
            EditTicketOutcome.Updated => Ok(ToDetailResponse(result.Ticket!)),
            EditTicketOutcome.InvalidInput => BadRequest(new ValidationErrorResponse("Revise los datos ingresados.", result.Errors!)),
            EditTicketOutcome.TicketNotFound => NotFound(new ErrorResponse("El ticket no existe.")),
            EditTicketOutcome.TicketClosed => Conflict(new ErrorResponse("El ticket está cerrado y ya no se puede modificar.")),
            _ => StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse("No tiene permiso para editar tickets."))
        };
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

    [HttpPut("{id:long:min(1)}/status")]
    [Authorize(Roles = "Administrator,Technician")]
    [ProducesResponseType(typeof(TicketListItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeStatus(
        long id, [FromBody] ChangeStatusRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetActor(out var actorUserId, out var actorRole))
        {
            return Unauthorized();
        }

        var result = await _statusService.ChangeAsync(
            id, new ChangeStatusCommand(request.StatusId), actorUserId, actorRole, cancellationToken);

        return result.Outcome switch
        {
            ChangeStatusOutcome.Changed => Ok(ToResponse(result.Ticket!)),
            ChangeStatusOutcome.InvalidInput => BadRequest(new ValidationErrorResponse("Revise los datos ingresados.", result.Errors!)),
            ChangeStatusOutcome.TicketNotFound => NotFound(new ErrorResponse("El ticket no existe.")),
            ChangeStatusOutcome.TicketClosed => Conflict(new ErrorResponse("El ticket está cerrado y ya no se puede modificar.")),
            ChangeStatusOutcome.TicketWithoutTechnician => Conflict(new ErrorResponse("El ticket no tiene técnico asignado. Asigne uno antes de cambiar su estado.")),
            ChangeStatusOutcome.TransitionNotAllowed => Conflict(new ErrorResponse(result.Detail ?? "El cambio de estado no está permitido.")),
            _ => StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse("No tiene permiso para cambiar el estado de este ticket."))
        };
    }

    private bool TryGetActor(out int actorUserId, out UserRole actorRole)
    {
        actorRole = default;

        return int.TryParse(User.FindFirst("sub")?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out actorUserId)
               && Enum.TryParse(User.FindFirst("role")?.Value, out actorRole)
               && Enum.IsDefined(actorRole);
    }

    private static TicketDetailResponse ToDetailResponse(TicketDetail ticket) =>
        new(ticket.Id, ticket.Number, ticket.Title, ticket.Description, ticket.StatusId, ticket.StatusName);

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