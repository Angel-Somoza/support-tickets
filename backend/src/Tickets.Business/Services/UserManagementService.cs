using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Tickets.Business.Models;
using Tickets.Business.Security;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Business.Services;

public sealed class UserManagementService
{
    private const int MaxSearchLength = 100;

    private static readonly Regex EmailPattern = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    private readonly IUserManagementRepository _users;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<UserManagementService> _logger;

    public UserManagementService(
        IUserManagementRepository users,
        IPasswordHasher passwordHasher,
        ILogger<UserManagementService> logger)
    {
        _users = users;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<SearchUsersResult> SearchAsync(UserSearchQuery query, CancellationToken cancellationToken)
    {
        UserRole? role = null;
        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            if (!TryParseRole(query.Role, out var parsedRole))
            {
                return SearchUsersResult.Invalid(new[] { "El rol debe ser Administrator, Technician o Requester." });
            }

            role = parsedRole;
        }

        var search = query.Search?.Trim();
        if (search is { Length: > MaxSearchLength })
        {
            return SearchUsersResult.Invalid(new[] { $"La búsqueda no puede superar {MaxSearchLength} caracteres." });
        }

        var filter = new UserFilter(string.IsNullOrEmpty(search) ? null : search, role, query.IsActive);
        var users = await _users.SearchAsync(filter, cancellationToken);

        return SearchUsersResult.Success(users);
    }

    public Task<UserDetail?> FindAsync(int userId, CancellationToken cancellationToken) =>
        _users.FindByIdAsync(userId, cancellationToken);

    public async Task<UpdateUserResult> UpdateAsync(
        int userId, UpdateUserCommand command, int actorUserId, CancellationToken cancellationToken)
    {
        var existing = await _users.FindByIdAsync(userId, cancellationToken);
        if (existing is null)
        {
            return UpdateUserResult.NotFound;
        }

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

        if (command.IsActive is null)
        {
            errors.Add("Debe indicar si el usuario está activo.");
        }

        string? specialty = null;
        if (existing.Role == UserRole.Technician)
        {
            specialty = (command.Specialty ?? string.Empty).Trim();
            if (specialty.Length is < 2 or > 80)
            {
                errors.Add("La especialidad del técnico debe tener entre 2 y 80 caracteres.");
            }
        }

        var changesPassword = !string.IsNullOrEmpty(command.Password);
        if (changesPassword)
        {
            errors.AddRange(PasswordPolicy.Validate(command.Password));
        }

        if (errors.Count > 0)
        {
            _logger.LogWarning(
                "User update rejected for {UserId} by {ActorUserId}: {ErrorCount} validation errors",
                userId, actorUserId, errors.Count);
            return UpdateUserResult.Invalid(errors);
        }

        var isActive = command.IsActive!.Value;
        if (userId == actorUserId && !isActive)
        {
            _logger.LogWarning("User {ActorUserId} tried to deactivate their own account", actorUserId);
            return UpdateUserResult.SelfDeactivation;
        }

        var changes = new UserChanges(
            fullName,
            email,
            area,
            specialty,
            isActive,
            changesPassword ? _passwordHasher.Hash(command.Password!) : null);

        try
        {
            var updated = await _users.UpdateAsync(userId, changes, actorUserId, cancellationToken);
            if (updated is null)
            {
                return UpdateUserResult.NotFound;
            }

            _logger.LogInformation(
                "User {UserCode} updated by user {ActorUserId} (active: {IsActive}, passwordChanged: {PasswordChanged})",
                updated.Code, actorUserId, updated.IsActive, changesPassword);
            return UpdateUserResult.Success(updated);
        }
        catch (EmailAlreadyExistsException)
        {
            _logger.LogWarning("User update rejected for {UserId} by {ActorUserId}: email already registered", userId, actorUserId);
            return UpdateUserResult.DuplicateEmail;
        }
    }

    private static bool TryParseRole(string? value, out UserRole role)
    {
        role = default;
        var name = (value ?? string.Empty).Trim();

        return Enum.GetNames<UserRole>().Contains(name, StringComparer.OrdinalIgnoreCase)
               && Enum.TryParse(name, ignoreCase: true, out role);
    }
}