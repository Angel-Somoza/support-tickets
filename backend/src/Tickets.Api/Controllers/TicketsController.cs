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

    public TicketsController(TicketService ticketService)
    {
        _ticketService = ticketService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create([FromBody] CreateTicketRequest request, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var actorUserId)
            || !Enum.TryParse<UserRole>(User.FindFirst("role")?.Value, out var actorRole)
            || !Enum.IsDefined(actorRole))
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
}