using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tickets.Api.Contracts;
using Tickets.Business.Models;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;

namespace Tickets.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Administrator")]
public sealed class UsersController : ControllerBase
{
    private readonly UserService _userService;
    private readonly UserManagementService _userManagementService;

    public UsersController(UserService userService, UserManagementService userManagementService)
    {
        _userService = userService;
        _userManagementService = userManagementService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetActorUserId(out var actorUserId))
        {
            return Unauthorized();
        }

        var command = new CreateUserCommand(
            request.FullName, request.Email, request.Area, request.Role, request.Password, request.Specialty);

        var result = await _userService.CreateAsync(command, actorUserId, cancellationToken);

        switch (result.Outcome)
        {
            case CreateUserOutcome.Created:
                var user = result.User!;
                return StatusCode(
                    StatusCodes.Status201Created,
                    new UserResponse(user.Id, user.Code, user.FullName, user.Email, user.Area, user.Role.ToString(), user.Specialty));
            case CreateUserOutcome.InvalidInput:
                return BadRequest(new ValidationErrorResponse("Revise los datos ingresados.", result.Errors!));
            default:
                return Conflict(new ErrorResponse("Ya existe un usuario con ese correo electrónico."));
        }
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UserDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Search(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] bool? active,
        CancellationToken cancellationToken)
    {
        var result = await _userManagementService.SearchAsync(new UserSearchQuery(search, role, active), cancellationToken);

        if (result.Outcome == SearchUsersOutcome.InvalidInput)
        {
            return BadRequest(new ValidationErrorResponse("Revise los filtros de búsqueda.", result.Errors!));
        }

        return Ok(result.Users!.Select(ToResponse).ToList());
    }

    [HttpGet("{id:int:min(1)}")]
    [ProducesResponseType(typeof(UserDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        var user = await _userManagementService.FindAsync(id, cancellationToken);

        return user is null
            ? NotFound(new ErrorResponse("Usuario no encontrado."))
            : Ok(ToResponse(user));
    }

    [HttpPut("{id:int:min(1)}")]
    [ProducesResponseType(typeof(UserDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetActorUserId(out var actorUserId))
        {
            return Unauthorized();
        }

        var command = new UpdateUserCommand(
            request.FullName, request.Email, request.Area, request.Specialty, request.IsActive, request.Password);

        var result = await _userManagementService.UpdateAsync(id, command, actorUserId, cancellationToken);

        return result.Outcome switch
        {
            UpdateUserOutcome.Updated => Ok(ToResponse(result.User!)),
            UpdateUserOutcome.InvalidInput => BadRequest(new ValidationErrorResponse("Revise los datos ingresados.", result.Errors!)),
            UpdateUserOutcome.NotFound => NotFound(new ErrorResponse("Usuario no encontrado.")),
            UpdateUserOutcome.CannotDeactivateSelf => Conflict(new ErrorResponse("No puede desactivar su propia cuenta.")),
            _ => Conflict(new ErrorResponse("Ya existe un usuario con ese correo electrónico."))
        };
    }

    private bool TryGetActorUserId(out int actorUserId) =>
        int.TryParse(User.FindFirst("sub")?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out actorUserId);

    private static UserDetailResponse ToResponse(UserDetail user) =>
        new(user.Id, user.Code, user.FullName, user.Email, user.Area, user.Role.ToString(), user.Specialty, user.IsActive);
}