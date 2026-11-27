using Microsoft.Extensions.Logging.Abstractions;
using Tickets.Business.Models;
using Tickets.Business.Security;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Tests;

public class UserManagementServiceTests
{
    private const string ValidPassword = "Clave#Segura2026";
    private const int ActorId = 1;
    private const int TargetId = 5;

    private readonly FakeUserManagementRepository _repository = new();
    private readonly UserManagementService _service;

    public UserManagementServiceTests()
    {
        _service = new UserManagementService(_repository, new FakePasswordHasher(), NullLogger<UserManagementService>.Instance);
    }

    private static UpdateUserCommand ValidCommand(
        string? fullName = "Lucia Ramirez Gomez",
        string? email = "Lucia.Ramirez@Gmail.com",
        string? area = "Compras",
        string? specialty = null,
        bool? isActive = true,
        string? password = null) =>
        new(fullName, email, area, specialty, isActive, password);

    [Fact]
    public async Task Update_ReturnsUpdated_AndPassesChangesAndActor()
    {
        var result = await _service.UpdateAsync(TargetId, ValidCommand(), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.Updated, result.Outcome);
        Assert.Equal(1, _repository.UpdateCalls);
        Assert.Equal(TargetId, _repository.LastUserId);
        Assert.Equal(ActorId, _repository.LastActorId);
        Assert.Equal("Lucia Ramirez Gomez", result.User!.FullName);
        Assert.Equal("Compras", result.User.Area);
    }

