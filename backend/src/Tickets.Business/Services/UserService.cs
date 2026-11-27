using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Tickets.Business.Models;
using Tickets.Business.Security;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Business.Services;

/// <summary>User registration use case. Only an administrator may call it (checked in the controller).</summary>
public sealed class UserService
{
    private static readonly Regex EmailPattern = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    private readonly IUserRepository _users;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<UserService> _logger;

    public UserService(IUserRepository users, IPasswordHasher passwordHasher, ILogger<UserService> logger)
    {
        _users = users;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<CreateUserResult> CreateAsync(
        CreateUserCommand command, int actorUserId, CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        var fullName = (command.FullName ?? string.Empty).Trim();
        if (fullName.Length is < 3 or > 100)
        {
            errors.Add("El nombre debe tener entre 3 y 100 caracteres.");
        }

        var email = (command.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (email.Length > 150 || !EmailPattern.IsMatch(email))
        {
            errors.Add("El correo electrónico no es válido.");
        }

        var area = (command.Area ?? string.Empty).Trim();
        if (area.Length is < 2 or > 80)
        {
            errors.Add("El área debe tener entre 2 y 80 caracteres.");
        }

        if (!TryParseRole(command.Role, out var role))
        {
            errors.Add("El rol debe ser Administrator, Technician o Requester.");
        }

        errors.AddRange(PasswordPolicy.Validate(command.Password));

        string? specialty = null;
        if (role == UserRole.Technician)
        {
            specialty = (command.Specialty ?? string.Empty).Trim();
            if (specialty.Length is < 2 or > 80)
            {
                errors.Add("La especialidad del técnico debe tener entre 2 y 80 caracteres.");
            }
        }

        if (errors.Count > 0)
        {
            _logger.LogWarning("User registration rejected by {ActorUserId}: {ErrorCount} validation errors", actorUserId, errors.Count);
            return CreateUserResult.Invalid(errors);
        }

        var newUser = new NewUser(fullName, email, area, role, _passwordHasher.Hash(command.Password!), specialty);

        try
        {
            var created = await _users.CreateAsync(newUser, actorUserId, cancellationToken);
            _logger.LogInformation(
                "User {UserCode} with role {Role} created by user {ActorUserId}", created.Code, created.Role, actorUserId);
            return CreateUserResult.Success(created);
        }
        catch (EmailAlreadyExistsException)
        {
            _logger.LogWarning("User registration rejected by {ActorUserId}: email already registered", actorUserId);
            return CreateUserResult.DuplicateEmail;
        }
    }

    // Enum.TryParse also accepts numbers ("1"); only the role names are valid here
    private static bool TryParseRole(string? value, out UserRole role)
    {
        role = default;
        var name = (value ?? string.Empty).Trim();

        return Enum.GetNames<UserRole>().Contains(name, StringComparer.OrdinalIgnoreCase)
               && Enum.TryParse(name, ignoreCase: true, out role);
    }
}