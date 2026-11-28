using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tickets.Api.Contracts;
using Tickets.Business.Models;
using Tickets.Business.Services;

namespace Tickets.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request.Code, request.Password, cancellationToken);

        switch (result.Outcome)
        {
            case LoginOutcome.Success:
                var success = result.Success!;
                Response.Cookies.Append(AuthCookie.Name, success.Token, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Strict,
                    Path = AuthCookie.Path,
                    Expires = new DateTimeOffset(DateTime.SpecifyKind(success.ExpiresAtUtc, DateTimeKind.Utc))
                });
                return Ok(new LoginResponse(new UserSummary(success.UserId, success.FullName, success.Role.ToString())));
            case LoginOutcome.InvalidInput:
                return BadRequest(new ErrorResponse("Ingrese su código de usuario y su contraseña con un formato válido."));
            case LoginOutcome.Locked:
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    new ErrorResponse("La cuenta está bloqueada temporalmente por intentos fallidos. Intente de nuevo en unos minutos."));
            default:
                return Unauthorized(new ErrorResponse("Código de usuario o contraseña incorrectos."));
        }
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(AuthCookie.Name, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Strict,
            Path = AuthCookie.Path
        });
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Me()
    {
        var idClaim = User.FindFirst("sub")?.Value;
        var name = User.FindFirst("name")?.Value;
        var role = User.FindFirst("role")?.Value;

        if (!int.TryParse(idClaim, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            || string.IsNullOrEmpty(name)
            || string.IsNullOrEmpty(role))
        {
            return Unauthorized();
        }

        return Ok(new UserSummary(id, name, role));
    }
}