    [Fact]
    public async Task Update_NormalizesEmailToLowercase_AndTrimsText()
    {
        await _service.UpdateAsync(
            TargetId, ValidCommand(fullName: "  Lucia Ramirez  ", email: " Lucia.Ramirez@Gmail.com ", area: " Compras "),
            ActorId, CancellationToken.None);

        Assert.Equal("lucia.ramirez@gmail.com", _repository.LastChanges!.Email);
        Assert.Equal("Lucia Ramirez", _repository.LastChanges.FullName);
        Assert.Equal("Compras", _repository.LastChanges.Area);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenUserDoesNotExist()
    {
        _repository.Existing = null;

        var result = await _service.UpdateAsync(TargetId, ValidCommand(), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.NotFound, result.Outcome);
        Assert.Equal(0, _repository.UpdateCalls);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenUserDisappearsBeforeSaving()
    {
        _repository.UpdateReturnsNull = true;

        var result = await _service.UpdateAsync(TargetId, ValidCommand(), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.NotFound, result.Outcome);
    }

    [Theory]
    [InlineData("ab", "lucia@gmail.com", "Compras")]
    [InlineData(null, "lucia@gmail.com", "Compras")]
    [InlineData("Lucia Ramirez", "correo-invalido", "Compras")]
    [InlineData("Lucia Ramirez", null, "Compras")]
    [InlineData("Lucia Ramirez", "lucia@gmail.com", "C")]
    [InlineData("Lucia Ramirez", "lucia@gmail.com", null)]
    public async Task Update_ReturnsInvalid_ForBadProfileData(string? fullName, string? email, string? area)
    {
        var result = await _service.UpdateAsync(
            TargetId, ValidCommand(fullName: fullName, email: email, area: area), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.InvalidInput, result.Outcome);
        Assert.NotEmpty(result.Errors!);
        Assert.Equal(0, _repository.UpdateCalls);
    }

    [Fact]
    public async Task Update_ReturnsInvalid_WhenIsActiveIsMissing()
    {
        var result = await _service.UpdateAsync(
            TargetId, ValidCommand(isActive: null), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.InvalidInput, result.Outcome);
        Assert.Equal(0, _repository.UpdateCalls);
    }

    [Fact]
    public async Task Update_RequiresSpecialty_ForTechnicians()
    {
        _repository.Existing = Technician();

        var result = await _service.UpdateAsync(
            TargetId, ValidCommand(specialty: " "), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.InvalidInput, result.Outcome);
        Assert.Equal(0, _repository.UpdateCalls);
    }

    [Fact]
    public async Task Update_SavesSpecialty_ForTechnicians()
    {
        _repository.Existing = Technician();

        var result = await _service.UpdateAsync(
            TargetId, ValidCommand(specialty: " Redes "), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.Updated, result.Outcome);
        Assert.Equal("Redes", _repository.LastChanges!.Specialty);
    }

    [Fact]
    public async Task Update_IgnoresSpecialty_ForNonTechnicians()
    {
        var result = await _service.UpdateAsync(
            TargetId, ValidCommand(specialty: "Redes"), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.Updated, result.Outcome);
        Assert.Null(_repository.LastChanges!.Specialty);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Update_KeepsPassword_WhenNoneIsSent(string? password)
    {
        await _service.UpdateAsync(TargetId, ValidCommand(password: password), ActorId, CancellationToken.None);

        Assert.Null(_repository.LastChanges!.PasswordHash);
    }

    [Fact]
    public async Task Update_HashesPassword_WhenSent()
    {
        await _service.UpdateAsync(TargetId, ValidCommand(password: ValidPassword), ActorId, CancellationToken.None);

        Assert.Equal("hash:" + ValidPassword, _repository.LastChanges!.PasswordHash);
        Assert.NotEqual(ValidPassword, _repository.LastChanges.PasswordHash);
    }

    [Theory]
    [InlineData("corta1A#")]
    [InlineData("sinmayusculas#2026")]
    [InlineData("SINMINUSCULAS#2026")]
    [InlineData("SinNumeros#Aqui")]
    [InlineData("SinSimbolos2026Aa")]
    public async Task Update_RejectsWeakPassword(string password)
    {
        var result = await _service.UpdateAsync(
            TargetId, ValidCommand(password: password), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.InvalidInput, result.Outcome);
        Assert.Equal(0, _repository.UpdateCalls);
    }

    [Fact]
    public async Task Update_ReturnsEmailTaken_WhenEmailBelongsToAnotherUser()
    {
        _repository.ThrowDuplicateEmail = true;

        var result = await _service.UpdateAsync(TargetId, ValidCommand(), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.EmailTaken, result.Outcome);
    }

    [Fact]
    public async Task Update_RejectsDeactivatingOwnAccount()
    {
        _repository.Existing = _repository.Existing! with { Id = ActorId };

        var result = await _service.UpdateAsync(
            ActorId, ValidCommand(isActive: false), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.CannotDeactivateSelf, result.Outcome);
        Assert.Equal(0, _repository.UpdateCalls);
    }

    [Fact]
    public async Task Update_AllowsEditingOwnAccount_WhenItStaysActive()
    {
        _repository.Existing = _repository.Existing! with { Id = ActorId };

        var result = await _service.UpdateAsync(
            ActorId, ValidCommand(isActive: true), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.Updated, result.Outcome);
    }

    [Fact]
    public async Task Update_AllowsDeactivatingAnotherUser()
    {
        var result = await _service.UpdateAsync(
            TargetId, ValidCommand(isActive: false), ActorId, CancellationToken.None);

        Assert.Equal(UpdateUserOutcome.Updated, result.Outcome);
        Assert.False(_repository.LastChanges!.IsActive);
        Assert.False(result.User!.IsActive);
    }

    [Fact]
    public async Task Search_PassesFilters_TrimmedAndParsed()
    {
        var result = await _service.SearchAsync(
            new UserSearchQuery("  lucia ", " technician ", true), CancellationToken.None);

        Assert.Equal(SearchUsersOutcome.Found, result.Outcome);
        Assert.Equal("lucia", _repository.LastFilter!.Search);
        Assert.Equal(UserRole.Technician, _repository.LastFilter.Role);
        Assert.True(_repository.LastFilter.IsActive);
    }

    [Fact]
    public async Task Search_UsesNoFilters_WhenQueryIsEmpty()
    {
        await _service.SearchAsync(new UserSearchQuery("   ", "", null), CancellationToken.None);

        Assert.Null(_repository.LastFilter!.Search);
        Assert.Null(_repository.LastFilter.Role);
        Assert.Null(_repository.LastFilter.IsActive);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("1")]
    public async Task Search_ReturnsInvalid_ForUnknownRole(string role)
    {
        var result = await _service.SearchAsync(new UserSearchQuery(null, role, null), CancellationToken.None);

        Assert.Equal(SearchUsersOutcome.InvalidInput, result.Outcome);
        Assert.Null(_repository.LastFilter);
    }

    [Fact]
    public async Task Search_ReturnsInvalid_WhenSearchTextIsTooLong()
    {
        var result = await _service.SearchAsync(
            new UserSearchQuery(new string('a', 101), null, null), CancellationToken.None);

        Assert.Equal(SearchUsersOutcome.InvalidInput, result.Outcome);
        Assert.Null(_repository.LastFilter);
    }

    private static UserDetail Technician() =>
        new(TargetId, "T5", "Tecnico Cinco", "tecnico5@gmail.com", "Tecnologia", UserRole.Technician, "Soporte", true);

    private sealed class FakeUserManagementRepository : IUserManagementRepository
    {
        public UserDetail? Existing { get; set; } =
            new(TargetId, "U5", "Lucia Ramirez", "lucia.ramirez@gmail.com", "Logistica", UserRole.Requester, null, true);

        public bool ThrowDuplicateEmail { get; set; }

        public bool UpdateReturnsNull { get; set; }

        public int UpdateCalls { get; private set; }

        public int? LastUserId { get; private set; }

        public int? LastActorId { get; private set; }

        public UserChanges? LastChanges { get; private set; }

        public UserFilter? LastFilter { get; private set; }

        public Task<IReadOnlyList<UserDetail>> SearchAsync(UserFilter filter, CancellationToken cancellationToken)
        {
            LastFilter = filter;
            IReadOnlyList<UserDetail> users = Existing is null ? Array.Empty<UserDetail>() : new[] { Existing };
            return Task.FromResult(users);
        }

        public Task<UserDetail?> FindByIdAsync(int userId, CancellationToken cancellationToken) =>
            Task.FromResult(Existing is not null && Existing.Id == userId ? Existing : null);

        public Task<UserDetail?> UpdateAsync(
            int userId, UserChanges changes, int actorUserId, CancellationToken cancellationToken)
        {
            UpdateCalls++;
            if (ThrowDuplicateEmail)
            {
                throw new EmailAlreadyExistsException();
            }

            LastUserId = userId;
            LastActorId = actorUserId;
            LastChanges = changes;

            if (UpdateReturnsNull || Existing is null)
            {
                return Task.FromResult<UserDetail?>(null);
            }

            return Task.FromResult<UserDetail?>(Existing with
            {
                FullName = changes.FullName,
                Email = changes.Email,
                Area = changes.Area,
                Specialty = changes.Specialty,
                IsActive = changes.IsActive
            });
        }
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => "hash:" + password;
    }
}